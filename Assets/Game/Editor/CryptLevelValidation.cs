using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonMerchant.Levels;
using UnityEditor;
using UnityEngine;

// An editor integration smoke test: exercises real spawn coroutines, deaths and progression.
// It deliberately does not claim that simulated kills validate human combat balance.
[InitializeOnLoad]
public static class CryptLevelValidation
{
    private const string ActiveKey = "CryptValidation.Active";
    private const string SaveKey = "CryptValidation.Save";
    private const string PrefKey = "CryptValidation.Prefs";
    private const string PreviewKey = "CryptValidation.Preview";
    private const string CancelKey = "CryptValidation.CancelSummon";
    private static readonly string[] IntKeys = {
        "DungeonMerchant.Player.TotalExperience.v1", "DungeonMerchant.Player.SpentSkillPoints.v1",
        "WorldMap.Cleared.crypt", "WorldMap.Unlocked.crypt",
        "Crypt.Tutorial.move", "Crypt.Tutorial.chain", "Crypt.Tutorial.potion", "Crypt.Tutorial.skill", "Crypt.Tutorial.core"
    };
    private static readonly string[] StringKeys = { "DungeonMerchant.Player.StatAllocations.v1", "WorldMap.CurrentDungeon", "WorldMap.ReturnScene" };
    [Serializable] private sealed class Pref { public string key, value; public bool exists, isString; }
    [Serializable] private sealed class Prefs { public List<Pref> values = new List<Pref>(); }
    // 20 regular x15 + 2 elite x35 + 4 mini-boss x70 + boss 200 (Level01Definition experience per tier).
    private const int ExpectedRunExperience = 850;
    [Serializable] private sealed class Report { public bool passed; public string error; public int spawned, experience, gold; public List<string> checks; }
    private static readonly List<string> checks = new List<string>();
    private static int stage, startXP, startGold;
    private static double deadline;
    private static bool finishing;
    private static Report completedRun;
    private static float cancelWaitUntil;
    private static readonly Dictionary<int, Vector2> patrolSamples = new Dictionary<int, Vector2>();
    private static float patrolSampleAt, waveOneHoldUntil;
    private static bool firstGuardKilled, firstWaveChecked;
    private static GameObject guardCover;
    private static readonly Dictionary<int, float> firstWaveClearedAt = new Dictionary<int, float>();
    private static readonly HashSet<int> automaticSecondWaves = new HashSet<int>();

