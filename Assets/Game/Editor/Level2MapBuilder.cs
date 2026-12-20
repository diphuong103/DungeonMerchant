using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Maintains the Level 2 player setup and routes its legacy build command to the editable swamp Tilemap builder.</summary>
[InitializeOnLoad]
public static class Level2MapBuilder
{
    private const string ScenePath = "Assets/Game/Scenes/Gameplay/Level 2.unity";
    private const string PlayerPath = "Assets/Game/Prefabs/Characters/Player.prefab";
    private const string PlayerKey = "DungeonMerchant.Level2MapBuilder.PlayerAdded.v2";

    static Level2MapBuilder()
    {
        EditorApplication.delayCall += AddPlayerOnce;
    }

    private static void AddPlayerOnce()
    {
        if (EditorPrefs.GetBool(PlayerKey, false) || AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) return;

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.IsValid() || !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            GameObject spawn = null;
            GameObject existingPlayer = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == "PlayerSpawn") spawn = root;
                else if (root.name == "Player") existingPlayer = root;
            }

            if (existingPlayer == null)
            {
                GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath);
                if (playerPrefab == null) throw new FileNotFoundException("Player prefab was not found.", PlayerPath);
                existingPlayer = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
                existingPlayer.name = "Player";
                existingPlayer.transform.localScale *= 2f;
            }

            if (spawn != null) existingPlayer.transform.position = spawn.transform.position;
            foreach (SpriteRenderer renderer in existingPlayer.GetComponentsInChildren<SpriteRenderer>(true))
            {
                renderer.sortingLayerName = "Obstacles";
                renderer.sortingOrder = 10;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save the Level 2 player.");
            EditorPrefs.SetBool(PlayerKey, true);
            Debug.Log("[Level 2] Added the player at PlayerSpawn.");
        }
        finally
        {
            if (openedHere) EditorSceneManager.CloseScene(scene, true);
        }
    }
    [MenuItem("Dungeon Merchant/Levels/Build Level 2 Forest Map")]
    public static void BuildFromMenu() => SwampTilemapPaletteSetup.BuildLevel2();

}
