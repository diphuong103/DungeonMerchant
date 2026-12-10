using DungeonMerchant.Levels;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class Level01GameplayValidation
{
    private const string JobKey = "Level01GameplayValidation.Job";
    static Level01GameplayValidation() { EditorApplication.update += Tick; }

    [MenuItem("Dungeon Merchant/Levels/Validate Level 01 Combat And Persistence")]
    public static void Run()
    {
        CryptLevelValidation.PreviewFresh();
        SessionState.SetBool(JobKey, true);
    }

    private static void Tick()
    {
        if (!SessionState.GetBool(JobKey, false)) return;
        if (!EditorApplication.isPlaying)
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) SessionState.SetBool(JobKey, false);
            return;
        }
        var run = CryptLevelController.Instance;
        if (run == null || run.Player == null) return;
        var runner = Object.FindFirstObjectByType<Level01CombatValidationRunner>();
        if (runner == null) new GameObject("Level 01 combat validation").AddComponent<Level01CombatValidationRunner>();
        else if (runner.Done)
        {
            SessionState.SetBool(JobKey, false);
            EditorApplication.isPlaying = false;
        }
    }
}
