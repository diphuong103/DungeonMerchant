using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Imports the Ancient Grove sprite atlas and builds reusable prop prefabs and a browseable palette.</summary>
public static class AncientGroveAssetSetup
{
    private const string Root = "Assets/Game/Art/Environments/Level02_SwampRuins/AncientGrove";
    private const string Sprites = Root + "/Sprites";
    private const string Prefabs = "Assets/Game/Prefabs/Props/AncientGrove";
    private const string Tiles = Root + "/PaletteTiles";
    private const string PaletteFolder = "Assets/Game/Art/Tile Palette";
    private const string PalettePath = PaletteFolder + "/TP Ancient Grove Props.prefab";

    [Serializable]
    private class AssetEntry
    {
        public string id;
        public string displayName;
        public string category;
        public string sprite;
        public string overheadSprite;
        public string collider;
        public float colliderWidth;
        public float colliderHeight;
        public string notes;
    }

    [Serializable]
    private class Manifest { public AssetEntry[] assets; }

    [MenuItem("Dungeon Merchant/Environment/Build Ancient Grove Props")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before building environment assets.");

        string manifestPath = Root + "/AncientGroveAssets.json";
        if (!File.Exists(manifestPath)) throw new FileNotFoundException("Ancient Grove asset manifest is missing.", manifestPath);
        EnsureFolder(Prefabs);
        EnsureFolder(Tiles);
        EnsureFolder(PaletteFolder);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureSpriteImporters();

        Manifest manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(manifestPath));
        if (manifest == null || manifest.assets == null || manifest.assets.Length == 0)
            throw new InvalidDataException("Ancient Grove asset manifest contains no assets.");

