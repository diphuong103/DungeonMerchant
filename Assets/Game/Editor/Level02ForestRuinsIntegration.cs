using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DungeonMerchant.Levels;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.UI;

public static class Level02ForestRuinsIntegration
{
    private const string Root = "Assets/Game/Art/Environments/Level02_SwampRuins";
    private const string Source = Root + "/Source";
    private const string Animations = Root + "/Animations";
    private const string Prefabs = "Assets/Game/Prefabs/Level02";
    private const string ScenePath = "Assets/Game/Scenes/Gameplay/Level02_SwampRuins.unity";
    private const string ArtRootName = "Level02_ForestRuins_Art";
    private const string UiRootName = "Level02_ForestHUD";
    private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
    private static Material spriteMaterial;
    private static TMP_FontAsset hudFont;

    [Serializable]
    private sealed class SheetFrame
    {
        public string name;
        public Rect frame;
        public Rect trimmed;
    }

    [MenuItem("Dungeon Merchant/Levels/Upgrade Level 02 - Forest Ruins Art and HUD")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before upgrading Level 02.");
        EnsureFolder(Animations);
        EnsureFolder(Prefabs);
        ImportSheet("props_sheet", "bottom-center");
        ImportSheet("tiles_sheet", "center-center");
        ImportSheet("characters_sheet", "bottom-center");
        ImportSheet("items_sheet", "center-center");
        LoadSprites();

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.IsValid() || !scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        SceneManager.SetActiveScene(scene);

        Transform existing = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(t => t.name == ArtRootName);
        if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
        Transform oldHud = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(t => t.name == UiRootName);
        if (oldHud != null) UnityEngine.Object.DestroyImmediate(oldHud.gameObject);

        GameObject art = new GameObject(ArtRootName);
        SceneManager.MoveGameObjectToScene(art, scene);
        spriteMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/MapAmbience/MapSpritesLit.mat");
        hudFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

        AddRuinsPlatforms(art.transform, scene);
        AddForestBorder(art.transform, scene);
        AddAnimatedAmbience(art.transform, scene);
        UpgradeChests(scene);
        BuildHud(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save Level02_SwampRuins after art integration.");
        AssetDatabase.SaveAssets();
        SceneManager.SetActiveScene(scene);
        Debug.Log("[Level02 Forest Ruins] Added metadata-sliced sprite assets, animated ambience, rune platforms and responsive HUD. Existing gameplay roots were preserved.");
    }

    private static void ImportSheet(string id, string pivot)
    {
        string texturePath = Source + "/" + id + ".png";
        string jsonPath = Source + "/" + id + ".json";
        if (!File.Exists(texturePath) || !File.Exists(jsonPath)) throw new FileNotFoundException("Missing Level 02 sprite sheet or metadata: " + id);
        AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Could not load texture importer for " + texturePath);

        string json = File.ReadAllText(jsonPath);
        Match size = Regex.Match(json, "\\\"size\\\"\\s*:\\s*\\{\\s*\\\"w\\\"\\s*:\\s*(?<w>\\d+)\\s*,\\s*\\\"h\\\"\\s*:\\s*(?<h>\\d+)");
        int width = int.Parse(size.Groups["w"].Value);
        int height = int.Parse(size.Groups["h"].Value);
        var frames = new List<SpriteMetaData>();
        var matches = Regex.Matches(json,
            "\\\"(?<name>[A-Za-z0-9_]+)\\\"\\s*:\\s*\\{\\s*\\\"frame\\\"\\s*:\\s*\\{\\s*\\\"x\\\"\\s*:\\s*(?<fx>\\d+)\\s*,\\s*\\\"y\\\"\\s*:\\s*(?<fy>\\d+)\\s*,\\s*\\\"w\\\"\\s*:\\s*(?<fw>\\d+)\\s*,\\s*\\\"h\\\"\\s*:\\s*(?<fh>\\d+)\\s*\\}.*?\\\"trimmed_sprite\\\"\\s*:\\s*\\{\\s*\\\"x\\\"\\s*:\\s*(?<tx>\\d+)\\s*,\\s*\\\"y\\\"\\s*:\\s*(?<ty>\\d+)\\s*,\\s*\\\"w\\\"\\s*:\\s*(?<tw>\\d+)\\s*,\\s*\\\"h\\\"\\s*:\\s*(?<th>\\d+)",
            RegexOptions.Singleline);
        if (matches.Count == 0) throw new InvalidDataException("No frame records found in " + jsonPath);
        foreach (Match m in matches)
        {
            float fx = Val(m, "fx"), fy = Val(m, "fy"), fw = Val(m, "fw"), fh = Val(m, "fh");
            float tx = Val(m, "tx"), ty = Val(m, "ty"), tw = Val(m, "tw"), th = Val(m, "th");
            float ax = 0.5f, ay = pivot == "bottom-center" ? 0f : 0.5f;
            float px = Mathf.Clamp01((fx + fw * ax - tx) / tw);
            float py = Mathf.Clamp01((ty + th - (fy + fh * (1f - ay))) / th);
            frames.Add(new SpriteMetaData
            {
                name = m.Groups["name"].Value,
                rect = new Rect(tx, height - ty - th, tw, th),
                alignment = (int)SpriteAlignment.Custom,
                pivot = new Vector2(px, py)
            });
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 100f;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 8192;
#pragma warning disable 618
        importer.spritesheet = frames.ToArray();
#pragma warning restore 618
        importer.SaveAndReimport();
        Debug.Log($"[Level02 Forest Ruins] Sliced {frames.Count} sprites from {id} ({width}x{height}).");
    }

    private static float Val(Match match, string group) => float.Parse(match.Groups[group].Value, System.Globalization.CultureInfo.InvariantCulture);

    private static void LoadSprites()
    {
        Sprites.Clear();
        foreach (string id in new[] { "props_sheet", "tiles_sheet", "characters_sheet", "items_sheet" })
        {
            string path = Source + "/" + id + ".png";
            foreach (Sprite sprite in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>())
                Sprites[sprite.name] = sprite;
        }
        if (!Sprites.ContainsKey("tile_02") || !Sprites.ContainsKey("hero_idle_01") || !Sprites.ContainsKey("rune_stone"))
            throw new InvalidOperationException("One or more expected sprites were not imported. Check Level02 Sprite Editor metadata.");
    }

    private static void AddRuinsPlatforms(Transform parent, Scene scene)
    {
        Grid grid = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Grid>(true)).FirstOrDefault(g => g.name == "Swamp Grid");
        if (grid == null) throw new InvalidOperationException("Swamp Grid was not found in Level02_SwampRuins.");
        Vector3 entry = grid.GetCellCenterWorld(new Vector3Int(5, -6, 0));
        Vector3 bog = grid.GetCellCenterWorld(new Vector3Int(22, -6, 0));
        Vector3 shrine = grid.GetCellCenterWorld(new Vector3Int(56, -6, 0));
        Vector3 boss = grid.GetCellCenterWorld(new Vector3Int(90, -6, 0));
        SpawnSprite(parent, "Mossy Arrival Court", "tile_01", entry + new Vector3(0f, 0f, -0.2f), new Vector3(2.5f, 2.5f, 1f), "Layer 2", -2);
        SpawnSprite(parent, "Drowned Grove Rune Plaza", "tile_02", shrine + new Vector3(0f, 0f, -0.2f), new Vector3(1.65f, 1.65f, 1f), "Layer 2", -2);
        SpawnSprite(parent, "Boss Chamber Ruin Floor", "tile_01", boss + new Vector3(0f, 0f, -0.2f), new Vector3(2.5f, 2.5f, 1f), "Layer 2", -2);
        SpawnSprite(parent, "Lily Pool North", "tile_09", bog + new Vector3(-5f, 3.4f, -0.15f), new Vector3(0.78f, 0.78f, 1f), "Layer 2", -1);
        SpawnSprite(parent, "Lily Pool South", "tile_13", bog + new Vector3(5f, -3.6f, -0.15f), new Vector3(0.72f, 0.72f, 1f), "Layer 2", -1);
        SpawnSprite(parent, "Mossy Arch Path Marker", "tile_07", entry + new Vector3(7f, 0f, -0.1f), new Vector3(0.8f, 0.8f, 1f), "Layer 2", 0);
        SpawnSprite(parent, "Rune Trail Marker", "tile_06", shrine + new Vector3(-10f, 0f, -0.1f), new Vector3(0.8f, 0.8f, 1f), "Layer 2", 0);
    }

    private static void AddForestBorder(Transform parent, Scene scene)
    {
        Grid grid = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Grid>(true)).First(g => g.name == "Swamp Grid");
        float left = grid.GetCellCenterWorld(new Vector3Int(0, -6, 0)).x - 5f;
        float right = grid.GetCellCenterWorld(new Vector3Int(95, -6, 0)).x + 5f;
        float top = grid.GetCellCenterWorld(new Vector3Int(0, 0, 0)).y + 3f;
        float bottom = grid.GetCellCenterWorld(new Vector3Int(0, -11, 0)).y - 3f;
        string[] plants = { "plant_01", "plant_02", "plant_03", "plant_04", "plant_05", "plant_06" };
        string[] rocks = { "rock_01", "rock_02", "rock_03", "rock_04", "rock_05" };
        int index = 0;
        for (float x = left; x <= right; x += 7.2f)
        {
            float jitter = (index % 3 - 1) * 0.55f;
            SpawnSprite(parent, "Canopy North " + index, plants[index % plants.Length], new Vector3(x, top + jitter, 0f), Vector3.one * 0.86f, "Layer 3", 0);
            SpawnSprite(parent, "Canopy South " + index, plants[(index + 3) % plants.Length], new Vector3(x + 2.2f, bottom - jitter, 0f), Vector3.one * 0.92f, "Layer 3", 0);
            if (index % 3 == 0)
            {
                SpawnSprite(parent, "Ruin Rock North " + index, rocks[(index / 3) % rocks.Length], new Vector3(x + 3f, top - 1.1f, 0f), Vector3.one * 0.72f, "Layer 3", 0);
                SpawnSprite(parent, "Ruin Rock South " + index, rocks[(index / 3 + 2) % rocks.Length], new Vector3(x - 1.8f, bottom + 1f, 0f), Vector3.one * 0.68f, "Layer 3", 0);
            }
            index++;
        }

        for (float y = bottom + 3f; y <= top - 3f; y += 5.5f)
        {
            SpawnSprite(parent, "West Grove " + y.ToString("F0"), plants[1], new Vector3(left - 1.3f, y, 0f), Vector3.one * 0.9f, "Layer 3", 0);
            SpawnSprite(parent, "East Grove " + y.ToString("F0"), plants[4], new Vector3(right + 1.3f, y, 0f), Vector3.one * 0.9f, "Layer 3", 0);
        }

        Vector3[] glowPoints =
        {
            grid.GetCellCenterWorld(new Vector3Int(13, -2, 0)),
            grid.GetCellCenterWorld(new Vector3Int(30, -9, 0)),
            grid.GetCellCenterWorld(new Vector3Int(46, -2, 0)),
            grid.GetCellCenterWorld(new Vector3Int(65, -9, 0)),
            grid.GetCellCenterWorld(new Vector3Int(82, -2, 0))
        };
        for (int i = 0; i < glowPoints.Length; i++)
        {
            GameObject glow = SpawnSprite(parent, "Glow Mushroom Cluster " + (i + 1), "mushroom_glow_0" + (i + 1), glowPoints[i], Vector3.one * 0.72f, "Layer 3", 1);
            glow.AddComponent<Level02AmbientPulse>();
        }
    }

