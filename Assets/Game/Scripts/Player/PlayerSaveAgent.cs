using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using DungeonMerchant.Player;
using UnityEngine;

[Serializable]
public sealed class SavedItemStack
{
    public string itemId;
    public int quantity;
}

[Serializable]
public sealed class PlayerSaveData
{
    public int version;
    public int totalExperience;
    public int spentSkillPoints;
    public int health;
    public int mana;
    public int inventoryCapacity;
    public List<SavedItemStack> inventory;
    public string[] equipment;
    public string[] quickSlots;
    public List<SavedQuest> quests;
    public string trackedQuestId;
    public List<SavedItemEnhancement> enhancements;
    public List<SavedItemDurability> durabilities;
    public List<SavedSpellProgress> spells;
    public string[] equippedSpells;
    public int[] statAllocations;
    public bool cryptCleared;
    public List<string> discoveredRegions;
    public List<string> level2CollectedPickupIds;
}

/// <summary>Owns the character save across scene changes and application restarts.</summary>
[DisallowMultipleComponent]
public sealed class PlayerSaveAgent : MonoBehaviour
{
    private const int CurrentVersion = 1;
    private static readonly EquipmentSlot[] EquipmentSlots = {
        EquipmentSlot.MainHand, EquipmentSlot.OffHand, EquipmentSlot.Armor,
        EquipmentSlot.Helmet, EquipmentSlot.Accessory
    };
    private PlayerInventory inventory;
    private PlayerEquipment equipment;
    private PlayerStats stats;
    private PlayerQuestLog quests;
    private FourSeasonsWorld.SeasonalDiscoveryProgress discovery;
    private PlayerSpellbook spellbook;
    private ConsumableQuickBarUI quickBar;
    private string[] quickSlots = new string[QuickSlotBindings.Capacity];
    private bool dirty;
    private bool loadFailed;
    private float retryAfter;
    private bool newProfile;
    private bool cryptCleared;
    private readonly HashSet<string> level2CollectedPickupIds = new HashSet<string>();

    public bool HasSavedQuickSlots { get; private set; }
    public string[] QuickSlots => (string[])quickSlots.Clone();

    private void Start()
    {
        // All dependencies have completed Awake. Never replace equipment on an existing save.
        if (newProfile && !loadFailed && equipment.GetEquipped(EquipmentSlot.MainHand) == null)
            equipment.TryEquipToSlot("I111", EquipmentSlot.MainHand);
    }

    public bool SaveCryptVictory()
    {
        cryptCleared = true;
        dirty = true;
        if (!Save()) return false;
        Cainos.PixelArtTopDown_Basic.WorldMapProgress.MarkDungeonCleared("crypt");
        return true;
    }
    #if UNITY_EDITOR
    // Editor smoke tests use an isolated profile; never redirect a shipped player's save.
    public static string EditorSavePathOverride;
    #endif
    public static string SavePath
    {
        get
        {
            #if UNITY_EDITOR
            if (!string.IsNullOrWhiteSpace(EditorSavePathOverride)) return EditorSavePathOverride;
            string foundationTestDirectory = UnityEditor.SessionState.GetString("DungeonMerchant.FoundationTestDirectory", "");
            if (!string.IsNullOrEmpty(foundationTestDirectory)) return Path.Combine(foundationTestDirectory, "player-save-v1.json");
            #endif
            return Path.Combine(Application.persistentDataPath, "player-save-v1.json");
        }
    }

