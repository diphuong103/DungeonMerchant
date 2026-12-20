using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using DungeonMerchant.Enemies;
using DungeonMerchant.Levels;
using DungeonMerchant.Player;

public static class DaCatLevel2PackSetup
{
    private const string Pack = "Assets/Game/Art/Environments/Level02_SwampRuins/DaCatPack";
    private const string Anims = Pack + "/Animations";
    private const string Prefabs = "Assets/Game/Prefabs/Level02_DaCat";
    private const string MonsterDataPath = "Assets/Game/Data/Levels/DaCatMonsters.json";
    private const string ItemDatabasePath = "Assets/Game/Data/Items/ItemDatabase.asset";
    private const string ScenePath = "Assets/Game/Scenes/Gameplay/Level 2.unity";
    private const string BehemothSheet = "Assets/Game/Art/Enemies/BogBehemoth/boss_sheet.png";
    private const string BehemothPrefab = "Assets/Game/Prefabs/Enemies/Outdoor/autumn_spore_king.prefab";
    private const string RootName = "Level2_DaCat_Pack";
    // The supplied map is 1,345 px wide and renders at 26.9 Unity units (source PPU 100, map scale 2).
    private const float SourcePixelsPerUnityUnit = 50f;

    [Serializable] private sealed class MonsterDefinition
    {
        public string name;
        public string tier;
        public string[] sprites;
        public MonsterViews views;
        public MonsterStats stats;
        public MonsterAi ai;
        public MonsterAbility[] abilities;
        public MonsterDrop[] drops;
        public int xp;
        public MonsterGold gold;
    }
    [Serializable] private sealed class MonsterViews { public int down, left, right, up; }
    [Serializable] private sealed class MonsterStats
    {
        public int hp, damage, defense, speed, aggroRange, attackRange;
        public float attackCooldown;
    }
    [Serializable] private sealed class MonsterAi
    {
        public string type, idle;
        public int wakeRange, leashRange, fleeBelowHpPct;
    }
    [Serializable] private sealed class MonsterAbility
    {
        public string id, kind;
        public float hpBelowPct, damageReduction, speedMultiplier;
        public float radius, duration, cooldown;
        public int damage;
        public MonsterAbilityEffect effect;
    }
    [Serializable] private sealed class MonsterAbilityEffect { public string status; public int dps; public float duration; }
    [Serializable] private sealed class MonsterDrop
    {
        public string itemId, itemName;
        public float chance;
        public int min, max;
    }
    [Serializable] private sealed class MonsterGold
    {
        public string itemId;
        public int min, max;
    }

    [MenuItem("Dungeon Merchant/Levels/Import DaCat Pack into Sample Level 2")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before importing the DaCat Level 2 assets.");
        if (SceneManager.GetActiveScene().path != ScenePath) throw new InvalidOperationException("Open the Level 2 scene 'Assets/Game/Scenes/Gameplay/Level 2.unity' before running this setup.");
        EnsureFolder(Anims); EnsureFolder(Prefabs);
        ImportSprites();
        ImportBehemothSheet();
        Dictionary<string, MonsterDefinition> definitions = ReadMonsterDefinitions();
        ItemDatabase items = Required<ItemDatabase>(ItemDatabasePath);

        Scene scene = SceneManager.GetActiveScene();
        GameObject player = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Player");
        if (player == null) throw new InvalidOperationException("The Level 2 sample scene has no Player object.");
        GameObject playerSpawn = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "PlayerSpawn");
        if (playerSpawn == null) throw new InvalidOperationException("The Level 2 sample scene has no PlayerSpawn checkpoint.");
        if (playerSpawn.GetComponent<Level2CheckpointRespawn>() == null)
            playerSpawn.AddComponent<Level2CheckpointRespawn>();
        var playerController = player.GetComponent<Cainos.PixelArtTopDown_Basic.TopDownCharacterController>();
        var playerRenderer = player.GetComponent<SpriteRenderer>();
        if (playerController == null || playerRenderer == null) throw new InvalidOperationException("Player requires TopDownCharacterController and SpriteRenderer.");
        PlayerWeaponVisualDatabase heroDatabase = Required<PlayerWeaponVisualDatabase>("Assets/Game/Resources/PlayerWeaponVisualDatabase.asset");
        var playerData = new SerializedObject(playerController);
        playerData.FindProperty("visualDatabase").objectReferenceValue = heroDatabase;
        playerData.ApplyModifiedPropertiesWithoutUndo();
        playerRenderer.sprite = heroDatabase.baseIdle != null && heroDatabase.baseIdle.Length > 0 ? heroDatabase.baseIdle[0] : playerRenderer.sprite;
        playerRenderer.spriteSortPoint = SpriteSortPoint.Pivot;
        EditorUtility.SetDirty(playerController); EditorUtility.SetDirty(playerRenderer);
        AddWorldHealthBar(player.transform, 0.72f, 0.76f, true);

