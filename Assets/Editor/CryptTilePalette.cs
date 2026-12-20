#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>Provides a painting palette without rebuilding or changing the crypt scene.</summary>
public static class CryptTilePalette
{
    public const string PalettePath = "Assets/Game/Art/Tile Palette/TP Crypt.prefab";
    const string PackRoot = "Assets/Game/Art/Environments/Level01_Crypt/ImproveMapLv1";
    const string TileFolder = PackRoot + "/Unity/Tiles";

    [MenuItem("Tools/Improve Map/Tile Palette/Create or Update TP Crypt")]
    public static void CreateOrUpdate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before creating the palette.");

        // Use a preview scene so creating palette objects never dirties the gameplay scene.
        var preview = EditorSceneManager.NewPreviewScene();
        GameObject root = null;
        try
        {
            root = new GameObject("TP Crypt");
            SceneManager.MoveGameObjectToScene(root, preview);
            root.AddComponent<Grid>().cellSize = Vector3.one;
            var layer = new GameObject("Ground (left) - Walls (right)");
            layer.transform.SetParent(root.transform, false);
            var tilemap = layer.AddComponent<Tilemap>();
            layer.AddComponent<TilemapRenderer>();
            var included = new HashSet<string>();

            // Retain each sheet's arrangement, with empty rows/columns separating groups.
            AddSheet(tilemap, "Floor/Floor_Tiles.png", 0, 0, false, included);
            AddSheet(tilemap, "Floor/Floor_Details.png", 0, -7, false, included);
            AddSheet(tilemap, "Walls/Wall_Tiles.png", 10, 0, true, included);
            AddSheet(tilemap, "Walls/Wall_Corners.png", 10, -7, true, included);
            AddSheet(tilemap, "Architecture/Stairs.png", 0, -13, false, included);
            AddSheet(tilemap, "Walls/Doors_Gates.png", 10, -13, true, included);

            // Include any existing map tiles outside the sheets above (for example barriers).
            int extra = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Tile", new[] { TileFolder }))
            {
                var tile = AssetDatabase.LoadAssetAtPath<Tile>(AssetDatabase.GUIDToAssetPath(guid));
                if (tile == null || tile.sprite == null || included.Contains(tile.name)) continue;
                tilemap.SetTile(new Vector3Int(extra % 8, -20 - extra / 8, 0), tile);
                included.Add(tile.name);
                extra++;
            }
            tilemap.CompressBounds();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PalettePath);
            if (prefab == null) throw new InvalidOperationException("Could not save TP Crypt.");
            var settings = AssetDatabase.LoadAllAssetsAtPath(PalettePath).OfType<GridPalette>().FirstOrDefault();
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<GridPalette>();
                settings.name = "Palette Settings";
                settings.cellSizing = GridPalette.CellSizing.Manual;
                AssetDatabase.AddObjectToAsset(settings, prefab);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(PalettePath, ImportAssetOptions.ForceUpdate);
            Debug.Log($"TP Crypt ready: {included.Count} tiles. Ground on the left, walls on the right. Scene unchanged.");
        }
        finally
        {
            if (root != null) UnityEngine.Object.DestroyImmediate(root);
            EditorSceneManager.ClosePreviewScene(preview);
        }
        PaintGround();
    }

    static void AddSheet(Tilemap tilemap, string sheet, int x, int y, bool solid, HashSet<string> included)
    {
        var sprites = AssetDatabase.LoadAllAssetsAtPath(PackRoot + "/" + sheet).OfType<Sprite>()
            .Where(sprite => sprite.rect.width == 32 && sprite.rect.height == 32).ToArray();
        if (sprites.Length == 0) throw new InvalidOperationException("Missing sliced tiles: " + sheet);
        foreach (var sprite in sprites)
        {
            string path = TileFolder + "/" + sprite.name + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.name = sprite.name;
                tile.sprite = sprite;
                tile.colliderType = solid ? Tile.ColliderType.Grid : Tile.ColliderType.None;
                AssetDatabase.CreateAsset(tile, path);
            }
            int col = Mathf.RoundToInt(sprite.rect.x / 32);
            int row = Mathf.RoundToInt((sprite.texture.height - sprite.rect.yMax) / 32);
            tilemap.SetTile(new Vector3Int(x + col, y - row, 0), tile);
            included.Add(tile.name);
        }
    }

    [MenuItem("Tools/Improve Map/Tile Palette/Paint Ground")]
    public static void PaintGround() => OpenFor("Ground", "Floor_Stone_A");

    [MenuItem("Tools/Improve Map/Tile Palette/Paint Ground Details")]
    public static void PaintGroundDetails() => OpenFor("Ground Details", "Detail_Moss_1");

    [MenuItem("Tools/Improve Map/Tile Palette/Paint Walls")]
    public static void PaintWalls() => OpenFor("Walls", "Wall_Fill_A");

    /// <summary>Level 1 keeps the grid at the scene root; Level 2 keeps it under MAP_CANVAS.</summary>
    static Transform FindGrid(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "Dungeon Grid") return root.transform;
            if (root.name != "MAP_CANVAS") continue;
            var nested = root.transform.Find("Dungeon Grid");
            if (nested != null) return nested;
        }
        return null;
    }

    static void OpenFor(string layer, string startTile)
    {
        var palette = AssetDatabase.LoadAssetAtPath<GameObject>(PalettePath);
        if (palette == null) throw new InvalidOperationException("Create TP Crypt first.");
        var window = EditorWindow.GetWindow<GridPaintPaletteWindow>();
        window.Show();
        GridPaintingState.palette = palette;
        var scene = SceneManager.GetActiveScene();
        var grid = FindGrid(scene);
        var target = grid == null ? null : grid.Find(layer);
        if (target != null && target.GetComponent<Tilemap>() != null)
        {
            Selection.activeGameObject = target.gameObject;
            GridPaintingState.scenePaintTarget = target.gameObject;
            // Palette import/selection callbacks can clear the target later in this frame.
            EditorApplication.delayCall += () =>
            {
                if (target == null || GridPaintingState.palette != palette) return;
                Selection.activeGameObject = target.gameObject;
                GridPaintingState.scenePaintTarget = target.gameObject;
                var brush = GridPaintingState.gridBrush as GridBrush;
                if (brush != null)
                {
                    var source = palette.GetComponentInChildren<Tilemap>();
                    foreach (var cell in source.cellBounds.allPositionsWithin)
                    {
                        var tile = source.GetTile(cell);
                        if (tile == null || tile.name != startTile) continue;
                        brush.Pick(palette.GetComponent<Grid>(), source.gameObject,
                            new BoundsInt(cell, Vector3Int.one), Vector3Int.zero);
                        break;
                    }
                    UnityEditor.EditorTools.ToolManager.SetActiveTool<PaintTool>();
                }
                if (window != null) window.Repaint();
            };
        }
        else Debug.LogWarning($"Scene '{scene.name}' has no Dungeon Grid/{layer} tilemap to paint on.");
        window.Repaint();
    }
}
#endif
