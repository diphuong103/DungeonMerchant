using DungeonMerchant.Levels;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class Level01CombatPlaytest
{
    private const string JobKey = "Level01CombatPlaytest.Job";
    static Level01CombatPlaytest() { EditorApplication.update += Tick; }
    [MenuItem("Dungeon Merchant/Levels/Playtest All Weapons With Combat Pilot")]
    public static void Run()
    {
        CryptLevelValidation.PreviewFresh();
        SessionState.SetBool(JobKey,true);
    }
    private static void Tick()
    {
        if (!SessionState.GetBool(JobKey,false)) return;
        if (!EditorApplication.isPlaying)
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) SessionState.SetBool(JobKey,false);
            return;
        }
        var pilot=Object.FindFirstObjectByType<Level01CombatPilot>();
        if (pilot==null)
        {
            var run=CryptLevelController.Instance;
            if(run!=null && run.Player!=null)new GameObject("Level 01 combat pilot").AddComponent<Level01CombatPilot>();
        }
        else if(pilot.Done)
        {
            SessionState.SetBool(JobKey,false); EditorApplication.isPlaying=false;
        }
    }
}
