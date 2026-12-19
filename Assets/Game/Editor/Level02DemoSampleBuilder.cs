using System;
using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>Builds an isolated Level 02 visual demo without replacing the user's open scene.</summary>
public static class Level02DemoSampleBuilder
{
    private const string ScenePath = "Assets/Game/Scenes/Samples/Level02_Demo.unity";
    private const string PlayerPath = "Assets/Game/Prefabs/Characters/Player.prefab";
    private const string GroundAPath = "Assets/Game/Art/Environments/CentralHubV2/Tiles/grass_00.asset";
    private const string GroundBPath = "Assets/Game/Art/Environments/CentralHubV2/Tiles/grass_01.asset";
    private const string DirtPath = "Assets/Game/Art/Environments/CentralHubV2/Tiles/dirt_00.asset";
    private const string DirtAltPath = "Assets/Game/Art/Environments/CentralHubV2/Tiles/dirt_01.asset";

    [MenuItem("Dungeon Merchant/Levels/Build Level 02 Demo in Samples")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before building the Level 02 demo.");
        var previous = SceneManager.GetActiveScene();
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        if (scene.IsValid() && scene.isLoaded)
        {
            if (scene.isDirty) throw new InvalidOperationException("Level02_Demo has unsaved changes. Save or close it before rebuilding.");
            SceneManager.SetActiveScene(scene);
            foreach (var root in scene.GetRootGameObjects()) UnityEngine.Object.DestroyImmediate(root);
        }
        else
        {
            if (previous.IsValid() && previous.isDirty)
                Debug.LogWarning("Level02_Demo builder is preserving the currently open dirty scene; it builds the demo additively.");
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        }
        scene.name = "Level02_Demo";
        SceneManager.SetActiveScene(scene);
        BuildWorld(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("Could not save " + ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[Level02 Demo] Saved demo scene to " + ScenePath + ". Other open scenes were preserved.");
    }

    private static void BuildWorld(Scene scene)
    {
        var gridObject = new GameObject("Level 02 Demo Grid", typeof(Grid));
        SceneManager.MoveGameObjectToScene(gridObject, scene);
        Grid grid = gridObject.GetComponent<Grid>();
        grid.cellSize = Vector3.one;

        TileBase groundA = Required<TileBase>(GroundAPath);
        TileBase groundB = AssetDatabase.LoadAssetAtPath<TileBase>(GroundBPath) ?? groundA;
        TileBase dirt = Required<TileBase>(DirtPath);
        TileBase dirtAlt = AssetDatabase.LoadAssetAtPath<TileBase>(DirtAltPath) ?? dirt;
        Tilemap ground = NewTilemap(gridObject.transform, "Ground", "Ground", -20);
        Tilemap decoration = NewTilemap(gridObject.transform, "Decoration", "Decoration", -10);
        Tilemap waterMap = NewTilemap(gridObject.transform, "Water", "Decoration", -5);
        Tilemap collision = NewTilemap(gridObject.transform, "Collision", "Obstacles", 0);

        // Wide clearing with broken moss-stone path and a small bog pool, framed by vegetation.
        for (int x = -15; x <= 15; x++)
        for (int y = -9; y <= 9; y++)
        {
            ground.SetTile(new Vector3Int(x, y, 0), ((x * 17 + y * 11) % 19 == 0) ? groundB : groundA);
            bool path = Mathf.Abs(x - (int)(2f * Mathf.Sin(y * .28f))) <= 1;
            if (path && y > -7 && y < 8) decoration.SetTile(new Vector3Int(x, y, 0), ((x + y) % 5 == 0) ? dirtAlt : dirt);
        }
        Sprite pondSprite = null;
        foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Sheets/tiles_sheet.png"))
        {
            Sprite sprite = asset as Sprite;
            if (sprite != null && sprite.name == "tile_09")
            {
                pondSprite = sprite;
                break;
            }
        }
        if (pondSprite != null)
        {
            var pond = new GameObject("Lily Pool"); SceneManager.MoveGameObjectToScene(pond, scene); pond.transform.position = new Vector3(9f, -4.8f, 0f);
            var sr = pond.AddComponent<SpriteRenderer>(); sr.sprite = pondSprite; sr.sortingLayerName = "Decoration"; sr.sortingOrder = -5;
        }
        var boundary = new GameObject("Map Boundaries"); SceneManager.MoveGameObjectToScene(boundary, scene);
        AddBoundary(boundary.transform, "North", new Vector2(0, 10), new Vector2(32, .5f));
        AddBoundary(boundary.transform, "South", new Vector2(0, -10), new Vector2(32, .5f));
        AddBoundary(boundary.transform, "West", new Vector2(-16, 0), new Vector2(.5f, 20));
        AddBoundary(boundary.transform, "East", new Vector2(16, 0), new Vector2(.5f, 20));

        PlaceProps(scene);
        GameObject playerPrefab = Required<GameObject>(PlayerPath);
        var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
        player.name = "Player - Existing Character"; player.transform.position = new Vector3(-8f, -1f, 0f); player.transform.localScale = Vector3.Scale(player.transform.localScale, new Vector3(2f, 2f, 1f));
        foreach (var renderer in player.GetComponentsInChildren<SpriteRenderer>(true)) renderer.sortingLayerName = "Obstacles";

        var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(DungeonCameraController));
        SceneManager.MoveGameObjectToScene(cameraObject, scene); cameraObject.tag = "MainCamera"; cameraObject.transform.position = new Vector3(0, 0, -10);
        var camera = cameraObject.GetComponent<Camera>(); camera.orthographic = true; camera.orthographicSize = 10f; camera.backgroundColor = new Color(.09f, .15f, .10f);
        camera.clearFlags = CameraClearFlags.SolidColor;

        var lightObject = new GameObject("Ambient Light"); SceneManager.MoveGameObjectToScene(lightObject, scene);
        var light = lightObject.AddComponent<Light>(); light.type = LightType.Directional; light.color = new Color(.78f, .88f, .70f); light.intensity = .45f;
        lightObject.transform.rotation = Quaternion.Euler(50, -30, 0);

        var spawn = new GameObject("PlayerSpawn"); SceneManager.MoveGameObjectToScene(spawn, scene); spawn.transform.position = new Vector3(-8f, -1f, 0f);
        var title = new GameObject("Level 02 Demo Label"); SceneManager.MoveGameObjectToScene(title, scene);
        var canvas = title.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 5000;
        title.AddComponent<UnityEngine.UI.CanvasScaler>(); title.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        var label = new GameObject("Title"); label.transform.SetParent(title.transform, false);
        var rect = label.AddComponent<RectTransform>(); rect.anchorMin = new Vector2(0, 1); rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1); rect.anchoredPosition = new Vector2(24, -18); rect.sizeDelta = new Vector2(420, 48);
        var text = label.AddComponent<TMPro.TextMeshProUGUI>(); text.font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset"); text.text = "LEVEL 02  |  SWAMP RUINS"; text.fontSize = 24; text.color = new Color(.92f, .90f, .72f); text.raycastTarget = false;
     }

