#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.Levels;
using DungeonMerchant.Player;
using UnityEngine;

/// <summary>
/// Disposable Play Mode checks for the save system (debounce, legacy migration, backup
/// recovery, tolerant load, reset, bag capacity). Every scenario uses its own file under
/// Temp/ and every PlayerPrefs key it can touch is restored afterwards.
/// Started by the "Dungeon Merchant/Validation/Validate Save System" menu.
/// </summary>
public sealed class SaveSystemValidationRunner : MonoBehaviour
{
    [Serializable] public sealed class Report { public bool passed; public string error; public List<string> checks = new List<string>(); }

    public bool Done { get; private set; }
    public Report Result { get; } = new Report();

    private string directory;
    private readonly List<GameObject> spawned = new List<GameObject>();

    private IEnumerator Start()
    {
        directory = Path.GetFullPath("Temp/SaveSystemValidation");
        if (Directory.Exists(directory)) Directory.Delete(directory, true);
        Directory.CreateDirectory(directory);
        var prefs = BackupPrefs();
        try { yield return Run(); }
        finally
        {
            RestorePrefs(prefs);
            PlayerSaveAgent.EditorSavePathOverride = null;
            Time.timeScale = 1f;
            foreach (GameObject go in spawned) if (go != null) Destroy(go);
            Result.passed = string.IsNullOrEmpty(Result.error);
            Directory.CreateDirectory("Artifacts/SaveSystem");
            File.WriteAllText("Artifacts/SaveSystem/validation.json", JsonUtility.ToJson(Result, true));
            Debug.Log(Result.passed ? $"[SaveSystem] PASS: {Result.checks.Count} checks."
                                    : "[SaveSystem] FAIL: " + Result.error);
            Done = true;
        }
    }

    private IEnumerator Run()
    {
        IEnumerator[] scenarios = { LegacyMigration(), DebouncedWrites(), BackupRecovery(), TolerantLoad(),
                                    UnrecoverableLoadAndReset(), BagCapacity() };
        foreach (IEnumerator scenario in scenarios)
        {
            while (true)
            {
                bool moved;
                try { moved = scenario.MoveNext(); }
                catch (Exception ex) { Result.error = ex.Message; yield break; }
                if (!moved) break;
                yield return scenario.Current;
            }
        }
    }

    // ------------------------------------------------------------ scenarios

    private IEnumerator LegacyMigration()
    {
        string path = UsePath("legacy");
        PlayerPrefs.SetInt(LegacySaveMigration.ExperienceKey, 50);
        PlayerPrefs.SetInt(LegacySaveMigration.SpentSkillPointsKey, 0);
        PlayerPrefs.SetInt(LegacySaveMigration.DurabilityKeyPrefix + "I111", 7);
        PlayerPrefs.SetInt(WorldMapProgress.LegacyClearedKeyPrefix + "crypt", 1);
        PlayerPrefs.SetInt(WorldMapProgress.LegacyUnlockedKeyPrefix + "crypt", 1);
        var player = CreatePlayer();
        yield return null;
        var stats = player.GetComponent<PlayerStats>();
        var equipment = player.GetComponent<PlayerEquipment>();
        var database = player.GetComponent<PlayerInventory>().Database;
        Check(stats.TotalExperience == 50, "Legacy EXP migrates into a new profile");
        ItemData sword = database.Get("I111");
        if (sword != null && sword.Durability > 7)
            Check(equipment.GetDurability(sword) == 7, "Legacy durability migrates into a new profile");
        Check(WorldMapProgress.IsCleared("crypt"), "Legacy world-map clear migrates into a new profile");
        Check(player.GetComponent<PlayerSaveAgent>().Save(), "Migrated profile saves");
        var data = Read(path);
        Check(data.version == 2 && data.totalExperience == 50 && data.clearedDungeons.Contains("crypt"), "Save v2 holds migrated progression and map");
        Check(!PlayerPrefs.HasKey(LegacySaveMigration.ExperienceKey) &&
              !PlayerPrefs.HasKey(LegacySaveMigration.DurabilityKeyPrefix + "I111") &&
              !PlayerPrefs.HasKey(WorldMapProgress.LegacyClearedKeyPrefix + "crypt"), "Legacy keys removed after first v2 save");
        stats.AddExperience(5);
        Check(!PlayerPrefs.HasKey(LegacySaveMigration.ExperienceKey), "Gaining EXP no longer writes PlayerPrefs");
        Destroy(player);
        yield return null;
    }

