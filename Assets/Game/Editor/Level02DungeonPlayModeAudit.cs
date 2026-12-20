using System;
using System.IO;
using System.Text;
using DungeonMerchant.Enemies;
using DungeonMerchant.Levels;
using DungeonMerchant.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Runs a contained Play Mode audit for the redesigned Level 2 scene.</summary>
[InitializeOnLoad]
public static class Level02DungeonPlayModeAudit
{
    private const string RunningKey = "Level02RedesignAudit.Running";
    private const string PhaseKey = "Level02RedesignAudit.Phase";
    private const string StartedKey = "Level02RedesignAudit.Started";
    private const string ReportPath = "Temp/Level02RedesignPlayModeAudit.txt";
    private const string ScenePath = "Assets/Game/Scenes/Gameplay/Level02_Dungeon_Redesign.unity";
    private static readonly StringBuilder Results = new StringBuilder();

    static Level02DungeonPlayModeAudit()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        if (SessionState.GetBool(RunningKey, false))
            EditorApplication.update += Tick;
    }

    [MenuItem("Tools/Level 02/Run Redesigned Scene Audit")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before starting the redesigned dungeon audit.");
        if (!File.Exists(ScenePath)) throw new FileNotFoundException("Redesigned dungeon scene not found.", ScenePath);

        Directory.CreateDirectory(Path.GetFullPath("Temp/Level02RedesignSmoke"));
        SessionState.SetString("DungeonMerchant.FoundationTestDirectory", Path.GetFullPath("Temp/Level02RedesignSmoke"));
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Append("Opened " + scene.path);
        SessionState.SetInt(PhaseKey, 0);
        SessionState.SetFloat(StartedKey, 0f);
        SessionState.SetBool(RunningKey, true);
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(RunningKey, false))
        {
            SessionState.SetInt(PhaseKey, 0);
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }
    }

    private static void Tick()
    {
        if (!SessionState.GetBool(RunningKey, false))
        {
            EditorApplication.update -= Tick;
            return;
        }
        if (!EditorApplication.isPlaying) return;

        try
        {
            int phase = SessionState.GetInt(PhaseKey, 0);
            if (phase == 0) BeginRespawnCheck();
            else if (phase == 1 && Time.realtimeSinceStartup >= SessionState.GetFloat(StartedKey, 0f) + 2.1f)
                FinishRespawnCheck();
            else if (phase == 2) KillBossAndOpenGate();
            else if (phase == 3 && Time.realtimeSinceStartup >= SessionState.GetFloat(StartedKey, 0f) + 1.2f)
                FinishBossGateCheck();
        }
        catch (Exception e)
        {
            Fail("Exception during Play Mode audit: " + e);
        }
    }

    private static void BeginRespawnCheck()
    {
        if (SceneManager.GetActiveScene().path != ScenePath) throw new InvalidOperationException("Wrong active scene.");
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) throw new InvalidOperationException("Player is missing.");
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        Level2CheckpointRespawn checkpoint = UnityEngine.Object.FindFirstObjectByType<Level2CheckpointRespawn>();
        Transform respawnMarker = GameObject.Find("Checkpoint_BeforeBoss")?.transform;
        if (health == null || checkpoint == null || respawnMarker == null)
            throw new InvalidOperationException("Player health, checkpoint manager, or boss checkpoint is missing.");

        checkpoint.SetCheckpoint(respawnMarker);
        player.transform.position = respawnMarker.position;
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (body != null) body.position = respawnMarker.position;
        Physics2D.SyncTransforms();

        if (player.GetComponentsInChildren<PlayerWorldHealthBar>(true).Length != 1)
            throw new InvalidOperationException("Expected exactly one Player World Health Bar.");
        Append("PASS: player spawned; exactly one player health bar.");

        health.TakeDamage(health.MaxHealth + 1000, Vector2.left, 0f);
        if (!health.IsDead) throw new InvalidOperationException("Lethal test damage did not enter the dead state.");
        SessionState.SetFloat(StartedKey, Time.realtimeSinceStartup);
        SessionState.SetInt(PhaseKey, 1);
        Append("PASS: lethal damage entered the death state.");
    }

    private static void FinishRespawnCheck()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        PlayerHealth health = player != null ? player.GetComponent<PlayerHealth>() : null;
        Level2CheckpointRespawn checkpoint = UnityEngine.Object.FindFirstObjectByType<Level2CheckpointRespawn>();
        if (health == null || checkpoint == null) throw new InvalidOperationException("Player or checkpoint manager disappeared.");
        if (health.IsDead || Vector2.Distance(player.transform.position, checkpoint.ActiveCheckpoint) > 0.15f)
            throw new InvalidOperationException("Player did not revive at the active checkpoint.");
        Append("PASS: player revived at Checkpoint_BeforeBoss with restored health.");
        SessionState.SetInt(PhaseKey, 2);
    }

    private static void KillBossAndOpenGate()
    {
        EnemyBrain boss = FindSceneComponent<EnemyBrain>("Cự Thần Đầm Lầy - North Exit Guard");
        if (boss == null) throw new InvalidOperationException("Boss EnemyBrain is missing.");
        GameObject northGate = GameObject.Find("North Exit Iron Gate");
        Level2DungeonBossGate gate = northGate != null ? northGate.GetComponent<Level2DungeonBossGate>() : null;
        if (gate == null) throw new InvalidOperationException("North iron gate controller is missing.");

        SerializedObject data = new SerializedObject(boss);
        data.FindProperty("experienceReward").intValue = 0;
        data.FindProperty("goldReward").intValue = 0;
        data.FindProperty("goldRewardMax").intValue = 0;
        SerializedProperty drops = data.FindProperty("itemDrops");
        if (drops != null) drops.arraySize = 0;
        data.FindProperty("lootPrefab").objectReferenceValue = null;
        data.ApplyModifiedPropertiesWithoutUndo();

        boss.gameObject.SetActive(true);
        boss.TakeDamage(boss.MaxHealth + 1000, Vector2.zero, 0f);
        if (!boss.IsDead) throw new InvalidOperationException("Boss did not enter the dead state.");
        if (!GameObject.Find("North Cliff Exit - Locked Until Boss Defeated"))
            throw new InvalidOperationException("North exit interactable is missing.");
        if (!northGate.GetComponent<Collider2D>().enabled)
            throw new InvalidOperationException("North gate opened before the boss death event.");
        SessionState.SetFloat(StartedKey, Time.realtimeSinceStartup);
        SessionState.SetInt(PhaseKey, 3);
        Append("PASS: boss died; north gate began its opening animation.");
    }

    private static void FinishBossGateCheck()
    {
        GameObject northGate = GameObject.Find("North Exit Iron Gate");
        GameObject exit = GameObject.Find("North Cliff Exit - Locked Until Boss Defeated");
        if (northGate == null || northGate.GetComponent<Collider2D>().enabled)
            throw new InvalidOperationException("North gate collider was not released after the opening animation.");
        if (exit == null) throw new InvalidOperationException("Boss-gated north exit is missing.");
        Append("PASS: north gate collider disabled after animation; boss-gated exit remains available.");
        Finish(0);
    }

    private static T FindSceneComponent<T>(string objectName) where T : Component
    {
        foreach (T component in Resources.FindObjectsOfTypeAll<T>())
            if (component.gameObject.scene == SceneManager.GetActiveScene() && component.gameObject.name == objectName)
                return component;
        return null;
    }

    private static void Fail(string message)
    {
        Append("FAIL: " + message);
        Finish(1);
    }

    private static void Append(string line)
    {
        Results.AppendLine(line);
        Debug.Log("[Level02 Play Mode Audit] " + line);
    }

    private static void Finish(int exitCode)
    {
        SessionState.SetBool(RunningKey, false);
        EditorApplication.update -= Tick;
        string path = Path.GetFullPath(ReportPath);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, Results.ToString());
        if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        EditorApplication.Exit(exitCode);
    }
}
