using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Imports the swamp sprite sheets, builds their animation assets, and animates Level 2 ambience.</summary>
[InitializeOnLoad]
public static class SwampSpriteAnimationsSetup
{
    private const string AssetRoot = "Assets/Game/Art/Environments/Level02_SwampRuins/DaCatPack/SwampAnimations";
    private const string ScenePath = "Assets/Game/Scenes/Gameplay/Level 2.unity";
    private const string RootName = "Level2_DaCat_Pack";
    private const string CompletedKey = "DungeonMerchant.SwampSpriteAnimationsSetup.v1";

    static SwampSpriteAnimationsSetup()
    {
        if (!EditorPrefs.GetBool(CompletedKey, false)) EditorApplication.delayCall += BuildOnFirstImport;
    }

    [Serializable]
    private sealed class FrameDefinition
    {
        public string id, name, mode, al;
        public int n, w, h, fps, fw, fh;
    }

    [Serializable]
    private sealed class FrameList { public FrameDefinition[] frames; }

    [MenuItem("Dungeon Merchant/Animations/Import Swamp Sprite Animations")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before importing swamp animations.");
        Directory.CreateDirectory(AssetRoot);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        FrameDefinition[] definitions = ReadDefinitions();
        foreach (FrameDefinition definition in definitions) ImportSheet(definition);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (FrameDefinition definition in definitions) BuildAnimation(definition);
        AttachToLevel2(definitions);

        AssetDatabase.SaveAssets();
        EditorPrefs.SetBool(CompletedKey, true);
        Debug.Log("[Swamp Animations] Imported 7 sprite sheets, built clips/controllers, and animated Level 2 ambience.");
    }