    private IEnumerator DebouncedWrites()
    {
        string path = UsePath("debounce");
        var player = CreatePlayer();
        yield return null;
        var agent = player.GetComponent<PlayerSaveAgent>();
        var stats = player.GetComponent<PlayerStats>();
        Check(agent.Save(), "Baseline save");
        DateTime baseline = File.GetLastWriteTimeUtc(path);
        int writes = 0;
        DateTime last = baseline;
        float until = Time.unscaledTime + 1.5f;
        while (Time.unscaledTime < until)
        {
            stats.TrySpendMana(1);
            stats.RestoreMana(1);
            yield return null;
            DateTime now = File.GetLastWriteTimeUtc(path);
            if (now != last) { writes++; last = now; }
        }
        Check(writes == 0, "No disk write within the 3 s autosave window despite per-frame mana changes (writes=" + writes + ")");
        yield return new WaitForSecondsRealtime(2f);
        Check(File.GetLastWriteTimeUtc(path) != baseline, "Pending changes are written once the window elapses");
        stats.TrySpendMana(1);
        DateTime beforeTransition = File.GetLastWriteTimeUtc(path);
        Check(agent.Save() && File.GetLastWriteTimeUtc(path) != beforeTransition, "Explicit (transition) save bypasses the autosave window");
        Destroy(player);
        yield return null;
    }

    private IEnumerator BackupRecovery()
    {
        string path = UsePath("backup");
        var player = CreatePlayer();
        yield return null;
        var agent = player.GetComponent<PlayerSaveAgent>();
        player.GetComponent<PlayerStats>().AddExperience(20);
        Check(agent.Save() && agent.Save(), "Two saves create a backup");
        Check(File.Exists(path + ".bak"), "Backup file exists");
        Destroy(player);
        yield return null;

        File.WriteAllText(path, "{ corrupt");
        player = CreatePlayer();
        yield return null;
        Check(PlayerSaveAgent.LoadFailureMessage == null && player.GetComponent<PlayerSaveAgent>().Save(), "Corrupt primary loads from backup and saving stays enabled");
        Check(File.Exists(path + ".corrupt"), "Corrupt primary kept for diagnosis");
        Check(player.GetComponent<PlayerStats>().TotalExperience == 20, "Backup progression restored");
        Destroy(player);
        yield return null;

        File.Delete(path);
        player = CreatePlayer();
        yield return null;
        Check(PlayerSaveAgent.LoadFailureMessage == null && File.Exists(path), "Missing primary is recovered from backup");
        Destroy(player);
        yield return null;
    }

    private IEnumerator TolerantLoad()
    {
        string path = UsePath("tolerant");
        var player = CreatePlayer();
        yield return null;
        Check(player.GetComponent<PlayerSaveAgent>().Save(), "Baseline save");
        Destroy(player);
        yield return null;
        var data = Read(path);
        data.inventory.Add(new SavedItemStack { itemId = "ZZZ_REMOVED_ITEM", quantity = 3 });
        data.equipment[0] = "ZZZ_REMOVED_WEAPON";
        File.WriteAllText(path, JsonUtility.ToJson(data));
        File.Delete(path + ".bak");
        player = CreatePlayer();
        yield return null;
        var agent = player.GetComponent<PlayerSaveAgent>();
        Check(PlayerSaveAgent.LoadFailureMessage == null && agent.Save(), "Save with removed items still loads and saves");
        var cleaned = Read(path);
        Check(!cleaned.inventory.Exists(s => s.itemId == "ZZZ_REMOVED_ITEM") && cleaned.equipment[0] != "ZZZ_REMOVED_WEAPON", "Removed items are dropped from the rewritten save");
        Destroy(player);
        yield return null;
    }

    private IEnumerator UnrecoverableLoadAndReset()
    {
        string path = UsePath("unrecoverable");
        File.WriteAllText(path, "not json");
        File.WriteAllText(path + ".bak", "also not json");
        string raised = null;
        Action<string> listener = reason => raised = reason;
        PlayerSaveAgent.LoadFailed += listener;
        var player = CreatePlayer();
        yield return null;
        PlayerSaveAgent.LoadFailed -= listener;
        Check(raised != null && PlayerSaveAgent.LoadFailureMessage != null, "Unrecoverable save raises LoadFailed");
        Check(!player.GetComponent<PlayerSaveAgent>().Save(), "Saving is disabled while the save is unreadable");
        Time.timeScale = 1f; // the recovery modal pauses the game
        Destroy(player);
        yield return null;
        Check(PlayerSaveAgent.ResetProfile(currentSaveIsCorrupt: true), "Reset profile succeeds");
        Check(!File.Exists(path) && !File.Exists(path + ".bak") && File.Exists(path + ".corrupt") &&
              PlayerSaveAgent.LoadFailureMessage == null, "Reset keeps a .corrupt copy and clears the failure");
        player = CreatePlayer();
        yield return null;
        Check(player.GetComponent<PlayerStats>().TotalExperience == 0 && player.GetComponent<PlayerSaveAgent>().Save(), "Fresh profile after reset saves");
        Destroy(player);
        yield return null;
    }

