using DungeonMerchant.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonMerchant.Editor
{
    /// <summary>
    /// Gives the dungeon levels the same skill + quick-item hotbar as the Hub (HubRefreshApply.ApplyHotbar).
    /// level2_v2 drops its own 6-slot "Action Bar" for the shared bars. Safe to run repeatedly.
    /// </summary>
    public static class LevelHotbarApply
    {
        private static readonly string[] Levels =
        {
            "Assets/Game/Scenes/Gameplay/Level01_Crypt.unity",
            "Assets/Game/Scenes/Gameplay/level2_v2.unity",
        };

        [MenuItem("Dungeon Merchant/UI/Apply Hub Hotbar To Levels")]
        public static void ApplyAll()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("[LevelHotbar] Exit Play mode first.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            foreach (string path in Levels) ApplyToScene(path);
        }

        private static void ApplyToScene(string path)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            bool wasOpen = scene.IsValid() && scene.isLoaded;
            if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                PlayerSkillBarUI skills = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    skills = root.GetComponentInChildren<PlayerSkillBarUI>(true);
                    if (skills != null) break;
                }
                if (skills == null)
                {
                    Debug.LogWarning("[LevelHotbar] No PlayerSkillBarUI in " + path);
                    return;
                }

                Transform canvas = skills.transform;
                var skillBar = DungeonMerchant.UI.HotbarLookup.Find(canvas, "HUD - Skills");
                var itemBar = DungeonMerchant.UI.HotbarLookup.Find(canvas, "HUD - Quick Items");
                if (skillBar == null || itemBar == null)
                {
                    Debug.LogWarning("[LevelHotbar] Hotbar panels missing under " + canvas.name + " in " + path);
                    return;
                }

                // The shared bars own the skill and quick-item keys (as in the Hub).
                skillBar.gameObject.SetActive(true);
                itemBar.gameObject.SetActive(true);
                skills.enabled = true;
                var quick = canvas.GetComponent<ConsumableQuickBarUI>();
                if (quick != null) quick.enabled = true;

                HubRefreshApply.ApplyHotbar(canvas);

                // level2_v2: retire the level-specific 6-slot bar so only one hotbar is shown.
                foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Level2V2CombatHUD hud in root.GetComponentsInChildren<Level2V2CombatHUD>(true))
                {
                    Transform legacy = hud.transform.Find("Action Bar");
                    if (legacy != null) legacy.gameObject.SetActive(false);
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[LevelHotbar] Hub hotbar applied to " + path);
            }
            finally
            {
                if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
