using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonMerchant.Editor
{
    // Scene visibility is editor-only: the HUD remains enabled in the Game view.
    [InitializeOnLoad]
    internal static class GameplayHudSceneVisibility
    {
        private const string ScenePath = "Assets/Game/Scenes/Gameplay/Gameplay.unity";
        private const string MenuPath = "Tools/Dungeon Merchant/Show HUD in Scene View";
        private static string PreferenceKey => Application.dataPath + ".ShowGameplayHudInScene";
        private static bool queued;

        static GameplayHudSceneVisibility()
        {
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.hierarchyChanged += QueueApply;
            QueueApply();
        }

        private static void OnSceneOpened(Scene scene, OpenSceneMode mode) => QueueApply();

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
                QueueApply();
        }

        private static void QueueApply()
        {
            if (queued) return;
            queued = true;
            EditorApplication.delayCall += Apply;
        }

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            EditorPrefs.SetBool(PreferenceKey, !EditorPrefs.GetBool(PreferenceKey, false));
            QueueApply();
        }

        [MenuItem(MenuPath, true)]
        private static bool ValidateToggle()
        {
            Menu.SetChecked(MenuPath, EditorPrefs.GetBool(PreferenceKey, false));
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        private static void Apply()
        {
            queued = false;
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            bool show = EditorPrefs.GetBool(PreferenceKey, false);
            var visibility = SceneVisibilityManager.instance;
            bool changed = false;
            foreach (var canvas in Object.FindObjectsByType<Canvas>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (canvas.gameObject.scene.path != ScenePath || !canvas.isRootCanvas)
                    continue;
                if (canvas.name != "UI - Rough Frame" && canvas.name != "World Map Canvas")
                    continue;

                var root = canvas.gameObject;
                if (show)
                {
                    if (!visibility.IsHidden(root) && visibility.AreAllDescendantsVisible(root))
                        continue;
                    visibility.Show(root, true);
                }
                else
                {
                    if (visibility.IsHidden(root) && visibility.AreAllDescendantsHidden(root))
                        continue;
                    visibility.Hide(root, true);
                }
                changed = true;
            }
            if (changed) SceneView.RepaintAll();
        }
    }
}