        string[] monsterIds = { "mushroom_monster", "toad_monster", "muck_elemental", "leech_small" };
        string[] displayNames = { "Mushroom Critter", "Bog Toad", "Muck Elemental", "Water Leech" };
        Vector3[] positions = { new Vector3(11.35f, 4.85f, 0f), new Vector3(12.2f, -3.45f, 0f), new Vector3(-12.0f, -3.4f, 0f), new Vector3(-12.3f, 3.1f, 0f) };
        float[] scales = { 2.0f, 1.45f, 1.55f, 2.1f };
        GameObject oldRoot = scene.GetRootGameObjects().FirstOrDefault(go => go.name == RootName);
        if (oldRoot != null) UnityEngine.Object.DestroyImmediate(oldRoot);
        GameObject root = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(root, scene);

        foreach (string id in monsterIds)
        {
            if (!definitions.TryGetValue(id, out MonsterDefinition definition)) throw new InvalidDataException("Monster definition not found: " + id);
            if (definition.sprites == null || definition.sprites.Length != 4 || definition.views == null)
                throw new InvalidDataException("Expected four directional views for " + id + ".");
            Sprite[] views = definition.sprites.Select(name => Required<Sprite>(Pack + "/khong_ve_vao_map/quai/" + name + ".png")).ToArray();
            GameObject prefab = CreateMonsterPrefab("DaCat_" + id, views, definition, id, items);
            int i = Array.IndexOf(monsterIds, id);
            Place(prefab, displayNames[i], positions[i], scales[i], root.transform, scene);
        }

        EnemyBrain boss = PlaceBehemoth(root.transform, scene, items);

