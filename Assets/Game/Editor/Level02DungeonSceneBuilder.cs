using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.Enemies;
using DungeonMerchant.Levels;
using DungeonMerchant.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>Builds the new dungeon-themed Level 2 scene without touching the existing swamp scene.</summary>
public static class Level02DungeonSceneBuilder
{
    private const string OldScenePath = "Assets/Game/Scenes/Gameplay/Level 2.unity";
    private const string NewScenePath = "Assets/Game/Scenes/Gameplay/Level02_Dungeon.unity";
    private const string ArtRoot = "Assets/Game/Art/Environments/Level02_Dungeon";
    private const string SpriteFolder = ArtRoot + "/Sprites";
    private const string AnimationFolder = ArtRoot + "/AnimationFrames";
    private const string TileFolder = ArtRoot + "/Tiles";
    private const string PaletteFolder = "Assets/Game/Art/Tile Palette";
    private const string PalettePath = PaletteFolder + "/TP Dungeon Modular.prefab";
    private const int MapWidth = 40;
    private const int MapHeight = 30;
    private const float CellSize = 0.96f;
    private const float PixelsPerUnit = 96f;

    private static readonly Vector3 GridOrigin = new Vector3(-MapWidth * CellSize * 0.5f, -MapHeight * CellSize * 0.5f, 0f);

    private sealed class MapLayout
    {
        public readonly HashSet<Vector2Int> walkable = new HashSet<Vector2Int>();
        public readonly HashSet<Vector2Int> water = new HashSet<Vector2Int>();
        public readonly HashSet<Vector2Int> bridge = new HashSet<Vector2Int>();
        public readonly HashSet<Vector2Int> spikes = new HashSet<Vector2Int>();
    }

    [MenuItem("Dungeon Merchant/Levels/Create New Level02 Dungeon Scene")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before building the new Level 2 dungeon.");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(NewScenePath) != null)
            throw new InvalidOperationException("Level02_Dungeon.unity already exists; refusing to overwrite the scene.");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(OldScenePath) == null)
            throw new FileNotFoundException("The existing Level 2 scene is required as a gameplay base.", OldScenePath);

        EnsureFolder(TileFolder);
        EnsureFolder(PaletteFolder);
        ConfigureSpriteImports();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Dictionary<string, Sprite> sprites = LoadSprites();
        Dictionary<string, Tile> tiles = CreateTiles(sprites);
        BuildPalette(tiles);
        // Tilemap cells need stable Tile asset references before the scene is serialized.
        AssetDatabase.SaveAssets();