    static CryptLevelValidation()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += state => {
            if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(ActiveKey, false)) Cleanup();
        };
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void IsolateSave()
    {
        if (SessionState.GetBool(ActiveKey, false)) PlayerSaveAgent.EditorSavePathOverride = SessionState.GetString(SaveKey, "");
    }

    [MenuItem("Dungeon Merchant/Levels/Validate Level 01 Flow")]
    public static void Run()
    {
        // Always a fresh level-1 save: the exact EXP/gold assertions would otherwise depend on the developer's own save.
        StartValidation(true);
    }

    private static void StartValidation(bool fresh)
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != CryptEnemyTestSetup.ScenePath)
            throw new InvalidOperationException("Open Level01_Crypt before starting this validation or preview.");
        var prefs = new Prefs();
        var intKeys = new List<string>(IntKeys);
        var database = Resources.Load<PlayerSaveSettings>("PlayerSaveSettings").ItemDatabase;
        foreach (var item in database.Items)
            if (item != null)
            {
                intKeys.Add("DungeonMerchant.Durability." + item.ItemId);
                intKeys.Add("DungeonMerchant.MaxDurability." + item.ItemId);
            }
        foreach (string key in intKeys) prefs.values.Add(new Pref { key=key, exists=PlayerPrefs.HasKey(key), value=PlayerPrefs.GetInt(key).ToString() });
        foreach (string key in StringKeys) prefs.values.Add(new Pref { key=key, exists=PlayerPrefs.HasKey(key), isString=true, value=PlayerPrefs.GetString(key) });
        SessionState.SetString(PrefKey, JsonUtility.ToJson(prefs));
        string directory = Path.GetFullPath("Library/CryptValidation"); Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, "player-save-v1.json");
        string actual = Path.Combine(Application.persistentDataPath, "player-save-v1.json");
        if (!fresh && File.Exists(actual)) File.Copy(actual, path, true);
        else if (File.Exists(path)) File.Delete(path);
        if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
        if (fresh)
        {
            foreach (var pref in prefs.values) PlayerPrefs.DeleteKey(pref.key);
            PlayerPrefs.Save();
        }
        SessionState.SetString(SaveKey, path); SessionState.SetBool(ActiveKey, true);
        stage = 0; finishing = false; completedRun = null; checks.Clear(); deadline = EditorApplication.timeSinceStartup + 90f;
        patrolSamples.Clear(); firstGuardKilled = false; firstWaveChecked = false;
        firstWaveClearedAt.Clear(); automaticSecondWaves.Clear();
        SessionState.SetBool(PreviewKey,false);
        SessionState.SetBool(CancelKey,false);
        EditorApplication.isPlaying = true;
    }

    [MenuItem("Dungeon Merchant/Levels/Preview Level 01 With Isolated Save")]
    public static void Preview() { StartValidation(false); SessionState.SetBool(PreviewKey,true); }

    [MenuItem("Dungeon Merchant/Levels/Preview Level 01 With Fresh Level 1 Save")]
    public static void PreviewFresh() { StartValidation(true); SessionState.SetBool(PreviewKey,true); }

    [MenuItem("Dungeon Merchant/Levels/Validate Boss Summon Cancellation")]
    public static void CancelSummon() { Run(); SessionState.SetBool(CancelKey,true); }

    private static void Check(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); checks.Add(message); }
    private static void Move(CryptLevelController run, Vector2 position)
    {
        run.Player.position = position; var body = run.Player.GetComponent<Rigidbody2D>(); body.position = position; body.linearVelocity = Vector2.zero;
        if (Camera.main != null) Camera.main.transform.position = new Vector3(position.x, position.y, Camera.main.transform.position.z);
        Physics2D.SyncTransforms();
    }
    private static void Kill(CryptLevelController run)
    {
        bool firstWave = run.CurrentZone <= 4 && run.CurrentWave == 0 && run.AliveCount > 0;
        foreach (var actor in run.Actors.ToArray()) actor.Health.TakeDamage(10000, Vector2.zero);
        if (firstWave && run.AliveCount == 0) firstWaveClearedAt[run.CurrentZone] = Time.time;
    }
    private static void Tick()
    {
        if (!SessionState.GetBool(ActiveKey, false) || SessionState.GetBool(PreviewKey,false) || !EditorApplication.isPlaying || finishing) return;
        var run = CryptLevelController.Instance;
        // Scene changes go through the async SceneLoader (fade + loading bar); loading the hub is not a stall.
        if (DungeonMerchant.Core.SceneLoader.IsLoading) { deadline = EditorApplication.timeSinceStartup + 60f; return; }
        if (stage == 12 && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Gameplay")
        {
            Check(run == null, "Return portal loads Hub and removes dungeon run");
            Finish(null, null); return;
        }
        if (run == null || run.Player == null) return;
        try
        {
            if (deadline == 0) deadline = EditorApplication.timeSinceStartup + 90f;
            if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Flow stalled at stage " + stage + ", zone " + run.CurrentZone + ", wave " + run.CurrentWave + ", pending " + run.PendingSpawns);
            Time.timeScale = 4f;
            if (stage < 8) run.Stats.RestoreHealth(run.Stats.MaxHealth);
            if (run.Failed && stage < 8) throw new InvalidOperationException("Unexpected death during flow smoke test.");
            CheckCaps(run);
            if (run.CurrentWave == 1 && run.AliveCount > 0 && !automaticSecondWaves.Contains(run.CurrentZone)
                && firstWaveClearedAt.TryGetValue(run.CurrentZone, out float clearedAt))
            {
                float elapsed = Time.time - clearedAt;
                Check(elapsed >= 1.95f && elapsed <= 2f + Mathf.Max(.35f, Time.deltaTime * 2f),
                    "Zone " + run.CurrentZone + " wave two appears automatically after 2s without interaction");
                automaticSecondWaves.Add(run.CurrentZone);
            }
            switch (stage)
            {
                case 0:
                    Check(run.Definition.enemies.Length == 14, "14 combat definitions");
                    Check(run.Definition.zones.Sum(z=>z.waves.Sum(w=>w.enemies.Length)) == 24, "24 pre-Boss spawns");
                    Check(!run.TryStartZone(2) && !run.TryBeginRitual(), "Cannot skip zones or ritual conditions");
                    Check(run.ResidentGuards.Count==9 && run.TotalSpawned==9 && run.PendingGuardPlacements==0,
                        "All nine first-wave guards already exist before entering an arena");
                    Check(!run.InEncounter && run.AliveCount==0 && run.ResidentGuards.All(g=>!g.IsAlerted),
                        "Dormant guards do not activate combat or later waves");
                    var menu=Cainos.PixelArtTopDown_Basic.HubMenuHotkeys.Instance;
                    Check(menu!=null && UnityEngine.Object.FindFirstObjectByType<ConsumableQuickBarUI>()!=null, "Inventory menus and quick potion HUD are available");
                    Check(DungeonMerchant.UI.HotbarLookup.Find(menu.transform, "HUD - Quick Items")?.Find("Quick Slot 1/Item Icon")!=null, "Quick potion HUD builds its actual slot icons");
                    menu.ToggleInventory(); run.GetComponent<CryptMenuPause>().SendMessage("Update");
                    Check(Time.timeScale==0f, "Inventory menu pauses dungeon simulation");
                    menu.CloseInventory(); run.GetComponent<CryptMenuPause>().SendMessage("Update");
                    Check(Time.timeScale>0f, "Closing inventory resumes simulation");
                    startXP = run.Stats.TotalExperience; startGold = run.Inventory.Gold;
                    foreach(var guard in run.ResidentGuards) patrolSamples[guard.GetInstanceID()]=guard.transform.position;
                    patrolSampleAt=Time.time+4f; stage=14; break;
                case 14:
                    if(Time.time<patrolSampleAt) break;
                    Check(!run.InEncounter && run.TotalSpawned==9 && run.ResidentGuards.All(g=>!g.IsAlerted),
                        "Patrolling guards cannot see or pursue the distant player through walls");
                    Check(run.ResidentGuards.Count(g=>Vector2.Distance(patrolSamples[g.GetInstanceID()],g.transform.position)>.25f)>=2,
                        "Resident guards move on patrol before combat, including outside the camera");
                    guardCover=new GameObject("Guard validation cover");
                    guardCover.transform.position=new Vector3(13f,-25f,0f);
                    guardCover.AddComponent<BoxCollider2D>().size=new Vector2(16f,.2f);
                    Move(run,new Vector2(13f,-23.45f));
                    patrolSampleAt=Time.time+1f; stage=15; break;
                case 15:
                    if(Time.time<patrolSampleAt) break;
                    Check(!run.InEncounter && run.ResidentGuards.Where(g=>g.Zone==1).All(g=>!g.IsAlerted
                        && !run.HasSight(g.transform.position,run.Player.position)),
                        "Nearby guards do not detect the player through solid cover");
                    UnityEngine.Object.DestroyImmediate(guardCover); Physics2D.SyncTransforms(); stage=1; break;
                case 1:
                    if (run.CurrentZone != 1) break;
                    if(!firstWaveChecked && run.CurrentWave==0)
                    {
                        if(!firstGuardKilled)
                        {
                            Check(run.ResidentGuards.Any(g=>g.Zone==1 && g.IsAlerted), "Seeing the player starts pursuit and engages the existing first wave");
                            Check(run.AliveCount==2 && run.TotalSpawned==9 && !run.TryStartZone(1), "Engaging guards never duplicates the first wave");
                            run.Actors[0].Health.TakeDamage(10000,Vector2.zero);
                            firstGuardKilled=true; waveOneHoldUntil=Time.time+2f; break;
                        }
                        if(Time.time<waveOneHoldUntil) break;
                        Check(run.CurrentWave==0 && run.AliveCount==1 && run.PendingSpawns==0 && run.TotalSpawned==9,
                            "Second wave waits until every first-wave guard is dead");
                        firstWaveChecked=true;
                    }
                    var mini = run.Actors.FirstOrDefault(a=>a.Definition.tier==CryptEnemyTier.MiniBoss);
                    if (mini != null)
                    {
                        mini.Health.TakeDamage(10000,Vector2.zero);
                        Check(!run.TakeSeal(0) && !run.Victory, "Mini-Boss death cannot grant seal while guards are pending");
                    }
                    Kill(run);
                    if (run.CurrentWave == 2 && run.PendingSpawns == 0 && run.AliveCount == 0 && !run.InEncounter)
                    {
                        var original=run.Inventory.Stacks.Select(s=>new InventoryStack(s.Item,s.Quantity)).ToList();
                        var full=original.Where(s=>s.Item.Category==ItemCategory.Currency).ToList();
                        var potion=run.Inventory.Database.Get("I127");
                        for(int slot=0;slot<run.Inventory.Capacity;slot++) full.Add(new InventoryStack(potion,potion.MaxStack));
                        run.Inventory.RestoreStacks(full);
                        var drop=UnityEngine.Object.FindObjectsByType<CryptPickup>(FindObjectsSortMode.None).First(p=>p.name.EndsWith("Bình HP"));
                        Move(run,drop.transform.position); drop.SendMessage("Update");
                        Check(drop!=null && !run.Inventory.AddItem("I127",1), "Full bag leaves guaranteed potion on ground");
                        Check(run.TakeSeal(0), "Z1 clears and grants seal only after all enemies");
                        run.Inventory.RestoreStacks(original);
                        Check(!run.TakeSeal(0), "Duplicate seal ignored");
                        Check(Time.timeScale > 0f, "Mini-Boss does not trigger victory overlay");
                        Move(run, run.World(run.Definition.zones[1].triggerCell)); stage = 2;
                    }
                    break;
                case 2:
                    if (run.CurrentZone != 2) break;
                    Kill(run);
                    if (run.CurrentWave == 2 && run.AliveCount == 0 && run.PendingSpawns == 0 && !run.InEncounter)
                    {
                        Check(run.TakeSeal(1) && run.HasCore, "Z2 grants seal and permanent run light core");
                        Check(run.UseRest(0) && !run.UseRest(0), "Rest has one use per run");
                        Move(run, run.World(run.Definition.zones[2].triggerCell)); stage = 3;
                    }
                    break;
                case 3:
                    if (run.CurrentZone != 3) break;
                    Kill(run);
                    if (run.CurrentWave == 2 && run.AliveCount == 0 && run.PendingSpawns == 0 && !run.InEncounter)
                    {
                        Check(run.TakeSeal(2), "Z3 seal granted");
                        Check(run.OpenChest() && !run.OpenChest(), "Chest opens once");
                        Move(run, run.World(run.Definition.zones[3].triggerCell));
                        stage = 4;
                    }
                    break;
                case 4:
                    if(run.CurrentZone!=4) break;
                    Kill(run);
                    if (run.CurrentWave == 2 && run.AliveCount == 0 && run.PendingSpawns == 0 && !run.InEncounter)
                    {
                        Check(run.TakeSeal(3), "Four unique seals obtained");
                        Check(run.UseRest(1) && !run.UseRest(1), "Pre-Boss rest is one-shot");
                        var circle = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                            .FirstOrDefault(s => s.sprite != null && s.sprite.name == "Ritual_Octagon_Blue");
                        Check(circle != null && Vector2.Distance(circle.transform.position, run.RitualPosition) < .5f,
                            "Ritual interaction matches the visible blue circle");
                        Move(run, run.RitualPosition + Vector2.down * (CryptLevelController.RitualInteractionRadius + 1f));
                        Check(!run.TryBeginRitual(), "Ritual rejects interaction outside circle reach");
                        Move(run, run.RitualPosition + Vector2.down * 3f);
                        stage = 20;
                    }
                    break;
                case 20:
                    Check(run.RitualReady && run.Prompt != null && run.Prompt.Contains("[F]"), "Approaching visible ritual circle shows F interaction");
                    Check(run.TrySpawnPoint(5, run.Definition.bossCell, run.Definition.Enemy("abyss_overlord").radius, out _),
                        "Boss spawn remains reachable when player stands beside the southern pillar");
                    Check(run.TryBeginRitual() && !run.TryBeginRitual(), "Ritual cannot start twice"); stage = 5;
                    break;
                case 5:
                    var boss = run.Actors.FirstOrDefault(a=>a.Definition.tier==CryptEnemyTier.FinalBoss);
                    if (boss == null) break;
                    boss.Health.TakeDamage(boss.Health.MaxHealth/2+5, Vector2.zero); stage = 6; break;
                case 6:
                    if(SessionState.GetBool(CancelKey,false) && run.BossPhaseTwo && run.PendingSpawns>0)
                    {
                        var finalBoss=run.Actors.First(a=>a.Definition.tier==CryptEnemyTier.FinalBoss);
                        if(finalBoss.Health.Invulnerable) break;
                        finalBoss.Health.TakeDamage(10000,Vector2.zero);
                        Check(run.Victory && run.PendingSpawns==0 && run.AliveCount==0, "Boss death cancels telegraphed summons immediately");
                        cancelWaitUntil=Time.time+3f; stage=13; break;
                    }
                    foreach (var add in run.Actors.Where(a=>a.BossAdd).ToArray()) add.Health.TakeDamage(10000,Vector2.zero);
                    if (run.TotalSpawned == 27 && run.PendingSpawns == 0)
                    {
                        Check(run.BossPhaseTwo, "Boss enters phase two and summons exactly two adds");
                        Kill(run); stage = 7;
                    }
                    break;
                case 7:
                    Check(automaticSecondWaves.Count==4, "All four zones transition to wave two without E or corridor triggers");
                    Check(run.Victory && run.TotalSpawned == 27, "Full run wins after exactly 27 spawns");
                    Check(run.AliveCount == 0 && run.PendingSpawns == 0, "Victory cancels remaining enemies and pending spawns");
                    Check(Time.timeScale > 0f && run.Player.GetComponent<Cainos.PixelArtTopDown_Basic.TopDownCharacterController>().enabled, "Victory permits movement and looting");
                    Check(run.ClosedGateCount == 0, "Victory reopens every arena gate so the player can return to the map");
                    Check(run.Stats.TotalExperience-startXP == ExpectedRunExperience, "Exact total EXP reward: " + ExpectedRunExperience + " (got " + (run.Stats.TotalExperience-startXP) + ")");
                    Check(run.Inventory.Gold-startGold == 196, "Exact total gold reward including chest: 196");
                    completedRun = new Report { spawned=run.TotalSpawned, experience=run.Stats.TotalExperience-startXP, gold=run.Inventory.Gold-startGold };
                    run.Retry(); stage = 8; break;
                case 8:
                    if (run.Victory) break;
                    Check(run.CurrentZone==0 && run.Seals.All(s=>!s) && !run.HasCore && run.TotalSpawned==9
                        && run.ResidentGuards.All(g=>!g.IsAlerted), "Retry resets progress and recreates first-wave patrols");
                    Check(run.Stats.TotalExperience-startXP==ExpectedRunExperience && run.Inventory.Gold-startGold==196, "Retry preserves earned assets");
                    Check(run.Stats.CurrentHealth==run.Stats.MaxHealth, "Retry restores full health");
                    Move(run,new Vector2(13f,-23.45f)); stage=9; break;
                case 9:
                    if (run.AliveCount==0) break;
                    run.PlayerHealth.TakeDamage(100000,Vector2.zero); stage=10; break;
                case 10:
                    Check(run.Failed && !run.CombatActive && run.PendingSpawns==0, "Death cancels combat and pending spawns");
                    run.Retry(); stage=11; break;
                case 11:
                    if (run.Failed) break;
                    Check(run.CurrentZone==0 && run.Seals.All(s=>!s), "Death retry begins at zone one without seals");
                    Check(run.Stats.TotalExperience-startXP==ExpectedRunExperience && run.Inventory.Gold-startGold==196, "Death retry preserves previously earned assets");
                    run.ReturnToHub(); stage=12; break;
                case 13:
                    if(Time.time<cancelWaitUntil) break;
                    Check(run.TotalSpawned==25 && run.Stats.TotalExperience-startXP==ExpectedRunExperience-2*15 && run.Inventory.Gold-startGold==192,
                        "Cancelled summons never spawn or grant rewards");
                    Check(run.Effects.childCount==0 && !run.PlayerHealth.IsDead, "Victory leaves no enemy hazards after cancellation");
                    Finish(run,null); break;
            }
        }
        catch (Exception ex) { Finish(run, ex.ToString()); }
    }
    private static void CheckCaps(CryptLevelController run)
    {
        if (run.AliveCount > 3 || run.TotalSpawned > 27 || run.PendingSpawns < 0) throw new InvalidOperationException("Spawn budget violated.");
    }
    private static void Finish(CryptLevelController run, string error)
    {
        finishing = true;
        var report = new Report { passed=error==null, error=error, spawned=completedRun != null ? completedRun.spawned : run.TotalSpawned,
            experience=completedRun != null ? completedRun.experience : run.Stats.TotalExperience-startXP,
            gold=completedRun != null ? completedRun.gold : run.Inventory.Gold-startGold, checks=new List<string>(checks) };
        Directory.CreateDirectory("Artifacts/Level01Validation");
        File.WriteAllText("Artifacts/Level01Validation/"+(SessionState.GetBool(CancelKey,false)?"boss-cancellation.json":"flow-smoke.json"),JsonUtility.ToJson(report,true));
        if (error==null) Debug.Log("[CryptValidation] PASS: "+checks.Count+" checks, "+report.spawned+" spawned actors.");
        else Debug.LogError("[CryptValidation] FAIL: " + error);
        EditorApplication.isPlaying = false;
    }
    private static void Cleanup()
    {
        var data=JsonUtility.FromJson<Prefs>(SessionState.GetString(PrefKey,"{}"));
        if (data != null && data.values != null)
            foreach(var p in data.values)
                if (!p.exists) PlayerPrefs.DeleteKey(p.key);
                else if(p.isString) PlayerPrefs.SetString(p.key,p.value);
                else PlayerPrefs.SetInt(p.key,int.Parse(p.value));
        PlayerPrefs.Save(); PlayerSaveAgent.EditorSavePathOverride=null;
        SessionState.SetBool(ActiveKey,false); Time.timeScale=1f;
    }
}
