using System;
using System.Collections.Generic;
using DungeonMerchant.Core;
using DungeonMerchant.Player;
using FourSeasonsWorld;
using UnityEditor;
using UnityEngine;

/// <summary>One-click editor validator for all runtime databases, catalogs, and JSON tables.</summary>
public static class DatabaseValidationTool
{
    private const string MainDatabasePath = "Assets/Game/Data/Items/ItemDatabase.asset";
    private const string OutdoorWorldPath = "Assets/Game/Settings/OutdoorWorld.asset";

    public readonly struct Report
    {
        public readonly List<string> Errors;
        public readonly List<string> Warnings;
        public readonly string Summary;

        public Report(List<string> errors, List<string> warnings, string summary)
        {
            Errors = errors;
            Warnings = warnings;
            Summary = summary;
        }
    }

    [MenuItem("Dungeon Merchant/Validate All Databases")]
    public static void ValidateMenu()
    {
        Report report = RunValidation();
        foreach (string warning in report.Warnings)
        {
            Debug.LogWarning("[DatabaseValidation] " + warning);
        }
        if (report.Errors.Count > 0)
        {
            foreach (string error in report.Errors)
            {
                Debug.LogError("[DatabaseValidation] " + error);
            }
            Debug.LogError($"[DatabaseValidation] FAILED: {report.Summary}");
            return;
        }
        Debug.Log($"[DatabaseValidation] PASSED: {report.Summary}");
    }

    public static Report RunValidation()
    {
        var errors = new List<string>();
        var warnings = new List<string>();

        ItemDatabase db = ValidateItemDatabase(errors, warnings);
        int recipeCount = ValidateCraftingRecipes(db, errors);
        int tradeCount = ValidateTradeExchanges(db, errors);
        int questCount = ValidateQuests(db, errors);
        int spellCount = ValidateSpellsAndPresentation(errors);
        int progCount = ValidateProgression(errors);
        int enemyCount = ValidateOutdoorWorld(db, errors);
        ValidateWeaponVisuals(db, errors);
        ValidateAudioCatalog(errors, warnings);

        string summary = $"Items={(db != null ? db.Count : 0)}, Recipes={recipeCount}, Trades={tradeCount}, Quests={questCount}, Spells={spellCount}, Levels={progCount}, OutdoorEnemies={enemyCount}, Errors={errors.Count}, Warnings={warnings.Count}";
        return new Report(errors, warnings, summary);
    }

