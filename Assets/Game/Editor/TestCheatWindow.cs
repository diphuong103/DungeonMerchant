// ============================================================================
//  TestCheatWindow.cs  –  Bảng cheat để test (chỉ trong Editor, chỉ khi Play).
//  Menu: Dungeon Merchant > Test > Bảng Cheat
//  Lần cheat đầu tiên tự sao lưu file save sang "<save>.pre-cheat";
//  nút "Khôi phục save" (khi đã thoát Play) chép bản đó về lại.
// ============================================================================
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.Player;
using FourSeasonsWorld;
using UnityEditor;
using UnityEngine;

public sealed class TestCheatWindow : EditorWindow
{
    const int MaxGold = 999999;
    static readonly string[] DungeonIds = { "crypt", "spider", "demon", "moon", "eye" };
    static readonly string[] RegionQuestIds =
        { "bounty_outdoor_spring", "bounty_outdoor_summer", "bounty_outdoor_autumn", "bounty_outdoor_winter" };
    static readonly List<string> AllRegions = new List<string> { "Spring", "Summer", "Autumn", "Winter" };

    string lastMessage = "";
    Vector2 scroll;

    static string BackupPath => PlayerSaveAgent.SavePath + ".pre-cheat";

    [MenuItem("Dungeon Merchant/Test/Bảng Cheat")]
    static void Open() => GetWindow<TestCheatWindow>("Bảng Cheat").minSize = new Vector2(320, 460);

    void OnInspectorUpdate() => Repaint();

    void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.HelpBox(
            "Cheat ghi thẳng vào save của nhân vật (autosave 3 giây).\n" +
            "Lần cheat đầu tiên sẽ tự sao lưu save sang:\n" + BackupPath, MessageType.Info);

        bool playing = EditorApplication.isPlaying;
        if (!playing) EditorGUILayout.HelpBox("Vào Play Mode để dùng cheat.", MessageType.Warning);

        using (new EditorGUI.DisabledScope(!playing))
        {
            GUI.backgroundColor = new Color(1f, 0.8f, 0.3f);
            if (GUILayout.Button("MAX TẤT CẢ", GUILayout.Height(36))) Run(MaxEverything);
            GUI.backgroundColor = Color.white;

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Nhân vật", EditorStyles.boldLabel);
            if (GUILayout.Button("Max cấp độ (+ hồi đầy)")) Run(MaxLevel);
            if (GUILayout.Button("Chia đều điểm kỹ năng còn lại vào 7 chỉ số")) Run(SpendAllStatPoints);
            if (GUILayout.Button("Hồi đầy Máu / Năng lượng / Thể lực")) Run(FullRestore);

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Túi đồ", EditorStyles.boldLabel);
            if (GUILayout.Button($"Vàng = {MaxGold:N0}")) Run(MaxGoldCheat);
            if (GUILayout.Button("Tất cả trang bị + nguyên liệu + bình thuốc")) Run(GiveAllItems);

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Chức năng", EditorStyles.boldLabel);
            if (GUILayout.Button("Học tất cả chiêu ở cấp tối đa")) Run(LearnAllSpells);
            if (GUILayout.Button("Mở khóa dịch chuyển 4 vùng + lộ bản đồ")) Run(UnlockRegions);
            if (GUILayout.Button("Mở khóa tất cả hầm ngục")) Run(UnlockDungeons);
        }

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("Chiêu thức (chỉ trong Editor)", EditorStyles.boldLabel);
        bool noCd = EditorGUILayout.ToggleLeft("Tắt thời gian hồi chiêu", SkillTestingSettings.NoCooldowns);
        if (noCd != SkillTestingSettings.NoCooldowns)
            EditorApplication.ExecuteMenuItem("Dungeon Merchant/Skills/Testing/Disable Skill Cooldowns");
        bool noCost = EditorGUILayout.ToggleLeft("Tắt tiêu hao Năng lượng / Thể lực của chiêu", SkillTestingSettings.NoResourceCosts);
        if (noCost != SkillTestingSettings.NoResourceCosts)
            EditorApplication.ExecuteMenuItem("Dungeon Merchant/Skills/Testing/Disable Skill Resource Costs");

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Sao lưu", EditorStyles.boldLabel);
        bool hasBackup = File.Exists(BackupPath);
        EditorGUILayout.LabelField(hasBackup ? "Đã có bản sao lưu trước khi cheat." : "Chưa có bản sao lưu.");
        using (new EditorGUI.DisabledScope(playing || !hasBackup))
        {
            if (GUILayout.Button("Khôi phục save trước khi cheat (thoát Play trước)"))
                RestoreBackup();
        }