    private void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        equipment = GetComponent<PlayerEquipment>();
        stats = GetComponent<PlayerStats>();
        quests = GetComponent<PlayerQuestLog>();
        discovery = GetComponent<FourSeasonsWorld.SeasonalDiscoveryProgress>() ?? gameObject.AddComponent<FourSeasonsWorld.SeasonalDiscoveryProgress>();
        spellbook = GetComponent<PlayerSpellbook>();
        if (spellbook == null) spellbook = gameObject.AddComponent<PlayerSpellbook>();
        if (inventory == null || equipment == null || stats == null || quests == null || inventory.Database == null)
        {
            loadFailed = true;
            Debug.LogError("Cannot load player: inventory, equipment, stats or item database is missing. Existing save was preserved.", this);
            return;
        }
        inventory.Initialize();
        spellbook.Initialize();
        Load();
        inventory.Changed += MarkDirty;
        equipment.Changed += MarkDirty;
        stats.Changed += MarkDirty;
        quests.Changed += MarkDirty;
        spellbook.Changed += MarkDirty;
        discovery.Changed += MarkDirty;
        if (!loadFailed) dirty = true;
    }

    private void OnDestroy()
    {
        if (inventory != null) inventory.Changed -= MarkDirty;
        if (equipment != null) equipment.Changed -= MarkDirty;
        if (stats != null) stats.Changed -= MarkDirty;
        if (quests != null) quests.Changed -= MarkDirty;
        if (spellbook != null) spellbook.Changed -= MarkDirty;
        if (discovery != null) discovery.Changed -= MarkDirty;
        if (quickBar != null) quickBar.Changed -= CaptureQuickBar;
    }

    private void LateUpdate()
    {
        // Defer until a complete inventory/equipment transaction has finished.
        if (dirty && !loadFailed && Time.unscaledTime >= retryAfter && !Save())
            retryAfter = Time.unscaledTime + 5f;
    }

    private void OnApplicationPause(bool paused) { if (paused && dirty) Save(); }
    private void OnApplicationQuit() { if (dirty) Save(); }
    private void MarkDirty() { dirty = true; }

    public void RegisterQuickBar(ConsumableQuickBarUI bar)
    {
        if (quickBar != null) quickBar.Changed -= CaptureQuickBar;
        quickBar = bar;
        if (quickBar == null) return;
        quickBar.Changed += CaptureQuickBar;
        CaptureQuickBar();
    }

    private void CaptureQuickBar()
    {
        if (quickBar == null) return;
        for (int i = 0; i < quickSlots.Length; i++) quickSlots[i] = quickBar.GetAssignment(i);
        HasSavedQuickSlots = true;
        MarkDirty();
    }

    public static bool SaveBeforeTransition()
    {
        PlayerSaveAgent agent = FindFirstObjectByType<PlayerSaveAgent>();
        if (agent != null) return agent.Save();
        Debug.LogError("Cannot change scene: player save system was not found.");
        return false;
    }

    public static bool HasCollectedLevel2Pickup(string pickupId)
    {
        if (string.IsNullOrWhiteSpace(pickupId)) return false;
        PlayerSaveAgent agent = FindFirstObjectByType<PlayerSaveAgent>();
        return agent != null && agent.level2CollectedPickupIds.Contains(pickupId);
    }

    public static void RecordLevel2Pickup(string pickupId)
    {
        if (string.IsNullOrWhiteSpace(pickupId)) return;
        PlayerSaveAgent agent = FindFirstObjectByType<PlayerSaveAgent>();
        if (agent != null && agent.level2CollectedPickupIds.Add(pickupId)) agent.MarkDirty();
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(SavePath))
            {
                if (File.Exists(SavePath + ".bak")) throw new InvalidDataException("Primary save is missing; a backup exists and must be recovered.");
                newProfile = true;
                quickSlots[0] = "I127";
                quickSlots[1] = "I130";
                HasSavedQuickSlots = true;
                return; // PlayerStats already migrated legacy EXP and spent skill points.
            }
            PlayerSaveData data = JsonUtility.FromJson<PlayerSaveData>(File.ReadAllText(SavePath));
            if (!Validate(data, out List<InventoryStack> restored, out ItemData[] equipped, out string error))
                throw new InvalidDataException(error);
            inventory.EnsureCapacity(data.inventoryCapacity);
            inventory.RestoreStacks(restored);
            equipment.RestoreEquipment(equipped);
            equipment.RestoreEnhancements(data.enhancements);
            equipment.RestoreDurabilities(data.durabilities);
            stats.RestoreSavedState(data.totalExperience, data.spentSkillPoints, data.health, data.mana);
            stats.RestoreStatAllocations(data.statAllocations);
            discovery.Restore(data.discoveredRegions);
            quests.Restore(data.quests, data.trackedQuestId);
            if (spellbook != null && (data.spells != null || data.equippedSpells != null))
                spellbook.Restore(data.spells, data.equippedSpells);
            quickSlots = (string[])data.quickSlots.Clone();
            HasSavedQuickSlots = true;
            cryptCleared = data.cryptCleared || Cainos.PixelArtTopDown_Basic.WorldMapProgress.IsCleared("crypt");
            level2CollectedPickupIds.Clear();
            if (data.level2CollectedPickupIds != null)
                foreach (string pickupId in data.level2CollectedPickupIds)
                    if (!string.IsNullOrWhiteSpace(pickupId)) level2CollectedPickupIds.Add(pickupId);
            if (cryptCleared) Cainos.PixelArtTopDown_Basic.WorldMapProgress.MarkDungeonCleared("crypt");
        }
        catch (Exception ex)
        {
            loadFailed = true;
            Debug.LogError("Player save could not be loaded. Saving and scene transitions are disabled to preserve it: " + ex.Message, this);
        }
    }

    private bool Validate(PlayerSaveData data, out List<InventoryStack> restored, out ItemData[] equipped, out string error)
    {
        restored = new List<InventoryStack>();
        equipped = new ItemData[EquipmentSlots.Length];
        error = "Invalid player save.";
        if (data == null || data.version != CurrentVersion || data.inventory == null ||
            data.equipment == null || data.equipment.Length != EquipmentSlots.Length ||
            data.quickSlots == null || data.quickSlots.Length != QuickSlotBindings.Capacity ||
            data.inventoryCapacity < 0 ||
            data.health < 0 || data.mana < 0 ||
            !stats.CanRestoreProgress(data.totalExperience, data.spentSkillPoints)) return false;
        if (!quests.CanRestore(data.quests))
        { error = "Quest save is invalid or its definitions are unavailable."; return false; }
        foreach (SavedItemStack stack in data.inventory)
        {
            ItemData item = stack != null ? inventory.Database.Get(stack.itemId) : null;
            if (item == null || stack.quantity <= 0 || stack.quantity > item.MaxStack)
            { error = "Unknown item or invalid inventory quantity: " + (stack != null ? stack.itemId : "null"); return false; }
            restored.Add(new InventoryStack(item, stack.quantity));
        }
        int itemSlots = 0;
        foreach (var stack in restored) if (stack.Item.Category != ItemCategory.Currency) itemSlots++;
        if (itemSlots > Mathf.Max(inventory.Capacity, data.inventoryCapacity))
        { error = "Inventory exceeds its item-slot capacity."; return false; }
        for (int i = 0; i < equipped.Length; i++)
        {
            if (string.IsNullOrEmpty(data.equipment[i])) continue;
            ItemData item = inventory.Database.Get(data.equipment[i]);
            if (item == null || !item.IsEquipment)
            { error = "Unknown or invalid equipped item: " + data.equipment[i]; return false; }
            bool validSlot = item.EquipmentSlot == EquipmentSlots[i] ||
                (i == 1 && item.Category == ItemCategory.Weapon && item.EquipmentSlot == EquipmentSlot.MainHand);
            if (!validSlot)
            { error = "Unknown or invalid equipped item: " + data.equipment[i]; return false; }
            equipped[i] = item;
        }
        var seen = new HashSet<string>();
        foreach (string id in data.quickSlots)
        {
            if (string.IsNullOrEmpty(id)) continue;
            ItemData item = inventory.Database.Get(id);
            if (item == null || !item.IsConsumable || !seen.Add(id))
            { error = "Unknown or invalid quick-slot item: " + id; return false; }
        }
        return true;
    }

    public bool Save()
    {
        if (loadFailed) return false;
        try
        {
            var data = new PlayerSaveData {
                version = CurrentVersion, totalExperience = stats.TotalExperience,
                spentSkillPoints = stats.SpentSkillPoints, health = stats.CurrentHealth,
                mana = stats.CurrentMana, inventoryCapacity = inventory.Capacity, inventory = new List<SavedItemStack>(),
                equipment = new string[EquipmentSlots.Length], quickSlots = (string[])quickSlots.Clone(),
                quests = quests.Capture(),
                trackedQuestId = quests.TrackedQuestId,
                enhancements = equipment.CaptureEnhancements(),
                durabilities = equipment.CaptureDurabilities(),
                spells = spellbook != null ? spellbook.CaptureSpells() : null,
                equippedSpells = spellbook != null ? spellbook.CaptureEquippedSlots() : null,
                statAllocations = stats.CaptureStatAllocations(),
                discoveredRegions = discovery != null ? discovery.Capture() : null,
                cryptCleared = cryptCleared,
                level2CollectedPickupIds = new List<string>(level2CollectedPickupIds)
            };
            foreach (InventoryStack stack in inventory.Stacks)
                data.inventory.Add(new SavedItemStack { itemId = stack.Item != null ? stack.Item.ItemId : null, quantity = stack.Quantity });
            for (int i = 0; i < EquipmentSlots.Length; i++)
            {
                ItemData item = equipment.GetEquipped(EquipmentSlots[i]);
                data.equipment[i] = item != null ? item.ItemId : null;
            }
            if (!Validate(data, out _, out _, out string error)) throw new InvalidDataException(error);
            string path = SavePath;
            string temporary = path + ".tmp";
            byte[] bytes = new UTF8Encoding(false).GetBytes(JsonUtility.ToJson(data, true));
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            if (File.Exists(path)) File.Replace(temporary, path, path + ".bak");
            else File.Move(temporary, path);
            dirty = false;
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError("Player save failed; the previous save was preserved: " + ex.Message, this);
            return false;
        }
    }
}
