using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.Core;
using DungeonMerchant.Player;
using UnityEngine;

[Serializable]
public sealed class SavedItemStack
{
    public string itemId;
    public int quantity;
}

// [TÌM] dữ liệu lưu game
// [TIM] du lieu luu game
// [BC-SAVE] Cấu trúc dữ liệu được lưu (JsonUtility): EXP, máu/mana, túi đồ, trang bị, độ bền, nhiệm vụ, kỹ năng, chỉ số, bản đồ, gợi ý đã xem...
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
    // v2: world map progression moved here from PlayerPrefs. Null in v1 files.
    public List<string> clearedDungeons;
    public List<string> unlockedDungeons;
    // First-time hints already shown to this profile. Null in older files: every hint shows once.
    public List<string> seenHints;
}

// [TÌM] lưu game | hệ thống save
// [TIM] luu game | he thong save
// [BC-SAVE] Lưu/tải game: file JSON player-save-v1.json trong Application.persistentDataPath (%USERPROFILE%/AppData/LocalLow/DefaultCompany/DungeonMerchant).
/// <summary>
/// Owns the character save across scene changes and application restarts.
/// The JSON file is the single source of truth (v2). Writes are debounced during play
/// and forced before scene transitions, on quit and on important one-time events.
/// An unreadable file falls back to its .bak; only if both fail is saving disabled,
/// and <see cref="LoadFailed"/> lets the UI offer a fresh start.
/// </summary>
[DisallowMultipleComponent]
public sealed class PlayerSaveAgent : MonoBehaviour
{
    private const int CurrentVersion = 2;
    private const int OldestSupportedVersion = 1;
    private const float AutosaveIntervalSeconds = 3f;
    private const float RetryDelaySeconds = 5f;
    private const string FileName = "player-save-v1.json"; // name kept so existing saves are found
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
    private float lastSaveAt = float.NegativeInfinity;
    private bool newProfile;
    private bool cryptCleared;
    private bool legacyKeysPending;
    private readonly HashSet<string> level2CollectedPickupIds = new HashSet<string>();

    // Mô tả: Lý do lỗi khi đọc file save (null nếu đọc được); dùng để hiện cảnh báo cho người chơi.
    /// <summary>Message of the last unrecoverable load failure in this session, or null.</summary>
    public static string LoadFailureMessage { get; private set; }
    /// <summary>Raised when neither the save nor its backup can be loaded.</summary>
    public static event Action<string> LoadFailed;

    // Mô tả: Đã có dữ liệu ô dùng nhanh (từ save hoặc thiết lập mặc định).
    public bool HasSavedQuickSlots { get; private set; }
    // Mô tả: Bản sao mảng id vật phẩm ở các ô dùng nhanh.
    public string[] QuickSlots => (string[])quickSlots.Clone();

