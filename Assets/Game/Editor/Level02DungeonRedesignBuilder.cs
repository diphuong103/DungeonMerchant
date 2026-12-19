using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonMerchant.Enemies;
using DungeonMerchant.Levels;
using DungeonMerchant.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>Builds a reorganized Level 2 scene from the saved dungeon without changing its source scene.</summary>
public static class Level02DungeonRedesignBuilder
{
    private const string SourcePath = "Assets/Game/Scenes/Gameplay/Level02_Dungeon.unity";
    private const string TargetPath = "Assets/Game/Scenes/Gameplay/Level02_Dungeon_Redesign.unity";
    private const string ArtRoot = "Assets/Game/Art/Environments/Level02_Dungeon";
    private const float Cell = 0.96f;

    [MenuItem("Dungeon Merchant/Levels/Build Level02 Dungeon Redesign")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before building the redesigned dungeon scene.");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TargetPath) != null)
            throw new InvalidOperationException("Level02_Dungeon_Redesign already exists; refusing to overwrite it.");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SourcePath) == null)
            throw new FileNotFoundException("The saved Level02_Dungeon source scene is missing.", SourcePath);

        AssetDatabase.SaveAssets();
        if (!AssetDatabase.CopyAsset(SourcePath, TargetPath))
            throw new IOException("Could not copy the dungeon scene for the redesign.");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Scene scene = EditorSceneManager.OpenScene(TargetPath, OpenSceneMode.Single);
        Reorganize(scene);
        AddBuildScene(TargetPath);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, TargetPath))
            throw new IOException("Could not save the redesigned dungeon scene.");
        AssetDatabase.SaveAssets();
        Debug.Log("[Level02 Redesign] Created a room-structured scene with a seal-key route, room encounters, two checkpoints, one player health bar, and the existing boss-gated north exit.");
    }

    private static void Reorganize(Scene scene)
    {
        GameObject player = RequiredRoot(scene, "Player");
        GameObject spawn = RequiredRoot(scene, "PlayerSpawn");
        GameObject camera = RequiredRoot(scene, "Main Camera");
        GameObject grid = RequiredRoot(scene, "Level02 Dungeon Tilemap");
        GameObject pack = RequiredRoot(scene, "Level2_DaCat_Pack");
        GameObject propsObject = RequiredRoot(scene, "Dungeon Props and Animations");
        Transform props = propsObject.transform;
        Grid gridComponent = grid.GetComponent<Grid>();
        if (gridComponent == null) throw new InvalidDataException("Dungeon grid component is missing.");
        Tilemap ground = grid.GetComponentsInChildren<Tilemap>(true).FirstOrDefault(m => m.name == "Dungeon Ground");
        Tilemap walls = grid.GetComponentsInChildren<Tilemap>(true).FirstOrDefault(m => m.name == "Dungeon Walls");
        if (ground == null || walls == null || ground.GetUsedTilesCount() == 0 || walls.GetUsedTilesCount() == 0)
            throw new InvalidDataException("Dungeon Ground or Dungeon Walls has no saved tiles.");

        if (PrefabUtility.IsPartOfPrefabInstance(player))
            PrefabUtility.UnpackPrefabInstance(player, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
        RemoveExtraPlayerHealthBars(player.transform);

        Transform systems = CreateGroup(scene, "_Systems", null);
        Transform cameras = CreateGroup(scene, "_Cameras", null);
        Transform playerRoot = CreateGroup(scene, "_Player", null);
        Transform world = CreateGroup(scene, "_World", null);
        Transform rooms = CreateGroup(scene, "_Rooms", null);
        Transform interactables = CreateGroup(scene, "_Interactables", null);

        camera.transform.SetParent(cameras, true);
        player.transform.SetParent(playerRoot, true);
        spawn.transform.SetParent(playerRoot, true);
        Level2CheckpointRespawn oldRespawn = spawn.GetComponent<Level2CheckpointRespawn>();
        if (oldRespawn != null) UnityEngine.Object.DestroyImmediate(oldRespawn);
        grid.transform.SetParent(world, true);
        spawn.name = "PlayerSpawn";

        Transform[] roomRoots = new Transform[6];
        Transform[] enemyRoots = new Transform[6];
        Transform[] propRoots = new Transform[6];
        Transform[] lootRoots = new Transform[6];
        int[][] rects =
        {
            new[] { 2, 2, 10, 9 }, new[] { 14, 2, 21, 9 }, new[] { 27, 2, 36, 10 },
            new[] { 14, 14, 23, 22 }, new[] { 2, 16, 10, 23 }, new[] { 28, 18, 37, 27 }
        };
        string[] roomNames = { "R1_Entrance", "R2_LowerCrypt", "R3_SupplyRoom", "R4_FloodedHall", "R5_WesternReliquary", "R6_BossChamber" };
        for (int i = 0; i < roomNames.Length; i++)
        {
            roomRoots[i] = CreateGroup(scene, roomNames[i], rooms);
            enemyRoots[i] = CreateGroup(scene, "Enemies", roomRoots[i]);
            propRoots[i] = CreateGroup(scene, "Props", roomRoots[i]);
            lootRoots[i] = CreateGroup(scene, "Loot", roomRoots[i]);
            CreateRoomTrigger(scene, grid.transform, roomRoots[i], roomNames[i], rects[i], i);
        }

        Level2CheckpointRespawn checkpointManager = CreateCheckpointManager(scene, systems, spawn.transform);
        CreateCheckpoint(scene, grid.transform, interactables, checkpointManager, "Checkpoint_LowerCrypt", 18, 5);
        CreateCheckpoint(scene, grid.transform, interactables, checkpointManager, "Checkpoint_BeforeBoss", 29, 19);

        Transform mushroom = MoveNamed(pack.transform, "Mushroom Critter", enemyRoots[0], true);
        Transform toad = MoveNamed(pack.transform, "Bog Toad", enemyRoots[4], true);
        Transform elemental = MoveNamed(pack.transform, "Muck Elemental", enemyRoots[4], true);
        Transform leech = MoveNamed(pack.transform, "Water Leech", enemyRoots[3], true);
        Transform bossTransform = MoveNamed(pack.transform, "Cự Thần Đầm Lầy - North Exit Guard", enemyRoots[5], true);
        if (bossTransform == null) throw new InvalidDataException("Dungeon boss is missing from the copied scene.");
        SetCell(mushroom, grid.transform, 6, 7);
        SetCell(toad, grid.transform, 6, 20);
        SetCell(elemental, grid.transform, 8, 21);
        SetCell(leech, grid.transform, 18, 20);
        SetCell(bossTransform, grid.transform, 33, 24);

        MoveNamed(pack.transform, "ancient_stone", propRoots[4], true);
        Transform glowReliquary = MoveNamed(pack.transform, "mushroom_glow_02", propRoots[4], true);
        MoveNamed(pack.transform, "mushroom_glow_05", propRoots[3], true);
        SetCell(glowReliquary, grid.transform, 4, 22);
        Transform treasure = MoveNamed(pack.transform, "treasure", lootRoots[5], true);
        Transform gold = MoveNamed(pack.transform, "Gold - Treasure", lootRoots[2], true);
        SetCell(treasure, grid.transform, 34, 25);
        SetCell(gold, grid.transform, 34, 7);
        MoveNamed(pack.transform, "Animated Swamp Campfire", propRoots[2], true);
        MoveNamed(pack.transform, "Animated North Lantern West", propRoots[5], true);
        MoveNamed(pack.transform, "Animated North Lantern East", propRoots[5], true);

        Transform exit = MoveNamed(pack.transform, "North Cliff Exit - Locked Until Boss Defeated", interactables, true);
        if (exit == null) throw new InvalidDataException("The boss-gated north exit is missing.");
        ConfigureExit(exit, bossTransform.GetComponent<EnemyBrain>());
        ConfigureBoss(bossTransform.GetComponent<EnemyBrain>());

        MoveNamed(props, "Entrance Stairs", propRoots[0], true);
        MoveNamed(props, "Western Stone Arch", propRoots[4], true);
        MoveNamed(props, "Dungeon Urn A", propRoots[0], true);
        Transform urnB = MoveNamed(props, "Dungeon Urn B", propRoots[1], true);
        Transform barrel = MoveNamed(props, "Dungeon Barrel A", propRoots[2], true);
        SetCell(urnB, grid.transform, 19, 8);
        SetCell(barrel, grid.transform, 31, 8);
        MoveNamed(props, "Broken Supply Crate", propRoots[2], true);
        MoveNamed(props, "Reliquary Wood Pile", propRoots[4], true);
        MoveNamed(props, "Flooded Hall Basin", propRoots[3], true);
        MoveNamed(props, "Boss Chamber Rubble", propRoots[5], true);
        Transform torchWest = MoveNamed(props, "Dungeon Torch West", propRoots[0], true);
        Transform torchCrypt = MoveNamed(props, "Dungeon Torch Lower Crypt", propRoots[1], true);
        SetCell(torchWest, grid.transform, 8, 8);
        SetCell(torchCrypt, grid.transform, 15, 8);
        MoveNamed(props, "Dungeon Torch Water Hall", propRoots[3], true);
        MoveNamed(props, "Dungeon Torch Boss Passage", propRoots[5], true);
        foreach (Transform shimmer in FindAll(props, "Water Shimmer").ToArray()) shimmer.SetParent(propRoots[3], true);
        Transform gate = MoveNamed(props, "North Exit Iron Gate", interactables, true);
        Transform[] spikeTraps = FindAll(props, "Timed Spike Trap").ToArray();
        int[,] spikeCells = { { 15, 16 }, { 21, 16 }, { 15, 20 }, { 22, 20 } };
        for (int i = 0; i < spikeTraps.Length; i++)
        {
            spikeTraps[i].SetParent(propRoots[3], true);
            SetCell(spikeTraps[i], grid.transform, spikeCells[i, 0], spikeCells[i, 1]);
        }
        if (gate == null) throw new InvalidDataException("The boss-gated iron exit gate is missing.");

        GameObject keyPickup = CreateSealKeyPickup(scene, grid.transform, lootRoots[4]);
        CreateSealDoor(scene, grid.transform, interactables, systems, gate);
        for (int i = 0; i < roomRoots.Length; i++)
        {
            Transform trigger = roomRoots[i].Find("Encounter Trigger");
            Level2RoomController controller = trigger.GetComponent<Level2RoomController>();
            GameObject[] actors = enemyRoots[i].GetComponentsInChildren<EnemyBrain>(true).Select(b => b.gameObject).ToArray();
            controller.Configure(roomNames[i], actors);
            foreach (GameObject actor in actors) actor.SetActive(false);
        }

        // Retire leftover swamp decorations that no longer belong in the stone dungeon.
        for (int i = pack.transform.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(pack.transform.GetChild(i).gameObject);
        UnityEngine.Object.DestroyImmediate(pack);
        for (int i = props.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(props.GetChild(i).gameObject);
        UnityEngine.Object.DestroyImmediate(propsObject);

        Level2DungeonDirector director = new GameObject("Level2Director").AddComponent<Level2DungeonDirector>();
        SceneManager.MoveGameObjectToScene(director.gameObject, scene);
        director.transform.SetParent(systems, false);
        ConfigureDirector(director, bossTransform.GetComponent<EnemyBrain>());
        WireDoorAndKey(director, interactables, keyPickup);
        EditorUtility.SetDirty(director);
    }

    private static void CreateRoomTrigger(Scene scene, Transform grid, Transform room, string id, int[] rect, int roomIndex)
    {
        float x = (rect[0] + rect[2] + 1) * 0.5f;
        float y = (rect[1] + rect[3] + 1) * 0.5f;
        GameObject trigger = new GameObject("Encounter Trigger", typeof(BoxCollider2D), typeof(Level2RoomController));
        SceneManager.MoveGameObjectToScene(trigger, scene);
        trigger.transform.SetParent(room, false);
        trigger.transform.position = CellWorld(grid, x, y);
        BoxCollider2D box = trigger.GetComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2((rect[2] - rect[0] + 1) * Cell, (rect[3] - rect[1] + 1) * Cell);
    }

    private static Level2CheckpointRespawn CreateCheckpointManager(Scene scene, Transform systems, Transform initial)
    {
        GameObject managerObject = new GameObject("CheckpointManager");
        SceneManager.MoveGameObjectToScene(managerObject, scene);
        managerObject.transform.SetParent(systems, false);
        Level2CheckpointRespawn manager = managerObject.AddComponent<Level2CheckpointRespawn>();
        SerializedObject data = new SerializedObject(manager);
        data.FindProperty("initialCheckpoint").objectReferenceValue = initial;
        data.ApplyModifiedPropertiesWithoutUndo();
        return manager;
    }

    private static void CreateCheckpoint(Scene scene, Transform grid, Transform parent, Level2CheckpointRespawn manager, string name, int x, int y)
    {
        GameObject marker = new GameObject(name, typeof(BoxCollider2D), typeof(Level2CheckpointTrigger));
        SceneManager.MoveGameObjectToScene(marker, scene);
        marker.transform.SetParent(parent, false);
        marker.transform.position = CellWorld(grid, x, y);
        BoxCollider2D box = marker.GetComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(0.9f, 0.9f);
        var data = new SerializedObject(marker.GetComponent<Level2CheckpointTrigger>());
        data.FindProperty("checkpointManager").objectReferenceValue = manager;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject CreateSealKeyPickup(Scene scene, Transform grid, Transform parent)
    {
        ItemData sealKey = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Game/Data/Items/Generated/I054_Ấn_phong_ấn.asset");
        if (sealKey == null || sealKey.Icon == null) throw new InvalidDataException("The existing I054 seal-key item or icon is missing.");
        GameObject key = new GameObject("Seal Key - Western Reliquary", typeof(SpriteRenderer), typeof(Level2DungeonKeyPickup));
        SceneManager.MoveGameObjectToScene(key, scene);
        key.transform.SetParent(parent, false);
        key.transform.position = CellWorld(grid, 4, 21);
        key.transform.localScale = Vector3.one * 1.2f;
        SpriteRenderer renderer = key.GetComponent<SpriteRenderer>();
        renderer.sprite = sealKey.Icon;
        renderer.sortingLayerName = "Obstacles";
        renderer.sortingOrder = 10;
        var data = new SerializedObject(key.GetComponent<Level2DungeonKeyPickup>());
        data.FindProperty("pickupId").stringValue = "Level02_Dungeon_Redesign/WesternReliquarySealKey";
        data.ApplyModifiedPropertiesWithoutUndo();
        return key;
    }

    private static void CreateSealDoor(Scene scene, Transform grid, Transform parent, Transform systems, Transform northGate)
    {
        GameObject door = new GameObject("Door_ReliquaryKey", typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(Level2DungeonSpriteAnimation), typeof(Level2DungeonSealDoor));
        SceneManager.MoveGameObjectToScene(door, scene);
        door.transform.SetParent(parent, false);
        door.transform.position = CellWorld(grid, 26, 17.5f);
        door.transform.localScale = new Vector3(1.1f, 1.05f, 1f);
        SpriteRenderer renderer = door.GetComponent<SpriteRenderer>();
        renderer.sprite = LoadSprite("Sprites/structure_04.png");
        renderer.sortingLayerName = "Obstacles";
        renderer.sortingOrder = 12;
        BoxCollider2D box = door.GetComponent<BoxCollider2D>();
        box.size = new Vector2(0.9f, 1.85f);
        Sprite[] frames = LoadAnimationFrames("gate_open_strip", 8);
        ConfigureAnimation(door.GetComponent<Level2DungeonSpriteAnimation>(), frames, 10f, false, false);
        var component = door.GetComponent<Level2DungeonSealDoor>();
        var data = new SerializedObject(component);
        data.FindProperty("blockingCollider").objectReferenceValue = box;
        data.FindProperty("openingAnimation").objectReferenceValue = door.GetComponent<Level2DungeonSpriteAnimation>();
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureDirector(Level2DungeonDirector director, EnemyBrain boss)
    {
        SerializedObject data = new SerializedObject(director);
        data.FindProperty("boss").objectReferenceValue = boss;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void WireDoorAndKey(Level2DungeonDirector director, Transform interactables, GameObject key)
    {
        Transform door = interactables.Find("Door_ReliquaryKey");
        if (door != null)
        {
            var data = new SerializedObject(door.GetComponent<Level2DungeonSealDoor>());
            data.FindProperty("director").objectReferenceValue = director;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        if (key != null)
        {
            var data = new SerializedObject(key.GetComponent<Level2DungeonKeyPickup>());
            data.FindProperty("director").objectReferenceValue = director;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void ConfigureExit(Transform exit, EnemyBrain boss)
    {
        Level2NorthDungeonEntrance entrance = exit.GetComponent<Level2NorthDungeonEntrance>();
        if (entrance == null) throw new InvalidDataException("North exit is missing Level2NorthDungeonEntrance.");
        SerializedObject data = new SerializedObject(entrance);
        data.FindProperty("guardedBoss").objectReferenceValue = boss;
        data.FindProperty("returnScene").stringValue = "Gameplay";
        data.FindProperty("dungeonId").stringValue = "spider";
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureBoss(EnemyBrain boss)
    {
        if (boss == null) throw new InvalidDataException("Boss EnemyBrain is missing.");
        SerializedObject data = new SerializedObject(boss);
        SerializedProperty isBoss = data.FindProperty("isBoss");
        SerializedProperty special = data.FindProperty("useBossSpecial");
        if (isBoss != null) isBoss.boolValue = true;
        if (special != null) special.boolValue = true;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void RemoveExtraPlayerHealthBars(Transform player)
    {
        PlayerWorldHealthBar[] bars = player.GetComponentsInChildren<PlayerWorldHealthBar>(true);
        if (bars.Length <= 1) return;
        for (int i = 1; i < bars.Length; i++)
            if (bars[i] != null) UnityEngine.Object.DestroyImmediate(bars[i].gameObject);
    }

    private static Transform MoveNamed(Transform from, string name, Transform to, bool active)
    {
        Transform child = from.Find(name);
        if (child == null) return null;
        child.SetParent(to, true);
        child.gameObject.SetActive(active);
        return child;
    }

    private static IEnumerable<Transform> FindAll(Transform parent, string name)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
            if (parent.GetChild(i).name == name) yield return parent.GetChild(i);
    }

    private static GameObject RequiredRoot(Scene scene, string name)
    {
        GameObject root = scene.GetRootGameObjects().FirstOrDefault(go => go.name == name);
        if (root == null) throw new InvalidDataException("Required root is missing: " + name);
        return root;
    }

    private static Transform CreateGroup(Scene scene, string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, scene);
        if (parent != null) go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static void SetCell(Transform target, Transform grid, int x, int y)
    {
        if (target != null) target.position = CellWorld(grid, x, y);
    }

    private static Vector3 CellWorld(Transform grid, float x, float y)
    {
        return grid.TransformPoint(new Vector3((x + 0.5f) * Cell, (y + 0.5f) * Cell, 0f));
    }

    private static Sprite LoadSprite(string path)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + "/" + path);
        if (sprite == null) throw new InvalidDataException("Dungeon sprite is missing: " + path);
        return sprite;
    }

    private static Sprite[] LoadAnimationFrames(string prefix, int count)
    {
        var frames = new Sprite[count];
        for (int i = 0; i < count; i++)
        {
            string path = ArtRoot + "/AnimationFrames/" + prefix + "_" + i.ToString("00") + ".png";
            frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (frames[i] == null) throw new InvalidDataException("Dungeon animation frame is missing: " + path);
        }
        return frames;
    }

    private static void ConfigureAnimation(Level2DungeonSpriteAnimation animation, Sprite[] frames, float fps, bool loop, bool playOnEnable)
    {
        SerializedObject data = new SerializedObject(animation);
        SerializedProperty array = data.FindProperty("frames");
        array.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
        data.FindProperty("framesPerSecond").floatValue = fps;
        data.FindProperty("loop").boolValue = loop;
        data.FindProperty("playOnEnable").boolValue = playOnEnable;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddBuildScene(string path)
    {
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        if (scenes.Any(s => s.path == path)) return;
        EditorBuildSettings.scenes = scenes.Concat(new[] { new EditorBuildSettingsScene(path, true) }).ToArray();
    }
}