    private static Tilemap NewTilemap(Transform parent, string name, string sortingLayer, int order)
    {
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer)); go.transform.SetParent(parent, false);
        var renderer = go.GetComponent<TilemapRenderer>(); renderer.sortingLayerName = sortingLayer; renderer.sortingOrder = order;
        renderer.mode = TilemapRenderer.Mode.Chunk;
        return go.GetComponent<Tilemap>();
    }

    private static void PlaceProps(Scene scene)
    {
        var placements = new (string name, Vector3 pos, float scale)[]
        {
            ("plant_01", new Vector3(-13, 8, 0), 1.35f), ("plant_03", new Vector3(-8, 8, 0), 1.3f), ("plant_05", new Vector3(-2, 8.5f, 0), 1.4f),
            ("plant_02", new Vector3(5, 8, 0), 1.35f), ("plant_06", new Vector3(12, 8, 0), 1.45f), ("plant_04", new Vector3(14, 2, 0), 1.35f),
            ("rock_02", new Vector3(-13, 3, 0), 1.25f), ("rock_04", new Vector3(-12, -5, 0), 1.2f), ("mushroom_glow_02", new Vector3(6, -5, 0), 1.15f),
            ("mushroom_glow_04", new Vector3(13, -7, 0), 1.1f), ("chest_closed", new Vector3(3, 3, 0), 1.05f)
        };
        foreach (var p in placements)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/" + p.name + ".prefab");
            if (prefab == null) continue;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene); instance.transform.position = p.pos; instance.transform.localScale *= p.scale;
            foreach (var sr in instance.GetComponentsInChildren<SpriteRenderer>(true)) sr.sortingLayerName = "Obstacles";
        }
    }

    private static void AddBoundary(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(BoxCollider2D)); go.transform.SetParent(parent, false); go.transform.position = position;
        go.GetComponent<BoxCollider2D>().size = size;
    }

    private static T Required<T>(string path) where T : UnityEngine.Object
    { var value = AssetDatabase.LoadAssetAtPath<T>(path); if (value == null) throw new InvalidOperationException("Required Level 02 demo asset is missing: " + path); return value; }
}