    // Mô tả: Reset trạng thái tĩnh khi vào Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        LoadFailureMessage = null;
        LoadFailed = null;
    }

    // Mô tả: Hồ sơ mới mà chưa cầm vũ khí thì tự trang bị kiếm khởi đầu (I111).
    private void Start()
    {
        // All dependencies have completed Awake. Never replace equipment on an existing save.
        if (newProfile && !loadFailed && equipment.GetEquipped(EquipmentSlot.MainHand) == null)
            equipment.TryEquipToSlot("I111", EquipmentSlot.MainHand);
    }

    // Mô tả: Ghi nhận đã phá đảo Hầm Mộ (màn 1), lưu ngay và đánh dấu hầm 'crypt' đã hoàn thành trên bản đồ.
    public bool SaveCryptVictory()
    {
        cryptCleared = true;
        dirty = true;
        if (!Save()) return false;
        WorldMapProgress.MarkDungeonCleared("crypt");
        return true;
    }
    #if UNITY_EDITOR
    // Editor smoke tests use an isolated profile; never redirect a shipped player's save.
    public static string EditorSavePathOverride;
    #endif
    // Mô tả: Đường dẫn file save: persistentDataPath/player-save-v1.json (Editor có thể chuyển sang thư mục test).
    public static string SavePath
    {
        get
        {
            #if UNITY_EDITOR
            if (!string.IsNullOrWhiteSpace(EditorSavePathOverride)) return EditorSavePathOverride;
            string foundationTestDirectory = UnityEditor.SessionState.GetString("DungeonMerchant.FoundationTestDirectory", "");
            if (!string.IsNullOrEmpty(foundationTestDirectory)) return Path.Combine(foundationTestDirectory, FileName);
            #endif
            return Path.Combine(Application.persistentDataPath, FileName);
        }
    }

    // Mô tả: Có file save chính hoặc bản sao lưu .bak không (để hiện nút TIẾP TỤC).
    /// <summary>True when a save (or its backup) exists, i.e. "Continue" makes sense.</summary>
    public static bool SaveExists => File.Exists(SavePath) || File.Exists(SavePath + ".bak");

    // [TÌM] chơi mới xóa save
    // [TIM] choi moi xoa save
    // [BC-SAVE] Chơi mới: giữ save cũ thành .old rồi xóa save hiện tại.
    // Mô tả: Bắt đầu hồ sơ mới: giữ một bản .old (hoặc .corrupt) của save cũ, xóa save/.bak/.tmp,
    //   xóa khóa PlayerPrefs kiểu cũ và tiến độ bản đồ. Lỗi thì giữ nguyên save cũ.
    /// <summary>
    /// Starts a new profile: the current save is kept as .old (or .corrupt), its backup and
    /// temp files are removed, and legacy PlayerPrefs progression and map state are wiped.
    /// Call before the gameplay scene activates.
    /// </summary>
    public static bool ResetProfile(bool currentSaveIsCorrupt = false)
    {
        string path = SavePath;
        try
        {
            if (File.Exists(path)) File.Copy(path, path + (currentSaveIsCorrupt ? ".corrupt" : ".old"), true);
            foreach (string file in new[] { path, path + ".bak", path + ".tmp" })
                if (File.Exists(file)) File.Delete(file);
        }
        catch (Exception ex)
        {
            Debug.LogError("Could not start a new profile; the existing save was left in place: " + ex.Message);
            return false;
        }
        var settings = Resources.Load<PlayerSaveSettings>("PlayerSaveSettings");
        LegacySaveMigration.DeleteKeys(settings != null ? settings.ItemDatabase : null);
        WorldMapProgress.ResetProgress();
        LoadFailureMessage = null;
        return true;
    }

    // Mô tả: Lấy túi đồ, trang bị, chỉ số, nhiệm vụ, khám phá vùng, sách phép; đọc file save (Load).
    //   Đăng ký sự kiện Changed của các hệ thống để đánh dấu cần lưu (dirty) — lưu tự động theo sự kiện.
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
            FailLoad("inventory, equipment, stats or item database is missing");
            return;
        }
        inventory.Initialize();
        spellbook.Initialize();
        Load();
        inventory.Changed += MarkDirty;
        equipment.Changed += MarkDirty;
        equipment.DurabilityChanged += MarkDirty;
        stats.Changed += MarkDirty;
        quests.Changed += MarkDirty;
        spellbook.Changed += MarkDirty;
        discovery.Changed += MarkDirty;
        WorldMapProgress.Changed += SaveWorldMapNow;
        DungeonMerchant.UI.FirstTimeHints.Changed += MarkDirty;
        if (!loadFailed) dirty = true;
    }

    // Mô tả: Hủy đăng ký mọi sự kiện đã đăng ký.
    private void OnDestroy()
    {
        if (inventory != null) inventory.Changed -= MarkDirty;
        if (equipment != null) { equipment.Changed -= MarkDirty; equipment.DurabilityChanged -= MarkDirty; }
        if (stats != null) stats.Changed -= MarkDirty;
        if (quests != null) quests.Changed -= MarkDirty;
        if (spellbook != null) spellbook.Changed -= MarkDirty;
        if (discovery != null) discovery.Changed -= MarkDirty;
        if (quickBar != null) quickBar.Changed -= CaptureQuickBar;
        WorldMapProgress.Changed -= SaveWorldMapNow;
        DungeonMerchant.UI.FirstTimeHints.Changed -= MarkDirty;
    }

    // [TÌM] tự động lưu
    // [TIM] tu dong luu
    // [BC-SAVE] Tự động lưu (autosave) khi dữ liệu thay đổi (cờ dirty), cách nhau tối thiểu 3 giây.
    // Mô tả: Lưu tự động: có thay đổi thì lưu, tối đa mỗi 3 giây một lần; lưu lỗi thì thử lại sau 5 giây.
    private void LateUpdate()
    {
        // Debounced autosave: health/mana/durability change many times per second in combat.
        if (!dirty || loadFailed) return;
        float now = Time.unscaledTime;
        if (now < retryAfter || now - lastSaveAt < AutosaveIntervalSeconds) return;
        if (!Save()) retryAfter = now + RetryDelaySeconds;
    }

    // Mô tả: Lưu khi game bị tạm dừng (chuyển cửa sổ trên thiết bị di động).
    private void OnApplicationPause(bool paused) { if (paused && !loadFailed) Save(); }
    // Mô tả: Lưu khi thoát game.
    private void OnApplicationQuit() { if (!loadFailed) Save(); }
    // Mô tả: Đánh dấu dữ liệu đã thay đổi, chờ lần lưu tự động kế tiếp.
    private void MarkDirty() { dirty = true; }

    // Mô tả: Tiến độ bản đồ thay đổi (mở/phá hầm) thì lưu ngay.
    /// <summary>Map clears happen right before a scene change, so they are written at once.</summary>
    private void SaveWorldMapNow()
    {
        dirty = true;
        if (!loadFailed) Save();
    }

    // Mô tả: Gắn thanh dùng nhanh để theo dõi thay đổi gán vật phẩm và ghi vào save.
    public void RegisterQuickBar(ConsumableQuickBarUI bar)
    {
        if (quickBar != null) quickBar.Changed -= CaptureQuickBar;
        quickBar = bar;
        if (quickBar == null) return;
        quickBar.Changed += CaptureQuickBar;
        CaptureQuickBar();
    }

    // Mô tả: Chép các vật phẩm đang gán trên thanh dùng nhanh và đánh dấu cần lưu.
    private void CaptureQuickBar()
    {
        if (quickBar == null) return;
        for (int i = 0; i < quickSlots.Length; i++) quickSlots[i] = quickBar.GetAssignment(i);
        HasSavedQuickSlots = true;
        MarkDirty();
    }

    // Mô tả: Lưu ngay trước khi chuyển scene; không tìm thấy hệ thống lưu thì chặn chuyển scene.
    public static bool SaveBeforeTransition()
    {
        PlayerSaveAgent agent = FindFirstObjectByType<PlayerSaveAgent>();
        if (agent != null) return agent.Save();
        Debug.LogError("Cannot change scene: player save system was not found.");
        return false;
    }

    // Mô tả: Vật phẩm/rương có id này ở màn 2 đã được nhặt chưa (để không sinh lại).
    public static bool HasCollectedLevel2Pickup(string pickupId)
    {
        if (string.IsNullOrWhiteSpace(pickupId)) return false;
        PlayerSaveAgent agent = FindFirstObjectByType<PlayerSaveAgent>();
        return agent != null && agent.level2CollectedPickupIds.Contains(pickupId);
    }

    // Mô tả: Ghi nhận đã nhặt vật phẩm/rương ở màn 2 và lưu ngay.
    /// <summary>One-time pickups (keys, chests) are written immediately so a crash cannot duplicate them.</summary>
    public static void RecordLevel2Pickup(string pickupId)
    {
        if (string.IsNullOrWhiteSpace(pickupId)) return;
        PlayerSaveAgent agent = FindFirstObjectByType<PlayerSaveAgent>();
        if (agent == null || !agent.level2CollectedPickupIds.Add(pickupId)) return;
        agent.MarkDirty();
        if (!agent.loadFailed) agent.Save();
    }

    // ---------------------------------------------------------------- Load

    // [TÌM] tải game | đọc file save
    // [TIM] tai game | doc file save
    // [BC-SAVE] Tải save: đọc file (hỏng thì thử .bak), kiểm tra hợp lệ (Sanitize), nâng cấp phiên bản cũ, rồi Apply vào nhân vật.
    // Mô tả: Đọc save: không có file → hồ sơ mới; đọc file chính, lỗi thì thử bản .bak
    //   (thành công thì chép .bak đè lên file chính, giữ file lỗi thành .corrupt). Cả hai lỗi → FailLoad.
    private void Load()
    {
        string path = SavePath;
        string backup = path + ".bak";
        bool hasPrimary = File.Exists(path);
        bool hasBackup = File.Exists(backup);
        if (!hasPrimary && !hasBackup)
        {
            StartFreshProfile();
            return;
        }

        string primaryError = hasPrimary ? null : "the save file is missing";
        if (hasPrimary && TryLoadFile(path, out primaryError)) return;

        string backupError = "no backup exists";
        if (hasBackup && TryLoadFile(backup, out backupError))
        {
            try
            {
                // Keep the unreadable primary for diagnosis, then promote the good backup.
                if (hasPrimary) File.Copy(path, path + ".corrupt", true);
                File.Copy(backup, path, true);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Backup loaded but could not replace the primary save: " + ex.Message, this);
            }
            Debug.LogWarning("Player save restored from backup because " + primaryError + ".", this);
            GameNotifications.Raise("Đã khôi phục tiến trình từ bản sao lưu.");
            dirty = true;
            return;
        }

        FailLoad(primaryError + "; backup: " + backupError);
    }

    // Mô tả: Đọc và kiểm tra một file save (Sanitize) rồi áp dụng vào game; vật phẩm không còn tồn tại thì bỏ qua và báo.
    private bool TryLoadFile(string file, out string error)
    {
        try
        {
            PlayerSaveData data = JsonUtility.FromJson<PlayerSaveData>(File.ReadAllText(file));
            var warnings = new List<string>();
            if (!Sanitize(data, false, warnings, out List<InventoryStack> restored, out ItemData[] equipped, out string[] slots, out error))
                return false;
            Apply(data, restored, equipped, slots);
            if (warnings.Count > 0)
            {
                foreach (string warning in warnings) Debug.LogWarning("Player save: " + warning, this);
                GameNotifications.Raise("Một số vật phẩm không còn tồn tại đã được bỏ qua khi tải tiến trình.");
                dirty = true;
            }
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    // Mô tả: Thiết lập hồ sơ mới: ô dùng nhanh mặc định (I127, I130), chuyển dữ liệu từ PlayerPrefs kiểu cũ nếu có.
    private void StartFreshProfile()
    {
        newProfile = true;
        DungeonMerchant.UI.FirstTimeHints.Restore(null);
        quickSlots[0] = "I127";
        quickSlots[1] = "I130";
        HasSavedQuickSlots = true;
        // Profiles from before save v1 kept progression only in PlayerPrefs.
        legacyKeysPending = LegacySaveMigration.ApplyToNewProfile(stats, equipment, inventory.Database);
        WorldMapProgress.Restore(null, null);
        legacyKeysPending |= WorldMapProgress.CaptureCleared().Count > 0 || WorldMapProgress.CaptureUnlocked().Count > 0;
    }

    // Mô tả: Áp dữ liệu save vào game: túi đồ, trang bị, cường hóa, độ bền, chỉ số, vùng đã khám phá, nhiệm vụ,
    //   sách phép, ô dùng nhanh, vật phẩm màn 2 đã nhặt, tiến độ bản đồ và gợi ý đã xem.
    //   Save phiên bản 1 thì chuyển độ bền từ PlayerPrefs cũ.
    private void Apply(PlayerSaveData data, List<InventoryStack> restored, ItemData[] equipped, string[] slots)
    {
        inventory.EnsureCapacity(data.inventoryCapacity);
        inventory.RestoreStacks(restored);
        equipment.RestoreEquipment(equipped);
        equipment.RestoreEnhancements(data.enhancements);
        equipment.RestoreDurabilities(data.durabilities);
        // One step: allocations raise Max HP/mana, so they must be in place before HP/mana are clamped.
        stats.RestoreSavedState(data.totalExperience, data.spentSkillPoints, data.health, data.mana, data.statAllocations);
        discovery.Restore(data.discoveredRegions);
        quests.Restore(data.quests, data.trackedQuestId);
        if (spellbook != null && (data.spells != null || data.equippedSpells != null))
            spellbook.Restore(data.spells, data.equippedSpells);
        quickSlots = slots;
        HasSavedQuickSlots = true;
        level2CollectedPickupIds.Clear();
        if (data.level2CollectedPickupIds != null)
            foreach (string pickupId in data.level2CollectedPickupIds)
                if (!string.IsNullOrWhiteSpace(pickupId)) level2CollectedPickupIds.Add(pickupId);

        if (data.version < 2)
        {
            // v1 kept map state and untouched items' durability in PlayerPrefs.
            var saved = new HashSet<string>();
            if (data.durabilities != null)
                foreach (SavedItemDurability entry in data.durabilities)
                    if (entry != null && !string.IsNullOrEmpty(entry.itemId)) saved.Add(entry.itemId);
            List<SavedItemDurability> legacy = LegacySaveMigration.CollectDurabilities(inventory.Database, saved);
            if (legacy.Count > 0) equipment.RestoreDurabilities(legacy);
            legacyKeysPending = true;
        }
        WorldMapProgress.Restore(data.clearedDungeons, data.unlockedDungeons);
        DungeonMerchant.UI.FirstTimeHints.Restore(data.seenHints);
        cryptCleared = data.cryptCleared || WorldMapProgress.IsCleared("crypt");
        if (cryptCleared) WorldMapProgress.MarkDungeonCleared("crypt");
    }

    // Mô tả: Không đọc được save: tắt lưu và chuyển scene để bảo vệ file cũ, ghi lỗi và báo sự kiện LoadFailed.
    private void FailLoad(string reason)
    {
        loadFailed = true;
        LoadFailureMessage = reason;
        Debug.LogError("Player save could not be loaded. Saving and scene transitions are disabled to preserve it: " + reason, this);
        LoadFailed?.Invoke(reason);
    }

    // ---------------------------------------------------------------- Validation

    // [TÌM] kiểm tra file save
    // [TIM] kiem tra file save
    // [BC-SAVE] Kiểm tra dữ liệu save (id vật phẩm tồn tại, số âm, sức chứa...) để file bị sửa tay/hỏng không làm crash game.
    // Mô tả: Kiểm tra và làm sạch dữ liệu save: đúng phiên bản, EXP/điểm hợp lệ, nhiệm vụ hợp lệ;
    //   bỏ vật phẩm không tồn tại, kẹp số lượng theo MaxStack, gỡ trang bị sai ô về túi,
    //   nới sức chứa túi nếu cần, xóa ô dùng nhanh không hợp lệ. strict = true thì có cảnh báo là lỗi (khi ghi).
    /// <summary>
    /// Checks a save and builds the runtime objects to restore. Structural problems are
    /// always fatal. Content problems (removed items, wrong slots, oversize stacks) are
    /// repaired with a warning when loading, but are fatal when <paramref name="strict"/>
    /// is set, which is how every write is checked before it reaches disk.
    /// </summary>
    private bool Sanitize(PlayerSaveData data, bool strict, List<string> warnings,
        out List<InventoryStack> restored, out ItemData[] equipped, out string[] slots, out string error)
    {
        restored = new List<InventoryStack>();
        equipped = new ItemData[EquipmentSlots.Length];
        slots = new string[QuickSlotBindings.Capacity];
        error = "Invalid player save.";
        if (data == null || data.version < OldestSupportedVersion || data.version > CurrentVersion || data.inventory == null ||
            data.inventoryCapacity < 0 || data.health < 0 || data.mana < 0 ||
            !stats.CanRestoreProgress(data.totalExperience, data.spentSkillPoints))
            return false;
        if (!quests.CanRestore(data.quests))
        { error = "Quest save is invalid or its definitions are unavailable."; return false; }

        foreach (SavedItemStack stack in data.inventory)
        {
            ItemData item = stack != null ? inventory.Database.Get(stack.itemId) : null;
            if (item == null || stack.quantity <= 0)
            {
                warnings.Add("dropped unknown or empty inventory entry '" + (stack != null ? stack.itemId : "null") + "'");
                continue;
            }
            int quantity = stack.quantity;
            if (quantity > item.MaxStack)
            {
                warnings.Add("clamped stack of " + item.ItemId + " from " + quantity + " to " + item.MaxStack);
                quantity = item.MaxStack;
            }
            restored.Add(new InventoryStack(item, quantity));
        }

        if (data.equipment == null || data.equipment.Length != EquipmentSlots.Length)
            warnings.Add("equipment list had an unexpected size");
        for (int i = 0; i < equipped.Length; i++)
        {
            string id = data.equipment != null && i < data.equipment.Length ? data.equipment[i] : null;
            if (string.IsNullOrEmpty(id)) continue;
            ItemData item = inventory.Database.Get(id);
            bool validSlot = item != null && item.IsEquipment && (item.EquipmentSlot == EquipmentSlots[i] ||
                (i == 1 && item.Category == ItemCategory.Weapon && item.EquipmentSlot == EquipmentSlot.MainHand));
            if (validSlot) { equipped[i] = item; continue; }
            warnings.Add("unequipped invalid item '" + id + "' from " + EquipmentSlots[i]);
            if (item != null) restored.Add(new InventoryStack(item, 1)); // keep a real item in the bag
        }

        int itemSlots = 0;
        foreach (InventoryStack stack in restored) if (PlayerInventory.CountsTowardCapacity(stack.Item)) itemSlots++;
        if (itemSlots > Mathf.Max(inventory.Capacity, data.inventoryCapacity))
        {
            warnings.Add("inventory holds " + itemSlots + " item stacks; bag capacity raised to fit");
            data.inventoryCapacity = itemSlots;
        }

        if (data.quickSlots == null || data.quickSlots.Length != QuickSlotBindings.Capacity)
            warnings.Add("quick-slot list had an unexpected size");
        var seen = new HashSet<string>();
        for (int i = 0; i < slots.Length; i++)
        {
            string id = data.quickSlots != null && i < data.quickSlots.Length ? data.quickSlots[i] : null;
            if (string.IsNullOrEmpty(id)) continue;
            ItemData item = inventory.Database.Get(id);
            if (item != null && item.IsConsumable && seen.Add(id)) { slots[i] = id; continue; }
            warnings.Add("cleared invalid quick-slot item '" + id + "'");
        }

        if (strict && warnings.Count > 0)
        {
            error = warnings[0];
            return false;
        }
        return true;
    }

    // ---------------------------------------------------------------- Save

    // [TÌM] ghi file save | sao lưu file save
    // [TIM] ghi file save | sao luu file save
    // [BC-SAVE] Ghi save an toàn: ghi ra .tmp -> File.Replace thay file chính, bản cũ thành .bak (tắt máy giữa chừng không làm hỏng save).
    // Mô tả: Lưu game ra JSON (JsonUtility) an toàn: gom dữ liệu mọi hệ thống, tự kiểm tra (Sanitize strict),
    //   ghi file .tmp rồi File.Replace thành file chính và giữ bản cũ làm .bak. Lỗi thì giữ nguyên save cũ.
    public bool Save()
    {
        if (loadFailed) return false;
        try
        {
            List<string> clearedDungeons = WorldMapProgress.CaptureCleared();
            List<string> unlockedDungeons = WorldMapProgress.CaptureUnlocked();
            if (cryptCleared)
            {
                // Recorded with the character before the map is told (see SaveCryptVictory).
                if (!clearedDungeons.Contains("crypt")) clearedDungeons.Add("crypt");
                if (!unlockedDungeons.Contains("crypt")) unlockedDungeons.Add("crypt");
            }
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
                level2CollectedPickupIds = new List<string>(level2CollectedPickupIds),
                clearedDungeons = clearedDungeons,
                unlockedDungeons = unlockedDungeons,
                seenHints = DungeonMerchant.UI.FirstTimeHints.Capture()
            };
            foreach (InventoryStack stack in inventory.Stacks)
                data.inventory.Add(new SavedItemStack { itemId = stack.Item != null ? stack.Item.ItemId : null, quantity = stack.Quantity });
            for (int i = 0; i < EquipmentSlots.Length; i++)
            {
                ItemData item = equipment.GetEquipped(EquipmentSlots[i]);
                data.equipment[i] = item != null ? item.ItemId : null;
            }
            if (!Sanitize(data, true, new List<string>(), out _, out _, out _, out string error))
                throw new InvalidDataException(error);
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
            lastSaveAt = Time.unscaledTime;
            if (legacyKeysPending)
            {
                // The v2 file now holds everything the legacy keys described.
                LegacySaveMigration.DeleteKeys(inventory.Database);
                legacyKeysPending = false;
            }
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError("Player save failed; the previous save was preserved: " + ex.Message, this);
            return false;
        }
    }
}
