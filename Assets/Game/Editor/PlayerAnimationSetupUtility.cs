using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PlayerAnimationSetupUtility
{
    private const string AnimationsRoot = "Assets/Game/Art/Characters/PlayerAnimations";
    private const string WeaponsRoot = "Assets/Game/Art/Weapons";
    private const string DatabasePath = "Assets/Game/Resources/PlayerWeaponVisualDatabase.asset";
    private const string PlayerPrefabPath = "Assets/Game/Prefabs/Characters/Player.prefab";
    private const float GeneratedSheetPpu = 425f;
    private static readonly string[] PlayerScenePaths =
    {
        "Assets/Game/Scenes/Gameplay/Gameplay.unity",
        "Assets/Game/Scenes/Gameplay/Level01_Crypt.unity",
        "Assets/Game/Scenes/Gameplay/Level01_Crypt_Improved.unity"
    };

    [Serializable]
    private sealed class SheetFrameJson
    {
        public int index;
        public string key;
        public int x;
        public int y;
        public int w;
        public int h;
    }

    [Serializable]
    private sealed class SheetMetadataJson
    {
        public string name;
        public int frameCount;
        public int frameWidth;
        public int frameHeight;
        public int cols;
        public int rows;
        public SheetFrameJson[] frames;
    }

    [MenuItem("Dungeon Merchant/Player Animations/1. Import Missing Walk, Slice All & Wire Player")]
    public static void ImportSliceAndWireAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run player animation setup outside Play Mode.");
        ImportMissingWalkFoldersFromDownloads();
        AssetDatabase.Refresh();

        int slicedCount = SliceAllGeneratedSheets();
        PlayerWeaponVisualDatabase db = BuildOrUpdateDatabase();
        int wiredCount = WireDatabaseToPrefabAndOpenScenes(db);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[PlayerAnimationSetup] Done! Sliced {slicedCount} sheets, built '{DatabasePath}' (9 profiles), wired {wiredCount} Player target(s).");
    }

    private static void ImportMissingWalkFoldersFromDownloads()
    {
        string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string downloads = Path.Combine(userProfile, "Downloads");

        CopyDirectoryFilesIfExists(
            Path.Combine(downloads, "cunghuyenthach_walk"),
            Path.GetFullPath(Path.Combine(AnimationsRoot, "player_cung_huyen_thach")));

        CopyDirectoryFilesIfExists(
            Path.Combine(downloads, "kiem_linh_moc_walk"),
            Path.GetFullPath(Path.Combine(AnimationsRoot, "player_kiem_linh_moc")));
    }

    private static void CopyDirectoryFilesIfExists(string sourceDir, string destDir)
    {
        if (!Directory.Exists(sourceDir))
            return;

        Directory.CreateDirectory(destDir);
        string[] files = Directory.GetFiles(sourceDir);
        int copied = 0;
        foreach (string srcFile in files)
        {
            // Never replace Unity GUIDs with metadata from an external export.
            if (Path.GetExtension(srcFile).Equals(".meta", StringComparison.OrdinalIgnoreCase))
                continue;
            string dstFile = Path.Combine(destDir, Path.GetFileName(srcFile));
            if (File.Exists(dstFile) && File.ReadAllBytes(srcFile).SequenceEqual(File.ReadAllBytes(dstFile)))
                continue;
            File.Copy(srcFile, dstFile, true);
            copied++;
        }

        if (copied > 0)
            Debug.Log($"[PlayerAnimationSetup] Copied {copied} file(s) from '{sourceDir}' to '{destDir}'.");
    }

    private static int SliceAllGeneratedSheets()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { AnimationsRoot });
        SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
        factory.Init();

        int sliced = 0;
        foreach (string guid in guids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            if (!assetPath.EndsWith("-sheet.png", StringComparison.OrdinalIgnoreCase))
                continue;

            string jsonAssetPath = assetPath.Substring(0, assetPath.Length - "-sheet.png".Length) + ".json";
            string jsonFullPath = Path.GetFullPath(jsonAssetPath);
            if (!File.Exists(jsonFullPath))
                continue;

            SheetMetadataJson meta = JsonUtility.FromJson<SheetMetadataJson>(File.ReadAllText(jsonFullPath));
            if (meta == null || meta.frames == null || meta.frames.Length == 0)
                continue;

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
                continue;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.spritePixelsPerUnit = GeneratedSheetPpu;
            importer.maxTextureSize = 4096;

            importer.GetSourceTextureWidthAndHeight(out int texWidth, out int texHeight);

            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();
            var previousRects = dataProvider.GetSpriteRects().ToDictionary(r => r.name);

            List<SpriteRect> rects = new List<SpriteRect>(meta.frames.Length);
            for (int i = 0; i < meta.frames.Length; i++)
            {
                SheetFrameJson f = meta.frames[i];
                if (f.w <= 0 || f.h <= 0 || f.x < 0 || f.y < 0 ||
                    f.x + f.w > texWidth || f.y + f.h > texHeight)
                    throw new InvalidDataException($"Invalid frame {i} in {jsonAssetPath}");
                string frameName = string.IsNullOrEmpty(f.key) ? $"{meta.name}_{i:00}" : f.key;
                float unityY = texHeight - f.y - f.h;
                rects.Add(new SpriteRect
                {
                    name = frameName,
                    rect = new Rect(f.x, unityY, f.w, f.h),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    spriteID = previousRects.TryGetValue(frameName, out SpriteRect previous) ? previous.spriteID : GUID.Generate()
                });
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(
                rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            dataProvider.Apply();
            importer.SaveAndReimport();
            sliced++;
        }

        return sliced;
    }

    private static PlayerWeaponVisualDatabase BuildOrUpdateDatabase()
    {
        string resourcesDir = Path.GetDirectoryName(DatabasePath);
        if (!string.IsNullOrEmpty(resourcesDir) && !Directory.Exists(resourcesDir))
            Directory.CreateDirectory(resourcesDir);

        PlayerWeaponVisualDatabase db = AssetDatabase.LoadAssetAtPath<PlayerWeaponVisualDatabase>(DatabasePath);
        if (db == null)
        {
            db = ScriptableObject.CreateInstance<PlayerWeaponVisualDatabase>();
            AssetDatabase.CreateAsset(db, DatabasePath);
        }

        // Base (Unarmed)
        db.baseWalk4Dir = LoadSortedSprites($"{AnimationsRoot}/player_base_cast_idle_punch_walk/walk-4dir-sheet.png");
        db.baseIdle = LoadSortedSprites($"{AnimationsRoot}/player_base_cast_idle_punch_walk/idle-sheet.png");
        db.basePunch = LoadSortedSprites($"{AnimationsRoot}/player_base_cast_idle_punch_walk/punch-sheet.png");
        db.baseCast = LoadSortedSprites($"{AnimationsRoot}/player_base_cast_idle_punch_walk/cast-sheet.png");
        db.baseDodge = LoadSortedSprites($"{AnimationsRoot}/player_base_dodge_fall_hurt_run_walk/dodge-sheet.png");
        db.baseHurt = LoadSortedSprites($"{AnimationsRoot}/player_base_dodge_fall_hurt_run_walk/hurt-sheet.png");
        db.baseFall = LoadSortedSprites($"{AnimationsRoot}/player_base_dodge_fall_hurt_run_walk/fall-sheet.png");

        // 4 Swords + 4 Bows
        db.weaponProfiles = new[]
        {
            CreateProfile(
                "I111", "Kiếm Linh Mộc", PlayerWeaponKind.Sword,
                $"{AnimationsRoot}/player_kiem_linh_moc/walk-4dir-sheet.png",
                $"{WeaponsRoot}/player_attack_kiem_linh_moc.png",
                $"{AnimationsRoot}/player_kiem_linh_moc_fall/fall-sheet.png",
                Color.white),

            CreateProfile(
                "I112", "Kiếm Huyền Thạch", PlayerWeaponKind.Sword,
                $"{AnimationsRoot}/player_kiem_huyen_thach_fall_walk/walk-4dir-sheet.png",
                $"{WeaponsRoot}/player_attack_kiem_huyen_thach.png",
                $"{AnimationsRoot}/player_kiem_huyen_thach_fall_walk/fall-sheet.png",
                Color.white),

            CreateProfile(
                "I113", "Kiếm Hắc Thiết", PlayerWeaponKind.Sword,
                $"{AnimationsRoot}/player_kiem_hac_thiet/walk-4dir-sheet.png",
                $"{WeaponsRoot}/player_attack_kiem_hac_thiet.png",
                $"{AnimationsRoot}/player_kiem_hac_thiet_fall/fall-sheet.png",
                Color.white),

            CreateProfile(
                "I114", "Kiếm Hồn Tinh", PlayerWeaponKind.Sword,
                $"{AnimationsRoot}/player_kiem_hon_tinh/walk-4dir-sheet.png",
                $"{WeaponsRoot}/player_attack_kiem_hon_tinh.png",
                $"{AnimationsRoot}/player_kiem_hon_tinh_fall_walk/fall-sheet.png",
                Color.white),

            CreateProfile(
                "I115", "Cung Linh Mộc", PlayerWeaponKind.Bow,
                $"{AnimationsRoot}/player_cung_linh_moc/walk-4dir-sheet.png",
                $"{AnimationsRoot}/player_cung_linh_moc/shoot-bow-sheet.png",
                $"{AnimationsRoot}/player_cung_linh_moc/fall-sheet.png",
                new Color(0.45f, 0.9f, 1f, 1f)),

            CreateProfile(
                "I116", "Cung Huyền Thạch", PlayerWeaponKind.Bow,
                $"{AnimationsRoot}/player_cung_huyen_thach/walk-4dir-sheet.png",
                $"{AnimationsRoot}/player_cung_huyen_thach/shoot-bow-sheet.png",
                $"{AnimationsRoot}/player_cung_huyen_thach/fall-sheet.png",
                new Color(0.75f, 0.45f, 1f, 1f)),

            CreateProfile(
                "I117", "Cung Hắc Thiết", PlayerWeaponKind.Bow,
                $"{AnimationsRoot}/player_cung_hac_thiet/walk-4dir-sheet.png",
                $"{AnimationsRoot}/player_cung_hac_thiet/shoot-bow-sheet.png",
                $"{AnimationsRoot}/player_cung_hac_thiet/fall-down-sheet.png",
                new Color(1f, 0.38f, 0.38f, 1f)),

            CreateProfile(
                "I118", "Cung Hồn Tinh", PlayerWeaponKind.Bow,
                $"{AnimationsRoot}/player_cung_hon_tinh/walk-4dir-sheet.png",
                $"{AnimationsRoot}/player_cung_hon_tinh/shoot-bow-sheet.png",
                $"{AnimationsRoot}/player_cung_hon_tinh/fall-sheet.png",
                new Color(0.35f, 1f, 0.72f, 1f))
        };

        ValidateDatabase(db);
        EditorUtility.SetDirty(db);

        foreach (WeaponVisualProfile p in db.weaponProfiles)
        {
            int walkCount = p.walk4Dir != null ? p.walk4Dir.Length : 0;
            int atkCount = p.attackSprites != null ? p.attackSprites.Length : 0;
            int fallCount = p.fallSprites != null ? p.fallSprites.Length : 0;
            Debug.Log($"[PlayerAnimationSetup] {p.itemId} ({p.displayName}): walk={walkCount}, attack={atkCount}, fall={fallCount}");
        }

        return db;
    }

    [MenuItem("Dungeon Merchant/Player Animations/2. Validate Animation Database")]
    public static void ValidateAnimationDatabase()
    {
        ValidateDatabase(AssetDatabase.LoadAssetAtPath<PlayerWeaponVisualDatabase>(DatabasePath));
        Debug.Log("[PlayerAnimationSetup] PASS: all 9 profiles have complete, ordered sprite references.");
    }

    private static void ValidateDatabase(PlayerWeaponVisualDatabase db)
    {
        if (db == null) throw new InvalidOperationException("Player animation database is missing.");
        RequireFrames(db.baseWalk4Dir, 16, "Base walk");
        RequireFrames(db.baseIdle, 8, "Base idle");
        RequireFrames(db.basePunch, 8, "Base punch");
        RequireFrames(db.baseCast, 8, "Base cast");
        RequireFrames(db.baseDodge, 8, "Base dodge");
        RequireFrames(db.baseHurt, 8, "Base hurt");
        RequireFrames(db.baseFall, 8, "Base fall");
        for (int id = 111; id <= 118; id++)
        {
            var profile = db.FindProfile($"I{id}");
            if (profile == null) throw new InvalidOperationException($"Missing I{id} profile.");
            RequireFrames(profile.walk4Dir, 16, $"I{id} walk");
            RequireFrames(profile.attackSprites, profile.weaponKind == PlayerWeaponKind.Sword ? 32 : 8, $"I{id} attack");
            RequireFrames(profile.fallSprites, 8, $"I{id} fall");
        }
    }

    private static void RequireFrames(Sprite[] frames, int count, string label)
    {
        if (frames == null || frames.Length != count || frames.Any(s => s == null))
            throw new InvalidOperationException($"{label}: expected {count} non-null sprites.");
        for (int i = 1; i < frames.Length; i++)
        {
            Rect a = frames[i - 1].rect, b = frames[i].rect;
            if (b.y > a.y || (Mathf.Approximately(a.y, b.y) && b.x <= a.x))
                throw new InvalidOperationException($"{label}: frames are not in sheet row order.");
        }
    }

    private static WeaponVisualProfile CreateProfile(
        string itemId,
        string displayName,
        PlayerWeaponKind kind,
        string walkPath,
        string attackPath,
        string fallPath,
        Color arrowTint)
    {
        return new WeaponVisualProfile
        {
            itemId = itemId,
            displayName = displayName,
            weaponKind = kind,
            walk4Dir = LoadSortedSprites(walkPath),
            attackSprites = kind == PlayerWeaponKind.Sword ? LoadAttack32Sprites(attackPath) : LoadSortedSprites(attackPath),
            fallSprites = LoadSortedSprites(fallPath),
            arrowTint = arrowTint
        };
    }

    private static Sprite[] LoadSortedSprites(string assetPath)
    {
        if (string.IsNullOrEmpty(assetPath) || !File.Exists(Path.GetFullPath(assetPath)))
            return Array.Empty<Sprite>();

        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().ToArray();
        Array.Sort(sprites, CompareSpriteNamesNumerically);
        return sprites;
    }

    private static Sprite[] LoadAttack32Sprites(string assetPath)
    {
        if (string.IsNullOrEmpty(assetPath) || !File.Exists(Path.GetFullPath(assetPath)))
            return Array.Empty<Sprite>();

        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().ToArray();
        // Sort by top-to-bottom row (highest rect.y first) then left-to-right (lowest rect.x first)
        Array.Sort(sprites, (a, b) =>
        {
            int rowCmp = b.rect.y.CompareTo(a.rect.y);
            return rowCmp != 0 ? rowCmp : a.rect.x.CompareTo(b.rect.x);
        });
        return sprites;
    }

    private static int CompareSpriteNamesNumerically(Sprite a, Sprite b)
    {
        int numA = ExtractTrailingNumber(a != null ? a.name : string.Empty);
        int numB = ExtractTrailingNumber(b != null ? b.name : string.Empty);
        int cmp = numA.CompareTo(numB);
        return cmp != 0 ? cmp : string.CompareOrdinal(a?.name, b?.name);
    }

    private static int ExtractTrailingNumber(string name)
    {
        Match m = Regex.Match(name, @"(\d+)$");
        return m.Success && int.TryParse(m.Groups[1].Value, out int val) ? val : 0;
    }

    private static int WireDatabaseToPrefabAndOpenScenes(PlayerWeaponVisualDatabase db)
    {
        int wired = 0;

        if (File.Exists(Path.GetFullPath(PlayerPrefabPath)))
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                if (WireControllerOnObject(prefabRoot, db))
                {
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, PlayerPrefabPath);
                    wired++;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        Scene activeScene = SceneManager.GetActiveScene();
        foreach (string path in PlayerScenePaths)
        {
            if (!File.Exists(path)) continue;
            Scene scene = SceneManager.GetSceneByPath(path);
            bool openedForSetup = !scene.IsValid() || !scene.isLoaded;
            if (openedForSetup) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (var controller in root.GetComponentsInChildren<TopDownCharacterController>(true))
                        if (WireControllerOnObject(controller.gameObject, db)) wired++;
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new IOException($"Could not save {path}");
            }
            finally
            {
                if (openedForSetup) EditorSceneManager.CloseScene(scene, true);
            }
        }
        if (activeScene.IsValid() && activeScene.isLoaded) SceneManager.SetActiveScene(activeScene);

        return wired;
    }

    private static bool WireControllerOnObject(GameObject target, PlayerWeaponVisualDatabase db)
    {
        TopDownCharacterController controller = target.GetComponent<TopDownCharacterController>();
        if (controller == null)
            return false;

        SerializedObject so = new SerializedObject(controller);
        SerializedProperty prop = so.FindProperty("visualDatabase");
        if (prop != null)
        {
            prop.objectReferenceValue = db;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        Transform pivot = target.transform.Find("WeaponPivot_I111");
        if (pivot != null)
        {
            pivot.gameObject.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(pivot.gameObject);
        }

        var renderer = target.GetComponent<SpriteRenderer>();
        if (renderer != null)
        {
            renderer.sprite = db.baseIdle[0];
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
        PrefabUtility.RecordPrefabInstancePropertyModifications(controller);

        EditorUtility.SetDirty(controller);
        return true;
    }
}
