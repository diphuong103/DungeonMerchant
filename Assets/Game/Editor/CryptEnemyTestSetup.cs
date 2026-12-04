using System;
using System.Linq;
using DungeonMerchant.Enemies;
using DungeonMerchant.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class CryptEnemyTestSetup
{
    public const string ScenePath = "Assets/Game/Scenes/Gameplay/Level01_Crypt.unity";
    public const string PrefabRoot = "Assets/Game/Prefabs/Enemies/Level01_Crypt";
    private const string ArtRoot = "Assets/Game/Art/Environments/Level01_Crypt/Enemies/";
    private const string TestRoot = "Area01_EnemyTest";

    [MenuItem("Dungeon Merchant/Enemies/Set Up Crypt Area 1 Test")]
    public static void SetUp()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Run setup outside Play mode.");
        EnsureFolder(PrefabRoot);
        var scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        var previous = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(scene);
        try
        {
            var crowFrames = LoadSheet(ArtRoot + "Area02_AncientCorridor/Regular/CrowArcher/crow_archer_sheet.png");
            var wolfFrames = LoadSheet(ArtRoot + "Area04_AncientSanctum/Regular/Hellhound/hellhound_sheet.png");
            var arrow = CreateArrow();
            var crow = CreateEnemy("CrowArcher", "crow_archer", crowFrames, false, arrow);
            var wolf = CreateEnemy("Hellhound", "hellhound", wolfFrames, true, null);

            var entryStair = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<CryptStairSurface>())
                .First(s => s.name == "Entry Stairway").GetComponent<BoxCollider2D>().bounds;
            float landingY = entryStair.min.y - 3f;
            Vector2 crowPosition = new Vector2(entryStair.center.x - 2f, landingY);
            Vector2 wolfPosition = new Vector2(entryStair.center.x + 2f, landingY);
            ValidateSpawn(scene, crowPosition, 0.25f);
            ValidateSpawn(scene, wolfPosition, 0.36f);
            var root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == TestRoot);
            if (root == null)
            {
                root = new GameObject(TestRoot);
                Undo.RegisterCreatedObjectUndo(root, "Add crypt enemy test");
            }
            var spawner = root.GetComponent<EnemySpawner>() ?? Undo.AddComponent<EnemySpawner>(root);
            var serialized = new SerializedObject(spawner);
            serialized.FindProperty("spawnOnStart").boolValue = true;
            var entries = serialized.FindProperty("entries"); entries.arraySize = 2;
            SetEntry(entries.GetArrayElementAtIndex(0), crow, crowPosition);
            SetEntry(entries.GetArrayElementAtIndex(1), wolf, wolfPosition);
            serialized.ApplyModifiedProperties();
            Marker(root.transform, "CrowArcher_Spawn", crowPosition);
            Marker(root.transform, "Hellhound_Spawn", wolfPosition);
            EditorUtility.SetDirty(spawner);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save crypt scene.");
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            Debug.Log($"[CryptEnemyTest] Below entry stairs: Crow Archer {crowPosition}, Hellhound {wolfPosition}. One of each on Play.");
        }
        finally { SceneManager.SetActiveScene(previous); }
    }

    [MenuItem("Dungeon Merchant/Enemies/Use Open Scenes For Play")]
    public static void UseOpenScenesForPlay()
    {
        EditorSceneManager.playModeStartScene = null;
        Debug.Log("Play will use the currently open scenes.");
    }

    private static Sprite[] LoadSheet(string path)
    {
        var frames = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
        if (frames.Length != 120) throw new InvalidOperationException(path + ": expected 120 frames.");
        return frames;
    }

    private static EnemyBrain CreateEnemy(string name, string id, Sprite[] frames, bool melee, EnemyProjectile projectile)
    {
        var go = new GameObject(name);
        try
        {
            if (melee) go.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
            var view = go.AddComponent<SpriteRenderer>();
            view.sprite = FindFrame(frames, id + "_idle_down_00");
            var body = go.AddComponent<Rigidbody2D>(); body.gravityScale = 0f;
            body.freezeRotation = true; body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var collider = go.AddComponent<CircleCollider2D>();
            collider.radius = melee ? 0.32f : 0.22f; collider.offset = new Vector2(0f, 0.16f);
            var animator = go.AddComponent<EnemySpriteAnimator>();
            var animation = new SerializedObject(animator);
            foreach (string action in new[] { "idle", "walk", "attack", "special", "death", "hurt" })
            foreach (var direction in new[] { ("Down", "down"), ("Up", "up"), ("Side", "right"), ("Left", "left") })
            {
                // The sheets contain no dedicated Hurt row. Their first Attack frame is a hit flash.
                string source = action == "hurt" ? "attack" : action;
                int count = action == "hurt" ? 1 : 6;
                var property = animation.FindProperty(action + direction.Item1); property.arraySize = count;
                for (int i = 0; i < count; i++) property.GetArrayElementAtIndex(i).objectReferenceValue =
                    FindFrame(frames, id + "_" + source + "_" + direction.Item2 + "_" + i.ToString("D2"));
            }
            animation.ApplyModifiedPropertiesWithoutUndo();
            go.AddComponent<CryptDepthSorting>();
            var brain = go.AddComponent<EnemyBrain>();
            var data = new SerializedObject(brain);
            data.FindProperty("enemyId").stringValue = id;
            data.FindProperty("maxHealth").intValue = melee ? 60 : 35;
            data.FindProperty("damage").intValue = melee ? 8 : 5;
            data.FindProperty("moveSpeed").floatValue = melee ? 2.2f : 1.6f;
            data.FindProperty("detectionRadius").floatValue = 8f;
            data.FindProperty("attackRadius").floatValue = melee ? 1.1f : 5.2f;
            data.FindProperty("attackCooldown").floatValue = melee ? 1.25f : 1.6f;
            data.FindProperty("attackHitTime").floatValue = 0.5f;
            data.FindProperty("patrolRadius").floatValue = 0.8f;
            data.FindProperty("attackType").enumValueIndex = (int)(melee ? EnemyAttackType.Melee : EnemyAttackType.Projectile);
            data.FindProperty("projectilePrefab").objectReferenceValue = projectile;
            data.FindProperty("projectileSpeed").floatValue = 5.5f;
            data.ApplyModifiedPropertiesWithoutUndo();
            AddHealthBar(go.transform, melee ? 2.05f : 1.2f);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabRoot + "/" + name + ".prefab");
            if (prefab == null) throw new InvalidOperationException("Could not save " + name);
            return prefab.GetComponent<EnemyBrain>();
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }

    private static EnemyProjectile CreateArrow()
    {
        var frames = Resources.LoadAll<Sprite>("SkillFX/FX/fx_bow_multishot_arrow_cream").OrderBy(s => s.name).ToArray();
        if (frames.Length == 0) throw new InvalidOperationException("Missing arrow sprites.");
        var go = new GameObject("CrowArrow"); go.layer = LayerMask.NameToLayer("Ignore Raycast");
        try
        {
            go.transform.localScale = Vector3.one * 0.65f;
            go.AddComponent<SpriteRenderer>().sprite = frames[0];
            var body = go.AddComponent<Rigidbody2D>(); body.gravityScale = 0f; body.bodyType = RigidbodyType2D.Kinematic;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var collider = go.AddComponent<CircleCollider2D>(); collider.radius = 0.12f; collider.isTrigger = true;
            go.AddComponent<CryptDepthSorting>();
            var projectile = go.AddComponent<EnemyProjectile>();
            var data = new SerializedObject(projectile); var array = data.FindProperty("frames"); array.arraySize = frames.Length;
            for (int i = 0; i < frames.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
            data.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(go, PrefabRoot + "/CrowArrow.prefab").GetComponent<EnemyProjectile>();
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }

    private static void AddHealthBar(Transform parent, float height)
    {
        const string root = "Assets/Game/Art/UI/HealthBars/Boss/";
        var frame = AssetDatabase.LoadAssetAtPath<Sprite>(root + "boss_hp_frame.png");
        var fill = AssetDatabase.LoadAssetAtPath<Sprite>(root + "boss_hp_fill.png");
        if (frame == null || fill == null) throw new InvalidOperationException("Missing health-bar sprites.");
        var bar = new GameObject("HealthBar"); bar.transform.SetParent(parent, false); bar.transform.localPosition = new Vector3(0, height);
        AddBarSprite(bar.transform, "Frame", frame, 1f, 0.15f);
        var fillView = AddBarSprite(bar.transform, "Fill", fill, 0.8f, 0.075f);
        var healthBar = bar.AddComponent<EnemyHealthBar>();
        var data = new SerializedObject(healthBar); data.FindProperty("fill").objectReferenceValue = fillView;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static SpriteRenderer AddBarSprite(Transform parent, string name, Sprite sprite, float width, float height)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        var view = go.AddComponent<SpriteRenderer>(); view.sprite = sprite;
        go.transform.localScale = new Vector3(width / sprite.bounds.size.x, height / sprite.bounds.size.y, 1f);
        return view;
    }

    private static Sprite FindFrame(Sprite[] frames, string name)
    {
        var sprite = Array.Find(frames, s => s.name == name);
        return sprite != null ? sprite : throw new InvalidOperationException("Missing frame " + name);
    }

    private static void SetEntry(SerializedProperty entry, EnemyBrain prefab, Vector2 position)
    {
        entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
        entry.FindPropertyRelative("count").intValue = 1;
        var positions = entry.FindPropertyRelative("positions"); positions.arraySize = 1;
        positions.GetArrayElementAtIndex(0).vector2Value = position;
    }

    private static void Marker(Transform parent, string name, Vector2 position)
    {
        var marker = parent.Find(name);
        if (marker == null) { marker = new GameObject(name).transform; marker.SetParent(parent, false); }
        marker.position = position;
    }

    private static void ValidateSpawn(Scene scene, Vector2 position, float radius)
    {
        var ground = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Tilemap>()).First(t => t.name == "Ground");
        if (!ground.HasTile(ground.WorldToCell(position))) throw new InvalidOperationException("Spawn has no floor: " + position);
        Physics2D.SyncTransforms();
        if (Physics2D.OverlapCircleAll(position, radius).Any(c => c.gameObject.scene == scene && !c.isTrigger))
            throw new InvalidOperationException("Spawn overlaps a solid collider: " + position);
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/'); string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
