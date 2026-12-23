using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using UnityEditor;
using UnityEngine;
using DungeonMerchant.Player;

// [BC-EDITOR][BC-DATA] Nhập dữ liệu vật phẩm từ file Excel -> tạo/cập nhật các ScriptableObject ItemData.
public static class ItemDatabaseExcelImporter
{
    private const string WorkbookPath = "Assets/Game/Data/Items/Dungeon_Merchant_Items_Complete.xlsx";
    private const string GeneratedFolder = "Assets/Game/Data/Items/Generated";
    // Items cut from the game that the workbook still lists (I150: the dungeon shield).
    private static readonly HashSet<string> RemovedItemIds = new HashSet<string> { "I150" };
    private const string DatabasePath = "Assets/Game/Data/Items/ItemDatabase.asset";

    private static readonly XNamespace MainNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace RelationshipNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace PackageRelationshipNs = "http://schemas.openxmlformats.org/package/2006/relationships";

    [MenuItem("Dungeon Merchant/Player/Test/Add 80 EXP")]
    private static void AddTestExperience()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogWarning("Enter Play Mode before adding test EXP.");
            return;
        }
        PlayerStats stats = UnityEngine.Object.FindFirstObjectByType<PlayerStats>();
        if (stats == null)
        {
            Debug.LogWarning("No PlayerStats found in the active scene.");
            return;
        }
        bool added = stats.AddExperience(80);
        Debug.Log(added ? "Test EXP added. Level: " + stats.Level + ", total EXP: " + stats.TotalExperience
            : "EXP not added: maximum level reached.");
    }

    [MenuItem("Dungeon Merchant/Items/Import Player Progression")]
    public static void ImportPlayerProgression()
    {
        try
        {
            var sheets = ReadWorkbook(WorkbookPath, out Dictionary<string, int> uncachedFormulas);
            EnsureCachedValuesPresent(uncachedFormulas, "PlayerProgression");
            var rows = GetRows(sheets, "PlayerProgression");
            var levels = new List<PlayerProgressionRow>();
            foreach (var row in rows)
            {
                int level = IntValue(row, "Level", 0);
                if (level == 0) continue;
                var value = new PlayerProgressionRow
                {
                    Level = level,
                    RequiredEXP = IntValue(row, "RequiredEXP", -1),
                    TotalEXP = IntValue(row, "TotalEXP", -1),
                    MaxHP = IntValue(row, "MaxHP", 0),
                    MaxMana = IntValue(row, "MaxMana", 0),
                    Attack = IntValue(row, "Attack", 0),
                    MagicPower = IntValue(row, "MagicPower", 0),
                    Defense = IntValue(row, "Defense", 0),
                    MagicDefense = IntValue(row, "MagicDefense", 0),
                    CritRate = FloatValue(row, "CritRate", 0),
                    CritDamage = FloatValue(row, "CritDamage", 1),
                    AttackSpeed = FloatValue(row, "AttackSpeed", 1),
                    MoveSpeed = FloatValue(row, "MoveSpeed", 0),
                    SkillPoints = IntValue(row, "SkillPoints", 0),
                    MaxStamina = IntValue(row, "MaxStamina", 0)
                };
                if (value.Level != levels.Count + 1 || value.MaxHP <= 0 || value.TotalEXP < 0 ||
                    value.RequiredEXP < 0 || (levels.Count == 0 && value.TotalEXP != 0) ||
                    (levels.Count > 0 && value.TotalEXP != levels[levels.Count - 1].TotalEXP + levels[levels.Count - 1].RequiredEXP))
                    throw new InvalidDataException("Invalid progression row at level " + level);
                levels.Add(value);
            }
            if (levels.Count == 0 || levels[levels.Count - 1].RequiredEXP != 0)
                throw new InvalidDataException("Progression must end with a maximum level (RequiredEXP = 0).");

            EnsureFolder("Assets/Game/Resources");
            const string output = "Assets/Game/Resources/PlayerProgression.json";
            File.WriteAllText(output, JsonUtility.ToJson(new PlayerProgressionTable { levels = levels.ToArray() }, true));
            AssetDatabase.ImportAsset(output, ImportAssetOptions.ForceUpdate);
            Debug.Log("Imported player progression: " + levels.Count + " levels from " + WorkbookPath);
        }
        catch (Exception exception)
        {
            Debug.LogError("Player progression import failed: " + exception.Message);
        }
    }

    [MenuItem("Dungeon Merchant/Items/Import Complete Workbook")]
    public static void ImportCompleteWorkbook()
    {
        if (!File.Exists(WorkbookPath))
        {
            Debug.LogError($"Item workbook not found: {WorkbookPath}");
            return;
        }

        try
        {
            EnsureFolder(GeneratedFolder);
            Dictionary<string, List<Dictionary<string, string>>> sheets = ReadWorkbook(WorkbookPath, out Dictionary<string, int> uncachedFormulas);
            EnsureCachedValuesPresent(uncachedFormulas, "Items", "Equipment", "Consumables");
            List<Dictionary<string, string>> itemRows = GetRows(sheets, "Items");
            List<Dictionary<string, string>> equipmentRows = GetRows(sheets, "Equipment");
            List<Dictionary<string, string>> consumableRows = GetRows(sheets, "Consumables");

            Dictionary<string, ItemData> existingById = IndexExistingItemsById(GeneratedFolder);
            Dictionary<string, Dictionary<string, string>> equipmentById = IndexById(equipmentRows, "ItemID");
            Dictionary<string, Dictionary<string, string>> consumablesById = IndexById(consumableRows, "ItemID");
            List<ItemData> importedItems = new List<ItemData>();
            int created = 0;
            int updated = 0;
            int missingIcons = 0;

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (Dictionary<string, string> row in itemRows)
                {
                    string itemId = Value(row, "ItemID");
                    if (string.IsNullOrWhiteSpace(itemId) || itemId == "ItemID" || RemovedItemIds.Contains(itemId.Trim()))
                    {
                        continue;
                    }

                    string itemName = Value(row, "Tên vật phẩm");
                    string assetPath = $"{GeneratedFolder}/{SafeFileName(itemId + "_" + itemName)}.asset";
                    if (!existingById.TryGetValue(itemId.Trim(), out ItemData item) || item == null)
                    {
                        item = AssetDatabase.LoadAssetAtPath<ItemData>(assetPath);
                    }
                    if (item == null)
                    {
                        item = ScriptableObject.CreateInstance<ItemData>();
                        AssetDatabase.CreateAsset(item, assetPath);
                        existingById[itemId.Trim()] = item;
                        created++;
                    }
                    else
                    {
                        updated++;
                    }

                    SerializedObject serialized = new SerializedObject(item);
                    SetString(serialized, "itemId", itemId);
                    SetString(serialized, "itemName", itemName);
                    SetString(serialized, "description", Value(row, "Description", "Mô tả hình ảnh"));
                    SetEnum(serialized, "category", Value(row, "Category", "Nhóm"), ItemCategory.Material);
                    SetEnum(serialized, "rarity", Value(row, "Rarity"), ItemRarity.Common);
                    SetInt(serialized, "maxStack", IntValue(row, "Stack tối đa", 1));
                    SetInt(serialized, "buyPrice", IntValue(row, "BuyPrice", IntValue(row, "Giá trị tham khảo (vàng)", 0)));
                    SetInt(serialized, "sellPrice", IntValue(row, "SellPrice", 0));
                    SetInt(serialized, "requiredLevel", IntValue(row, "RequiredLevel", IntValue(row, "Cấp", 1)));
                    SetFloat(serialized, "weight", FloatValue(row, "Weight", 0f));
                    SetBool(serialized, "isTradable", BoolValue(row, "IsTradable", true));
                    SetBool(serialized, "isCraftable", BoolValue(row, "IsCraftable", false));

                    string iconPath = Value(row, "IconPath");
                    Sprite icon = string.IsNullOrWhiteSpace(iconPath)
                        ? item.Icon
                        : AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
                    if (icon == null && !string.IsNullOrWhiteSpace(iconPath))
                    {
                        missingIcons++;
                        Debug.LogWarning($"Icon not found for {itemId}: {iconPath}");
                    }
                    if (!string.IsNullOrWhiteSpace(iconPath) || item.Icon == null)
                    {
                        SetObject(serialized, "icon", icon);
                    }

                    if (equipmentById.TryGetValue(itemId, out Dictionary<string, string> equipment))
                    {
                        SetEnum(serialized, "equipmentSlot", Value(equipment, "EquipmentSlot", "Vị trí"), EquipmentSlot.None);
                        SetInt(serialized, "attackBonus", IntValue(equipment, "AttackBonus", 0));
                        SetInt(serialized, "magicPowerBonus", IntValue(equipment, "MagicPowerBonus", 0));
                        SetInt(serialized, "hpBonus", IntValue(equipment, "HPBonus", 0));
                        SetInt(serialized, "manaBonus", IntValue(equipment, "ManaBonus", 0));
                        SetInt(serialized, "defenseBonus", IntValue(equipment, "DefenseBonus", 0));
                        SetInt(serialized, "magicDefenseBonus", IntValue(equipment, "MagicDefenseBonus", 0));
                        SetFloat(serialized, "critRateBonus", FloatValue(equipment, "CritRateBonus", 0f));
                        SetFloat(serialized, "critDamageBonus", FloatValue(equipment, "CritDamageBonus", 0f));
                        SetFloat(serialized, "attackSpeedBonus", FloatValue(equipment, "AttackSpeedBonus", 0f));
                        SetFloat(serialized, "moveSpeedBonus", FloatValue(equipment, "MoveSpeedBonus", 0f));
                        SetFloat(serialized, "cooldownRateBonus", FloatValue(equipment, "CooldownRateBonus", 0f));
                        SetFloat(serialized, "luckBonus", FloatValue(equipment, "LuckBonus", 0f));
                        SetInt(serialized, "durability", IntValue(equipment, "Durability", 0));
                    }

                    if (consumablesById.TryGetValue(itemId, out Dictionary<string, string> consumable))
                    {
                        SetEnum(serialized, "effectType", Value(consumable, "EffectType", "Loại hiệu quả"), ItemEffectType.None);
                        SetFloat(serialized, "effectValue", FloatValue(consumable, "Giá trị", 0f));
                        SetFloat(serialized, "effectDuration", FloatValue(consumable, "Thời lượng (giây)", 0f));
                        SetFloat(serialized, "cooldown", FloatValue(consumable, "Hồi chiêu (giây)", 0f));
                        SetString(serialized, "statusEffectId", Value(consumable, "StatusID"));
                        SetBool(serialized, "removeEffectOnDeath", BoolValue(consumable, "RemoveOnDeath", false));
                    }

                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(item);
                    importedItems.Add(item);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            ItemDatabase database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DatabasePath);
            if (database == null)
            {
                Debug.LogError($"ItemDatabase asset not found: {DatabasePath}");
                return;
            }

            SerializedObject databaseSerialized = new SerializedObject(database);
            SerializedProperty itemList = databaseSerialized.FindProperty("items");
            itemList.arraySize = importedItems.Count;
            for (int i = 0; i < importedItems.Count; i++)
            {
                itemList.GetArrayElementAtIndex(i).objectReferenceValue = importedItems[i];
            }
            databaseSerialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"Item import complete: {importedItems.Count} items ({created} created, {updated} updated, {missingIcons} missing icons). Database: {DatabasePath}");
        }
        catch (Exception exception)
        {
            Debug.LogError($"Item import failed: {exception.Message}\n{exception.StackTrace}");
        }
    }

    private static Dictionary<string, List<Dictionary<string, string>>> ReadWorkbook(string path)
    {
        return ReadWorkbook(path, out _);
    }

    private static Dictionary<string, List<Dictionary<string, string>>> ReadWorkbook(string path, out Dictionary<string, int> uncachedFormulaCounts)
    {
        uncachedFormulaCounts = new Dictionary<string, int>();
        Dictionary<string, List<Dictionary<string, string>>> result = new Dictionary<string, List<Dictionary<string, string>>>();
        using (ZipArchive archive = ZipFile.OpenRead(path))
        {
            Dictionary<int, string> sharedStrings = ReadSharedStrings(archive);
            XDocument workbook = XDocument.Load(archive.GetEntry("xl/workbook.xml").Open());
            XDocument relationships = XDocument.Load(archive.GetEntry("xl/_rels/workbook.xml.rels").Open());
            Dictionary<string, string> relationTargets = relationships.Root
                .Elements(PackageRelationshipNs + "Relationship")
                .ToDictionary(element => (string)element.Attribute("Id"), element => ((string)element.Attribute("Target") ?? string.Empty).TrimStart('/'));

            XElement sheetsElement = workbook.Root.Element(MainNs + "sheets");
            foreach (XElement sheet in sheetsElement.Elements(MainNs + "sheet"))
            {
                string name = (string)sheet.Attribute("name");
                string relationId = (string)sheet.Attribute(RelationshipNs + "id");
                if (!relationTargets.TryGetValue(relationId, out string target))
                {
                    continue;
                }

                string entryName = target.StartsWith("xl/", StringComparison.Ordinal)
                    ? target
                    : "xl/" + target;
                ZipArchiveEntry entry = archive.GetEntry(entryName);
                if (entry == null)
                {
                    continue;
                }

                XDocument sheetDocument = XDocument.Load(entry.Open());
                List<XElement> rows = sheetDocument.Descendants(MainNs + "row").ToList();
                if (rows.Count == 0)
                {
                    result[name] = new List<Dictionary<string, string>>();
                    continue;
                }

                int uncachedInSheet = 0;
                Dictionary<string, string> header = ReadRow(rows[0], sharedStrings, ref uncachedInSheet);
                List<Dictionary<string, string>> data = new List<Dictionary<string, string>>();
                foreach (XElement row in rows.Skip(1))
                {
                    Dictionary<string, string> cells = ReadRow(row, sharedStrings, ref uncachedInSheet);
                    Dictionary<string, string> named = new Dictionary<string, string>();
                    foreach (KeyValuePair<string, string> cell in cells)
                    {
                        if (header.TryGetValue(cell.Key, out string columnName) && !string.IsNullOrWhiteSpace(columnName))
                        {
                            named[columnName] = cell.Value;
                        }
                    }
                    data.Add(named);
                }
                result[name] = data;
                uncachedFormulaCounts[name] = uncachedInSheet;
            }
        }
        return result;
    }

    private static void EnsureCachedValuesPresent(Dictionary<string, int> uncachedFormulaCounts, params string[] sheetNames)
    {
        List<string> badSheets = new List<string>();
        foreach (string sheetName in sheetNames)
        {
            if (uncachedFormulaCounts.TryGetValue(sheetName, out int count) && count > 0)
            {
                badSheets.Add($"{sheetName} ({count})");
            }
        }
        if (badSheets.Count > 0)
        {
            throw new InvalidDataException(
                $"Aborted import to prevent data loss: workbook '{WorkbookPath}' has formula cells without cached values in [{string.Join(", ", badSheets)}]. " +
                "Open the .xlsx file in Microsoft Excel and Save (Ctrl+S) so cached formula values are written before importing.");
        }
    }

    private static Dictionary<string, ItemData> IndexExistingItemsById(string folder)
    {
        Dictionary<string, ItemData> map = new Dictionary<string, ItemData>(StringComparer.OrdinalIgnoreCase);
        if (!AssetDatabase.IsValidFolder(folder))
        {
            return map;
        }
        foreach (string guid in AssetDatabase.FindAssets("t:ItemData", new[] { folder }))
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            ItemData existing = AssetDatabase.LoadAssetAtPath<ItemData>(assetPath);
            if (existing != null && !string.IsNullOrWhiteSpace(existing.ItemId) && !map.ContainsKey(existing.ItemId.Trim()))
            {
                map[existing.ItemId.Trim()] = existing;
            }
        }
        return map;
    }

    private static Dictionary<int, string> ReadSharedStrings(ZipArchive archive)
    {
        Dictionary<int, string> values = new Dictionary<int, string>();
        ZipArchiveEntry entry = archive.GetEntry("xl/sharedStrings.xml");
        if (entry == null)
        {
            return values;
        }

        XDocument document = XDocument.Load(entry.Open());
        int index = 0;
        foreach (XElement sharedString in document.Descendants(MainNs + "si"))
        {
            values[index++] = string.Concat(sharedString.Descendants(MainNs + "t").Select(text => text.Value));
        }
        return values;
    }

    private static Dictionary<string, string> ReadRow(XElement row, Dictionary<int, string> sharedStrings, ref int uncachedFormulaCells)
    {
        Dictionary<string, string> values = new Dictionary<string, string>();
        foreach (XElement cell in row.Elements(MainNs + "c"))
        {
            string reference = (string)cell.Attribute("r") ?? string.Empty;
            string column = new string(reference.TakeWhile(char.IsLetter).ToArray());
            string type = (string)cell.Attribute("t") ?? string.Empty;
            string value = string.Empty;

            if (type == "inlineStr")
            {
                value = string.Concat(cell.Descendants(MainNs + "t").Select(text => text.Value));
            }
            else
            {
                XElement vEl = cell.Element(MainNs + "v");
                if (cell.Element(MainNs + "f") != null && (vEl == null || string.IsNullOrEmpty(vEl.Value)))
                {
                    uncachedFormulaCells++;
                }
                string raw = vEl?.Value ?? string.Empty;
                if (type == "s" && int.TryParse(raw, out int sharedIndex))
                {
                    sharedStrings.TryGetValue(sharedIndex, out value);
                }
                else
                {
                    value = raw;
                }
            }
            values[column] = value ?? string.Empty;
        }
        return values;
    }

    private static List<Dictionary<string, string>> GetRows(Dictionary<string, List<Dictionary<string, string>>> sheets, string sheetName)
    {
        return sheets.TryGetValue(sheetName, out List<Dictionary<string, string>> rows)
            ? rows
            : new List<Dictionary<string, string>>();
    }

    private static Dictionary<string, Dictionary<string, string>> IndexById(List<Dictionary<string, string>> rows, string idColumn)
    {
        Dictionary<string, Dictionary<string, string>> index = new Dictionary<string, Dictionary<string, string>>();
        foreach (Dictionary<string, string> row in rows)
        {
            string id = Value(row, idColumn);
            if (!string.IsNullOrWhiteSpace(id))
            {
                index[id] = row;
            }
        }
        return index;
    }

    private static string Value(Dictionary<string, string> row, params string[] keys)
    {
        foreach (string key in keys)
        {
            if (row.TryGetValue(key, out string value) && !string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }
        return string.Empty;
    }

    private static int IntValue(Dictionary<string, string> row, string key, int fallback)
    {
        return int.TryParse(Value(row, key), out int value) ? value : fallback;
    }

    private static float FloatValue(Dictionary<string, string> row, string key, float fallback)
    {
        return float.TryParse(Value(row, key), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float value)
            ? value
            : fallback;
    }

    private static bool BoolValue(Dictionary<string, string> row, string key, bool fallback)
    {
        string value = Value(row, key).ToLowerInvariant();
        if (value == "1" || value == "true" || value == "yes" || value == "có")
        {
            return true;
        }
        if (value == "0" || value == "false" || value == "no" || value == "không")
        {
            return false;
        }
        return fallback;
    }

    private static void SetString(SerializedObject serialized, string propertyName, string value)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property != null)
        {
            property.stringValue = value ?? string.Empty;
        }
    }

    private static void SetInt(SerializedObject serialized, string propertyName, int value)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property != null)
        {
            property.intValue = value;
        }
    }

    private static void SetFloat(SerializedObject serialized, string propertyName, float value)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property != null)
        {
            property.floatValue = value;
        }
    }

    private static void SetBool(SerializedObject serialized, string propertyName, bool value)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property != null)
        {
            property.boolValue = value;
        }
    }

    private static void SetObject(SerializedObject serialized, string propertyName, UnityEngine.Object value)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property != null)
        {
            property.objectReferenceValue = value;
        }
    }

    private static void SetEnum<T>(SerializedObject serialized, string propertyName, string value, T fallback) where T : struct
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
        {
            return;
        }

        if (!Enum.TryParse(value, true, out T parsed))
        {
            parsed = fallback;
        }
        property.enumValueIndex = Convert.ToInt32(parsed);
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder))
        {
            return;
        }

        string[] segments = folder.Split('/');
        string current = segments[0];
        for (int i = 1; i < segments.Length; i++)
        {
            string next = current + "/" + segments[i];
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, segments[i]);
            }
            current = next;
        }
    }

    private static string SafeFileName(string value)
    {
        foreach (char invalid in Path.GetInvalidFileNameChars())
        {
            value = value.Replace(invalid.ToString(), string.Empty);
        }
        return value.Replace("/", "_").Replace("\\", "_").Replace(" ", "_");
    }
}
