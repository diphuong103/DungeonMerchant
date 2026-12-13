using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FourSeasonsWorld;

[InitializeOnLoad]
public static class OutdoorGameplayValidation
{
    const string Key="OutdoorGameplayValidation.Active";
    static OutdoorGameplayValidation(){EditorApplication.update+=Tick;}
    [MenuItem("Dungeon Merchant/Validation/Validate Outdoor Gameplay")]
    public static void Run()
    {
        if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Stop Play Mode first");
        EditorSceneManager.OpenScene("Assets/Game/Scenes/Gameplay/Level01_Crypt.unity");
        SessionState.SetBool(Key,true);CryptLevelValidation.PreviewFresh();
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false))return;
        if(!EditorApplication.isPlaying){if(!EditorApplication.isPlayingOrWillChangePlaymode)SessionState.SetBool(Key,false);return;}
        var runner=Object.FindFirstObjectByType<OutdoorValidationRunner>();
        if(runner==null)new GameObject("Outdoor validation").AddComponent<OutdoorValidationRunner>();
        else if(runner.Done){SessionState.SetBool(Key,false);EditorApplication.isPlaying=false;}
    }
}