        if (!string.IsNullOrEmpty(lastMessage))
            EditorGUILayout.HelpBox(lastMessage, MessageType.None);
        EditorGUILayout.EndScrollView();
    }

    // ------------------------------------------------------------------ helpers

    sealed class Ctx
    {
        public PlayerStats Stats;
        public PlayerInventory Inventory;
        public PlayerSpellbook Spellbook;
        public PlayerQuestLog Quests;
        public SeasonalDiscoveryProgress Discovery;
        public readonly List<string> Log = new List<string>();
    }

    void Run(System.Action<Ctx> cheat)
    {
        var ctx = new Ctx { Stats = Object.FindFirstObjectByType<PlayerStats>() };
        if (ctx.Stats == null) { lastMessage = "Không tìm thấy nhân vật (PlayerStats) trong scene."; return; }
        ctx.Inventory = ctx.Stats.GetComponent<PlayerInventory>();
        ctx.Spellbook = ctx.Stats.GetComponent<PlayerSpellbook>();
        ctx.Quests = ctx.Stats.GetComponent<PlayerQuestLog>();
        ctx.Discovery = ctx.Stats.GetComponent<SeasonalDiscoveryProgress>();
        BackupOnce(ctx);
        cheat(ctx);
        lastMessage = string.Join("\n", ctx.Log);
        Debug.Log("[Cheat] " + lastMessage.Replace("\n", " | "));
    }

    static void BackupOnce(Ctx ctx)
    {
        string save = PlayerSaveAgent.SavePath;
        if (File.Exists(BackupPath) || !File.Exists(save)) return;
        File.Copy(save, BackupPath);
        ctx.Log.Add("Đã sao lưu save → " + Path.GetFileName(BackupPath));
    }

    void RestoreBackup()
    {
        if (!EditorUtility.DisplayDialog("Khôi phục save",
                "Ghi đè save hiện tại bằng bản sao lưu trước khi cheat?", "Khôi phục", "Hủy")) return;
        File.Copy(BackupPath, PlayerSaveAgent.SavePath, true);
        File.Delete(BackupPath);
        lastMessage = "Đã khôi phục save trước khi cheat.";
    }

    // ------------------------------------------------------------------ cheats

    static void MaxEverything(Ctx c)
    {
        MaxLevel(c);
        LearnAllSpells(c);
        UnlockRegions(c);
        UnlockDungeons(c);
        MaxGoldCheat(c);
        GiveAllItems(c);
        SpendAllStatPoints(c);
        FullRestore(c);
    }

    static void MaxLevel(Ctx c)
    {
        int before = c.Stats.Level;
        c.Stats.AddExperience(int.MaxValue);
        c.Stats.ReviveAtCheckpoint();
        c.Log.Add($"Cấp {before} → {c.Stats.Level} (tối đa {c.Stats.MaxLevel}), điểm kỹ năng: {c.Stats.SkillPoints}");
    }

    static void SpendAllStatPoints(Ctx c)
    {
        int points = c.Stats.SkillPoints;
        if (points <= 0) { c.Log.Add("Không còn điểm kỹ năng để chia."); return; }
        int n = PlayerStats.StatAxisCount;
        var deltas = new int[n];
        for (int i = 0; i < n; i++) deltas[i] = points / n + (i < points % n ? 1 : 0);
        c.Stats.TryCommitStatAllocations(deltas, out string msg);
        c.Log.Add(msg);
    }

    static void FullRestore(Ctx c)
    {
        c.Stats.ReviveAtCheckpoint();
        c.Log.Add($"Hồi đầy: Máu {c.Stats.CurrentHealth}, Năng lượng {c.Stats.CurrentMana}, Thể lực {c.Stats.CurrentStamina:0}");
    }

    static void MaxGoldCheat(Ctx c)
    {
        if (c.Inventory == null) { c.Log.Add("Thiếu PlayerInventory."); return; }
        int need = MaxGold - c.Inventory.Gold;
        if (need > 0) c.Inventory.AddGold(need);
        c.Log.Add($"Vàng: {c.Inventory.Gold:N0}");
    }

    static void GiveAllItems(Ctx c)
    {
        var inv = c.Inventory;
        if (inv == null || inv.Database == null) { c.Log.Add("Thiếu túi đồ / ItemDatabase."); return; }
        // Quest and key items are skipped so story progression is not short-circuited.
        var items = inv.Database.Items.Where(i => i != null && PlayerInventory.CountsTowardCapacity(i)).ToList();
        inv.EnsureCapacity(inv.UsedItemSlots + items.Count + 10);
        int added = 0;
        foreach (var item in items)
        {
            bool isGear = item.MaxStack == 1;
            int want = isGear ? 1 : item.MaxStack;
            int have = inv.CountOf(item.ItemId);
            if (isGear && have > 0) continue;
            if (!isGear && have >= want) continue;
            if (inv.AddItem(item, want - have)) added++;
        }
        c.Log.Add($"Đã thêm {added} loại vật phẩm (túi đồ: {inv.UsedItemSlots}/{inv.Capacity} ô).");
    }

    static void LearnAllSpells(Ctx c)
    {
        if (c.Spellbook == null) { c.Log.Add("Thiếu PlayerSpellbook."); return; }
        var spells = SpellCatalog.Spells
            .Select(s => new SavedSpellProgress { spellId = s.id, level = s.GetEffectiveMaxLevel() })
            .ToList();
        c.Spellbook.Restore(spells, c.Spellbook.CaptureEquippedSlots());
        c.Log.Add($"Đã học {spells.Count} chiêu ở cấp tối đa.");
    }

    static void UnlockRegions(Ctx c)
    {
        if (c.Quests != null)
        {
            var saved = c.Quests.Capture();
            foreach (string id in RegionQuestIds)
            {
                var q = saved.FirstOrDefault(s => s.id == id);
                if (q == null) saved.Add(q = new SavedQuest { id = id, state = 0 });
                q.completedCount = Mathf.Max(1, q.completedCount);
            }
            c.Quests.Restore(saved, c.Quests.TrackedQuest()?.id);
        }
        if (c.Discovery != null) c.Discovery.Restore(AllRegions);
        c.Log.Add("Đã mở khóa dịch chuyển Xuân / Hạ / Thu / Đông và lộ bản đồ 4 vùng.");
    }

    static void UnlockDungeons(Ctx c)
    {
        var ids = new HashSet<string>(DungeonIds);
        foreach (var node in Object.FindObjectsByType<WorldMapNode>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (!string.IsNullOrEmpty(node.NodeID)) ids.Add(node.NodeID);
        foreach (string id in ids) WorldMapProgress.Unlock(id);
        c.Log.Add("Đã mở khóa hầm ngục: " + string.Join(", ", ids));
    }
}