    private IEnumerator BagCapacity()
    {
        UsePath("capacity");
        var player = CreatePlayer();
        yield return null;
        var inventory = player.GetComponent<PlayerInventory>();
        ItemData potion = inventory.Database.Get("I127");
        var full = new List<InventoryStack>();
        for (int i = 0; i < inventory.Capacity; i++) full.Add(new InventoryStack(potion, potion.MaxStack));
        inventory.RestoreStacks(full);
        Check(!inventory.AddItem("I127", 1), "Full bag rejects a normal item");
        Check(inventory.AddItem("I054", 1) && inventory.CountOf("I054") == 1, "Full bag still accepts a quest item");
        Check(inventory.AddItem("I049", 1), "Full bag still accepts a key item");
        Check(inventory.UsedItemSlots == inventory.Capacity, "Quest and key items do not use bag slots");
        Check(player.GetComponent<PlayerSaveAgent>().Save(), "Full bag with quest and key items saves");
        var drop = DaCatItemPickup.SpawnRuntimeDrop(potion, 2, new Vector3(500f, 500f, 0f), 0);
        spawned.Add(drop != null ? drop.gameObject : null);
        yield return null;
        Check(drop != null && drop.gameObject.activeInHierarchy, "Overflow loot spawns as a ground pickup");
        Destroy(player);
        yield return null;
    }

    // ------------------------------------------------------------ helpers

    private GameObject CreatePlayer()
    {
        var go = new GameObject("Save Validation Player");
        go.SetActive(false);
        go.AddComponent<PlayerInventory>();
        go.AddComponent<PlayerEquipment>();
        go.AddComponent<PlayerStats>();
        go.AddComponent<PlayerQuestLog>();
        go.AddComponent<PlayerSaveAgent>();
        go.SetActive(true);
        spawned.Add(go);
        return go;
    }

    private string UsePath(string name)
    {
        string path = Path.Combine(directory, name, "player-save-v1.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        PlayerSaveAgent.EditorSavePathOverride = path;
        // Each scenario starts from the map state its own (absent) file and current keys describe.
        WorldMapProgress.Restore(null, null);
        return path;
    }

    private static PlayerSaveData Read(string path) => JsonUtility.FromJson<PlayerSaveData>(File.ReadAllText(path));

    private void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        Result.checks.Add("PASS " + message);
    }

    private sealed class Pref { public string key; public bool exists; public bool isString; public int intValue; public string stringValue; }

    private static List<string> IntKeys()
    {
        var keys = new List<string> { LegacySaveMigration.ExperienceKey, LegacySaveMigration.SpentSkillPointsKey };
        var settings = Resources.Load<PlayerSaveSettings>("PlayerSaveSettings");
        if (settings != null && settings.ItemDatabase != null)
            foreach (ItemData item in settings.ItemDatabase.Items)
                if (item != null)
                {
                    keys.Add(LegacySaveMigration.DurabilityKeyPrefix + item.ItemId);
                    keys.Add(LegacySaveMigration.MaxDurabilityKeyPrefix + item.ItemId);
                }
        foreach (string id in WorldMapProgress.KnownDungeonIds)
        {
            keys.Add(WorldMapProgress.LegacyClearedKeyPrefix + id);
            keys.Add(WorldMapProgress.LegacyUnlockedKeyPrefix + id);
        }
        return keys;
    }

    private static readonly string[] StringKeys = { LegacySaveMigration.StatAllocationsKey, "WorldMap.CurrentDungeon", "WorldMap.ReturnScene" };

    private static List<Pref> BackupPrefs()
    {
        var prefs = new List<Pref>();
        foreach (string key in IntKeys())
            prefs.Add(new Pref { key = key, exists = PlayerPrefs.HasKey(key), intValue = PlayerPrefs.GetInt(key) });
        foreach (string key in StringKeys)
            prefs.Add(new Pref { key = key, exists = PlayerPrefs.HasKey(key), isString = true, stringValue = PlayerPrefs.GetString(key) });
        foreach (Pref pref in prefs) PlayerPrefs.DeleteKey(pref.key);
        return prefs;
    }

    private static void RestorePrefs(List<Pref> prefs)
    {
        foreach (Pref pref in prefs)
        {
            if (!pref.exists) { PlayerPrefs.DeleteKey(pref.key); continue; }
            if (pref.isString) PlayerPrefs.SetString(pref.key, pref.stringValue);
            else PlayerPrefs.SetInt(pref.key, pref.intValue);
        }
        PlayerPrefs.Save();
    }
}
#endif
