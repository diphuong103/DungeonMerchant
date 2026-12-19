using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>Builds an editable Level 2 tilemap and a matching Tile Palette from the supplied 48px tiles.</summary>
[InitializeOnLoad]
public static class SwampTilemapPaletteSetup
{
    private const string Root = "Assets/Game/Art/Environments/Level02_SwampRuins/Tilemap48";
    private const string SheetPath = Root + "/Swamp_Tiles_48px.png";
    private const string OverheadSheetPath = Root + "/Swamp_Overhead_48px.png";
    private const string TileFolder = Root + "/Tiles";
    private const string OverheadTileFolder = Root + "/OverheadTiles";
    private const string PaletteFolder = "Assets/Game/Art/Tile Palette";
    private const string PalettePath = PaletteFolder + "/TP Swamp 48px.prefab";
    private const string ScenePath = "Assets/Game/Scenes/Gameplay/Level 2.unity";
    private const string OldMapPath = "Assets/Game/Art/Maps/Level2_Forest_Map.png";
    private const string AppliedKey = "DungeonMerchant.SwampTilemapPaletteSetup.v2";
    private const int Columns = 32;
    private const int Rows = 18;
    private const int TilePixels = 48;
    private const float PixelsPerUnit = 50f;
    private const float CellSize = TilePixels / PixelsPerUnit;

    static SwampTilemapPaletteSetup()
    {
        if (!EditorPrefs.GetBool(AppliedKey, false)) EditorApplication.delayCall += BuildOnEditorReady;
    }

    [MenuItem("Dungeon Merchant/Levels/Build Level 2 Swamp Tilemap + Palette")]
    public static void BuildLevel2()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before rebuilding the Level 2 Tilemap.");