    private static void AddAnimatedAmbience(Transform parent, Scene scene)
    {
        Dictionary<string, AnimationClip> clips = CreateAnimations();
        AnimatorController heroController = CreateHeroController(clips["hero_idle"], clips["hero_walk"], clips["hero_attack"]);
        var controllers = new Dictionary<string, AnimatorController>
        {
            ["hero"] = heroController,
            ["mushroom"] = CreateLoopController("MushroomCritter", clips["mushroom_monster"]),
            ["toad"] = CreateLoopController("BogToad", clips["toad_monster"]),
            ["muck"] = CreateLoopController("MuckElemental", clips["muck_elemental"]),
            ["leech"] = CreateLoopController("Leech", clips["leech_small"])
        };
        var prefabs = new Dictionary<string, GameObject>
        {
            ["hero"] = CreateAnimatedPrefab("PF_L2_ForestEcho", "hero_idle_01", controllers["hero"], true),
            ["mushroom"] = CreateAnimatedPrefab("PF_L2_MushroomCritter", "mushroom_monster_01", controllers["mushroom"], false),
            ["toad"] = CreateAnimatedPrefab("PF_L2_BogToad", "toad_monster_01", controllers["toad"], false),
            ["muck"] = CreateAnimatedPrefab("PF_L2_MuckElemental", "muck_elemental_01", controllers["muck"], false),
            ["leech"] = CreateAnimatedPrefab("PF_L2_Leech", "leech_small_01", controllers["leech"], false)
        };

        Grid grid = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Grid>(true)).First(g => g.name == "Swamp Grid");
        PlaceAnimated(prefabs["hero"], "Wandering Forest Echo", grid.GetCellCenterWorld(new Vector3Int(2, -3, 0)), Vector3.one * 0.82f, parent, scene);
        PlaceAnimated(prefabs["mushroom"], "Animated Mushroom Fauna A", grid.GetCellCenterWorld(new Vector3Int(28, -2, 0)), Vector3.one * 0.72f, parent, scene);
        PlaceAnimated(prefabs["toad"], "Animated Bog Toad", grid.GetCellCenterWorld(new Vector3Int(37, -9, 0)), Vector3.one * 0.8f, parent, scene);
        PlaceAnimated(prefabs["muck"], "Animated Moss Guardian Echo", grid.GetCellCenterWorld(new Vector3Int(72, -3, 0)), Vector3.one * 0.78f, parent, scene);
        PlaceAnimated(prefabs["leech"], "Animated Water Leech", grid.GetCellCenterWorld(new Vector3Int(24, -9, 0)), Vector3.one * 0.82f, parent, scene);
    }

    private static Dictionary<string, AnimationClip> CreateAnimations()
    {
        var result = new Dictionary<string, AnimationClip>();
        foreach (string id in new[] { "characters_sheet" })
        {
            string json = File.ReadAllText(Source + "/" + id + ".json");
            Match section = Regex.Match(json, "\\\"animations\\\"\\s*:\\s*\\{(?<body>.*)\\}\\s*\\}", RegexOptions.Singleline);
            foreach (Match group in Regex.Matches(section.Groups["body"].Value, "\\\"(?<name>[A-Za-z0-9_]+)\\\"\\s*:\\s*\\[(?<frames>[^\\]]*)\\]"))
            {
                string[] names = Regex.Matches(group.Groups["frames"].Value, "\\\"(?<sprite>[A-Za-z0-9_]+)\\\"")
                    .Cast<Match>().Select(m => m.Groups["sprite"].Value).ToArray();
                if (names.Length == 0) continue;
                string key = group.Groups["name"].Value;
                AnimationClip clip = CreateSpriteClip("L2_" + key, names, key != "hero_attack");
                result[key] = clip;
            }
        }
        return result;
    }

    private static AnimationClip CreateSpriteClip(string clipName, string[] names, bool loop)
    {
        string path = Animations + "/" + clipName + ".anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
        clip.name = clipName;
        clip.frameRate = 8f;
        var keys = new ObjectReferenceKeyframe[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            if (!Sprites.TryGetValue(names[i], out Sprite sprite)) throw new InvalidOperationException("Animation sprite not found: " + names[i]);
            keys[i] = new ObjectReferenceKeyframe { time = i / clip.frameRate, value = sprite };
        }
        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimatorController CreateHeroController(AnimationClip idleClip, AnimationClip walkClip, AnimationClip attackClip)
    {
        string path = Animations + "/L2_ForestEcho.controller";
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Walking", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState idle = machine.AddState("Idle"); idle.motion = idleClip;
        AnimatorState walk = machine.AddState("Walk"); walk.motion = walkClip;
        AnimatorState attack = machine.AddState("Attack"); attack.motion = attackClip;
        machine.defaultState = idle;
        AnimatorStateTransition idleWalk = idle.AddTransition(walk); idleWalk.hasExitTime = false; idleWalk.duration = 0.08f; idleWalk.AddCondition(AnimatorConditionMode.If, 0f, "Walking");
        AnimatorStateTransition walkIdle = walk.AddTransition(idle); walkIdle.hasExitTime = false; walkIdle.duration = 0.08f; walkIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "Walking");
        AnimatorStateTransition anyAttack = machine.AddAnyStateTransition(attack); anyAttack.hasExitTime = false; anyAttack.duration = 0.05f; anyAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
        AnimatorStateTransition attackIdle = attack.AddTransition(idle); attackIdle.hasExitTime = true; attackIdle.exitTime = 0.95f; attackIdle.duration = 0.08f;
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static AnimatorController CreateLoopController(string name, AnimationClip clip)
    {
        string path = Animations + "/L2_" + name + ".controller";
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState state = machine.defaultState;
        if (state == null) state = machine.AddState("Loop");
        state.name = "Loop";
        state.motion = clip;
        machine.defaultState = state;
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static GameObject CreateAnimatedPrefab(string name, string spriteName, RuntimeAnimatorController controller, bool walker)
    {
        string path = Prefabs + "/" + name + ".prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) AssetDatabase.DeleteAsset(path);
        GameObject go = new GameObject(name);
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = Sprites[spriteName];
        renderer.spriteSortPoint = SpriteSortPoint.Pivot;
        renderer.sortingLayerName = "Layer 3";
        if (spriteMaterial != null) renderer.sharedMaterial = spriteMaterial;
        Animator animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        if (walker) go.AddComponent<Level02AmbientWalker>();
        PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    private static void PlaceAnimated(GameObject prefab, string name, Vector3 position, Vector3 scale, Transform parent, Scene scene)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        go.name = name;
        go.transform.SetParent(parent, true);
        go.transform.position = position;
        go.transform.localScale = scale;
    }

    private static GameObject SpawnSprite(Transform parent, string name, string sprite, Vector3 position, Vector3 scale, string sortingLayer, int order)
    {
        if (!Sprites.TryGetValue(sprite, out Sprite source)) throw new InvalidOperationException("Sprite not found: " + sprite);
        var go = new GameObject(name, typeof(SpriteRenderer));
        go.transform.SetParent(parent, true);
        go.transform.position = position;
        go.transform.localScale = scale;
        SpriteRenderer renderer = go.GetComponent<SpriteRenderer>();
        renderer.sprite = source;
        renderer.spriteSortPoint = SpriteSortPoint.Pivot;
        renderer.sortingLayerName = sortingLayer;
        renderer.sortingOrder = order;
        if (spriteMaterial != null) renderer.sharedMaterial = spriteMaterial;
        return go;
    }

    private static void UpgradeChests(Scene scene)
    {
        if (!Sprites.TryGetValue("chest_closed", out Sprite closed) || !Sprites.TryGetValue("chest_open", out Sprite open)) return;
        foreach (SwampInteractable item in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SwampInteractable>(true)))
        {
            if (item.Kind != SwampInteractableKind.Chest && item.Kind != SwampInteractableKind.BossChest) continue;
            SpriteRenderer visual = item.GetComponentInChildren<SpriteRenderer>(true);
            if (visual == null) continue;
            visual.sprite = closed;
            visual.spriteSortPoint = SpriteSortPoint.Pivot;
            if (spriteMaterial != null) visual.sharedMaterial = spriteMaterial;
            var serialized = new SerializedObject(item);
            SerializedProperty opened = serialized.FindProperty("openedSprite");
            if (opened != null) { opened.objectReferenceValue = open; serialized.ApplyModifiedPropertiesWithoutUndo(); }
            EditorUtility.SetDirty(visual);
            EditorUtility.SetDirty(item);
        }
    }

    private static void BuildHud(Scene scene)
    {
        GameObject levelObject = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SwampRuinsController>(true)).FirstOrDefault()?.gameObject;
        if (levelObject == null) throw new InvalidOperationException("SwampRuinsController was not found in the target scene.");
        GameObject canvasObject = new GameObject(UiRootName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        SceneManager.MoveGameObjectToScene(canvasObject, scene);
        Canvas canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 30;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;

        RectTransform header = Panel(canvasObject.transform, "Forest Objective Panel", new Vector2(0, 1), new Vector2(0, 1), new Vector2(300, -94), new Vector2(530, 154), new Color(0.035f, 0.075f, 0.058f, 0.93f));
        TMP_Text title = Text(header, "Level Title", "LEVEL 02  /  RỪNG TÀN TÍCH", 25, new Color(0.87f, 0.75f, 0.40f), TextAlignmentOptions.Left, new Vector2(24, -22), new Vector2(480, 38));
        TMP_Text subtitle = Text(header, "Level Subtitle", "TÀN TÍCH RỪNG NGẬP", 17, new Color(0.72f, 0.87f, 0.68f), TextAlignmentOptions.Left, new Vector2(24, -64), new Vector2(480, 28));
        TMP_Text objective = Text(header, "Objective", "Tìm đường qua khu rừng.", 18, new Color(0.93f, 0.94f, 0.84f), TextAlignmentOptions.Left, new Vector2(24, -108), new Vector2(480, 36));

        RectTransform runePanel = Panel(canvasObject.transform, "Rune Progress Panel", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-230, -72), new Vector2(340, 86), new Color(0.035f, 0.075f, 0.058f, 0.93f));
        Image runeIcon = Image(runePanel, "Rune Icon", Sprites["rune_stone"], new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(51, 0), new Vector2(58, 58), Color.white);
        TMP_Text runeText = Text(runePanel, "Rune Count", "ẤN RỪNG     0 / 3", 19, new Color(0.91f, 0.84f, 0.59f), TextAlignmentOptions.Left, new Vector2(88, 0), new Vector2(230, 54), new Vector2(0, 0.5f), new Vector2(0, 0.5f));

        RectTransform prompt = Panel(canvasObject.transform, "Interaction Prompt Panel", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 90), new Vector2(420, 66), new Color(0.035f, 0.075f, 0.058f, 0.95f));
        TMP_Text promptText = Text(prompt, "Interaction Prompt", "", 20, new Color(0.95f, 0.89f, 0.66f), TextAlignmentOptions.Center, Vector2.zero, new Vector2(390, 50));
        prompt.gameObject.SetActive(false);

        RectTransform boss = Panel(canvasObject.transform, "Boss Health Panel", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -38), new Vector2(690, 78), new Color(0.035f, 0.045f, 0.035f, 0.91f));
        TMP_Text bossTitle = Text(boss, "Boss Name", "MẪU THÂN RỪNG NGẬP", 19, new Color(0.94f, 0.80f, 0.52f), TextAlignmentOptions.Center, new Vector2(0, -6), new Vector2(660, 28));
        RectTransform bar = Rect(boss, "Boss Health Back", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(610, 16));
        Image back = bar.gameObject.AddComponent<Image>(); back.color = new Color(0.14f, 0.16f, 0.12f, 1f);
        RectTransform fillRect = Rect(bar, "Boss Health Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); fillRect.offsetMin = Vector2.zero; fillRect.offsetMax = Vector2.zero;
        Image bossFill = fillRect.gameObject.AddComponent<Image>(); bossFill.color = new Color(0.68f, 0.24f, 0.15f, 1f); bossFill.type = UnityEngine.UI.Image.Type.Filled; bossFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal; bossFill.fillAmount = 1f;
        boss.gameObject.SetActive(false);

        Level02ForestHUD hud = canvasObject.AddComponent<Level02ForestHUD>();
        var serialized = new SerializedObject(hud);
        serialized.FindProperty("level").objectReferenceValue = levelObject.GetComponent<SwampRuinsController>();
        serialized.FindProperty("objectiveText").objectReferenceValue = objective;
        serialized.FindProperty("runeText").objectReferenceValue = runeText;
        serialized.FindProperty("interactionText").objectReferenceValue = promptText;
        serialized.FindProperty("bossPanel").objectReferenceValue = boss.gameObject;
        serialized.FindProperty("bossTitle").objectReferenceValue = bossTitle;
        serialized.FindProperty("bossFill").objectReferenceValue = bossFill;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static RectTransform Panel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, Color color)
    {
        RectTransform rect = Rect(parent, name, anchorMin, anchorMax, position, size);
        Image image = rect.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = false;
        return rect;
    }

    private static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false);
        rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.pivot = new Vector2(0.5f, 0.5f); rect.anchoredPosition = position; rect.sizeDelta = size;
        return rect;
    }

    private static TMP_Text Text(Transform parent, string name, string value, float size, Color color, TextAlignmentOptions alignment, Vector2 position, Vector2 dimensions, Vector2? anchorMin = null, Vector2? anchorMax = null)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false);
        rect.anchorMin = anchorMin ?? new Vector2(0.5f, 0.5f); rect.anchorMax = anchorMax ?? new Vector2(0.5f, 0.5f); rect.pivot = new Vector2(0.5f, 0.5f); rect.anchoredPosition = position; rect.sizeDelta = dimensions;
        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>(); text.text = value; text.fontSize = size; text.color = color; text.alignment = alignment; text.raycastTarget = false;
        if (hudFont != null) text.font = hudFont;
        return text;
    }

    private static Image Image(Transform parent, string name, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, Color color)
    {
        RectTransform rect = Rect(parent, name, anchorMin, anchorMax, position, size);
        Image image = rect.gameObject.AddComponent<Image>(); image.sprite = sprite; image.preserveAspect = true; image.color = color; image.raycastTarget = false;
        return image;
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