        var paletteTiles = new List<Tile>();
        foreach (AssetEntry entry in manifest.assets)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Sprites + "/" + entry.sprite);
            if (sprite == null) throw new FileNotFoundException("Sprite was not imported: " + entry.sprite);
            CreatePropPrefab(entry, sprite);
            paletteTiles.Add(CreatePaletteTile(entry, sprite));
        }

        BuildPalette(paletteTiles);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Ancient Grove] Imported " + manifest.assets.Length + " sprites, prefabs and palette. Gameplay scene was not changed.");
    }

    private static void ConfigureSpriteImporters()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Sprites }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            bool changed = importer.textureType != TextureImporterType.Sprite
                || importer.spriteImportMode != SpriteImportMode.Single
                || !Mathf.Approximately(importer.spritePixelsPerUnit, 50f)
                || importer.filterMode != FilterMode.Point
                || importer.textureCompression != TextureImporterCompression.Uncompressed
                || importer.mipmapEnabled
                || !importer.alphaIsTransparency;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 50f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            SpriteRect[] rects = provider.GetSpriteRects();
            for (int i = 0; i < rects.Length; i++)
            {
                if (rects[i].alignment != SpriteAlignment.BottomCenter
                    || rects[i].pivot != new Vector2(.5f, 0f))
                    changed = true;
                rects[i].alignment = SpriteAlignment.BottomCenter;
                rects[i].pivot = new Vector2(.5f, 0f);
            }
            provider.SetSpriteRects(rects);
            provider.Apply();
            if (changed) importer.SaveAndReimport();
        }
    }

    private static void CreatePropPrefab(AssetEntry entry, Sprite sprite)
    {
        string path = Prefabs + "/PF_AG_" + entry.id + ".prefab";
        GameObject root = new GameObject(entry.id);
        int obstacleLayer = LayerMask.NameToLayer("Obstacles");
        if (obstacleLayer >= 0) root.layer = obstacleLayer;
        SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = "Obstacles";
        renderer.sortingOrder = 10;
        renderer.spriteSortPoint = SpriteSortPoint.Pivot;

        float width = Mathf.Max(.2f, entry.colliderWidth);
        float height = Mathf.Max(.2f, entry.colliderHeight);
        switch (entry.collider)
        {
            case "Circle":
                CircleCollider2D circle = root.AddComponent<CircleCollider2D>();
                circle.radius = width * .5f;
                circle.offset = new Vector2(0f, height * .5f);
                break;
            case "Capsule":
                CapsuleCollider2D capsule = root.AddComponent<CapsuleCollider2D>();
                capsule.size = new Vector2(width, height);
                capsule.offset = new Vector2(0f, height * .5f);
                break;
            case "Polygon":
                PolygonCollider2D polygon = root.AddComponent<PolygonCollider2D>();
                polygon.SetPath(0, new[]
                {
                    new Vector2(-width * .5f, 0f), new Vector2(-width * .45f, height * .55f),
                    new Vector2(-width * .2f, height), new Vector2(width * .25f, height * .95f),
                    new Vector2(width * .5f, height * .45f), new Vector2(width * .42f, 0f)
                });
                break;
            case "Box":
                BoxCollider2D box = root.AddComponent<BoxCollider2D>();
                box.size = new Vector2(width, height);
                box.offset = new Vector2(0f, height * .5f);
                break;
        }

        if (!string.IsNullOrEmpty(entry.overheadSprite))
        {
            Sprite overhead = AssetDatabase.LoadAssetAtPath<Sprite>(Sprites + "/" + entry.overheadSprite);
            if (overhead == null) throw new FileNotFoundException("Overhead sprite was not imported: " + entry.overheadSprite);
            GameObject canopy = new GameObject("Overhead_Canopy");
            int overheadLayer = LayerMask.NameToLayer("Overhead");
            if (overheadLayer >= 0) canopy.layer = overheadLayer;
            canopy.transform.SetParent(root.transform, false);
            SpriteRenderer canopyRenderer = canopy.AddComponent<SpriteRenderer>();
            canopyRenderer.sprite = overhead;
            canopyRenderer.sortingLayerName = "Overhead";
            canopyRenderer.sortingOrder = 0;
            canopyRenderer.spriteSortPoint = SpriteSortPoint.Pivot;
        }

        PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
    }

    private static Tile CreatePaletteTile(AssetEntry entry, Sprite sprite)
    {
        string path = Tiles + "/T_AG_" + entry.id + ".asset";
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null) tile = ScriptableObject.CreateInstance<Tile>();
        tile.name = "T_AG_" + entry.id;
        tile.sprite = sprite;
        tile.colliderType = Tile.ColliderType.None;
        if (AssetDatabase.LoadAssetAtPath<Tile>(path) == null) AssetDatabase.CreateAsset(tile, path);
        else EditorUtility.SetDirty(tile);
        return tile;
    }

    private static void BuildPalette(List<Tile> tiles)
    {
        GameObject palette = AssetDatabase.LoadAssetAtPath<GameObject>(PalettePath);
        if (palette == null)
            palette = GridPaletteUtility.CreateNewPalette(
                PaletteFolder, "TP Ancient Grove Props", GridLayout.CellLayout.Rectangle,
                GridPalette.CellSizing.Automatic, Vector3.one, GridLayout.CellSwizzle.XYZ);
        if (palette == null) throw new InvalidOperationException("Unity could not create the Ancient Grove Tile Palette.");
        string path = AssetDatabase.GetAssetPath(palette);
        GameObject contents = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Grid grid = contents.GetComponentInChildren<Grid>(true);
            if (grid == null) grid = contents.AddComponent<Grid>();
            Tilemap map = contents.GetComponentInChildren<Tilemap>(true);
            if (map == null)
            {
                GameObject layer = new GameObject("AncientGrove_Props", typeof(Tilemap), typeof(TilemapRenderer));
                layer.transform.SetParent(grid.transform, false);
                map = layer.GetComponent<Tilemap>();
            }
            map.name = "AncientGrove_Props";
            map.ClearAllTiles();
            for (int i = 0; i < tiles.Count; i++) map.SetTile(new Vector3Int(i % 8, -(i / 8), 0), tiles[i]);
            PrefabUtility.SaveAsPrefabAsset(contents, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
