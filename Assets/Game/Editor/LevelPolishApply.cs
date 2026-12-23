using System.Linq;
using DungeonMerchant.Levels;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonMerchant.Editor
{
    /// <summary>
    /// Dungeon polish pass, safe to run repeatedly:
    /// gives level inventory panels the Hub's slot frames (unset frames rendered as white squares),
    /// hands the crypt HUD its minimap art, and gives floor clutter a solid footprint.
    /// </summary>
    public static class LevelPolishApply
    {
        private const string Crypt = "Assets/Game/Scenes/Gameplay/Level01_Crypt.unity";
        private const string Level2 = "Assets/Game/Scenes/Gameplay/level2_v2.unity";
        private const string InventoryPrefab = "Assets/Game/Prefabs/UI/Panel_-_Inventory.prefab";
        private const string MapHud = "Assets/Game/Art/UI/HubRefresh/MapHUD/";

        // The Hub's (Gameplay.unity) InventoryPanelUI slot frames.
        private const string NormalSlotGuid = "c21fe39b31d4e1748b10de117fabf5b7";
        private const long NormalSlotId = 9061751733500797726;
        private const string SelectedSlotGuid = "07a2c0f2bd90acc43a6f60fa00c5d933";
        private const long SelectedSlotId = -6023263358938864934;

        // Floor clutter the player used to walk through: name prefix -> footprint (world units).
        private static readonly (string prefix, Vector2 size)[] Clutter =
        {
            ("Skull_Pile", new Vector2(1.0f, 0.6f)),
            ("Coins_Pile", new Vector2(1.0f, 0.55f)),
            ("Crystal_Cyan_Shards", new Vector2(1.0f, 0.6f)),
            ("Candle_", new Vector2(0.5f, 0.35f)),
        };

        [MenuItem("Dungeon Merchant/Levels/Apply Dungeon Polish (inventory, minimap, props)")]
        public static void ApplyAll()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[LevelPolish] Exit Play mode first."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Sprite normal = Load(NormalSlotGuid, NormalSlotId), selected = Load(SelectedSlotGuid, SelectedSlotId);
            if (normal == null || selected == null) { Debug.LogError("[LevelPolish] Hub slot sprites not found."); return; }

            var prefab = PrefabUtility.LoadPrefabContents(InventoryPrefab);
            try
            {
                if (AssignSlots(prefab.GetComponentsInChildren<InventoryPanelUI>(true), normal, selected) > 0)
                    PrefabUtility.SaveAsPrefabAsset(prefab, InventoryPrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }

            Edit(Crypt, scene =>
            {
                AssignSlots(Find<InventoryPanelUI>(scene), normal, selected);
                foreach (var ui in Find<CryptRunUI>(scene)) AssignMinimapArt(ui);
                AddClutterColliders(scene);
            });
            Edit(Level2, scene =>
            {
                AssignSlots(Find<InventoryPanelUI>(scene), normal, selected);
                foreach (var hud in Find<DungeonMerchant.UI.Level2V2CombatHUD>(scene)) AssignMinimapArt(hud);
                if (Find<Level2RunResults>(scene).Length == 0)
                {
                    // Victory panel, run summary and minimap objective for Level 2.
                    var results = new GameObject("Level2 Run Results", typeof(Level2RunResults));
                    SceneManager.MoveGameObjectToScene(results, scene);
                }
            });
        }

        private static int AssignSlots(InventoryPanelUI[] panels, Sprite normal, Sprite selected)
        {
            int changed = 0;
            foreach (var panel in panels)
            {
                var so = new SerializedObject(panel);
                var n = so.FindProperty("normalSlotSprite"); var s = so.FindProperty("selectedSlotSprite");
                if (n.objectReferenceValue == null) { n.objectReferenceValue = normal; changed++; }
                if (s.objectReferenceValue == null) { s.objectReferenceValue = selected; changed++; }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return changed;
        }

        private static void AssignMinimapArt(Component ui)
        {
            var so = new SerializedObject(ui);
            var art = so.FindProperty("minimapArt");
            art.FindPropertyRelative("frame").objectReferenceValue = Sprite(MapHud + "minimap_frame.png");
            art.FindPropertyRelative("mask").objectReferenceValue = Sprite(MapHud + "minimap_mask.png");
            art.FindPropertyRelative("player").objectReferenceValue = Sprite(MapHud + "icon_player.png");
            art.FindPropertyRelative("objective").objectReferenceValue = Sprite(MapHud + "icon_quest.png");
            art.FindPropertyRelative("exit").objectReferenceValue = Sprite(MapHud + "icon_portal.png");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddClutterColliders(Scene scene)
        {
            var grid = scene.GetRootGameObjects().FirstOrDefault(r => r.name == "Dungeon Grid");
            var props = grid != null ? grid.transform.Find("Props") : null;
            if (props == null) { Debug.LogWarning("[LevelPolish] Dungeon Grid/Props not found in " + scene.path); return; }
            int added = 0;
            foreach (Transform prop in props)
            {
                var match = Clutter.FirstOrDefault(c => prop.name.StartsWith(c.prefix));
                if (match.prefix == null || prop.GetComponent<SpriteRenderer>() == null) continue;
                var existing = prop.GetComponent<Collider2D>();
                if (existing != null && !(existing is BoxCollider2D)) continue;
                if (existing == null) added++;
                CryptLowProp.AddFootprint(prop.gameObject, match.size.x, match.size.y);
            }
            Debug.Log("[LevelPolish] Solid footprints on floor clutter: " + added + " new.");
        }

        private static T[] Find<T>(Scene scene) where T : Component
            => scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();

        private static void Edit(string path, System.Action<Scene> change)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            bool wasOpen = scene.IsValid() && scene.isLoaded;
            if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                change(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[LevelPolish] Applied to " + path);
            }
            finally { if (!wasOpen) EditorSceneManager.CloseScene(scene, true); }
        }

        private static Sprite Sprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        private static Sprite Load(string guid, long localId)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is Sprite sprite && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out _, out long id) && id == localId)
                    return sprite;
            return null;
        }
    }
}