        DeleteLegacyDirectionalAnimationClips(monsterIds);
        AddProp(root.transform, scene, "treasure", "khong_ve_vao_map/ruong/chest_closed.png", new Vector3(3.0f, -0.3f, 0f), 0.78f, 12);
        AddProp(root.transform, scene, "ancient_stone", "khong_ve_vao_map/vat_pham/rune_stone.png", new Vector3(-1.2f, 2.2f, 0f), 0.48f, 11);
        AddProp(root.transform, scene, "plant_01", "trong_map/trang_tri/plant_01.png", new Vector3(-10.6f, 3.0f, 0f), 0.85f, 10);
        AddProp(root.transform, scene, "plant_04", "trong_map/trang_tri/plant_04.png", new Vector3(10.8f, 3.0f, 0f), 0.85f, 10);
        AddProp(root.transform, scene, "rock_02", "trong_map/trang_tri/rock_02.png", new Vector3(-8.2f, -2.8f, 0f), 0.72f, 10);
        AddProp(root.transform, scene, "rock_04", "trong_map/trang_tri/rock_04.png", new Vector3(8.2f, -2.5f, 0f), 0.72f, 10);
        AddProp(root.transform, scene, "mushroom_glow_02", "trong_map/trang_tri/mushroom_glow_02.png", new Vector3(-6.5f, 1.4f, 0f), 0.62f, 11);
        AddProp(root.transform, scene, "mushroom_glow_05", "trong_map/trang_tri/mushroom_glow_05.png", new Vector3(7.2f, 0.3f, 0f), 0.62f, 11);
        AddItemPickup(root.transform, scene, "Health Potion - Camp", "I127", 1,
            "khong_ve_vao_map/vat_pham/potion_health.png", new Vector3(7.0f, -1.55f, 0f), 0.42f);
        AddItemPickup(root.transform, scene, "Mana Potion - Shrine", "I130", 1,
            "khong_ve_vao_map/vat_pham/potion_mana.png", new Vector3(-2.05f, 1.9f, 0f), 0.42f);
        AddItemPickup(root.transform, scene, "Gold - Treasure", PlayerInventory.GoldItemId, 14,
            "khong_ve_vao_map/vat_pham/coins_stack.png", new Vector3(3.7f, -0.9f, 0f), 0.48f);
        var northEntrance = new GameObject("North Cliff Dungeon Entrance");
        SceneManager.MoveGameObjectToScene(northEntrance, scene);
        northEntrance.transform.SetParent(root.transform, false);
        northEntrance.transform.position = new Vector3(0f, 5.25f, 0f);
        northEntrance.name = "North Cliff Exit - Locked Until Boss Defeated";
        northEntrance.AddComponent<Level2NorthDungeonEntrance>().ConfigureBossExit(boss, "Gameplay", "spider");

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save Level 2 sample scene.");
        AssetDatabase.SaveAssets();
        Debug.Log("[DaCat Level 2] Imported the Bog Behemoth before the northern exit; the exit unlocks on boss death and boss drops are wired through ItemDatabase.");
    }

    private static EnemyBrain PlaceBehemoth(Transform parent, Scene scene, ItemDatabase items)
    {
        GameObject prefab = Required<GameObject>(BehemothPrefab);
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        go.name = "Cự Thần Đầm Lầy - North Exit Guard";
        go.transform.SetParent(parent, true);
        go.transform.position = new Vector3(0f, 1.55f, 0f);
        go.transform.localScale = Vector3.one * .72f;

        Sprite[] idle = LoadBehemothFrames("idle");
        Sprite[] cast = LoadBehemothFrames("cast");
        Sprite[] slam = LoadBehemothFrames("slam");
        SpriteRenderer renderer = go.GetComponent<SpriteRenderer>();
        if (renderer != null) { renderer.sprite = idle[0]; renderer.spriteSortPoint = SpriteSortPoint.Pivot; renderer.sortingLayerName = "Obstacles"; renderer.sortingOrder = 10; }
        var animator = go.GetComponent<EnemySpriteAnimator>();
        if (animator != null)
        {
            var animation = new SerializedObject(animator);
            foreach (string state in new[] { "idle", "walk" }) SetAnimatedFrames(animation, state, idle);
            foreach (string state in new[] { "attack", "death" }) SetAnimatedFrames(animation, state, slam);
            foreach (string state in new[] { "special", "hurt" }) SetAnimatedFrames(animation, state, cast);
            animation.FindProperty("idleFps").floatValue = 8f;
            animation.FindProperty("walkFps").floatValue = 8f;
            animation.FindProperty("attackFps").floatValue = 10f;
            animation.FindProperty("specialFps").floatValue = 8f;
            animation.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        }
        if (renderer != null) PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);

        EnemyBrain brain = go.GetComponent<EnemyBrain>();
        var data = new SerializedObject(brain);
        data.FindProperty("enemyId").stringValue = "bog_behemoth";
        data.FindProperty("isBoss").boolValue = true;
        data.FindProperty("useBossSpecial").boolValue = true;
        data.FindProperty("maxHealth").intValue = 650;
        data.FindProperty("damage").intValue = 18;
        data.FindProperty("defense").intValue = 26;
        data.FindProperty("moveSpeed").floatValue = 1.65f;
        data.FindProperty("detectionRadius").floatValue = 9f;
        data.FindProperty("attackRadius").floatValue = 1.8f;
        data.FindProperty("attackCooldown").floatValue = 1.6f;
        data.FindProperty("patrolRadius").floatValue = .4f;
        data.FindProperty("specialCooldown").floatValue = 12f;
        data.FindProperty("specialRadius").floatValue = 2.8f;
        data.FindProperty("specialTelegraphDuration").floatValue = 1.2f;
        GameObject warningPrefab = Required<GameObject>("Assets/Game/Prefabs/Level02_DaCat/PF_L2_BossSpecialTelegraph.prefab");
        AnimatedSpriteEffect warningVfx = warningPrefab.GetComponent<AnimatedSpriteEffect>();
        data.FindProperty("telegraphEffectPrefab").objectReferenceValue = warningVfx;
        data.FindProperty("blastEffectPrefab").objectReferenceValue = warningVfx;
        data.FindProperty("startsIdle").boolValue = true;
        data.FindProperty("experienceReward").intValue = 500;
        data.FindProperty("goldReward").intValue = 100;
        data.FindProperty("goldRewardMax").intValue = 125;
        List<MonsterDrop> drops = new List<MonsterDrop>
        {
            new MonsterDrop { itemId = "I058", chance = 1f, min = 1, max = 1 },
            new MonsterDrop { itemId = "I104", chance = 1f, min = 3, max = 5 },
            new MonsterDrop { itemId = "I108", chance = .8f, min = 2, max = 3 }
        }.Where(drop => items.TryGet(drop.itemId, out _)).ToList();
        SerializedProperty itemDrops = data.FindProperty("itemDrops");
        itemDrops.arraySize = drops.Count;
        for (int i = 0; i < drops.Count; i++)
        {
            SerializedProperty drop = itemDrops.GetArrayElementAtIndex(i);
            drop.FindPropertyRelative("itemId").stringValue = drops[i].itemId;
            drop.FindPropertyRelative("chance").floatValue = drops[i].chance;
            drop.FindPropertyRelative("minAmount").intValue = drops[i].min;
            drop.FindPropertyRelative("maxAmount").intValue = drops[i].max;
        }
        data.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.RecordPrefabInstancePropertyModifications(brain);
        EditorUtility.SetDirty(go);
        return brain;
    }

    private static void SetAnimatedFrames(SerializedObject data, string state, Sprite[] frames)
    {
        foreach (string direction in new[] { "Down", "Up", "Side", "Left" })
        {
            SerializedProperty property = data.FindProperty(state + direction);
            property.arraySize = frames.Length;
            for (int i = 0; i < frames.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
        }
    }

    private static Sprite[] LoadBehemothFrames(string row)
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(BehemothSheet);
        Sprite[] frames = new Sprite[8];
        for (int i = 0; i < frames.Length; i++)
            frames[i] = assets.OfType<Sprite>().FirstOrDefault(sprite => sprite.name == row + "_" + i);
        if (frames.Any(sprite => sprite == null)) throw new InvalidDataException("Bog Behemoth sprite row is missing: " + row);
        return frames;
    }

    private static void ImportBehemothSheet()
    {
        if (!File.Exists(BehemothSheet)) throw new FileNotFoundException("Bog Behemoth sprite sheet is missing.", BehemothSheet);
        AssetDatabase.ImportAsset(BehemothSheet, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(BehemothSheet) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Could not configure Bog Behemoth sprite sheet.");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 100f;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        SpriteRect[] rects = new SpriteRect[24];
        string[] rows = { "idle", "cast", "slam" };
        for (int y = 0; y < rows.Length; y++)
        for (int x = 0; x < 8; x++)
            rects[y * 8 + x] = new SpriteRect
            {
                name = rows[y] + "_" + x,
                rect = new Rect(x * 446, 1284 - (y + 1) * 428, 446, 428),
                alignment = SpriteAlignment.BottomCenter,
                pivot = new Vector2(.5f, 0f),
                spriteID = GUID.Generate()
            };
        var factories = new SpriteDataProviderFactories();
        factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        provider.SetSpriteRects(rects);
        provider.Apply();
        importer.SaveAndReimport();
    }

    private static Dictionary<string, MonsterDefinition> ReadMonsterDefinitions()
    {
        string json = File.ReadAllText(MonsterDataPath);
        int property = json.IndexOf("\"monsters\"", StringComparison.Ordinal);
        int root = property < 0 ? -1 : json.IndexOf('{', property);
        if (root < 0) throw new InvalidDataException("The DaCat monster JSON has no monsters object.");
        var definitions = new Dictionary<string, MonsterDefinition>();
        int index = root + 1;
        while (index < json.Length)
        {
            SkipWhitespace(json, ref index);
            if (index >= json.Length || json[index] == '}') break;
            if (json[index] == ',') { index++; continue; }
            string id = ReadJsonString(json, ref index);
            SkipWhitespace(json, ref index);
            if (index >= json.Length || json[index++] != ':') throw new InvalidDataException("Expected ':' after monster id " + id);
            SkipWhitespace(json, ref index);
            int valueStart = index;
            int valueEnd = FindJsonObjectEnd(json, valueStart);
            MonsterDefinition definition = JsonUtility.FromJson<MonsterDefinition>(json.Substring(valueStart, valueEnd - valueStart + 1));
            if (definition == null || definition.stats == null || definition.ai == null)
                throw new InvalidDataException("Invalid monster definition: " + id);
            definitions.Add(id, definition);
            index = valueEnd + 1;
        }
        return definitions;
    }

    private static string ReadJsonString(string json, ref int index)
    {
        if (json[index] != '"') throw new InvalidDataException("Expected a quoted monster id.");
        index++;
        var value = new System.Text.StringBuilder();
        bool escaped = false;
        while (index < json.Length)
        {
            char c = json[index++];
            if (escaped) { value.Append(c); escaped = false; }
            else if (c == '\\') escaped = true;
            else if (c == '"') return value.ToString();
            else value.Append(c);
        }
        throw new InvalidDataException("Unterminated monster id.");
    }

    private static int FindJsonObjectEnd(string json, int start)
    {
        if (start >= json.Length || json[start] != '{') throw new InvalidDataException("Expected a monster object.");
        int depth = 0; bool inString = false; bool escaped = false;
        for (int i = start; i < json.Length; i++)
        {
            char c = json[i];
            if (inString)
            {
                if (escaped) escaped = false;
                else if (c == '\\') escaped = true;
                else if (c == '"') inString = false;
                continue;
            }
            if (c == '"') inString = true;
            else if (c == '{') depth++;
            else if (c == '}' && --depth == 0) return i;
        }
        throw new InvalidDataException("Unterminated monster object.");
    }

    private static void SkipWhitespace(string value, ref int index)
    { while (index < value.Length && char.IsWhiteSpace(value[index])) index++; }

    private static GameObject CreateMonsterPrefab(string name, Sprite[] views, MonsterDefinition definition, string id, ItemDatabase items)
    {
        string path = Prefabs + "/" + name + ".prefab";
        AssetDatabase.DeleteAsset(path);
        var go = new GameObject(name);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = views[definition.views.down];
        renderer.spriteSortPoint = SpriteSortPoint.Pivot;
        renderer.sortingLayerName = "Obstacles";
        renderer.sortingOrder = 10;
        Rigidbody2D body = go.AddComponent<Rigidbody2D>();
        body.gravityScale = 0f; body.freezeRotation = true; body.interpolation = RigidbodyInterpolation2D.Interpolate;
        var collider = go.AddComponent<CapsuleCollider2D>();
        collider.size = new Vector2(0.38f, 0.44f); collider.offset = new Vector2(0f, -0.04f);

        EnemySpriteAnimator directions = go.AddComponent<EnemySpriteAnimator>();
        var directionData = new SerializedObject(directions);
        SetFrames(directionData, "idleDown", views[definition.views.down]);
        SetFrames(directionData, "idleLeft", views[definition.views.left]);
        SetFrames(directionData, "idleSide", views[definition.views.right]);
        SetFrames(directionData, "idleUp", views[definition.views.up]);
        foreach (string state in new[] { "walk", "attack", "hurt", "special", "death" })
        {
            SetFrames(directionData, state + "Down", views[definition.views.down]);
            SetFrames(directionData, state + "Left", views[definition.views.left]);
            SetFrames(directionData, state + "Side", views[definition.views.right]);
            SetFrames(directionData, state + "Up", views[definition.views.up]);
        }
        directionData.ApplyModifiedPropertiesWithoutUndo();

        EnemyBrain brain = go.AddComponent<EnemyBrain>();
        ConfigureBrain(brain, definition, id, items);
        ConfigureAbilities(go, definition);
        AddWorldHealthBar(go.transform, 0.72f, 0.68f, false);
        PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
        return Required<GameObject>(path);
    }

    private static void ConfigureBrain(EnemyBrain brain, MonsterDefinition definition, string id, ItemDatabase items)
    {
        SerializedObject data = new SerializedObject(brain);
        data.FindProperty("enemyId").stringValue = id;
        data.FindProperty("isBoss").boolValue = definition.tier == "miniboss";
        data.FindProperty("useBossSpecial").boolValue = false;
        data.FindProperty("experienceReward").intValue = Mathf.Max(0, definition.xp);
        bool validGold = definition.gold != null && definition.gold.itemId == PlayerInventory.GoldItemId;
        data.FindProperty("goldReward").intValue = validGold ? definition.gold.min : 0;
        data.FindProperty("goldRewardMax").intValue = validGold ? Mathf.Max(definition.gold.min, definition.gold.max) : 0;
        data.FindProperty("maxHealth").intValue = Mathf.Max(1, definition.stats.hp);
        data.FindProperty("damage").intValue = Mathf.Max(0, definition.stats.damage);
        data.FindProperty("defense").intValue = Mathf.Max(0, definition.stats.defense);
        data.FindProperty("moveSpeed").floatValue = Mathf.Max(0.1f, definition.stats.speed / SourcePixelsPerUnityUnit);
        data.FindProperty("detectionRadius").floatValue = Mathf.Max(0.1f, definition.stats.aggroRange / SourcePixelsPerUnityUnit);
        data.FindProperty("attackRadius").floatValue = Mathf.Max(0.1f, definition.stats.attackRange / SourcePixelsPerUnityUnit);
        data.FindProperty("attackCooldown").floatValue = Mathf.Max(0.1f, definition.stats.attackCooldown);
        data.FindProperty("attackType").enumValueIndex = (int)EnemyAttackType.Melee;
        data.FindProperty("leashRadius").floatValue = Mathf.Max(0f, definition.ai.leashRange / SourcePixelsPerUnityUnit);
        bool standStill = definition.ai.idle == "stand_still" || definition.ai.idle == "patrol_near_water";
        float patrol = standStill ? 0f : Mathf.Min(1.4f, definition.ai.leashRange / SourcePixelsPerUnityUnit * 0.35f);
        data.FindProperty("patrolRadius").floatValue = patrol;
        data.FindProperty("startsIdle").boolValue = patrol <= 0.05f;

        MonsterAbility hide = definition.abilities == null ? null : definition.abilities.FirstOrDefault(a => a.kind == "passive_threshold");
        data.FindProperty("defenseThresholdHealthRatio").floatValue = hide != null ? Mathf.Clamp01(hide.hpBelowPct / 100f) : 0f;
        data.FindProperty("defenseThresholdDamageReduction").floatValue = hide != null ? Mathf.Clamp01(hide.damageReduction) : 0f;
        data.FindProperty("defenseThresholdMoveSpeedMultiplier").floatValue = hide != null ? Mathf.Max(0f, hide.speedMultiplier) : 1f;

        List<MonsterDrop> validDrops = new List<MonsterDrop>();
        if (definition.drops != null)
            foreach (MonsterDrop drop in definition.drops)
                if (items.TryGet(drop.itemId, out _)) validDrops.Add(drop);
                else Debug.LogWarning("DaCat drop ignored because ItemDatabase has no " + drop.itemId + " entry.");
        SerializedProperty drops = data.FindProperty("itemDrops");
        drops.arraySize = validDrops.Count;
        for (int i = 0; i < validDrops.Count; i++)
        {
            SerializedProperty element = drops.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("itemId").stringValue = validDrops[i].itemId;
            element.FindPropertyRelative("chance").floatValue = Mathf.Clamp01(validDrops[i].chance);
            element.FindPropertyRelative("minAmount").intValue = Mathf.Max(1, validDrops[i].min);
            element.FindPropertyRelative("maxAmount").intValue = Mathf.Max(validDrops[i].min, validDrops[i].max);
        }
        EditorUtility.SetDirty(brain);
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureAbilities(GameObject go, MonsterDefinition definition)
    {
        MonsterAbility spore = definition.abilities == null ? null : definition.abilities.FirstOrDefault(a => a.id == "spore_cloud");
        MonsterAbility burst = definition.abilities == null ? null : definition.abilities.FirstOrDefault(a => a.id == "toxic_burst");
        if (spore == null && burst == null) return;
        DaCatMonsterAbilities abilities = go.AddComponent<DaCatMonsterAbilities>();
        var data = new SerializedObject(abilities);
        if (spore != null && spore.effect != null && spore.effect.status == "poison")
        {
            data.FindProperty("sporeRadius").floatValue = spore.radius / SourcePixelsPerUnityUnit;
            data.FindProperty("sporeDuration").floatValue = spore.duration;
            data.FindProperty("sporeCooldown").floatValue = spore.cooldown;
            data.FindProperty("sporeDamagePerTick").intValue = spore.effect.dps;
            data.FindProperty("poisonDuration").floatValue = spore.effect.duration;
            data.FindProperty("cloudSprite").objectReferenceValue = Required<Sprite>(Pack + "/trong_map/trang_tri/mushroom_glow_02.png");
        }
        if (burst != null && burst.effect != null && burst.effect.status == "poison")
        {
            data.FindProperty("deathBurstRadius").floatValue = burst.radius / SourcePixelsPerUnityUnit;
            data.FindProperty("deathBurstDamage").intValue = burst.damage;
            data.FindProperty("deathBurstPoisonDamage").intValue = burst.effect.dps;
            data.FindProperty("deathBurstPoisonDuration").floatValue = burst.effect.duration;
        }
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetFrames(SerializedObject serialized, string propertyName, Sprite sprite)
    {
        SerializedProperty frames = serialized.FindProperty(propertyName);
        frames.arraySize = 1;
        frames.GetArrayElementAtIndex(0).objectReferenceValue = sprite;
    }

    private static void AddWorldHealthBar(Transform parent, float height, float width, bool playerBar)
    {
        const string spriteRoot = "Assets/Game/Art/UI/HealthBars/Boss/";
        Sprite frame = Required<Sprite>(spriteRoot + "boss_hp_frame.png");
        Sprite fill = Required<Sprite>(spriteRoot + "boss_hp_fill.png");

        var bar = new GameObject("World Health Bar");
        bar.transform.SetParent(parent, false);
        bar.transform.localPosition = new Vector3(0f, height, 0f);
        var frameView = AddBarSprite(bar.transform, "Frame", frame, width, 0.13f);
        frameView.sortingLayerName = "Obstacles";
        frameView.sortingOrder = 29;
        var fillView = AddBarSprite(bar.transform, "Fill", fill, width * 0.88f, 0.065f);
        fillView.sortingLayerName = "Obstacles";
        fillView.sortingOrder = 30;

        if (playerBar)
        {
            var healthBar = bar.AddComponent<PlayerWorldHealthBar>();
            var data = new SerializedObject(healthBar);
            data.FindProperty("fill").objectReferenceValue = fillView;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        else
        {
            var healthBar = bar.AddComponent<EnemyHealthBar>();
            var data = new SerializedObject(healthBar);
            data.FindProperty("fill").objectReferenceValue = fillView;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static SpriteRenderer AddBarSprite(Transform parent, string name, Sprite sprite, float width, float height)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var view = go.AddComponent<SpriteRenderer>();
        view.sprite = sprite;
        go.transform.localScale = new Vector3(width / sprite.bounds.size.x, height / sprite.bounds.size.y, 1f);
        return view;
    }

    private static void DeleteLegacyDirectionalAnimationClips(IEnumerable<string> ids)
    {
        foreach (string id in ids)
        {
            AssetDatabase.DeleteAsset(Anims + "/Enemy_" + id + ".anim");
            AssetDatabase.DeleteAsset(Anims + "/DaCat_Enemy_" + id + ".controller");
            AssetDatabase.DeleteAsset(Anims + "/DaCat_" + id + ".controller");
        }
    }

    private static void ImportSprites()
    {
        foreach (string path in Directory.GetFiles(Pack, "*.png", SearchOption.AllDirectories))
        {
            string assetPath = path.Replace('\\', '/');
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            }
            if (importer == null) continue;
            Vector2 pivot = assetPath.Contains("nhan_vat_chinh/") ? new Vector2(0.5f, 0.20f) : new Vector2(0.5f, 0.08f);
            bool changed = importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single
                || !Mathf.Approximately(importer.spritePixelsPerUnit, 160f) || importer.filterMode != FilterMode.Point
                || importer.textureCompression != TextureImporterCompression.Uncompressed || importer.mipmapEnabled
                || !importer.alphaIsTransparency || importer.wrapMode != TextureWrapMode.Clamp || importer.spritePivot != pivot;
            if (!changed) continue;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 160f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.spritePivot = pivot;
            importer.SaveAndReimport();
        }
    }

    private static void AddProp(Transform parent, Scene scene, string name, string path, Vector3 position, float scale, int order)
    {
        var go = new GameObject(name, typeof(SpriteRenderer)); SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.SetParent(parent, true); go.transform.position = position; go.transform.localScale = Vector3.one * scale;
        var sr = go.GetComponent<SpriteRenderer>(); sr.sprite = Required<Sprite>(Pack + "/" + path); sr.spriteSortPoint = SpriteSortPoint.Pivot; sr.sortingLayerName = "Obstacles"; sr.sortingOrder = order;
    }

    private static void AddItemPickup(Transform parent, Scene scene, string name, string itemId, int quantity, string spritePath, Vector3 position, float worldSize)
    {
        var go = new GameObject(name, typeof(SpriteRenderer));
        SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.SetParent(parent, true);
        go.transform.position = position;
        SpriteRenderer view = go.GetComponent<SpriteRenderer>();
        view.sprite = Required<Sprite>(Pack + "/" + spritePath);
        view.spriteSortPoint = SpriteSortPoint.Pivot;
        view.sortingLayerName = "Obstacles";
        view.sortingOrder = 14;
        float extent = Mathf.Max(view.sprite.bounds.size.x, view.sprite.bounds.size.y);
        go.transform.localScale = Vector3.one * (worldSize / Mathf.Max(0.01f, extent));
        go.AddComponent<DaCatItemPickup>().Configure(itemId, quantity);
    }

    private static void Place(GameObject prefab, string name, Vector3 position, float scale, Transform parent, Scene scene)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.name = name; instance.transform.SetParent(parent, true); instance.transform.position = position; instance.transform.localScale = Vector3.one * scale;
    }

    private static T Required<T>(string path) where T : UnityEngine.Object
    { T asset = AssetDatabase.LoadAssetAtPath<T>(path); if (asset == null) throw new FileNotFoundException("Required DaCat asset missing: " + path); return asset; }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/'); string current = parts[0];
        for (int i = 1; i < parts.Length; i++) { string next = current + "/" + parts[i]; if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]); current = next; }
    }
}
