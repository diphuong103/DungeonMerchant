using System;
using System.IO;
using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.Enemies;
using DungeonMerchant.Levels;
using DungeonMerchant.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class SwampRuinsSetup
{
    private const string ScenePath = "Assets/Game/Scenes/Gameplay/Level02_SwampRuins.unity";
    private const string LayoutPath = "Assets/Game/Data/Levels/SwampRuinsLayout.json";
    private const string FloorPath = "Assets/Game/Art/Environments/Level01_Crypt/ImproveMapLv1/Unity/Tiles/Floor_Mossy_A.asset";
    private const string FloorAltPath = "Assets/Game/Art/Environments/Level01_Crypt/ImproveMapLv1/Unity/Tiles/Floor_Mossy_B.asset";
    private const string WallPath = "Assets/Game/Art/Environments/Level01_Crypt/ImproveMapLv1/Unity/Tiles/Wall_N_Face_Mossy.asset";
    private const string WaterPath = "Assets/Game/Art/Environments/FourSeasons/00_Common/HubPolish/Tiles/HP_Water_04.asset";
    private const string PlayerPath = "Assets/Game/Prefabs/Characters/Player.prefab";
    private const string SporePath = "Assets/Game/Prefabs/Enemies/Outdoor/autumn_spore.prefab";
    private const string MatriarchPath = "Assets/Game/Prefabs/Enemies/Outdoor/autumn_spore_king.prefab";
    private const string ChestPath = "Assets/Game/Prefabs/Props/PF Props - Chest 01.prefab";
    private const string OpenChestPath = "Assets/Game/Prefabs/Props/PF Props - Chest 01 Open.prefab";
    private const string RunePillarPath = "Assets/Game/Prefabs/Props/PF Props - Rune Pillar Broken.prefab";
    private const string LanternPath = "Assets/Game/Prefabs/Props/PF Props - Stone Lantern 01.prefab";
    private const string MushroomPath = "Assets/Game/Prefabs/SeasonalIllustrated/Plants/Summer/summer_plant_firefly_mushroom.prefab";
    private const string AutumnMushroomPath = "Assets/Game/Prefabs/FourSeasons/03_Autumn/PF_FS_sf_autumn_mushrooms.prefab";
    private const string MossStumpPath = "Assets/Game/Prefabs/FourSeasons/02_Summer/PF_FS_stump_mossy_1_summer.prefab";
    private const string RockPath = "Assets/Game/Prefabs/FourSeasons/00_Common/PF_FS_Rock_shadow3_4.prefab";
    private const string BossSheetPath = "Assets/Game/Art/Enemies/BogBehemoth/boss_sheet.png";

    [Serializable] private sealed class Room
    {
        public string id, displayName;
        public int x, y, width, height;
    }
    [Serializable] private sealed class Layout
    {
        public int cellScale = 2, corridorY = 5, corridorHeight = 2;
        public Room[] rooms;
    }

    [MenuItem("Dungeon Merchant/Levels/Build Playable Level 02 - Swamp Ruins")]
    public static void Build()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode before building Level 02.");
        ImportBossSheet();
        TextAsset layoutAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(LayoutPath);
        Layout layout = layoutAsset != null ? JsonUtility.FromJson<Layout>(layoutAsset.text) : null;
        if (layout == null || layout.rooms == null || layout.rooms.Length != 6)
            throw new InvalidOperationException("SwampRuinsLayout.json must contain six rooms.");

        Directory.CreateDirectory("Assets/Game/Art/Environments/Level02_SwampRuins");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "Level02_SwampRuins";
        TileBase floor = Required<TileBase>(FloorPath);
        TileBase floorAlt = AssetDatabase.LoadAssetAtPath<TileBase>(FloorAltPath) ?? floor;
        TileBase wall = Required<TileBase>(WallPath);
        TileBase water = Required<TileBase>(WaterPath);
        GameObject playerPrefab = Required<GameObject>(PlayerPath);
        GameObject sporePrefab = Required<GameObject>(SporePath);
        GameObject matriarchPrefab = Required<GameObject>(MatriarchPath);
        var gridObject = new GameObject("Swamp Grid", typeof(Grid));
        Grid grid = gridObject.GetComponent<Grid>();
        grid.cellSize = Vector3.one;
        gridObject.transform.position = new Vector3(0f, 0f, -.5f);
        gridObject.transform.localScale = new Vector3(layout.cellScale, layout.cellScale, 1f);

        Tilemap floorMap = CreateTilemap(gridObject.transform, "Ground", -10, scene);
        Tilemap waterMap = CreateTilemap(gridObject.transform, "Deep Bog", -8, scene);
        Tilemap stonesMap = CreateTilemap(gridObject.transform, "Stepping Stones", -6, scene);
        Tilemap wallMap = CreateTilemap(gridObject.transform, "Mossy Ruin Walls", 1, scene);
        wallMap.gameObject.AddComponent<TilemapCollider2D>();

        for (int i = 0; i < layout.rooms.Length; i++) DrawRoom(grid, layout.rooms[i], layout.corridorY, layout.corridorHeight, floorMap, wallMap, floor, floorAlt, wall, i);
        for (int i = 0; i < layout.rooms.Length - 1; i++) DrawCorridor(grid, layout.rooms[i], layout.rooms[i + 1], layout.corridorY, layout.corridorHeight, floorMap, wallMap, floor, wall);
        DrawBogRoom(grid, layout.rooms[1], waterMap, stonesMap, water, floorAlt);
        PersistTilemap(floorMap); PersistTilemap(waterMap); PersistTilemap(stonesMap); PersistTilemap(wallMap);

        GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
        player.name = "Player";
        player.transform.position = Center(grid, layout.rooms[0].x + 5, layout.rooms[0].y + 5);
        player.transform.localScale = new Vector3(2f, 2f, 1f);
        player.tag = "Player";
        AddDepthSorting(player);

        var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(DungeonCameraController));
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = player.transform.position + new Vector3(0f, 0f, -10f);
        Camera camera = cameraObject.GetComponent<Camera>();
        camera.orthographic = true; camera.orthographicSize = 9f; camera.backgroundColor = new Color(.055f, .085f, .06f);

        var ambientObject = new GameObject("Ambient Light");
        var ambient = ambientObject.AddComponent<Light>(); ambient.type = LightType.Directional; ambient.color = new Color(.68f, .78f, .58f); ambient.intensity = .45f;
        ambientObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var decor = new GameObject("Swamp Ruins Decor");
        var room = layout.rooms;
        BuildBogHazards(grid, room[1], decor.transform, scene);
        PlaceRoomDecor(grid, decor.transform, room);

        var checkpoint = SpawnPrefab(LanternPath, "Checkpoint - Blue Lantern", Center(grid, room[0].x + 2, room[0].y + 5), decor.transform);
        AddDepthSorting(checkpoint);
        AddInteractable(checkpoint, SwampInteractableKind.Checkpoint, 0);
        SpawnPrefab(MossStumpPath, "Moss Stump - Entry", Center(grid, room[0].x + 2, room[0].y + 2), decor.transform);

        SpawnInteractablePrefab(MushroomPath, "Mana Mushroom - West", Center(grid, room[2].x + 2, room[2].y + 3), decor.transform, SwampInteractableKind.ManaMushroom, 0);
        SpawnInteractablePrefab(MushroomPath, "Mana Mushroom - East", Center(grid, room[2].x + 8, room[2].y + 7), decor.transform, SwampInteractableKind.ManaMushroom, 0);
        SpawnChest(grid, room[2], false, decor.transform);

        for (int i = 0; i < 3; i++)
        {
            Vector3 p = Center(grid, room[3].x + 3 + i * 2, room[3].y + 5);
            var rune = SpawnPrefab(RunePillarPath, "Rune Pillar " + (i + 1), p, decor.transform);
            rune.transform.localScale *= .8f; AddDepthSorting(rune);
            AddInteractable(rune, SwampInteractableKind.Rune, i);
        }

        var puzzleGate = CreateGate("Rune Gate", Center(grid, room[3].x + room[3].width + 2, layout.corridorY), wall, decor.transform, scene);
        var eliteGate = CreateGate("Elite Gate", Center(grid, room[4].x + room[4].width + 2, layout.corridorY), wall, decor.transform, scene);
        EnemyBrain spore = ConfigureEnemy(sporePrefab, "bog_spore", "Swamp Spore", Center(grid, room[1].x + 7, room[1].y + 8), 30, 7, 2.0f, 0, decor.transform, 1f, false, scene);
        ConfigureEnemy(sporePrefab, "bog_spore", "Swamp Spore", Center(grid, room[1].x + 7, room[1].y + 2), 30, 7, 2.0f, 0, decor.transform, 1f, false, scene);
        ConfigureEnemy(sporePrefab, "bog_spore", "Swamp Spore", Center(grid, room[2].x + 3, room[2].y + 8), 30, 7, 2.1f, 0, decor.transform, 1f, false, scene);
        ConfigureEnemy(sporePrefab, "bog_spore", "Swamp Spore", Center(grid, room[3].x + 8, room[3].y + 8), 30, 7, 2.1f, 0, decor.transform, 1f, false, scene);
        EnemyBrain elite = ConfigureEnemy(matriarchPrefab, "bog_elite", "Swamp Elite", Center(grid, room[4].x + 5, room[4].y + 5), 80, 12, 1.9f, 20, decor.transform, 1.65f, false, scene);
        ConfigureEnemy(sporePrefab, "bog_spore", "Swamp Spore", Center(grid, room[4].x + 2, room[4].y + 8), 30, 7, 2.1f, 0, decor.transform, 1f, false, scene);
        // Place the boss on the approach to the exit, so the final encounter guards it.
        EnemyBrain boss = ConfigureEnemy(matriarchPrefab, "bog_behemoth", "Cự Thần Đầm Lầy", Center(grid, room[5].x + 6, room[5].y + 7), 650, 18, 1.65f, 120, decor.transform, 2.5f, true, scene);
        ConfigureBehemothVisuals(boss.gameObject);
        ConfigureBossDrops(boss);
        SpawnChest(grid, room[5], true, decor.transform);
        var exit = CreateMarker("Exit - Swamp Ruins", Center(grid, room[5].x + 9, room[5].y + 7), new Color(.45f, .95f, .55f), decor.transform, scene);
        AddInteractable(exit, SwampInteractableKind.Exit, 0);
        var chestInteractable = Array.Find(decor.GetComponentsInChildren<SwampInteractable>(true), x => x != null && x.Kind == SwampInteractableKind.BossChest);

        var controllerObject = new GameObject("Level02_SwampRuins");
        var controller = controllerObject.AddComponent<SwampRuinsController>();
        controller.Configure(elite, boss, spore, puzzleGate, eliteGate, chestInteractable, exit.transform);

        GameObject overlayPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/UI/PF_DungeonOverlayUI.prefab");
        if (overlayPrefab != null) PrefabUtility.InstantiatePrefab(overlayPrefab, scene);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save Level02_SwampRuins scene.");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        AddToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[SwampRuins] Built six connected rooms, three rune pedestals, one elite encounter, one phase boss, checkpoint, loot and exit.");
    }

    private static T Required<T>(string path) where T : UnityEngine.Object
    { T asset = AssetDatabase.LoadAssetAtPath<T>(path); if (asset == null) throw new FileNotFoundException("Required Level 2 asset missing: " + path); return asset; }

    private static Tilemap CreateTilemap(Transform parent, string name, int order, Scene scene)
    {
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer)); go.transform.SetParent(parent, false);
        var renderer = go.GetComponent<TilemapRenderer>(); renderer.sortingOrder = order; renderer.mode = TilemapRenderer.Mode.Chunk;
        return go.GetComponent<Tilemap>();
    }

    private static void PersistTilemap(Tilemap map)
    {
        map.RefreshAllTiles();
        map.CompressBounds();
        EditorUtility.SetDirty(map);
        EditorUtility.SetDirty(map.GetComponent<TilemapRenderer>());
    }

    private static Vector3 Center(Grid grid, int x, int y) => grid.GetCellCenterWorld(new Vector3Int(x, y, 0));

    private static void DrawRoom(Grid grid, Room room, int corridorY, int corridorHeight, Tilemap floorMap, Tilemap wallMap,
        TileBase floor, TileBase alternate, TileBase wall, int roomIndex)
    {
        for (int y = room.y; y < room.y + room.height; y++)
        for (int x = room.x; x < room.x + room.width; x++)
        {
            bool edge = x == room.x || x == room.x + room.width - 1 || y == room.y || y == room.y + room.height - 1;
            if (!edge)
            {
                floorMap.SetTile(new Vector3Int(x, y, 0), ((x * 13 + y * 7 + roomIndex) % 13 == 0) ? alternate : floor);
                continue;
            }
            bool openingY = y >= room.y + corridorY && y < room.y + corridorY + corridorHeight;
            bool opening = openingY && ((x == room.x && roomIndex > 0) || (x == room.x + room.width - 1 && roomIndex < 5));
            if (opening) floorMap.SetTile(new Vector3Int(x, y, 0), floor);
            else wallMap.SetTile(new Vector3Int(x, y, 0), wall);
        }
    }

    private static void DrawCorridor(Grid grid, Room left, Room right, int corridorY, int corridorHeight,
        Tilemap floorMap, Tilemap wallMap, TileBase floor, TileBase wall)
    {
        int start = left.x + left.width, end = right.x - 1;
        for (int x = start; x <= end; x++)
        for (int y = left.y + corridorY - 1; y <= left.y + corridorY + corridorHeight; y++)
        {
            bool boundary = y == left.y + corridorY - 1 || y == left.y + corridorY + corridorHeight;
            if (boundary) wallMap.SetTile(new Vector3Int(x, y, 0), wall);
            else floorMap.SetTile(new Vector3Int(x, y, 0), floor);
        }
    }

    private static void DrawBogRoom(Grid grid, Room room, Tilemap waterMap, Tilemap stonesMap, TileBase water, TileBase stone)
    {
        for (int y = room.y + 2; y <= room.y + 8; y++)
        for (int x = room.x + 2; x <= room.x + 8; x++) waterMap.SetTile(new Vector3Int(x, y, 0), water);
        int[] pathX = { 3, 4, 5, 6, 7 }; int pathY = 5;
        foreach (int px in pathX) stonesMap.SetTile(new Vector3Int(room.x + px, room.y + pathY, 0), stone);
    }

    private static void BuildBogHazards(Grid grid, Room room, Transform parent, Scene scene)
    {
        for (int y = room.y + 2; y <= room.y + 8; y++)
        for (int x = room.x + 2; x <= room.x + 8; x++)
        {
            if (y == room.y + 5 && x >= room.x + 3 && x <= room.x + 7) continue;
            var go = new GameObject("Deep Water Hazard", typeof(BoxCollider2D), typeof(SwampWaterHazard));
            go.transform.SetParent(parent, true); go.transform.position = Center(grid, x, y);
            var collider = go.GetComponent<BoxCollider2D>(); collider.size = new Vector2(1.8f, 1.8f); collider.isTrigger = true;
        }
    }

    private static void PlaceRoomDecor(Grid grid, Transform parent, Room[] rooms)
    {
        for (int i = 0; i < rooms.Length; i++)
        {
            Room r = rooms[i];
            string prop = (i % 2 == 0) ? RockPath : MossStumpPath;
            GameObject left = SpawnPrefab(prop, "Ruin Prop " + (i + 1) + "A", Center(grid, r.x + 2, r.y + 8), parent); AddDepthSorting(left);
            GameObject right = SpawnPrefab(prop, "Ruin Prop " + (i + 1) + "B", Center(grid, r.x + 8, r.y + 2), parent); AddDepthSorting(right);
            if (i == 1 || i == 2 || i == 4)
            {
                GameObject fungus = SpawnPrefab(AutumnMushroomPath, "Swamp Fungus Cluster " + i, Center(grid, r.x + 8, r.y + 8), parent); fungus.transform.localScale *= .75f; AddDepthSorting(fungus);
            }
            if (i == 2 || i == 5)
            {
                GameObject tree = SpawnPrefab("Assets/Game/Prefabs/FourSeasons/00_Common/PF_FS_ValleyRuin_GiantTree.prefab", "Ancient Root " + i, Center(grid, r.x + 2, r.y + 8), parent); tree.transform.localScale *= .65f; AddDepthSorting(tree);
            }
        }
    }

    private static GameObject SpawnPrefab(string path, string name, Vector3 position, Transform parent)
    {
        GameObject prefab = Required<GameObject>(path);
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.gameObject.scene);
        instance.name = name; instance.transform.SetParent(parent, true); instance.transform.position = position; return instance;
    }

    private static GameObject SpawnInteractablePrefab(string path, string name, Vector3 position, Transform parent, SwampInteractableKind kind, int index)
    {
        var go = SpawnPrefab(path, name, position, parent); AddDepthSorting(go); AddInteractable(go, kind, index); return go;
    }

    private static SwampInteractable AddInteractable(GameObject go, SwampInteractableKind kind, int index, Sprite opened = null)
    { var interactable = go.GetComponent<SwampInteractable>() ?? go.AddComponent<SwampInteractable>(); interactable.Configure(kind, index, opened); return interactable; }

    private static void SpawnChest(Grid grid, Room room, bool bossChest, Transform parent)
    {
        Vector3 position = Center(grid, room.x + (bossChest ? 7 : 8), room.y + (bossChest ? 2 : 8));
        var go = SpawnPrefab(ChestPath, bossChest ? "Final Treasure Chest" : "Hidden Mushroom Chest", position, parent);
        AddDepthSorting(go);
        Sprite open = null; var openPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(OpenChestPath);
        if (openPrefab != null) { var sprite = openPrefab.GetComponentInChildren<SpriteRenderer>(); if (sprite != null) open = sprite.sprite; }
        AddInteractable(go, bossChest ? SwampInteractableKind.BossChest : SwampInteractableKind.Chest, 0, open);
    }

    private static EnemyBrain ConfigureEnemy(GameObject prefab, string id, string displayName, Vector3 position,
        int hp, int damage, float speed, int gold, Transform parent, float scale, bool isBoss, Scene scene)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        go.name = displayName; go.transform.SetParent(parent, true); go.transform.position = position; go.transform.localScale *= scale;
        EnemyBrain brain = go.GetComponent<EnemyBrain>(); if (brain == null) throw new InvalidOperationException(prefab.name + " has no EnemyBrain.");
        var data = new SerializedObject(brain);
        data.FindProperty("enemyId").stringValue = id;
        data.FindProperty("maxHealth").intValue = hp;
        data.FindProperty("damage").intValue = damage;
        data.FindProperty("moveSpeed").floatValue = speed;
        data.FindProperty("detectionRadius").floatValue = isBoss ? 10f : 7f;
        data.FindProperty("attackRadius").floatValue = isBoss ? 1.8f : 1.1f;
        data.FindProperty("attackCooldown").floatValue = isBoss ? .9f : 1.5f;
        data.FindProperty("patrolRadius").floatValue = isBoss ? 0f : 2f;
        data.FindProperty("experienceReward").intValue = isBoss ? 150 : hp >= 80 ? 35 : 12;
        data.FindProperty("goldReward").intValue = gold > 0 ? gold : UnityEngine.Random.Range(1, 6);
        data.FindProperty("isBoss").boolValue = isBoss;
        data.FindProperty("startsIdle").boolValue = true;
        data.ApplyModifiedPropertiesWithoutUndo();
        AddDepthSorting(go); EditorUtility.SetDirty(go); return brain;
    }

    private static void ConfigureBossDrops(EnemyBrain boss)
    {
        var serialized = new SerializedObject(boss);
        SerializedProperty drops = serialized.FindProperty("itemDrops");
        drops.arraySize = 3;
        SetDrop(drops.GetArrayElementAtIndex(0), "I058", 1f, 1, 1);
        SetDrop(drops.GetArrayElementAtIndex(1), "I104", 1f, 3, 5);
        SetDrop(drops.GetArrayElementAtIndex(2), "I108", .8f, 2, 3);
        serialized.FindProperty("useBossSpecial").boolValue = false;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(boss);
    }

    private static void ImportBossSheet()
    {
        if (!File.Exists(BossSheetPath)) throw new FileNotFoundException("Bog Behemoth sprite sheet was not imported from files (5).zip.", BossSheetPath);
        AssetDatabase.ImportAsset(BossSheetPath, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(BossSheetPath) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Could not configure Bog Behemoth sprite sheet.");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 100f;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        var frames = new SpriteRect[24];
        string[] rows = { "idle", "cast", "slam" };
        for (int row = 0; row < 3; row++)
        for (int frame = 0; frame < 8; frame++)
        {
            frames[row * 8 + frame] = new SpriteRect
            {
                name = rows[row] + "_" + frame,
                rect = new Rect(frame * 446, 1284 - (row + 1) * 428, 446, 428),
                alignment = SpriteAlignment.BottomCenter,
                pivot = new Vector2(.5f, 0f),
                spriteID = GUID.Generate()
            };
        }
        var factories = new SpriteDataProviderFactories();
        factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        provider.SetSpriteRects(frames);
        provider.Apply();
        importer.SaveAndReimport();
    }

    private static void ConfigureBehemothVisuals(GameObject boss)
    {
        var allSprites = AssetDatabase.LoadAllAssetsAtPath(BossSheetPath);
        Sprite[] Frames(string prefix)
        {
            var result = new Sprite[8];
            for (int i = 0; i < result.Length; i++)
                result[i] = Array.Find(allSprites, asset => asset is Sprite sprite && sprite.name == prefix + "_" + i) as Sprite;
            return result;
        }
        Sprite[] idle = Frames("idle"), cast = Frames("cast"), slam = Frames("slam");
        if (idle[0] == null || cast[0] == null || slam[0] == null) throw new InvalidOperationException("Bog Behemoth sprite slicing failed.");
        var renderer = boss.GetComponent<SpriteRenderer>();
        if (renderer != null) renderer.sprite = idle[0];
        var animator = boss.GetComponent<EnemySpriteAnimator>();
        if (animator == null) return;
        var serialized = new SerializedObject(animator);
        foreach (string field in new[] { "idleDown", "idleUp", "idleSide", "walkDown", "walkUp", "walkSide" }) SetFrames(serialized.FindProperty(field), idle);
        foreach (string field in new[] { "attackDown", "attackUp", "attackSide", "deathDown", "deathUp", "deathSide" }) SetFrames(serialized.FindProperty(field), slam);
        foreach (string field in new[] { "specialDown", "specialUp", "specialSide", "hurtDown", "hurtUp", "hurtSide" }) SetFrames(serialized.FindProperty(field), cast);
        serialized.FindProperty("idleFps").floatValue = 8f;
        serialized.FindProperty("walkFps").floatValue = 8f;
        serialized.FindProperty("attackFps").floatValue = 10f;
        serialized.FindProperty("specialFps").floatValue = 8f;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        if (renderer != null) PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
    }

    private static void SetFrames(SerializedProperty array, Sprite[] frames)
    {
        array.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
    }

    private static void SetDrop(SerializedProperty drop, string itemId, float chance, int minAmount, int maxAmount)
    {
        drop.FindPropertyRelative("itemId").stringValue = itemId;
        drop.FindPropertyRelative("chance").floatValue = chance;
        drop.FindPropertyRelative("minAmount").intValue = minAmount;
        drop.FindPropertyRelative("maxAmount").intValue = maxAmount;
    }

    private static GameObject CreateGate(string name, Vector3 position, TileBase wall, Transform parent, Scene scene)
    {
        var go = new GameObject(name, typeof(SpriteRenderer), typeof(BoxCollider2D)); go.transform.SetParent(parent, true); go.transform.position = position;
        var renderer = go.GetComponent<SpriteRenderer>(); renderer.sprite = (wall as Tile)?.sprite; renderer.color = new Color(.16f, .24f, .15f, 1f); renderer.sortingOrder = 500;
        go.transform.localScale = new Vector3(1.7f, 4.6f, 1f);
        var collider = go.GetComponent<BoxCollider2D>(); collider.size = new Vector2(.55f, 1f); collider.isTrigger = false;
        return go;
    }

    private static GameObject CreateMarker(string name, Vector3 position, Color color, Transform parent, Scene scene)
    {
        var go = new GameObject(name, typeof(SpriteRenderer)); go.transform.SetParent(parent, true); go.transform.position = position;
        var renderer = go.GetComponent<SpriteRenderer>(); renderer.sprite = AssetDatabase.LoadAssetAtPath<Tile>(FloorPath).sprite; renderer.color = color; renderer.sortingOrder = 1200; go.transform.localScale = Vector3.one * .6f;
        return go;
    }

    private static void AddDepthSorting(GameObject go)
    {
        if (go.GetComponent<SortingGroup>() == null) go.AddComponent<SortingGroup>();
        if (go.GetComponent<CryptDepthSorting>() == null) go.AddComponent<CryptDepthSorting>();
    }

    private static void AddToBuildSettings(string path)
    {
        string guidText = AssetDatabase.AssetPathToGUID(path);
        if (string.IsNullOrWhiteSpace(guidText) || guidText == "00000000000000000000000000000000")
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            guidText = AssetDatabase.AssetPathToGUID(path);
        }
        if ((string.IsNullOrWhiteSpace(guidText) || guidText == "00000000000000000000000000000000") && File.Exists(path + ".meta"))
        {
            foreach (string line in File.ReadAllLines(path + ".meta"))
                if (line.StartsWith("guid: ", StringComparison.Ordinal)) { guidText = line.Substring(6).Trim(); break; }
        }

        GUID assetGuid;
        if (!GUID.TryParse(guidText, out assetGuid) || guidText == "00000000000000000000000000000000")
            throw new InvalidOperationException("Could not resolve scene GUID: " + path);
        var entry = new EditorBuildSettingsScene(assetGuid, true);
        var scenes = EditorBuildSettings.scenes;
        for (int i = 0; i < scenes.Length; i++)
            if (scenes[i].path == path)
            {
                scenes[i] = entry;
                EditorBuildSettings.scenes = scenes;
                return;
            }
        var next = new EditorBuildSettingsScene[scenes.Length + 1]; Array.Copy(scenes, next, scenes.Length); next[scenes.Length] = entry; EditorBuildSettings.scenes = next;
    }

    [MenuItem("Dungeon Merchant/Levels/Repair Level 02 Build Scene Reference")]
    private static void RepairBuildSceneReference() => AddToBuildSettings(ScenePath);
}
