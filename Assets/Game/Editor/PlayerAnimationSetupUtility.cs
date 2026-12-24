using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.Player;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class PlayerAnimationSetupUtility
{
    private const string AnimationsRoot = "Assets/Game/Art/Characters/PlayerAnimations";
    private const string WeaponsRoot = "Assets/Game/Art/Weapons";
    private const string DatabasePath = "Assets/Game/Resources/PlayerWeaponVisualDatabase.asset";
    private const string PlayerPrefabPath = "Assets/Game/Prefabs/Characters/Player.prefab";
    // All generated sheets in PlayerAnimations share the exact same ~275px character model scale
    // (jump/dodge/fall just have taller transparent headroom), so use uniform PPU=530.
    private const float GeneratedSheetPpu = 530f;
    // Sword attack sheets have ~63px body height -> 63 / 145 = 0.434u (exact match)
    private const float SwordAttackSheetPpu = 145f;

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
        if (Application.isPlaying)
        {
            Debug.LogWarning("[PlayerAnimationSetup] Vui lòng tắt Play Mode trước khi chạy công cụ setup để lưu được thay đổi vào Scene!");
            return;
        }

        ImportMissingWalkFoldersFromDownloads();
        AssetDatabase.Refresh();

        int slicedCount = SliceAllGeneratedSheets();
        NormalizeSwordAttackSheets();
        PlayerWeaponVisualDatabase db = BuildOrUpdateDatabase();
        int wiredCount = WireDatabaseToPrefabAndOpenScenes(db);
        UpdateSkillKeyLabelsInOpenScenes();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[PlayerAnimationSetup] Done! Sliced {slicedCount} sheets (normalized PPU), built '{DatabasePath}' (9 profiles + jump), wired {wiredCount} Player target(s), and updated Skill HUD keys to Q/E/R/T.");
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
            string dstFile = Path.Combine(destDir, Path.GetFileName(srcFile));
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
            importer.spritePixelsPerUnit = assetPath.EndsWith("dodge-sheet.png", StringComparison.OrdinalIgnoreCase) ? 640f : GeneratedSheetPpu;
            importer.maxTextureSize = 4096;

            importer.GetSourceTextureWidthAndHeight(out int texWidth, out int texHeight);

            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();

            List<SpriteRect> rects = new List<SpriteRect>(meta.frames.Length);
            for (int i = 0; i < meta.frames.Length; i++)
            {
                SheetFrameJson f = meta.frames[i];
                float unityY = texHeight - f.y - f.h;
                rects.Add(new SpriteRect
                {
                    name = string.IsNullOrEmpty(f.key) ? $"{meta.name}_{i:00}" : f.key,
                    rect = new Rect(f.x, unityY, f.w, f.h),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    spriteID = GUID.Generate()
                });
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            dataProvider.Apply();
            importer.SaveAndReimport();
            sliced++;
        }

        return sliced;
    }

    private static void NormalizeSwordAttackSheets()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { WeaponsRoot });
        int normalized = 0;
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string fileName = Path.GetFileName(path);
            if (string.IsNullOrEmpty(fileName) || !fileName.StartsWith("player_attack_", StringComparison.OrdinalIgnoreCase))
                continue;

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;

            if (!Mathf.Approximately(importer.spritePixelsPerUnit, SwordAttackSheetPpu) ||
                importer.filterMode != FilterMode.Point ||
                importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.spritePixelsPerUnit = SwordAttackSheetPpu;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            normalized++;
        }

        Debug.Log($"[PlayerAnimationSetup] Normalized {normalized} weapon attack sheet(s) in '{WeaponsRoot}' to PPU={SwordAttackSheetPpu}.");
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
        db.baseRun4Dir = LoadSortedSprites($"{AnimationsRoot}/player_base_dodge_fall_hurt_run_walk/run-4dir-sheet.png");
        db.baseRun = LoadSortedSprites($"{AnimationsRoot}/player_base_dodge_fall_hurt_run_walk/run-sheet.png");
        db.baseJump = LoadSortedSprites($"{AnimationsRoot}/player_base_dodge_fall_hurt_run_walk/jump-sheet.png");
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
                $"{AnimationsRoot}/player_kiem_linh_moc/run-4dir-sheet.png",
                $"{AnimationsRoot}/player_kiem_linh_moc/run-sheet.png",
                $"{WeaponsRoot}/player_attack_kiem_linh_moc.png",
                $"{AnimationsRoot}/player_kiem_linh_moc/slash-sheet.png",
                $"{AnimationsRoot}/player_kiem_linh_moc_fall/fall-sheet.png",
                $"{AnimationsRoot}/player_kiem_linh_moc/jump-sheet.png",
                Color.white, 1),

            CreateProfile(
                "I112", "Kiếm Huyền Thạch", PlayerWeaponKind.Sword,
                $"{AnimationsRoot}/player_kiem_huyen_thach_fall_walk/walk-4dir-sheet.png",
                $"{AnimationsRoot}/player_kiem_huyen_thach_fall_walk/run-4dir-sheet.png",
                $"{AnimationsRoot}/player_kiem_huyen_thach_fall_walk/run-sheet.png",
                $"{WeaponsRoot}/player_attack_kiem_huyen_thach.png",
                $"{AnimationsRoot}/player_kiem_huyen_thach_fall_walk/slash-sheet.png",
                $"{AnimationsRoot}/player_kiem_huyen_thach_fall_walk/fall-sheet.png",
                $"{AnimationsRoot}/player_kiem_huyen_thach_fall_walk/jump-sheet.png",
                Color.white, 1),

            CreateProfile(
                "I113", "Kiếm Hắc Thiết", PlayerWeaponKind.Sword,
                $"{AnimationsRoot}/player_kiem_hac_thiet/walk-4dir-sheet.png",
                $"{AnimationsRoot}/player_kiem_hac_thiet/run-4dir-sheet.png",
                $"{AnimationsRoot}/player_kiem_hac_thiet/run-sheet.png",
                $"{WeaponsRoot}/player_attack_kiem_hac_thiet.png",
                $"{AnimationsRoot}/player_kiem_hac_thiet/slash-sheet.png",
                $"{AnimationsRoot}/player_kiem_hac_thiet_fall/fall-sheet.png",
                $"{AnimationsRoot}/player_kiem_hac_thiet/jump-sheet.png",
                Color.white, 1),

            CreateProfile(
                "I114", "Kiếm Hồn Tinh", PlayerWeaponKind.Sword,
                $"{AnimationsRoot}/player_kiem_hon_tinh/walk-4dir-sheet.png",
                $"{AnimationsRoot}/player_kiem_hon_tinh/run-4dir-sheet.png",
                $"{AnimationsRoot}/player_kiem_hon_tinh/run-sheet.png",
                $"{WeaponsRoot}/player_attack_kiem_hon_tinh.png",
                $"{AnimationsRoot}/player_kiem_hon_tinh/slash-sheet.png",
                $"{AnimationsRoot}/player_kiem_hon_tinh_fall_walk/fall-sheet.png",
                $"{AnimationsRoot}/player_kiem_hon_tinh/jump-sheet.png",
                Color.white, 1),

            CreateProfile(
                "I115", "Cung Linh Mộc", PlayerWeaponKind.Bow,
                $"{AnimationsRoot}/player_cung_linh_moc/walk-4dir-sheet.png",
                $"{AnimationsRoot}/player_cung_linh_moc/run-4dir-sheet.png",
                $"{AnimationsRoot}/player_cung_linh_moc/run-sheet.png",
                $"{AnimationsRoot}/player_cung_linh_moc/shoot-bow-sheet.png",
                null,
                $"{AnimationsRoot}/player_cung_linh_moc/fall-sheet.png",
                $"{AnimationsRoot}/player_cung_linh_moc/jump-sheet.png",
                new Color(0.45f, 0.9f, 1f, 1f), 1),

            CreateProfile(
                "I116", "Cung Huyền Thạch", PlayerWeaponKind.Bow,
                $"{AnimationsRoot}/player_cung_huyen_thach/walk-4dir-sheet.png",
                $"{AnimationsRoot}/player_cung_huyen_thach/run-4dir-sheet.png",
                $"{AnimationsRoot}/player_cung_huyen_thach/run-sheet.png",
                $"{AnimationsRoot}/player_cung_huyen_thach/shoot-bow-sheet.png",
                null,
                $"{AnimationsRoot}/player_cung_huyen_thach/fall-sheet.png",
                $"{AnimationsRoot}/player_cung_huyen_thach/jump-sheet.png",
                new Color(0.75f, 0.45f, 1f, 1f), 1),

            CreateProfile(
                "I117", "Cung Hắc Thiết", PlayerWeaponKind.Bow,
                $"{AnimationsRoot}/player_cung_hac_thiet/walk-4dir-sheet.png",
                $"{AnimationsRoot}/player_cung_hac_thiet/run-4dir-sheet.png",
                $"{AnimationsRoot}/player_cung_hac_thiet/run-sheet.png",
                $"{AnimationsRoot}/player_cung_hac_thiet/shoot-bow-sheet.png",
                null,
                $"{AnimationsRoot}/player_cung_hac_thiet/fall-down-sheet.png",
                $"{AnimationsRoot}/player_cung_hac_thiet/jump-sheet.png",
                new Color(1f, 0.38f, 0.38f, 1f), 1),

            CreateProfile(
                "I118", "Cung Hồn Tinh", PlayerWeaponKind.Bow,
                $"{AnimationsRoot}/player_cung_hon_tinh/walk-4dir-sheet.png",
                $"{AnimationsRoot}/player_cung_hon_tinh/run-4dir-sheet.png",
                $"{AnimationsRoot}/player_cung_hon_tinh/run-sheet.png",
                $"{AnimationsRoot}/player_cung_hon_tinh/shoot-bow-sheet.png",
                null,
                $"{AnimationsRoot}/player_cung_hon_tinh/fall-sheet.png",
                $"{AnimationsRoot}/player_cung_hon_tinh/jump-sheet.png",
                new Color(0.35f, 1f, 0.72f, 1f), 2)
        };

        EditorUtility.SetDirty(db);

        Debug.Log($"[PlayerAnimationSetup] Base: walk={db.baseWalk4Dir.Length}, run4Dir={db.baseRun4Dir.Length}, run={db.baseRun.Length}, jump={db.baseJump.Length}");
        foreach (WeaponVisualProfile p in db.weaponProfiles)
        {
            int walkCount = p.walk4Dir != null ? p.walk4Dir.Length : 0;
            int run4Count = p.run4Dir != null ? p.run4Dir.Length : 0;
            int runCount = p.runSprites != null ? p.runSprites.Length : 0;
            int atkCount = p.attackSprites != null ? p.attackSprites.Length : 0;
            int specialCount = p.specialAttackSprites != null ? p.specialAttackSprites.Length : 0;
            int fallCount = p.fallSprites != null ? p.fallSprites.Length : 0;
            int jumpCount = p.jumpSprites != null ? p.jumpSprites.Length : 0;
            Debug.Log($"[PlayerAnimationSetup] {p.itemId} ({p.displayName}): walk={walkCount}, run4Dir={run4Count}, run={runCount}, attack={atkCount}, special={specialCount}, fall={fallCount}, jump={jumpCount}");
        }

        return db;
    }

    private static WeaponVisualProfile CreateProfile(
        string itemId,
        string displayName,
        PlayerWeaponKind kind,
        string walkPath,
        string run4DirPath,
        string runPath,
        string attackPath,
        string specialAttackPath,
        string fallPath,
        string jumpPath,
        Color arrowTint,
        int pierceCount)
    {
        return new WeaponVisualProfile
        {
            itemId = itemId,
            displayName = displayName,
            weaponKind = kind,
            walk4Dir = LoadSortedSprites(walkPath),
            run4Dir = LoadSortedSprites(run4DirPath),
            runSprites = LoadSortedSprites(runPath),
            attackSprites = kind == PlayerWeaponKind.Sword ? LoadAttack32Sprites(attackPath) : LoadSortedSprites(attackPath),
            specialAttackSprites = LoadSortedSprites(specialAttackPath),
            fallSprites = LoadSortedSprites(fallPath),
            jumpSprites = LoadSortedSprites(jumpPath),
            arrowTint = arrowTint,
            arrowPierceCount = Mathf.Max(1, pierceCount)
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

        TopDownCharacterController[] sceneControllers = UnityEngine.Object.FindObjectsByType<TopDownCharacterController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (TopDownCharacterController controller in sceneControllers)
        {
            if (WireControllerOnObject(controller.gameObject, db))
            {
                EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
                wired++;
            }
        }

        return wired;
    }

    private static void UpdateSkillKeyLabelsInOpenScenes()
    {
        string[] keys = { "Q", "E", "R", "T" };
        Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Canvas canvas in canvases)
        {
            Transform bar = DungeonMerchant.UI.HotbarLookup.Find(canvas.transform, "HUD - Skills");
            if (bar == null) continue;
            for (int i = 0; i < 4; i++)
            {
                Transform keyObj = bar.Find($"Skill Slot {i + 1}/Skill Key");
                if (keyObj != null && keyObj.GetComponent<TMP_Text>() != null)
                {
                    keyObj.GetComponent<TMP_Text>().text = keys[i];
                    EditorUtility.SetDirty(keyObj.GetComponent<TMP_Text>());
                }
            }
            EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        }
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
            pivot.gameObject.SetActive(false);

        EditorUtility.SetDirty(controller);
        return true;
    }
}
