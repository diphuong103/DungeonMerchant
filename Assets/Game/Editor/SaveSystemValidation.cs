using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// [BC-EDITOR][BC-SAVE] Công cụ kiểm thử tự động hệ thống save (menu Dungeon Merchant > Validation > Validate Save System).
/// <summary>Runs <see cref="SaveSystemValidationRunner"/> in an empty Play Mode scene.</summary>
[InitializeOnLoad]
public static class SaveSystemValidation
{
    private const string JobKey = "SaveSystemValidation.Job";
    static SaveSystemValidation() { EditorApplication.update += Tick; }

    [MenuItem("Dungeon Merchant/Validation/Validate Save System")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Save system validation: leave Play Mode first.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SessionState.SetBool(JobKey, true);
        EditorApplication.isPlaying = true;
    }

    private static void Tick()
    {
        if (!SessionState.GetBool(JobKey, false)) return;
        if (!EditorApplication.isPlaying)
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) SessionState.SetBool(JobKey, false);
            return;
        }
        var runner = Object.FindFirstObjectByType<SaveSystemValidationRunner>();
        if (runner == null) new GameObject("Save system validation").AddComponent<SaveSystemValidationRunner>();
        else if (runner.Done)
        {
            SessionState.SetBool(JobKey, false);
            EditorApplication.isPlaying = false;
        }
    }
}