    private static void BuildOnFirstImport()
    {
        if (EditorApplication.isPlaying || EditorPrefs.GetBool(CompletedKey, false)) return;
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) return;
        try { Build(); }
        catch (Exception exception) { Debug.LogError("[Swamp Animations] Automatic import failed. Run Dungeon Merchant/Animations/Import Swamp Sprite Animations to retry.\n" + exception); }
    }

    private static FrameDefinition[] ReadDefinitions()
    {
        string path = AssetRoot + "/frames.json";
        if (!File.Exists(path)) throw new FileNotFoundException("swamp_sprites.zip frames.json is missing.", path);
        string json = File.ReadAllText(path);
        FrameList list = JsonUtility.FromJson<FrameList>("{\"frames\":" + json + "}");
        if (list == null || list.frames == null || list.frames.Length != 7)
            throw new InvalidDataException("Expected seven sprite-sheet records in frames.json.");
        return list.frames;
    }

    private static string SheetPath(string id) => AssetRoot + "/" + id + ".png";
    private static string AnimationFolder => AssetRoot + "/Animations";

    private static void ImportSheet(FrameDefinition definition)
    {
        string path = SheetPath(definition.id);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new FileNotFoundException("Swamp sprite sheet was not imported: " + path, path);

        string signature = "SwampAnimations:" + definition.id + ":" + definition.n + ":" + definition.w + ":" + definition.h;
        if (importer.userData == signature) return;

        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (texture == null || texture.width < definition.w * definition.n || texture.height < definition.h)
            throw new InvalidDataException("Sheet dimensions do not match frames.json: " + path);

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 160f;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var rects = new SpriteRect[definition.n];
        var pairs = new SpriteNameFileIdPair[definition.n];
        for (int i = 0; i < definition.n; i++)
        {
            string spriteName = definition.id + "_" + i.ToString("00");
            GUID spriteGuid = StableGuid(path + "/" + spriteName);
            Vector2 pivot = definition.al == "top" ? new Vector2(.5f, 1f)
                : definition.al == "ground" ? new Vector2(.5f, .5f) : new Vector2(.5f, 0f);
            rects[i] = new SpriteRect
            {
                name = spriteName,
                spriteID = spriteGuid,
                rect = new Rect(i * definition.w, texture.height - definition.h, definition.w, definition.h),
                alignment = SpriteAlignment.Custom,
                pivot = pivot
            };
            pairs[i] = new SpriteNameFileIdPair(spriteName, spriteGuid);
        }
        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(pairs);
        provider.Apply();
        importer.userData = signature;
        importer.SaveAndReimport();
    }

    private static GUID StableGuid(string value)
    {
        using (MD5 md5 = MD5.Create())
            return new GUID(BitConverter.ToString(md5.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant());
    }

    private static Sprite[] LoadFrames(FrameDefinition definition)
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(SheetPath(definition.id));
        Sprite[] frames = new Sprite[definition.n];
        for (int i = 0; i < frames.Length; i++)
        {
            string name = definition.id + "_" + i.ToString("00");
            frames[i] = assets.OfType<Sprite>().FirstOrDefault(sprite => sprite.name == name);
            if (frames[i] == null) throw new InvalidDataException("Missing sliced sprite: " + name);
        }
        return frames;
    }

    private static void BuildAnimation(FrameDefinition definition)
    {
        EnsureFolder(AnimationFolder);
        Sprite[] frames = LoadFrames(definition);
        string stem = "L2_Swamp_" + definition.id;

        if (definition.mode == "toggle")
        {
            AnimationClip opening = CreateClip(stem + "_Open", frames, definition.fps, false);
            AnimationClip closing = CreateClip(stem + "_Close", frames.Reverse().ToArray(), definition.fps, false);
            AnimationClip closed = CreateClip(stem + "_Closed", new[] { frames[0] }, definition.fps, true);
            AnimationClip open = CreateClip(stem + "_Opened", new[] { frames[frames.Length - 1] }, definition.fps, true);
            CreateToggleController(stem, closed, opening, open, closing);
        }
        else
        {
            AnimationClip clip = CreateClip(stem, frames, definition.fps, definition.mode == "loop");
            CreateSingleStateController(stem, clip);
        }
    }

    private static AnimationClip CreateClip(string name, Sprite[] frames, int fps, bool loop)
    {
        string path = AnimationFolder + "/" + name + ".anim";
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null) AssetDatabase.DeleteAsset(path);
        var clip = new AnimationClip { name = name, frameRate = Mathf.Max(1, fps) };
        var keys = new ObjectReferenceKeyframe[frames.Length];
        for (int i = 0; i < frames.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / clip.frameRate, value = frames[i] };
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite"), keys);
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    private static AnimatorController CreateController(string name)
    {
        string path = AnimationFolder + "/" + name + ".controller";
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);
        return AnimatorController.CreateAnimatorControllerAtPath(path);
    }

    private static void CreateSingleStateController(string name, AnimationClip clip)
    {
        AnimatorController controller = CreateController(name);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState state = machine.AddState("Play");
        state.motion = clip;
        machine.defaultState = state;
        EditorUtility.SetDirty(controller);
    }

    private static void CreateToggleController(string name, AnimationClip closedClip, AnimationClip openClip,
        AnimationClip openedClip, AnimationClip closeClip)
    {
        AnimatorController controller = CreateController(name);
        controller.AddParameter("Open", AnimatorControllerParameterType.Bool);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState closed = machine.AddState("Closed"); closed.motion = closedClip;
        AnimatorState opening = machine.AddState("Opening"); opening.motion = openClip;
        AnimatorState opened = machine.AddState("Open"); opened.motion = openedClip;
        AnimatorState closing = machine.AddState("Closing"); closing.motion = closeClip;
        machine.defaultState = closed;

        AnimatorStateTransition openTransition = closed.AddTransition(opening);
        openTransition.hasExitTime = false; openTransition.duration = .05f;
        openTransition.AddCondition(AnimatorConditionMode.If, 0f, "Open");
        AnimatorStateTransition openedTransition = opening.AddTransition(opened);
        openedTransition.hasExitTime = true; openedTransition.exitTime = 1f; openedTransition.duration = 0f;
        AnimatorStateTransition closeTransition = opened.AddTransition(closing);
        closeTransition.hasExitTime = false; closeTransition.duration = .05f;
        closeTransition.AddCondition(AnimatorConditionMode.IfNot, 0f, "Open");
        AnimatorStateTransition closedTransition = closing.AddTransition(closed);
        closedTransition.hasExitTime = true; closedTransition.exitTime = 1f; closedTransition.duration = 0f;
        EditorUtility.SetDirty(controller);
    }

    private static void AttachToLevel2(FrameDefinition[] definitions)
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.IsValid() || !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            GameObject root = scene.GetRootGameObjects().FirstOrDefault(go => go.name == RootName);
            if (root == null) throw new InvalidOperationException("Level 2 DaCat content root was not found.");

            AnimatorController mushroomController = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimationFolder + "/L2_Swamp_mushroom.controller");
            Sprite[] mushroomFrames = LoadFrames(definitions.First(x => x.id == "mushroom"));
            foreach (string name in new[] { "mushroom_glow_02", "mushroom_glow_05" })
            {
                Transform target = root.transform.Find(name);
                if (target == null) continue;
                target.position = name == "mushroom_glow_02"
                    ? new Vector3(11.04f, 4.84f, 0f)
                    : new Vector3(13.24f, -4.56f, 0f);
                target.localScale = Vector3.one * .5f;
                AttachAnimator(target.gameObject, mushroomController, mushroomFrames[0]);
            }

            FrameDefinition fire = definitions.First(x => x.id == "fire");
            GameObject campfire = GetOrCreate(root.transform, "Animated Swamp Campfire");
            campfire.transform.position = new Vector3(3.66f, -3.16f, 0f);
            campfire.transform.localScale = Vector3.one * .8f;
            AttachAnimator(campfire, AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimationFolder + "/L2_Swamp_fire.controller"), LoadFrames(fire)[0]);

            FrameDefinition lantern = definitions.First(x => x.id == "lantern");
            Sprite lanternSprite = LoadFrames(lantern)[0];
            AnimatorController lanternController = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimationFolder + "/L2_Swamp_lantern.controller");
            PlaceLantern(root.transform, "Animated North Lantern West", new Vector3(-3.86f, 7.06f, 0f), lanternController, lanternSprite);
            PlaceLantern(root.transform, "Animated North Lantern East", new Vector3(3.04f, 7.06f, 0f), lanternController, lanternSprite);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save Level 2 swamp animations.");
        }
        finally
        {
            if (openedHere) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void AttachAnimator(GameObject target, RuntimeAnimatorController controller, Sprite firstFrame)
    {
        SpriteRenderer renderer = target.GetComponent<SpriteRenderer>();
        if (renderer == null) renderer = target.AddComponent<SpriteRenderer>();
        renderer.sprite = firstFrame;
        renderer.spriteSortPoint = SpriteSortPoint.Pivot;
        renderer.sortingLayerName = "Obstacles";
        if (renderer.sortingOrder == 0) renderer.sortingOrder = 9;
        Animator animator = target.GetComponent<Animator>();
        if (animator == null) animator = target.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        EditorUtility.SetDirty(target);
    }

    private static void PlaceLantern(Transform parent, string name, Vector3 position, RuntimeAnimatorController controller, Sprite sprite)
    {
        GameObject lantern = GetOrCreate(parent, name);
        lantern.transform.position = position;
        lantern.transform.localScale = Vector3.one * .72f;
        AttachAnimator(lantern, controller, sprite);
    }

    private static GameObject GetOrCreate(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null) return existing.gameObject;
        var result = new GameObject(name);
        result.transform.SetParent(parent, false);
        return result;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