        EnsureFolder(TileFolder);
        EnsureFolder(OverheadTileFolder);
        EnsureFolder(PaletteFolder);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ImportTileSheet(SheetPath);
        ImportTileSheet(OverheadSheetPath);
        Sprite[] sprites = LoadTileSprites(SheetPath);
        Sprite[] overheadSprites = LoadTileSprites(OverheadSheetPath);
        Tile[] tiles = CreateTiles(sprites, TileFolder);
        Tile[] overheadTiles = CreateTiles(overheadSprites, OverheadTileFolder);
        BuildPalette(tiles, overheadSprites, overheadTiles);
        BuildScene(tiles, overheadSprites, overheadTiles);

        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(OldMapPath) != null)
            AssetDatabase.DeleteAsset(OldMapPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorPrefs.SetBool(AppliedKey, true);
        Debug.Log("[Level 2] Built a 32x18 (576-tile) swamp Tilemap and TP Swamp 48px palette; removed the old background image.");
    }

    private static void BuildOnEditorReady()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorPrefs.GetBool(AppliedKey, false)) return;
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) return;
        try { BuildLevel2(); }
        catch (Exception exception)
        {
            Debug.LogError("[Level 2] Tilemap setup failed. Run Dungeon Merchant/Levels/Build Level 2 Swamp Tilemap + Palette to retry.\n" + exception);
        }
    }

    private static void ImportTileSheet(string sheetPath)
    {
        TextureImporter importer = AssetImporter.GetAtPath(sheetPath) as TextureImporter;
        if (importer == null) throw new FileNotFoundException("A reconstructed 48px swamp tile sheet is missing.", sheetPath);
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(sheetPath);
        if (texture == null || texture.width != Columns * TilePixels || texture.height != Rows * TilePixels)
            throw new InvalidDataException("The swamp tiles must reconstruct a 1536x864 atlas.");

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.isReadable = true;

        var factories = new SpriteDataProviderFactories();
        factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var rects = new SpriteRect[Columns * Rows];
        var pairs = new SpriteNameFileIdPair[rects.Length];
        int index = 0;
        for (int row = 0; row < Rows; row++)
        for (int column = 0; column < Columns; column++)
        {
            string name = TileName(row, column);
            GUID id = StableGuid(sheetPath + "/" + name);
            rects[index] = new SpriteRect
            {
                name = name,
                spriteID = id,
                rect = new Rect(column * TilePixels, texture.height - (row + 1) * TilePixels, TilePixels, TilePixels),
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(.5f, .5f)
            };
            pairs[index] = new SpriteNameFileIdPair(name, id);
            index++;
        }
        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(pairs);
        provider.Apply();
        importer.SaveAndReimport();
    }

    private static Sprite[] LoadTileSprites(string sheetPath)
    {
        var sprites = AssetDatabase.LoadAllAssetsAtPath(sheetPath).OfType<Sprite>().ToArray();
        if (sprites.Length != Columns * Rows)
            throw new InvalidDataException($"Expected 576 sliced swamp sprites; imported {sprites.Length}.");
        return sprites.OrderBy(sprite => sprite.name, StringComparer.Ordinal).ToArray();
    }

    private static Tile[] CreateTiles(Sprite[] sprites, string folder)
    {
        var result = new Tile[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
        {
            string path = folder + "/" + sprites[i].name + ".asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.name = sprites[i].name;
                AssetDatabase.CreateAsset(tile, path);
            }
            tile.sprite = sprites[i];
            tile.colliderType = Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
            result[i] = tile;
        }
        return result;
    }

    private static void BuildPalette(Tile[] tiles, Sprite[] overheadSprites, Tile[] overheadTiles)
    {
        GameObject palette = AssetDatabase.LoadAssetAtPath<GameObject>(PalettePath);
        if (palette == null)
            palette = GridPaletteUtility.CreateNewPalette(PaletteFolder, "TP Swamp 48px",
                GridLayout.CellLayout.Rectangle, GridPalette.CellSizing.Manual,
                new Vector3(CellSize, CellSize, 0f), GridLayout.CellSwizzle.XYZ);
        if (palette == null) throw new IOException("Could not create the TP Swamp 48px palette prefab.");

        GameObject contents = PrefabUtility.LoadPrefabContents(PalettePath);
        try
        {
            Grid grid = contents.GetComponent<Grid>();
            Tilemap map = contents.GetComponentInChildren<Tilemap>(true);
            if (grid == null || map == null) throw new InvalidDataException("The swamp palette prefab has no Grid/Tilemap.");
            grid.cellSize = new Vector3(CellSize, CellSize, 1f);
            map.gameObject.name = "Swamp Ground Palette Layer";
            map.ClearAllTiles();
            for (int row = 0; row < Rows; row++)
            for (int column = 0; column < Columns; column++)
                map.SetTile(new Vector3Int(column, -row, 0), tiles[row * Columns + column]);
            map.CompressBounds();

            Transform overheadTransform = contents.transform.Find("Canopy Palette Layer");
            GameObject overheadObject;
            if (overheadTransform == null)
            {
                overheadObject = new GameObject("Canopy Palette Layer", typeof(Tilemap), typeof(TilemapRenderer));
                overheadObject.transform.SetParent(contents.transform, false);
            }
            else overheadObject = overheadTransform.gameObject;
            Tilemap overhead = overheadObject.GetComponent<Tilemap>();
            TilemapRenderer overheadRenderer = overheadObject.GetComponent<TilemapRenderer>();
            overheadRenderer.sortingOrder = 1;
            overhead.ClearAllTiles();
            for (int row = 0; row < Rows; row++)
            for (int column = 0; column < Columns; column++)
            {
                int index = row * Columns + column;
                if (HasVisiblePixels(overheadSprites[index]))
                    overhead.SetTile(new Vector3Int(column, -row, 0), overheadTiles[index]);
            }
            overhead.CompressBounds();
            PrefabUtility.SaveAsPrefabAsset(contents, PalettePath);
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }
    }

    private static void BuildScene(Tile[] tiles, Sprite[] overheadSprites, Tile[] overheadTiles)
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.IsValid() || !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            foreach (var obsolete in scene.GetRootGameObjects().Where(go => go.name == "Level 2 Swamp Kit Dungeon").ToArray()) UnityEngine.Object.DestroyImmediate(obsolete);
            GameObject sceneRoot = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Level 2 Swamp Tilemap");
            if (sceneRoot == null)
            {
                sceneRoot = new GameObject("Level 2 Swamp Tilemap", typeof(Grid));
                SceneManager.MoveGameObjectToScene(sceneRoot, scene);
            }
            Grid grid = sceneRoot.GetComponent<Grid>();
            grid.cellLayout = GridLayout.CellLayout.Rectangle;
            grid.cellSize = new Vector3(CellSize, CellSize, 1f);

            Transform groundTransform = sceneRoot.transform.Find("Swamp Ground");
            GameObject groundObject;
            if (groundTransform == null)
            {
                groundObject = new GameObject("Swamp Ground", typeof(Tilemap), typeof(TilemapRenderer));
                groundObject.transform.SetParent(sceneRoot.transform, false);
            }
            else groundObject = groundTransform.gameObject;
            Tilemap ground = groundObject.GetComponent<Tilemap>();
            TilemapRenderer renderer = groundObject.GetComponent<TilemapRenderer>();
            ground.ClearAllTiles();
            renderer.sortingOrder = -100;
            renderer.mode = TilemapRenderer.Mode.Chunk;
            for (int row = 0; row < Rows; row++)
            for (int column = 0; column < Columns; column++)
                ground.SetTile(new Vector3Int(column - Columns / 2, Rows / 2 - 1 - row, 0), tiles[row * Columns + column]);
            ground.CompressBounds();

            Transform overheadTransform = sceneRoot.transform.Find("Swamp Canopy Overhead");
            GameObject overheadObject;
            if (overheadTransform == null)
            {
                overheadObject = new GameObject("Swamp Canopy Overhead", typeof(Tilemap), typeof(TilemapRenderer));
                overheadObject.transform.SetParent(sceneRoot.transform, false);
            }
            else overheadObject = overheadTransform.gameObject;
            Tilemap overhead = overheadObject.GetComponent<Tilemap>();
            TilemapRenderer overheadRenderer = overheadObject.GetComponent<TilemapRenderer>();
            overhead.ClearAllTiles();
            overheadRenderer.sortingLayerName = "Overhead";
            overheadRenderer.sortingOrder = 0;
            for (int row = 0; row < Rows; row++)
            for (int column = 0; column < Columns; column++)
            {
                int index = row * Columns + column;
                if (HasVisiblePixels(overheadSprites[index]))
                    overhead.SetTile(new Vector3Int(column - Columns / 2, Rows / 2 - 1 - row, 0), overheadTiles[index]);
            }
            overhead.CompressBounds();
            CreateObstacleColliders(sceneRoot.transform);

            GameObject oldBackground = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Forest Ruins Map");
            if (oldBackground != null) UnityEngine.Object.DestroyImmediate(oldBackground);

            Transform contentRoot = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(t => t.name == "Level2_DaCat_Pack");
            if (contentRoot != null)
            {
                SetPosition(contentRoot, "Animated Swamp Campfire", new Vector3(3.66f, -3.16f, 0f));
                SetPosition(contentRoot, "Animated North Lantern West", new Vector3(-3.86f, 7.06f, 0f));
                SetPosition(contentRoot, "Animated North Lantern East", new Vector3(3.04f, 7.06f, 0f));
                SetPosition(contentRoot, "Mushroom Critter", new Vector3(11.35f, 4.85f, 0f));
                SetPosition(contentRoot, "Bog Toad", new Vector3(12.2f, -3.45f, 0f));
                SetPosition(contentRoot, "Muck Elemental", new Vector3(-12.0f, -3.4f, 0f));
                SetPosition(contentRoot, "Water Leech", new Vector3(-12.3f, 3.1f, 0f));
                SetScale(contentRoot, "Animated Swamp Campfire", .8f);
                SetScale(contentRoot, "Bog Toad", 1.45f);
            }

            Camera camera = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Camera>(true))
                .FirstOrDefault(component => component.name == "Main Camera");
            if (camera != null)
            {
                var follow = camera.GetComponent<Cainos.PixelArtTopDown_Basic.DungeonCameraController>();
                if (follow == null) follow = camera.gameObject.AddComponent<Cainos.PixelArtTopDown_Basic.DungeonCameraController>();
                SerializedObject settings = new SerializedObject(follow);
                settings.FindProperty("defaultZoom").floatValue = 7.2f;
                settings.FindProperty("minZoom").floatValue = 5f;
                settings.FindProperty("maxZoom").floatValue = 12f;
                settings.FindProperty("followSpeed").floatValue = 7f;
                settings.FindProperty("boundsRenderer").objectReferenceValue = renderer;
                settings.FindProperty("clampToMapBounds").boolValue = true;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save Level 2 with the swamp Tilemap.");
        }
        finally { if (openedHere) EditorSceneManager.CloseScene(scene, true); }
    }

    private static bool HasVisiblePixels(Sprite sprite)
    {
        Rect rect = sprite.rect;
        Color[] pixels = sprite.texture.GetPixels(Mathf.RoundToInt(rect.x), Mathf.RoundToInt(rect.y),
            Mathf.RoundToInt(rect.width), Mathf.RoundToInt(rect.height));
        for (int i = 0; i < pixels.Length; i++)
            if (pixels[i].a > .02f) return true;
        return false;
    }

    private static void CreateObstacleColliders(Transform gridRoot)
    {
        Transform previous = gridRoot.Find("Swamp Solid Obstacles");
        if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);

        var obstacleRoot = new GameObject("Swamp Solid Obstacles", typeof(Rigidbody2D), typeof(PolygonCollider2D));
        obstacleRoot.transform.SetParent(gridRoot, false);
        obstacleRoot.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
        PolygonCollider2D collider = obstacleRoot.GetComponent<PolygonCollider2D>();

        // Forest edge barriers leave the three visible dungeon/cave approaches open.
        var paths = new System.Collections.Generic.List<Vector2[]>
        {
            PixelRect(0, 0, 1536, 100),
            PixelRect(0, 808, 1536, 864),
            PixelRect(0, 100, 48, 808),
            PixelRect(1488, 100, 1536, 808),

            // Readable trunk, boulder, cave-wall, and campsite collision footprints (pixel coordinates in the source map).
            PixelRect(98, 342, 130, 369), PixelRect(205, 451, 237, 479),
            PixelRect(320, 290, 350, 318), PixelRect(449, 365, 478, 392),
            PixelRect(548, 408, 578, 434), PixelRect(838, 364, 870, 390),
            PixelRect(1007, 282, 1038, 309), PixelRect(1124, 330, 1157, 360),
            PixelRect(1274, 384, 1309, 415), PixelRect(1364, 482, 1398, 515),
            PixelRect(374, 561, 407, 589), PixelRect(455, 642, 488, 671),
            PixelRect(1126, 670, 1159, 699), PixelRect(1309, 690, 1343, 722),

            // Fire ring and logs at the camp keep the animated flame from being walked through.
            PixelRect(918, 566, 987, 611),
            // Cave façades: side walls only, so the doorways remain reachable.
            PixelRect(51, 675, 91, 749), PixelRect(211, 666, 250, 743),
            PixelRect(1340, 176, 1370, 252), PixelRect(1442, 176, 1475, 252),
            PixelRect(176, 99, 198, 153), PixelRect(271, 97, 296, 151)
        };
        collider.pathCount = paths.Count;
        for (int i = 0; i < paths.Count; i++) collider.SetPath(i, paths[i]);
    }

    private static Vector2[] PixelRect(float left, float top, float right, float bottom)
    {
        return new[]
        {
            PixelToWorld(left, top), PixelToWorld(right, top),
            PixelToWorld(right, bottom), PixelToWorld(left, bottom)
        };
    }

    private static Vector2 PixelToWorld(float x, float y)
    {
        return new Vector2((x - 768f) / PixelsPerUnit, (432f - y) / PixelsPerUnit);
    }

    private static void SetPosition(Transform parent, string name, Vector3 position)
    {
        Transform target = parent.Find(name);
        if (target != null) target.position = position;
    }

    private static void SetScale(Transform parent, string name, float scale)
    {
        Transform target = parent.Find(name);
        if (target != null) target.localScale = Vector3.one * scale;
    }

    private static string TileName(int row, int column) => $"tile_r{row:00}_c{column:00}";

    private static GUID StableGuid(string value)
    {
        using (MD5 md5 = MD5.Create())
            return new GUID(BitConverter.ToString(md5.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant());
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}

