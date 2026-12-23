#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using DungeonMerchant.Enemies;
using DungeonMerchant.Levels;
using DungeonMerchant.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class Level2V2MapBuilder
{
    const string PackRoot = "Assets/Game/Art/Environments/Level01_Crypt/ImproveMapLv1";

    [MenuItem("Tools/Level 2 V2/Build Crypt Map")]
    public static void BuildMapFromLayout()
    {
        // Inclusive [left, top, right, bottom], in image coordinates (Y down).
        // JsonUtility cannot deserialize jagged arrays.
        var layout = Newtonsoft.Json.JsonConvert.DeserializeObject<MapLayout>(
            File.ReadAllText("Assets/Game/Art/Environments/Level02_CryptV2/map_layout.json"));
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        // This build clears every tile, so it must never run over a map that is painted by hand.
        if (System.Array.Exists(scene.GetRootGameObjects(), g => g.name == "MAP_CANVAS"))
            throw new System.InvalidOperationException("This map is painted by hand under MAP_CANVAS. " +
                "Use Tools/Improve Map/Tile Palette instead; rebuilding from JSON would erase the painted tiles.");
        var gridGO = System.Array.Find(scene.GetRootGameObjects(), g => g.name == "Dungeon Grid");
        if (gridGO == null) throw new System.InvalidOperationException("Active scene needs Dungeon Grid.");
        var sprites = new Dictionary<string, Sprite>();
        LoadAllSprites(sprites);
        foreach (var p in layout.placements)
            if (!sprites.ContainsKey(p.sprite)) throw new System.InvalidOperationException("Missing sprite: " + p.sprite);
        var ground = gridGO.transform.Find("Ground").GetComponent<Tilemap>();
        var walls = gridGO.transform.Find("Walls").GetComponent<Tilemap>();
        var props = gridGO.transform.Find("Props");
        Undo.RegisterFullObjectHierarchyUndo(gridGO, "Repair crypt layout");
        ground.ClearAllTiles();
        walls.ClearAllTiles();
        var floor = new HashSet<Vector2Int>();
        foreach (var rect in layout.floorRects)
            for (int x = rect[0]; x <= rect[2]; x++)
                for (int y = rect[1]; y <= rect[3]; y++) floor.Add(new Vector2Int(x, y));
        var tiles = new Dictionary<string, Tile>();
        foreach (var cell in floor)
        {
            int variation = (cell.x * 73 + cell.y * 37) % 23;
            string name = ((cell.x + cell.y) % 2 == 0) ? "Floor_Stone_A" : "Floor_Dark_A";
            if (variation == 0) name = "Floor_Cracked_A";
            else if (variation == 1) name = "Floor_Mossy_A";
            ground.SetTile(new Vector3Int(cell.x, -cell.y - 1, 0), StoredTile(name, sprites, tiles));
        }
        var shell = new HashSet<Vector2Int>();
        foreach (var cell in floor)
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -2; dy <= 2; dy++)
                {
                    var next = cell + new Vector2Int(dx, dy);
                    if (!floor.Contains(next)) shell.Add(next);
                }
        foreach (var cell in shell)
        {
            string name = "Wall_Fill_A";
            if (floor.Contains(cell + Vector2Int.down)) name = "Wall_S_Cap";
            else if (floor.Contains(cell + Vector2Int.down * 2)) name = "Wall_S_Face";
            else if (floor.Contains(cell + Vector2Int.up)) name = "Wall_N_Face";
            else if (floor.Contains(cell + Vector2Int.up * 2)) name = "Wall_N_Cap";
            else if (floor.Contains(cell + Vector2Int.right)) name = "Wall_W_Cap";
            else if (floor.Contains(cell + Vector2Int.left)) name = "Wall_E_Cap";
            walls.SetTile(new Vector3Int(cell.x, -cell.y - 1, 0), StoredTile(name, sprites, tiles));
        }
        var existing = new Dictionary<string, Queue<GameObject>>();
        var obsoleteProps = new List<GameObject>();
        foreach (Transform child in props)
        {
            if (child.name.StartsWith("OldL2_Urn_") || child.name == "OldL2_Barrel_Broken")
            {
                obsoleteProps.Add(child.gameObject);
                continue;
            }
            if (!existing.ContainsKey(child.name)) existing[child.name] = new Queue<GameObject>();
            existing[child.name].Enqueue(child.gameObject);
        }
        foreach (GameObject obsolete in obsoleteProps)
            if (obsolete != null) Undo.DestroyObjectImmediate(obsolete);
        foreach (var p in layout.placements)
        {
            var sprite = sprites[p.sprite];
            if (p.kind == "ground" && sprite.rect.width == 32 && sprite.rect.height == 32)
            {
                ground.SetTile(new Vector3Int(p.col, -p.row - 1, 0), StoredTile(p.sprite, sprites, tiles));
                continue;
            }
            GameObject go;
            Queue<GameObject> queue;
            if (existing.TryGetValue(p.sprite, out queue) && queue.Count > 0) go = queue.Dequeue();
            else
            {
                go = new GameObject(p.sprite);
                Undo.RegisterCreatedObjectUndo(go, "Create layout detail");
                go.transform.SetParent(props, false);
            }
            var sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            // Layout positions are top-left sprite coordinates.
            go.transform.localPosition = new Vector3(p.col + sprite.pivot.x / sprite.pixelsPerUnit,
                -p.row - (sprite.rect.height - sprite.pivot.y) / sprite.pixelsPerUnit, 0);
            ScaleForPlayer(go, sprite, p.sprite);
            if (!IsEnemySprite(p.sprite) && !IsDungeonDoor(p.sprite))
                go.transform.localScale *= 2f;
            sr.sortingOrder = p.kind == "ground" ? 2 : 10 + p.row * 10;
            if (p.kind == "object") CryptDecorationPhysics.Configure(sr);
            var sortGroup = go.GetComponent<UnityEngine.Rendering.SortingGroup>();
            if (sortGroup == null) sortGroup = Undo.AddComponent<UnityEngine.Rendering.SortingGroup>(go);
            var depthSort = go.GetComponent<DungeonMerchant.World.CryptDepthSorting>();
            if (depthSort == null) depthSort = Undo.AddComponent<DungeonMerchant.World.CryptDepthSorting>(go);
            depthSort.RefreshOrder();
            ConfigureAssetPhysics(go, sr, p.sprite);
            ConfigurePickupBehavior(go, p.sprite, p.kind, sprites);
            if (IsEnemySprite(p.sprite)) ConfigureEnemy(go, sr, p.sprite);
        }
        foreach (var entry in existing)
            if (System.Array.Exists(layout.placements, p => p.sprite == entry.Key))
                while (entry.Value.Count > 0) Undo.DestroyObjectImmediate(entry.Value.Dequeue());
        ConfigureBossExit(props);
        ground.CompressBounds();
        walls.CompressBounds();
        CryptStairBuilder.Apply();
        var brownMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Environments/Level02_CryptV2/MT Crypt Floor Brown.mat");

        var stairDetails = gridGO.transform.Find("Stair Details");
        if (stairDetails != null)
            foreach (var stairRenderer in stairDetails.GetComponentsInChildren<SpriteRenderer>(true))
            {
                var color = stairRenderer.color;
                stairRenderer.color = new Color(color.r * 1.34f, color.g * 0.9f, color.b * 0.55f, color.a);
            }
        CryptFloorAppearance.Apply();
        Level2V2HudBuilder.Build(scene);
        if (brownMaterial != null) ground.GetComponent<TilemapRenderer>().sharedMaterial = brownMaterial;
        EditorUtility.SetDirty(ground);
        EditorUtility.SetDirty(walls);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Crypt rebuilt: {floor.Count} floor cells, {shell.Count} wall cells, {layout.placements.Length} placements.");
    }

    static bool IsEnemySprite(string spriteName)
    {
        return spriteName == "goblin_spearman" || spriteName == "skeleton_warrior" ||
            spriteName == "slime" || spriteName == "orc_boss";
    }

    static bool IsDungeonDoor(string spriteName)
    {
        string name = spriteName.ToLowerInvariant();
        return name.Contains("door") || name.Contains("portal") || name.Contains("entrance") ||
            name.Contains("exit") || name.Contains("gate");
    }

    static void ScaleForPlayer(GameObject go, Sprite sprite, string spriteName)
    {
        // Props sit under the 2x level grid. Size them against the Level 1 player,
        // whose world-space sprite height is about 1.06 units.
        if (spriteName == "orc_boss") return; // Keep the boss's established scale.
        float targetWorldHeight = 1.05f;
        if (IsEnemySprite(spriteName)) targetWorldHeight = 2.12f;
        else if (spriteName == "Altar_Ancient") targetWorldHeight = 1.0f;
        else if (spriteName.StartsWith("Chest_")) targetWorldHeight = 0.85f;
        else if (spriteName == "Portal_Arch_Blue_0") targetWorldHeight = 2.15f;
        else if (spriteName == "Door_N_Iron") targetWorldHeight = 2.0f;
        else if (spriteName == "key" || spriteName == "gold_coins" || spriteName == "potion_red" ||
                 spriteName == "potion_blue" || spriteName == "sword" || spriteName == "shield") targetWorldHeight = 0.72f;
        else if (spriteName.StartsWith("torch_wall_")) targetWorldHeight = 0.9f;
        float parentScale = Mathf.Max(0.01f, go.transform.parent != null ? go.transform.parent.lossyScale.y : 1f);
        float uniform = targetWorldHeight / Mathf.Max(0.01f, sprite.bounds.size.y * parentScale);
        go.transform.localScale = spriteName == "Door_N_Iron"
            ? new Vector3(uniform * 2.6f, uniform, 1f)
            : Vector3.one * uniform;
    }

    static void ConfigureEnemy(GameObject go, SpriteRenderer renderer, string spriteName)
    {
        var animator = go.GetComponent<EnemySpriteAnimator>();
        if (animator == null) animator = Undo.AddComponent<EnemySpriteAnimator>(go);
        var animationData = new SerializedObject(animator);
        string[] directions = { "Down", "Up", "Side" };
        string[] states = { "idle", "walk", "attack", "hurt", "special", "death" };
        foreach (string state in states)
            foreach (string direction in directions)
            {
                var frames = animationData.FindProperty(state + direction);
                frames.arraySize = 1;
                frames.GetArrayElementAtIndex(0).objectReferenceValue = renderer.sprite;
            }
        animationData.ApplyModifiedPropertiesWithoutUndo();

        var body = go.GetComponent<Rigidbody2D>();
        if (body == null) body = Undo.AddComponent<Rigidbody2D>(go);
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var brain = go.GetComponent<EnemyBrain>();
        if (brain == null) brain = Undo.AddComponent<EnemyBrain>(go);
        if (go.GetComponent<Level2V2SpecialAttacks>() == null)
            Undo.AddComponent<Level2V2SpecialAttacks>(go);
        var data = new SerializedObject(brain);
        bool boss = spriteName == "orc_boss";
        data.FindProperty("enemyId").stringValue = spriteName;
        data.FindProperty("isBoss").boolValue = boss;
        // The V2 ability component supplies visible, dodgeable specials for all enemy types.
        data.FindProperty("useBossSpecial").boolValue = false;
        data.FindProperty("maxHealth").intValue = boss ? 120 : spriteName == "skeleton_warrior" ? 38 : 30;
        data.FindProperty("damage").intValue = boss ? 18 : spriteName == "goblin_spearman" ? 8 : 6;
        data.FindProperty("defense").intValue = boss ? 4 : spriteName == "skeleton_warrior" ? 1 : 0;
        data.FindProperty("experienceReward").intValue = boss ? 250 : 28;
        data.FindProperty("goldReward").intValue = boss ? 80 : 8;
        data.FindProperty("goldRewardMax").intValue = boss ? 120 : 14;
        data.FindProperty("moveSpeed").floatValue = boss ? 1.0f : spriteName == "slime" ? 1.05f : 1.35f;
        data.FindProperty("detectionRadius").floatValue = boss ? 9f : 5f;
        data.FindProperty("attackRadius").floatValue = boss ? 1.65f : 1.0f;
        data.FindProperty("attackCooldown").floatValue = boss ? 1.6f : 1.5f;
        data.FindProperty("patrolRadius").floatValue = boss ? 0.6f : 1.1f;
        data.FindProperty("leashRadius").floatValue = boss ? 10f : 6f;
        data.FindProperty("attackType").enumValueIndex = 0;
        data.FindProperty("specialRadius").floatValue = 3.2f;
        data.FindProperty("specialCooldown").floatValue = 11f;
        data.ApplyModifiedPropertiesWithoutUndo();

        var aura = go.transform.Find("Soul Aura");
        if (aura == null)
        {
            var auraObject = new GameObject("Soul Aura", typeof(ParticleSystem));
            Undo.RegisterCreatedObjectUndo(auraObject, "Add enemy aura effect");
            auraObject.transform.SetParent(go.transform, false);
            auraObject.transform.localPosition = new Vector3(0f, 0f, 0.1f);
            aura = auraObject.transform;
        }
        var particles = aura.GetComponent<ParticleSystem>();
        var main = particles.main;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = boss ? 1.15f : 0.8f;
        main.startSpeed = boss ? 0.32f : 0.20f;
        main.startSize = boss ? 0.18f : 0.11f;
        main.startColor = boss ? new Color(0.95f, 0.32f, 0.12f, 0.75f) :
            spriteName == "slime" ? new Color(0.34f, 1f, 0.40f, 0.72f) : new Color(0.50f, 0.83f, 1f, 0.72f);
        main.maxParticles = boss ? 40 : 18;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var emission = particles.emission;
        emission.rateOverTime = boss ? 18f : 8f;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = boss ? 0.8f : 0.34f;
        var color = particles.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(main.startColor.color, 0f), new GradientColorKey(main.startColor.color, 1f) },
            new[] { new GradientAlphaKey(0.65f, 0f), new GradientAlphaKey(0f, 1f) });
        color.color = gradient;
        var particleRenderer = aura.GetComponent<ParticleSystemRenderer>();
        particleRenderer.sortingOrder = renderer.sortingOrder + 1;
        EditorUtility.SetDirty(go);
    }

    static void ConfigureBossExit(Transform props)
    {
        Transform door = null, boss = null;
        foreach (Transform child in props)
        {
            if (child.name == "Door_N_Iron") door = child;
            else if (child.name == "orc_boss") boss = child;
        }
        if (door == null || boss == null) return;
        // Center the gate in the three-cell escape corridor.
        door.localPosition += Vector3.right;
        var blocker = door.GetComponent<BoxCollider2D>();
        if (blocker == null) blocker = Undo.AddComponent<BoxCollider2D>(door.gameObject);
        // Span the full three-cell exit corridor so the player cannot walk around it.
        blocker.isTrigger = false;
        blocker.size = new Vector2(2.85f, 0.4f);
        blocker.offset = new Vector2(0f, 0.5f);
        var gate = door.GetComponent<Level2DungeonBossGate>();
        if (gate == null) gate = Undo.AddComponent<Level2DungeonBossGate>(door.gameObject);
        gate.Configure(boss.GetComponent<EnemyBrain>(), null, blocker);
    }

    static void ConfigureAssetPhysics(GameObject go, SpriteRenderer renderer, string spriteName)
    {
        Vector2 artSize = renderer.sprite.bounds.size;
        bool enemy = spriteName == "goblin_spearman" || spriteName == "skeleton_warrior" ||
            spriteName == "slime" || spriteName == "orc_boss";
        bool pickup = spriteName == "key" || spriteName == "gold_coins" || spriteName == "potion_red" ||
            spriteName == "potion_blue" || spriteName == "sword" || spriteName == "shield";
        if (pickup)
        {
            var trigger = go.GetComponent<CircleCollider2D>();
            if (trigger == null) trigger = Undo.AddComponent<CircleCollider2D>(go);
            trigger.isTrigger = true;
            trigger.radius = 0.22f;
            trigger.offset = Vector2.zero;
            return;
        }
        if (enemy)
        {
            var capsule = go.GetComponent<CapsuleCollider2D>();
            if (capsule == null) capsule = Undo.AddComponent<CapsuleCollider2D>(go);
            capsule.direction = CapsuleDirection2D.Vertical;
            capsule.isTrigger = false;
            capsule.size = new Vector2(Mathf.Clamp(artSize.x * 0.40f, 0.35f, 1.1f), Mathf.Clamp(artSize.y * 0.58f, 0.55f, 1.7f));
            capsule.offset = new Vector2(0f, -artSize.y * 0.21f);
            return;
        }
        bool chest = spriteName == "chest" || spriteName.StartsWith("Chest_");
        bool altar = spriteName == "Altar_Ancient";
        if (spriteName.StartsWith("brazier_") || chest || altar || spriteName == "Door_N_Iron")
        {
            var box = go.GetComponent<BoxCollider2D>();
            if (box == null) box = Undo.AddComponent<BoxCollider2D>(go);
            box.isTrigger = false;
            if (chest)
            {
                box.size = new Vector2(artSize.x * 0.78f, artSize.y * 0.36f);
                box.offset = new Vector2(0f, -artSize.y * 0.28f);
            }
            else if (altar)
            {
                box.size = new Vector2(artSize.x * 0.52f, artSize.y * 0.24f);
                box.offset = new Vector2(0f, -artSize.y * 0.32f);
            }
            else if (spriteName.StartsWith("brazier_"))
            {
                box.size = new Vector2(Mathf.Min(artSize.x * 0.56f, 0.95f), Mathf.Min(artSize.y * 0.24f, 0.52f));
                box.offset = new Vector2(0f, -artSize.y * 0.32f);
            }
            else
            {
                box.size = new Vector2(artSize.x * 0.9f, artSize.y * 0.34f);
                box.offset = new Vector2(0f, -artSize.y * 0.28f);
            }
        }
    }

    static void ConfigurePickupBehavior(GameObject go, string spriteName, string placementKind, Dictionary<string, Sprite> sprites)
    {
        if (spriteName == "chest" || spriteName.StartsWith("Chest_"))
        {
            var chest = go.GetComponent<Level2V2TreasureChest>();
            if (chest == null) chest = Undo.AddComponent<Level2V2TreasureChest>(go);
            if (placementKind == "supply-cache")
                chest.Configure(GetSprite("Chest_Iron_Open", sprites), "Level2V2/WestSupplyCache", 3f, 1, 1, 20, 0);
            else
                chest.Configure(GetSprite("Chest_Gold_Open", sprites), 3f);
            EditorUtility.SetDirty(chest);
            return;
        }
        if (spriteName == "Altar_Ancient")
        {
            var altar = go.GetComponent<Level2V2HealingAltar>();
            if (altar == null) altar = Undo.AddComponent<Level2V2HealingAltar>(go);
            EditorUtility.SetDirty(altar);
            return;
        }
        string itemId = null;
        int quantity = 1;
        if (spriteName == "gold_coins") { itemId = PlayerInventory.GoldItemId; quantity = 25; }
        else if (spriteName == "potion_red") itemId = "I127";
        else if (spriteName == "potion_blue") itemId = "I130";
        else if (spriteName == "sword") itemId = "I111";
        // The shield (I150) was removed from the game; its map sprite stays decorative.

        if (spriteName == "key")
        {
            var pickup = go.GetComponent<Level2DungeonKeyPickup>();
            if (pickup == null) pickup = Undo.AddComponent<Level2DungeonKeyPickup>(go);
            pickup.Configure(null, "Level2V2/CryptSealKey");
            EditorUtility.SetDirty(pickup);
            return;
        }

        if (string.IsNullOrEmpty(itemId)) return;
        var itemPickup = go.GetComponent<DaCatItemPickup>();
        if (itemPickup == null) itemPickup = Undo.AddComponent<DaCatItemPickup>(go);
        itemPickup.Configure(itemId, quantity, spriteName == "sword" || spriteName == "shield" ? 1.7f : 1.15f);
        EditorUtility.SetDirty(itemPickup);
    }
    static Tile StoredTile(string name, Dictionary<string, Sprite> sprites, Dictionary<string, Tile> cache)
    {
        Tile tile;
        if (cache.TryGetValue(name, out tile)) return tile;
        string folder = PackRoot + "/Unity/Tiles";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(PackRoot + "/Unity", "Tiles");
        string path = folder + "/" + name + ".asset";
        tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, path);
        }
        tile.sprite = sprites[name];
        tile.colliderType = name.StartsWith("Wall_") ? Tile.ColliderType.Grid : Tile.ColliderType.None;
        EditorUtility.SetDirty(tile);
        cache[name] = tile;
        return tile;
    }

    static void LoadAllSprites(Dictionary<string, Sprite> cache)
    {
        string root = "Assets/Game/Art/Environments/Level01_Crypt/ImproveMapLv1";
        var pngs = Directory.GetFiles(root, "*.png", SearchOption.AllDirectories);
        foreach (var pngPath in pngs)
        {
            if (pngPath.EndsWith("_meta.png")) continue;
            var assets = AssetDatabase.LoadAllAssetsAtPath(pngPath);
            foreach (var a in assets)
            {
                var sp = a as Sprite;
                if (sp != null && !cache.ContainsKey(sp.name))
                    cache[sp.name] = sp;
            }
        }
        string importedRoot = "Assets/Game/Art/Environments/Level02_CryptV2/ImportedSprites";
        if (Directory.Exists(importedRoot))
            foreach (var pngPath in Directory.GetFiles(importedRoot, "*.png", SearchOption.AllDirectories))
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(pngPath))
                {
                    var sprite = asset as Sprite;
                    if (sprite != null && !cache.ContainsKey(sprite.name)) cache[sprite.name] = sprite;
                }        Debug.Log($"Loaded {cache.Count} sprites into cache");
    }

    static Sprite GetSprite(string name, Dictionary<string, Sprite> cache)
    {
        if (cache.TryGetValue(name, out var s)) return s;
        return null;
    }

    static Tile CreateTile(Sprite sprite)
    {
        var tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = sprite;
        return tile;
    }

    static void CreatePropGameObject(string spriteName, Sprite sprite, Vector3Int cellPos, GameObject parent)
    {
        var go = new GameObject(spriteName);
        if (parent != null) go.transform.SetParent(parent.transform);
        var gridGO = GameObject.Find("Dungeon Grid");
        if (gridGO != null)
        {
            var grid = gridGO.GetComponent<Grid>();
            go.transform.position = grid.CellToWorld(cellPos);
        }
        else
        {
            go.transform.position = new Vector3(cellPos.x, cellPos.y, 0);
        }
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 2;
    }

    [System.Serializable] class SpriteData { public string name; public int x, y, w, h; }
    [System.Serializable] class SheetData { public string sheet; public int cellSize, width, height; public List<SpriteData> sprites; }

    [System.Serializable] class MapLayout
    {
        public int[] grid;
        public int tile;
        public int[][] floorRects;
        public Placement[] placements;
    }

    [System.Serializable] class Placement
    {
        public string kind;
        public string sprite;
        public int col;
        public int row;
    }
}
#endif
