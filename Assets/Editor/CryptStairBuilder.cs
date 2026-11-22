#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class CryptStairBuilder
{
    private const string Root = "Assets/Game/Art/Environments/Level01_Crypt/ImproveMapLv1";

    [MenuItem("Tools/Improve Map/Improve Stairways")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var grid = Array.Find(scene.GetRootGameObjects(), go => go.name == "Dungeon Grid");
        if (grid == null) throw new InvalidOperationException("Missing Dungeon Grid.");
        var old = grid.transform.Find("Stair Details");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        var root = new GameObject("Stair Details");
        Undo.RegisterCreatedObjectUndo(root, "Build stone stairways");
        root.transform.SetParent(grid.transform, false);
        var importer = (TextureImporter)AssetImporter.GetAtPath(Root + "/Floor/Floor_Tiles.png");
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        if (settings.spriteMeshType != SpriteMeshType.FullRect)
        {
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
        var stone = LoadSprite("Floor/Floor_Tiles.png", "Floor_Stone_B");
        var dark = LoadSprite("Floor/Floor_Tiles.png", "Floor_Dark_A");
        var ground = grid.transform.Find("Ground").GetComponent<Tilemap>();
        Undo.RegisterCompleteObjectUndo(ground, "Restore stone beneath stairs");
        var floorTile = AssetDatabase.LoadAssetAtPath<Tile>(Root + "/Unity/Tiles/Floor_Stone_A.asset");
        foreach (var pos in ground.cellBounds.allPositionsWithin)
        {
            var sprite = ground.GetSprite(pos);
            if (sprite != null && sprite.name.StartsWith("Stairs_")) ground.SetTile(pos, floorTile);
        }
        foreach (var sr in grid.transform.Find("Props").GetComponentsInChildren<SpriteRenderer>())
            if (sr.sprite != null && sr.sprite.name.StartsWith("Stairs_"))
            {
                Undo.RecordObject(sr, "Replace flat stair artwork");
                sr.enabled = false;
            }
        Build(root.transform, "Portal Stairway", 5, 4, 4, 2, stone, dark);
        Build(root.transform, "Entry Stairway", 5, 9, 4, 2, stone, dark);
        Build(root.transform, "Sanctum Stairway", 30, 12, 4, 1, stone, dark);
        Build(root.transform, "Throne Stairway", 46, 20, 3, 1, stone, dark);
        EditorUtility.SetDirty(ground);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    private static Sprite LoadSprite(string sheet, string name)
    {
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(Root + "/" + sheet))
            if (asset is Sprite sprite && sprite.name == name) return sprite;
        throw new InvalidOperationException("Missing stair material sprite: " + name);
    }

    private static void Build(Transform parent, string name, float x, float row, float width, float height, Sprite stone, Sprite dark)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x + width / 2, -row - height / 2, 0);
        var area = go.AddComponent<BoxCollider2D>();
        area.size = new Vector2(width - 0.5f, height);
        area.isTrigger = true;
        go.AddComponent<DungeonMerchant.World.CryptStairSurface>();
        Surface(go.transform, "Recess", dark, Vector2.zero, new Vector2(width, height), new Color(0.5f, 0.53f, 0.62f), 3);
        int steps = Mathf.RoundToInt(height * 4);
        float pitch = height / steps;
        for (int i = 0; i < steps; i++)
        {
            float y = -height / 2 + pitch * i;
            float shade = Mathf.Lerp(0.78f, 1f, (float)i / (steps - 1));
            Surface(go.transform, "Tread " + i, stone, new Vector2(0, y + pitch * 0.66f),
                new Vector2(width - 0.42f, pitch * 0.64f), new Color(shade, shade, shade), 4);
            Surface(go.transform, "Riser shadow " + i, dark, new Vector2(0, y + pitch * 0.16f),
                new Vector2(width - 0.42f, pitch * 0.30f), new Color(0.53f, 0.55f, 0.64f), 4);
            Surface(go.transform, "Worn step edge " + i, stone, new Vector2(0, y + pitch * 0.35f),
                new Vector2(width - 0.42f, 1f / 32f), new Color(1.12f, 1.12f, 1.15f), 5);
        }
        foreach (int side in new[] { -1, 1 })
        {
            var rail = Surface(go.transform, side < 0 ? "Left stone cheek" : "Right stone cheek", stone,
                new Vector2(side * (width / 2 - 0.12f), 0), new Vector2(0.24f, height), new Color(0.72f, 0.75f, 0.85f), 6);
            var collider = rail.gameObject.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(0.24f, height - 0.12f);
            for (int end = -1; end <= 1; end += 2)
                Surface(go.transform, "Stone end cap", stone, new Vector2(side * (width / 2 - 0.12f), end * (height / 2 - 0.13f)),
                    new Vector2(0.28f, 0.26f), new Color(0.94f, 0.96f, 1f), 7);
        }
    }

    private static SpriteRenderer Surface(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.drawMode = SpriteDrawMode.Tiled;
        renderer.size = size;
        renderer.color = color;
        renderer.sortingOrder = order;
        return renderer;
    }
}
#endif