        if (!AssetDatabase.CopyAsset(OldScenePath, NewScenePath))
            throw new IOException("Could not create Level02_Dungeon.unity from the current Level 2 gameplay setup.");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Scene scene = EditorSceneManager.OpenScene(NewScenePath, OpenSceneMode.Single);
        BuildDungeonScene(scene, sprites, tiles);
        AddSceneToBuildSettings(NewScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Level02 Dungeon] Created Level02_Dungeon with a 40x30 Tilemap, TP Dungeon Modular palette, supplied environment animations, and the existing boss-gated Gameplay return.");
    }

    private static void ConfigureSpriteImports()
    {
        foreach (string folder in new[] { SpriteFolder, AnimationFolder })
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spritePivot = new Vector2(0.5f, 0.5f);
            importer.SaveAndReimport();
        }
    }

    private static Dictionary<string, Sprite> LoadSprites()
    {
        var result = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        foreach (string folder in new[] { SpriteFolder, AnimationFolder })
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) result[sprite.name] = sprite;
        }
        string[] required = { "floor_01", "floor_02", "floor_03", "floor_edge_01", "floor_edge_02", "floor_edge_05", "floor_edge_06", "floor_edge_08", "floor_edge_09", "wall_upper_01", "structure_01", "structure_04", "structure_05", "wall_torch", "urn_small", "barrel", "crate", "gate_open_strip_00", "torch_strip_00", "water_strip_00", "spikes_4_strip_00" };
        string[] missing = required.Where(name => !result.ContainsKey(name)).ToArray();
        if (missing.Length > 0) throw new InvalidDataException("Dungeon sprites are missing: " + string.Join(", ", missing));
        return result;
    }

    private static Dictionary<string, Tile> CreateTiles(Dictionary<string, Sprite> sprites)
    {
        var result = new Dictionary<string, Tile>(StringComparer.Ordinal);
        foreach (var pair in sprites.Where(x => x.Key.StartsWith("wall_", StringComparison.Ordinal)
                     || x.Key.StartsWith("floor", StringComparison.Ordinal)
                     || x.Key.StartsWith("structure_", StringComparison.Ordinal)
                     || x.Key.StartsWith("hazard_", StringComparison.Ordinal)
                     || x.Key == "urn_small" || x.Key == "urn_ornate" || x.Key == "rubble"
                     || x.Key == "barrel" || x.Key == "barrel_lidded" || x.Key == "barrel_broken"
                     || x.Key == "crate" || x.Key == "crate_broken" || x.Key == "wood_pile"
                     || x.Key == "stone_basin" || x.Key == "wall_torch"))
        {
            string path = TileFolder + "/" + pair.Key + ".asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.name = pair.Key;
                AssetDatabase.CreateAsset(tile, path);
            }
            tile.sprite = pair.Value;
            tile.colliderType = Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
            result[pair.Key] = tile;
        }

        string wallPath = TileFolder + "/DungeonWallBlock.asset";
        Tile wallBlock = AssetDatabase.LoadAssetAtPath<Tile>(wallPath);
        if (wallBlock == null)
        {
            wallBlock = ScriptableObject.CreateInstance<Tile>();
            wallBlock.name = "DungeonWallBlock";
            AssetDatabase.CreateAsset(wallBlock, wallPath);
        }
        wallBlock.sprite = sprites["wall_upper_01"];
        wallBlock.colliderType = Tile.ColliderType.Grid;
        EditorUtility.SetDirty(wallBlock);
        result["DungeonWallBlock"] = wallBlock;
        return result;
    }

    private static void BuildPalette(Dictionary<string, Tile> tiles)
    {
        GameObject palette = AssetDatabase.LoadAssetAtPath<GameObject>(PalettePath);
        if (palette == null)
            palette = GridPaletteUtility.CreateNewPalette(PaletteFolder, "TP Dungeon Modular",
                GridLayout.CellLayout.Rectangle, GridPalette.CellSizing.Manual,
                new Vector3(CellSize, CellSize, 0f), GridLayout.CellSwizzle.XYZ);
        if (palette == null) throw new IOException("Could not create TP Dungeon Modular palette.");

        GameObject contents = PrefabUtility.LoadPrefabContents(PalettePath);
        try
        {
            Grid grid = contents.GetComponent<Grid>();
            Tilemap map = contents.GetComponentInChildren<Tilemap>(true);
            if (grid == null || map == null) throw new InvalidDataException("TP Dungeon Modular needs a Grid and Tilemap.");
            grid.cellSize = new Vector3(CellSize, CellSize, 1f);
            map.gameObject.name = "Dungeon Tile Palette Layer";
            map.ClearAllTiles();

            string[] categories = { "wall_", "floor", "structure_", "hazard_", "prop" };
            int categoryColumn = 0;
            foreach (string category in categories)
            {
                string[] names = tiles.Keys.Where(name => name.StartsWith(category, StringComparison.Ordinal))
                    .OrderBy(name => name, StringComparer.Ordinal).ToArray();
                int row = 0;
                foreach (string name in names)
                {
                    map.SetTile(new Vector3Int(categoryColumn + row % 8, -(row / 8), 0), tiles[name]);
                    row++;
                }
                categoryColumn += 10;
            }
            foreach (string name in new[] { "urn_small", "urn_ornate", "rubble", "barrel", "barrel_lidded", "barrel_broken", "crate", "crate_broken", "wood_pile", "stone_basin", "wall_torch" })
                if (tiles.TryGetValue(name, out Tile tile)) map.SetTile(new Vector3Int(42 + Array.IndexOf(new[] { "urn_small", "urn_ornate", "rubble", "barrel", "barrel_lidded", "barrel_broken", "crate", "crate_broken", "wood_pile", "stone_basin", "wall_torch" }, name), 0, 0), tile);
            map.CompressBounds();
            PrefabUtility.SaveAsPrefabAsset(contents, PalettePath);
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }
    }

    private static void BuildDungeonScene(Scene scene, Dictionary<string, Sprite> sprites, Dictionary<string, Tile> tiles)
    {
        GameObject gridRoot = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Level 2 Swamp Tilemap");
        if (gridRoot == null) throw new InvalidDataException("The copied Level 2 scene has no swamp Grid root.");
        gridRoot.name = "Level02 Dungeon Tilemap";
        gridRoot.transform.position = GridOrigin;
        Grid grid = gridRoot.GetComponent<Grid>();
        grid.cellSize = new Vector3(CellSize, CellSize, 1f);
        for (int i = gridRoot.transform.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(gridRoot.transform.GetChild(i).gameObject);

        Tilemap ground = CreateTilemap(gridRoot.transform, "Dungeon Ground", -100, addCollider: false);
        Tilemap walls = CreateTilemap(gridRoot.transform, "Dungeon Walls", -50, addCollider: true);
        MapLayout layout = CreateLayout();
        Tile[] groundTiles = { tiles["floor_01"], tiles["floor_02"], tiles["floor_03"] };
        Matrix4x4 wallScale = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(0.70f, 0.84f, 1f));

        for (int y = 0; y < MapHeight; y++)
        for (int x = 0; x < MapWidth; x++)
        {
            var cell = new Vector3Int(x, y, 0);
            Vector2Int point = new Vector2Int(x, y);
            if (layout.walkable.Contains(point))
            {
                int variant = (x * 17 + y * 31) % 13;
                Tile floor = variant == 0 ? groundTiles[2] : variant < 4 ? groundTiles[1] : groundTiles[0];
                ground.SetTile(cell, floor);
            }
            else if (IsWalkableEdge(layout.walkable, point))
            {
                walls.SetTile(cell, tiles["DungeonWallBlock"]);
                walls.SetTransformMatrix(cell, wallScale);
            }
        }

        foreach (Vector2Int water in layout.water)
        {
            if (layout.bridge.Contains(water)) continue;
            string key = water.x % 2 == 0 ? (water.y % 2 == 0 ? "floor_edge_05" : "floor_edge_08")
                : (water.y % 2 == 0 ? "floor_edge_06" : "floor_edge_09");
            ground.SetTile(new Vector3Int(water.x, water.y, 0), tiles[key]);
        }

        ground.RefreshAllTiles();
        walls.RefreshAllTiles();
        EditorUtility.SetDirty(ground);
        EditorUtility.SetDirty(walls);

        Transform decor = CreateContainer(scene, "Dungeon Props and Animations").transform;
        PlaceDungeonProps(decor, sprites, tiles, layout, gridRoot.transform);
        PlaceDungeonActors(scene, decor, gridRoot.transform, layout);
        ConfigureCamera(scene, ground);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, NewScenePath)) throw new IOException("Could not save Level02_Dungeon.unity.");
    }

    private static bool IsWalkableEdge(HashSet<Vector2Int> walkable, Vector2Int point)
    {
        return walkable.Contains(point + Vector2Int.up)
            || walkable.Contains(point + Vector2Int.down)
            || walkable.Contains(point + Vector2Int.left)
            || walkable.Contains(point + Vector2Int.right);
    }

    private static Tilemap CreateTilemap(Transform parent, string name, int order, bool addCollider)
    {
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(parent, false);
        TilemapRenderer renderer = go.GetComponent<TilemapRenderer>();
        renderer.sortingLayerName = "Default";
        renderer.sortingOrder = order;
        renderer.mode = TilemapRenderer.Mode.Chunk;
        Tilemap map = go.GetComponent<Tilemap>();
        if (addCollider)
        {
            Rigidbody2D body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            TilemapCollider2D tileCollider = go.AddComponent<TilemapCollider2D>();
            tileCollider.compositeOperation = Collider2D.CompositeOperation.Merge;
            CompositeCollider2D composite = go.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Outlines;
        }
        return map;
    }

    private static MapLayout CreateLayout()
    {
        var layout = new MapLayout();
        AddRoom(layout, 2, 2, 10, 9);      // Entrance and spawn.
        AddRoom(layout, 14, 2, 21, 9);    // Lower crypt.
        AddRoom(layout, 27, 2, 36, 10);   // Store room.
        AddRoom(layout, 2, 16, 10, 23);   // Western reliquary.
        AddRoom(layout, 14, 14, 23, 22); // Flooded hall.
        AddRoom(layout, 28, 18, 37, 27); // Boss chamber.
        AddHorizontal(layout, 10, 14, 5, 2);
        AddHorizontal(layout, 21, 27, 5, 2);
        AddVertical(layout, 18, 9, 14, 2);
        AddVertical(layout, 6, 9, 16, 2);
        AddHorizontal(layout, 10, 14, 18, 2);
        AddHorizontal(layout, 23, 28, 18, 2);
        // Open a three-cell doorway at the north wall for the boss-gated exit.
        for (int x = 32; x <= 34; x++) layout.walkable.Add(new Vector2Int(x, 28));

        // Decorative water around a safe stone crossing; water itself remains non-damaging.
        for (int y = 16; y <= 19; y++)
        for (int x = 16; x <= 20; x++) layout.water.Add(new Vector2Int(x, y));
        for (int x = 16; x <= 20; x++) layout.bridge.Add(new Vector2Int(x, 18));

        // Spike hazards sit in a side pocket of the final chamber, away from the approach to the boss.
        for (int y = 20; y <= 21; y++)
        for (int x = 35; x <= 36; x++) layout.spikes.Add(new Vector2Int(x, y));
        return layout;
    }

    private static void AddRoom(MapLayout layout, int x0, int y0, int x1, int y1)
    {
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) layout.walkable.Add(new Vector2Int(x, y));
    }

    private static void AddHorizontal(MapLayout layout, int x0, int x1, int y, int width)
    {
        int low = y - width / 2;
        for (int x = Mathf.Min(x0, x1); x <= Mathf.Max(x0, x1); x++)
        for (int dy = 0; dy < width; dy++) layout.walkable.Add(new Vector2Int(x, low + dy));
    }

    private static void AddVertical(MapLayout layout, int x, int y0, int y1, int width)
    {
        int low = x - width / 2;
        for (int y = Mathf.Min(y0, y1); y <= Mathf.Max(y0, y1); y++)
        for (int dx = 0; dx < width; dx++) layout.walkable.Add(new Vector2Int(low + dx, y));
    }

    private static Transform CreateContainer(Scene scene, string name)
    {
        var go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, scene);
        return go.transform;
    }

    private static void PlaceDungeonProps(Transform parent, Dictionary<string, Sprite> sprites,
        Dictionary<string, Tile> tiles, MapLayout layout, Transform gridRoot)
    {
        PlaceSprite(parent, sprites["structure_01"], CellWorld(gridRoot, 6, 2), "Entrance Stairs", new Vector3(1.35f, 1.2f, 1f), 2);
        PlaceSprite(parent, sprites["structure_03"], CellWorld(gridRoot, 7, 21), "Western Stone Arch", new Vector3(1.15f, 1.15f, 1f), 2);
        PlaceSprite(parent, sprites["urn_small"], CellWorld(gridRoot, 3, 3), "Dungeon Urn A", Vector3.one, 3);
        PlaceSprite(parent, sprites["urn_ornate"], CellWorld(gridRoot, 9, 8), "Dungeon Urn B", Vector3.one, 3);
        PlaceSprite(parent, sprites["barrel"], CellWorld(gridRoot, 19, 3), "Dungeon Barrel A", Vector3.one, 3);
        PlaceSprite(parent, sprites["crate_broken"], CellWorld(gridRoot, 34, 3), "Broken Supply Crate", Vector3.one, 3);
        PlaceSprite(parent, sprites["wood_pile"], CellWorld(gridRoot, 4, 22), "Reliquary Wood Pile", new Vector3(.8f, .8f, 1f), 3);
        PlaceSprite(parent, sprites["stone_basin"], CellWorld(gridRoot, 22, 21), "Flooded Hall Basin", Vector3.one, 3);
        PlaceSprite(parent, sprites["rubble"], CellWorld(gridRoot, 30, 20), "Boss Chamber Rubble", Vector3.one, 3);

        CreateLoop(parent, "Dungeon Torch West", CellWorld(gridRoot, 11, 6), sprites, "torch_strip", 10f, true, new Vector3(.78f, .78f, 1f));
        CreateLoop(parent, "Dungeon Torch Lower Crypt", CellWorld(gridRoot, 16, 10), sprites, "torch_strip", 10f, true, new Vector3(.78f, .78f, 1f));
        CreateLoop(parent, "Dungeon Torch Water Hall", CellWorld(gridRoot, 24, 17), sprites, "torch_strip", 10f, true, new Vector3(.78f, .78f, 1f));
        CreateLoop(parent, "Dungeon Torch Boss Passage", CellWorld(gridRoot, 29, 18), sprites, "torch_strip", 10f, true, new Vector3(.78f, .78f, 1f));

        foreach (Vector2Int point in layout.water.Where(p => !layout.bridge.Contains(p) && p.x % 2 == 0 && p.y % 2 == 0))
            CreateLoop(parent, "Water Shimmer", CellWorld(gridRoot, point.x, point.y), sprites, "water_strip", 8f, true, Vector3.one);
        foreach (Vector2Int point in layout.spikes)
        {
            GameObject spike = CreateLoop(parent, "Timed Spike Trap", CellWorld(gridRoot, point.x, point.y), sprites, "spikes_4_strip", 7f, true, Vector3.one);
            var box = spike.AddComponent<BoxCollider2D>();
            box.size = new Vector2(.86f, .86f);
            box.isTrigger = true;
            spike.AddComponent<Level2DungeonSpikeHazard>();
        }

        // The iron gate opens only when the existing boss reference reports defeat.
        GameObject gate = new GameObject("North Exit Iron Gate");
        SceneManager.MoveGameObjectToScene(gate, parent.gameObject.scene);
        gate.transform.SetParent(parent, false);
        gate.transform.position = CellWorld(gridRoot, 33, 28);
        SpriteRenderer gateRenderer = gate.AddComponent<SpriteRenderer>();
        gateRenderer.sprite = sprites["structure_04"];
        gateRenderer.spriteSortPoint = SpriteSortPoint.Pivot;
        gateRenderer.sortingLayerName = "Obstacles";
        gateRenderer.sortingOrder = 8;
        gate.transform.localScale = new Vector3(1.2f, 1.25f, 1f);
        BoxCollider2D gateCollider = gate.AddComponent<BoxCollider2D>();
        gateCollider.size = new Vector2(1.05f, .65f);
        gateCollider.offset = new Vector2(0f, -.20f);
        Level2DungeonSpriteAnimation gateAnimation = gate.AddComponent<Level2DungeonSpriteAnimation>();
        ConfigureAnimation(gateAnimation, LoadFrames(sprites, "gate_open_strip", 8), 10f, false, false);

        GameObject pack = GameObject.Find("Level2_DaCat_Pack");
        if (pack != null)
        {
            var boss = pack.transform.Find("Cự Thần Đầm Lầy - North Exit Guard");
            var bossBrain = boss != null ? boss.GetComponent<EnemyBrain>() : null;
            Level2DungeonBossGate bossGate = gate.AddComponent<Level2DungeonBossGate>();
            var gateData = new SerializedObject(bossGate);
            gateData.FindProperty("boss").objectReferenceValue = bossBrain;
            gateData.FindProperty("openingAnimation").objectReferenceValue = gateAnimation;
            gateData.FindProperty("blockingCollider").objectReferenceValue = gateCollider;
            gateData.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void PlaceDungeonActors(Scene scene, Transform decor, Transform gridRoot, MapLayout layout)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        GameObject spawn = GameObject.Find("PlayerSpawn");
        GameObject pack = GameObject.Find("Level2_DaCat_Pack");
        if (player == null || spawn == null || pack == null) throw new InvalidDataException("The source Level 2 scene is missing Player, PlayerSpawn, or DaCat content.");

        Vector3 spawnPosition = CellWorld(gridRoot, 6, 5);
        spawn.transform.position = spawnPosition;
        player.transform.position = spawnPosition;
        SetPosition(pack.transform.Find("Mushroom Critter"), gridRoot, 17, 5);
        SetPosition(pack.transform.Find("Bog Toad"), gridRoot, 6, 20);
        SetPosition(pack.transform.Find("Muck Elemental"), gridRoot, 32, 7);
        SetPosition(pack.transform.Find("Water Leech"), gridRoot, 18, 12);
        SetPosition(pack.transform.Find("Cự Thần Đầm Lầy - North Exit Guard"), gridRoot, 33, 24);
        SetPosition(pack.transform.Find("Health Potion - Camp"), gridRoot, 8, 7);
        SetPosition(pack.transform.Find("Mana Potion - Shrine"), gridRoot, 21, 17);
        SetPosition(pack.transform.Find("Gold - Treasure"), gridRoot, 31, 22);

        foreach (string inactive in new[] { "plant_01", "plant_04", "rock_02", "rock_04", "Animated Swamp Campfire", "Animated North Lantern West", "Animated North Lantern East" })
        {
            Transform t = pack.transform.Find(inactive);
            if (t != null) t.gameObject.SetActive(false);
        }
        SetPosition(pack.transform.Find("ancient_stone"), gridRoot, 4, 19);
        SetPosition(pack.transform.Find("mushroom_glow_02"), gridRoot, 16, 15);
        SetPosition(pack.transform.Find("mushroom_glow_05"), gridRoot, 22, 19);
        SetPosition(pack.transform.Find("treasure"), gridRoot, 34, 25);

        Transform exit = pack.transform.Find("North Cliff Exit - Locked Until Boss Defeated");
        Transform boss = pack.transform.Find("Cự Thần Đầm Lầy - North Exit Guard");
        if (exit == null || boss == null) throw new InvalidDataException("The copied boss-gated exit or boss is missing.");
        exit.position = CellWorld(gridRoot, 33, 28);
        var entrance = exit.GetComponent<Level2NorthDungeonEntrance>();
        if (entrance == null) throw new InvalidDataException("The copied exit has no Level2NorthDungeonEntrance component.");
        var entranceData = new SerializedObject(entrance);
        entranceData.FindProperty("guardedBoss").objectReferenceValue = boss.GetComponent<EnemyBrain>();
        entranceData.FindProperty("returnScene").stringValue = "Gameplay";
        entranceData.FindProperty("dungeonId").stringValue = "spider";
        entranceData.FindProperty("interactionRadius").floatValue = 2f;
        entranceData.ApplyModifiedPropertiesWithoutUndo();

        GameObject cameraObject = GameObject.Find("Main Camera");
        if (cameraObject != null)
        {
            DungeonCameraController cameraController = cameraObject.GetComponent<DungeonCameraController>();
            if (cameraController != null)
            {
                var data = new SerializedObject(cameraController);
                data.FindProperty("boundsRenderer").objectReferenceValue = GameObject.Find("Dungeon Ground").GetComponent<TilemapRenderer>();
                data.FindProperty("clampToMapBounds").boolValue = true;
                data.FindProperty("target").objectReferenceValue = player.transform;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }

    private static void ConfigureCamera(Scene scene, Tilemap ground)
    {
        GameObject camera = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Main Camera");
        if (camera == null) return;
        var controller = camera.GetComponent<DungeonCameraController>();
        if (controller == null) return;
        var data = new SerializedObject(controller);
        data.FindProperty("boundsRenderer").objectReferenceValue = ground.GetComponent<TilemapRenderer>();
        data.FindProperty("clampToMapBounds").boolValue = true;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        data.FindProperty("target").objectReferenceValue = player != null ? player.transform : null;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void PlaceSprite(Transform parent, Sprite sprite, Vector3 position, string name, Vector3 scale, int order)
    {
        var go = new GameObject(name, typeof(SpriteRenderer));
        SceneManager.MoveGameObjectToScene(go, parent.gameObject.scene);
        go.transform.SetParent(parent, true);
        go.transform.position = position;
        go.transform.localScale = scale;
        SpriteRenderer renderer = go.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.spriteSortPoint = SpriteSortPoint.Pivot;
        renderer.sortingLayerName = "Obstacles";
        renderer.sortingOrder = order;
    }

    private static GameObject CreateLoop(Transform parent, string name, Vector3 position,
        Dictionary<string, Sprite> sprites, string prefix, float fps, bool loop, Vector3 scale)
    {
        int count = prefix == "torch_strip" ? 6 : 8;
        Sprite[] frames = LoadFrames(sprites, prefix, count);
        var go = new GameObject(name, typeof(SpriteRenderer), typeof(Level2DungeonSpriteAnimation));
        SceneManager.MoveGameObjectToScene(go, parent.gameObject.scene);
        go.transform.SetParent(parent, true);
        go.transform.position = position;
        go.transform.localScale = scale;
        SpriteRenderer renderer = go.GetComponent<SpriteRenderer>();
        renderer.sprite = frames[0];
        renderer.spriteSortPoint = SpriteSortPoint.Pivot;
        renderer.sortingLayerName = "Obstacles";
        renderer.sortingOrder = 4;
        ConfigureAnimation(go.GetComponent<Level2DungeonSpriteAnimation>(), frames, fps, loop, true);
        return go;
    }

    private static Sprite[] LoadFrames(Dictionary<string, Sprite> sprites, string prefix, int count)
    {
        var result = new Sprite[count];
        for (int i = 0; i < count; i++)
        {
            string key = prefix + "_" + i.ToString("00");
            if (!sprites.TryGetValue(key, out result[i])) throw new InvalidDataException("Animation frame not found: " + key);
        }
        return result;
    }

    private static void ConfigureAnimation(Level2DungeonSpriteAnimation animation, Sprite[] frames, float fps, bool loop, bool playOnEnable)
    {
        var data = new SerializedObject(animation);
        SerializedProperty array = data.FindProperty("frames");
        array.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
        data.FindProperty("framesPerSecond").floatValue = fps;
        data.FindProperty("loop").boolValue = loop;
        data.FindProperty("playOnEnable").boolValue = playOnEnable;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetPosition(Transform target, Transform gridRoot, int x, int y)
    {
        if (target != null) target.position = CellWorld(gridRoot, x, y);
    }

    private static Vector3 CellWorld(Transform gridRoot, int x, int y)
    {
        return gridRoot.TransformPoint(new Vector3((x + .5f) * CellSize, (y + .5f) * CellSize, 0f));
    }

    private static void AddSceneToBuildSettings(string scenePath)
    {
        EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
        if (current.Any(s => s.path == scenePath)) return;
        string guid = AssetDatabase.AssetPathToGUID(scenePath);
        EditorBuildSettings.scenes = current.Concat(new[] { new EditorBuildSettingsScene(scenePath, true) }).ToArray();
        if (string.IsNullOrEmpty(guid)) throw new InvalidDataException("New Level 2 scene has no asset GUID.");
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        string name = Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }
}