    private static ItemDatabase ValidateItemDatabase(List<string> errors, List<string> warnings)
    {
        string[] dbGuids = AssetDatabase.FindAssets("t:ItemDatabase", new[] { "Assets/Game" });
        if (dbGuids.Length != 1)
        {
            errors.Add($"Expected exactly 1 ItemDatabase under Assets/Game, found {dbGuids.Length}.");
        }

        ItemDatabase db = AssetDatabase.LoadAssetAtPath<ItemDatabase>(MainDatabasePath);
        if (db == null)
        {
            errors.Add($"Missing main ItemDatabase at '{MainDatabasePath}'.");
            return null;
        }
        db.RebuildLookup();

        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var inDb = new HashSet<ItemData>();
        foreach (ItemData item in db.Items)
        {
            if (item == null)
            {
                errors.Add("Null entry inside ItemDatabase.items.");
                continue;
            }
            inDb.Add(item);
            if (string.IsNullOrWhiteSpace(item.ItemId) || !seenIds.Add(item.ItemId.Trim()))
            {
                errors.Add($"Invalid or duplicate ItemId '{item.ItemId}' on '{item.name}'.");
            }
            if (item.MaxStack <= 0)
            {
                errors.Add($"{item.ItemId}: MaxStack must be > 0 (found {item.MaxStack}).");
            }
            if (item.BuyPrice > 0 && item.SellPrice > item.BuyPrice)
            {
                errors.Add($"{item.ItemId}: SellPrice ({item.SellPrice}) > BuyPrice ({item.BuyPrice}).");
            }
            if (item.IsEquipment && item.Category == ItemCategory.Weapon && item.Durability <= 0)
            {
                errors.Add($"{item.ItemId}: Weapon Durability must be > 0.");
            }
            if (item.Icon == null)
            {
                warnings.Add($"{item.ItemId} ({item.ItemName}) has no Icon sprite assigned.");
            }
        }

        foreach (string guid in AssetDatabase.FindAssets("t:ItemData", new[] { "Assets/Game" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ItemData asset = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (asset != null && !inDb.Contains(asset))
            {
                errors.Add($"Orphan ItemData '{asset.ItemId}' not registered in main ItemDatabase: {path}");
            }
        }

        PlayerSaveSettings saveSettings = Resources.Load<PlayerSaveSettings>("PlayerSaveSettings");
        if (saveSettings == null || saveSettings.ItemDatabase != db)
        {
            errors.Add("Resources/PlayerSaveSettings does not reference the main ItemDatabase.");
        }

        return db;
    }

    private static int ValidateCraftingRecipes(ItemDatabase db, List<string> errors)
    {
        TextAsset asset = Resources.Load<TextAsset>("CraftingRecipes");
        CraftingRecipeTable table = asset != null ? JsonUtility.FromJson<CraftingRecipeTable>(asset.text) : null;
        if (table == null || table.recipes == null)
        {
            errors.Add("Missing or invalid Resources/CraftingRecipes.json.");
            return 0;
        }

        var outputs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (CraftingRecipe recipe in table.recipes)
        {
            if (recipe == null || string.IsNullOrWhiteSpace(recipe.outputItemId))
            {
                errors.Add("CraftingRecipes contains a recipe with empty outputItemId.");
                continue;
            }
            if (!outputs.Add(recipe.outputItemId))
            {
                errors.Add($"Duplicate crafting recipe outputItemId '{recipe.outputItemId}'.");
            }
            if (db != null && db.Get(recipe.outputItemId) == null)
            {
                errors.Add($"Crafting recipe outputItemId '{recipe.outputItemId}' not found in ItemDatabase.");
            }
            if (recipe.ingredients != null)
            {
                foreach (CraftingIngredient ing in recipe.ingredients)
                {
                    if (ing == null || ing.quantity <= 0 || (db != null && db.Get(ing.itemId) == null))
                    {
                        errors.Add($"Crafting recipe '{recipe.outputItemId}' has invalid ingredient '{ing?.itemId}'.");
                    }
                }
            }
        }
        return table.recipes.Length;
    }

    private static int ValidateTradeExchanges(ItemDatabase db, List<string> errors)
    {
        TextAsset asset = Resources.Load<TextAsset>("TradeExchanges");
        TradeExchangeTable table = asset != null ? JsonUtility.FromJson<TradeExchangeTable>(asset.text) : null;
        if (table == null || table.exchanges == null)
        {
            errors.Add("Missing or invalid Resources/TradeExchanges.json.");
            return 0;
        }

        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (TradeExchangeOffer offer in table.exchanges)
        {
            if (offer == null || string.IsNullOrWhiteSpace(offer.id) || !ids.Add(offer.id))
            {
                errors.Add($"Invalid or duplicate TradeExchange id '{offer?.id}'.");
                continue;
            }
            if (offer.inputQuantity <= 0 || offer.outputQuantity <= 0)
            {
                errors.Add($"TradeExchange '{offer.id}' has non-positive quantity.");
            }
            if (db != null && (db.Get(offer.inputItemId) == null || db.Get(offer.outputItemId) == null))
            {
                errors.Add($"TradeExchange '{offer.id}' references missing ItemId ({offer.inputItemId} -> {offer.outputItemId}).");
            }
        }
        return table.exchanges.Length;
    }

    private static int ValidateQuests(ItemDatabase db, List<string> errors)
    {
        TextAsset asset = Resources.Load<TextAsset>("QuestDefinitions");
        QuestDefinitionTable table = asset != null ? JsonUtility.FromJson<QuestDefinitionTable>(asset.text) : null;
        if (table == null || table.quests == null)
        {
            errors.Add("Missing or invalid Resources/QuestDefinitions.json.");
            return 0;
        }

        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (QuestDefinition q in table.quests)
        {
            if (q == null || string.IsNullOrWhiteSpace(q.id) || !ids.Add(q.id))
            {
                errors.Add($"Invalid or duplicate quest id '{q?.id}'.");
            }
        }
        foreach (QuestDefinition q in table.quests)
        {
            if (q == null) continue;
            if (!string.IsNullOrEmpty(q.prerequisiteQuestId) && !ids.Contains(q.prerequisiteQuestId))
            {
                errors.Add($"Quest '{q.id}' references missing prerequisite '{q.prerequisiteQuestId}'.");
            }
            if (q.itemRewards != null)
            {
                foreach (QuestRewardItem rw in q.itemRewards)
                {
                    if (rw == null || rw.quantity <= 0 || (db != null && db.Get(rw.itemId) == null))
                    {
                        errors.Add($"Quest '{q.id}' has invalid reward item '{rw?.itemId}'.");
                    }
                }
            }
            foreach (QuestObjectiveDefinition obj in q.GetObjectives())
            {
                if (!string.IsNullOrEmpty(obj.collectItemId) && db != null && db.Get(obj.collectItemId) == null)
                {
                    errors.Add($"Quest '{q.id}' collectItemId '{obj.collectItemId}' not found in ItemDatabase.");
                }
            }
        }
        return table.quests.Length;
    }

    private static int ValidateSpellsAndPresentation(List<string> errors)
    {
        TextAsset asset = Resources.Load<TextAsset>("SpellDefinitions");
        SpellDefinitionTable table = asset != null ? JsonUtility.FromJson<SpellDefinitionTable>(asset.text) : null;
        if (table == null || table.spells == null)
        {
            errors.Add("Missing or invalid Resources/SpellDefinitions.json.");
            return 0;
        }

        SkillPresentationCatalog catalog = SkillPresentationCatalog.Current;
        if (catalog == null)
        {
            errors.Add("Missing Resources/SkillPresentationCatalog.");
            return table.spells.Length;
        }

        foreach (SpellDefinition spell in table.spells)
        {
            if (spell == null || string.IsNullOrWhiteSpace(spell.id))
            {
                errors.Add("SpellDefinitions contains empty spell id.");
                continue;
            }
            if (catalog.Find(spell.id) == null)
            {
                errors.Add($"Spell '{spell.id}' has no valid SkillPresentationProfile in SkillPresentationCatalog.");
            }
        }
        return table.spells.Length;
    }

    private static int ValidateProgression(List<string> errors)
    {
        TextAsset asset = Resources.Load<TextAsset>("PlayerProgression");
        PlayerProgressionTable table = asset != null ? JsonUtility.FromJson<PlayerProgressionTable>(asset.text) : null;
        if (table == null || table.levels == null || table.levels.Length == 0)
        {
            errors.Add("Missing or invalid Resources/PlayerProgression.json.");
            return 0;
        }

        for (int i = 0; i < table.levels.Length; i++)
        {
            PlayerProgressionRow row = table.levels[i];
            if (row.Level != i + 1 || row.MaxHP <= 0 || row.TotalEXP < 0 || row.RequiredEXP < 0)
            {
                errors.Add($"PlayerProgression invalid row at index {i} (Level={row.Level}).");
            }
            if (i == 0 && row.TotalEXP != 0)
            {
                errors.Add("PlayerProgression level 1 must have TotalEXP == 0.");
            }
            if (i > 0 && row.TotalEXP != table.levels[i - 1].TotalEXP + table.levels[i - 1].RequiredEXP)
            {
                errors.Add($"PlayerProgression TotalEXP mismatch at Level {row.Level}.");
            }
        }
        if (table.levels[table.levels.Length - 1].RequiredEXP != 0)
        {
            errors.Add("PlayerProgression max level must have RequiredEXP == 0.");
        }
        return table.levels.Length;
    }

    private static int ValidateOutdoorWorld(ItemDatabase db, List<string> errors)
    {
        OutdoorWorldDefinition world = AssetDatabase.LoadAssetAtPath<OutdoorWorldDefinition>(OutdoorWorldPath);
        if (world == null)
        {
            errors.Add($"Missing OutdoorWorldDefinition at '{OutdoorWorldPath}'.");
            return 0;
        }

        foreach (OutdoorEnemyDefinition enemy in world.enemies)
        {
            if (enemy == null)
            {
                errors.Add("Null enemy entry in OutdoorWorld.asset.");
                continue;
            }
            if (enemy.prefab == null)
            {
                errors.Add($"Outdoor enemy '{enemy.id}' has no prefab assigned.");
            }
            if (enemy.lootTable != null && enemy.lootTable.Length > 0)
            {
                foreach (OutdoorLootDrop drop in enemy.lootTable)
                {
                    if (drop == null || drop.chance <= 0f || drop.minQuantity <= 0 || drop.maxQuantity < drop.minQuantity ||
                        (db != null && db.Get(drop.itemId) == null))
                    {
                        errors.Add($"Outdoor enemy '{enemy.id}' has invalid lootTable entry '{drop?.itemId}'.");
                    }
                }
            }
            else if (db != null && db.Get(enemy.materialId) == null)
            {
                errors.Add($"Outdoor enemy '{enemy.id}' missing materialId '{enemy.materialId}' in ItemDatabase.");
            }
        }
        return world.enemies.Length;
    }

    private static void ValidateWeaponVisuals(ItemDatabase db, List<string> errors)
    {
        PlayerWeaponVisualDatabase visuals = Resources.Load<PlayerWeaponVisualDatabase>("PlayerWeaponVisualDatabase");
        if (visuals == null)
        {
            errors.Add("Missing Resources/PlayerWeaponVisualDatabase.");
            return;
        }
        if (visuals.weaponProfiles == null) return;
        foreach (WeaponVisualProfile profile in visuals.weaponProfiles)
        {
            if (profile != null && db != null && db.Get(profile.itemId) == null)
            {
                errors.Add($"PlayerWeaponVisualDatabase references missing itemId '{profile.itemId}'.");
            }
        }
    }

    private static void ValidateAudioCatalog(List<string> errors, List<string> warnings)
    {
        AudioCatalog catalog = Resources.Load<AudioCatalog>("GameAudioCatalog");
        if (catalog == null)
        {
            errors.Add("Missing Resources/GameAudioCatalog.");
            return;
        }
        if (catalog.cues == null) return;
        foreach (AudioCatalog.CueEntry cue in catalog.cues)
        {
            if (cue != null && cue.clip == null)
            {
                warnings.Add($"AudioCatalog SFX cue '{cue.id}' has no AudioClip assigned.");
            }
        }
    }
}
