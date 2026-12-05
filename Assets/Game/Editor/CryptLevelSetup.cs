using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using DungeonMerchant.Enemies;
using DungeonMerchant.Levels;
using DungeonMerchant.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class CryptLevelSetup
{
    public const string DefinitionPath = "Assets/Game/Data/Levels/Level01Definition.asset";
    public const string RootName = "Level01_Run";
    private const string PrefabRoot = "Assets/Game/Prefabs/Enemies/Level01_Crypt/Combat";
    [Serializable] private sealed class Frame
    {
        public string name, state, direction;
        public int index, x, y, w, h;
        public float pivotX, pivotY;
    }
    [Serializable] private sealed class Sheet
    {
        public string enemyId, path, sha256;
        public int width, height;
        public float ppu;
        public Frame[] frames;
    }
    [Serializable] private sealed class Cells { public Vector2Int[] cells; }
    [Serializable] private sealed class Manifest { public Sheet[] sheets; public Cells[] zones; }

    [MenuItem("Dungeon Merchant/Levels/Build Playable Level 01")]
    public static void Build()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode before building the level.");
        var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText("Assets/Game/Data/Levels/crypt-combat-import.json"));
        var frames = new Dictionary<string, Sprite[]>();
        foreach (var sheet in manifest.sheets) frames[sheet.path] = ImportSheet(sheet);
        Directory.CreateDirectory(PrefabRoot); AssetDatabase.Refresh();
        var definition = AssetDatabase.LoadAssetAtPath<CryptLevelDefinition>(DefinitionPath);
        if (definition == null) { definition = ScriptableObject.CreateInstance<CryptLevelDefinition>(); AssetDatabase.CreateAsset(definition, DefinitionPath); }
        definition.enemies = EnemyDefinitions();
        foreach (var enemy in definition.enemies)
            enemy.prefab = BuildEnemy(enemy, manifest.sheets.Where(s => s.enemyId == enemy.id).ToArray(), frames);
        definition.zones = Zones(manifest);
        definition.gates = new[] {
            Gate("Entry arena", new Vector2(13f,-22f), new Vector2(10.2f,.35f), 0, 0, 1),
            Gate("G12", new Vector2(26f,-27f), new Vector2(.4f,6.2f), 1, 1, 2),
            Gate("G13", new Vector2(26f,-41f), new Vector2(.4f,6.2f), 2, 1, 3),
            Gate("G23", new Vector2(40f,-38f), new Vector2(8.2f,.4f), 2, 2, 3),
            Gate("G23b", new Vector2(44f,-35f), new Vector2(.4f,6.2f), 2, 2, 3),
            Gate("G34", new Vector2(64f,-30f), new Vector2(4.2f,.4f), 3, 3, 4),
            Gate("G45", new Vector2(86f,-21f), new Vector2(.4f,6.2f), 4, 4, 5)
        };
        EditorUtility.SetDirty(definition);
        var scene = SceneManager.GetSceneByPath(CryptEnemyTestSetup.ScenePath);
        if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(CryptEnemyTestSetup.ScenePath, OpenSceneMode.Additive);
        var previous = SceneManager.GetActiveScene(); SceneManager.SetActiveScene(scene);
        try
        {
            var roots = scene.GetRootGameObjects();
            ConfigurePlayerUI();
            var props = roots.SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true)).ToArray();
            definition.brazierSprite = props.FirstOrDefault(s => s.name == "Brazier_Blue_0")?.sprite;
            definition.pillarSprite = props.FirstOrDefault(s => s.name == "Pillar_Stone")?.sprite;
            definition.chestSprite = props.FirstOrDefault(s => s.name == "Chest_Gold_Closed")?.sprite;
            var overview = roots.FirstOrDefault(g => g.name == "Level01_EnemyOverview");
            if (overview != null)
            {
                var data = new SerializedObject(overview.GetComponent<CryptEnemyOverview>());
                data.FindProperty("legacyTestWasActive").boolValue = false;
                data.ApplyModifiedPropertiesWithoutUndo(); overview.SetActive(false);
            }
            var legacy = roots.FirstOrDefault(g => g.name == "Area01_EnemyTest"); if (legacy != null) legacy.SetActive(false);
            var old = roots.FirstOrDefault(g => g.name == RootName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            var root = new GameObject(RootName); var controller = root.AddComponent<CryptLevelController>();
            var serialized = new SerializedObject(controller);
            serialized.FindProperty("definition").objectReferenceValue = definition;
            serialized.FindProperty("ground").objectReferenceValue = roots.SelectMany(g => g.GetComponentsInChildren<Tilemap>(true)).First(t => t.name == "Ground");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Cannot save crypt scene.");
            AssetDatabase.SaveAssets(); Selection.activeGameObject = root;
            Debug.Log("[CryptLevel] Playable five-zone level built: 25 main enemies + 2 conditional adds, 14 prefabs, four seals and final Boss.");
        }
        finally { SceneManager.SetActiveScene(previous); }
    }

    private static void ConfigurePlayerUI()
    {
        var overlay = UnityEngine.Object.FindFirstObjectByType<DungeonMerchant.UI.DungeonOverlayUI>();
        if (overlay == null) throw new InvalidOperationException("Dungeon overlay canvas is missing.");
        GameObject Add(string asset, string name, bool active)
        {
            var existing=overlay.transform.Find(name);
            var go=existing != null ? existing.gameObject : (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/UI/"+asset+".prefab"),overlay.transform);
            go.name=name; go.SetActive(active); return go;
        }
        var hud=Add("HUD_Player","HUD - Player",true); hud.transform.SetAsFirstSibling();
        var oldHUD=hud.GetComponent<DungeonMerchant.UI.DungeonHUDController>(); if(oldHUD != null) oldHUD.enabled=false;
        var quick=Add("HUD_-_Quick_Items","HUD - Quick Items",true); quick.transform.SetAsFirstSibling();
        // ConsumableQuickBarUI resolves its child panel from the canvas root, as in the Hub.
        var misplaced=quick.GetComponent<ConsumableQuickBarUI>();
        if(misplaced!=null) UnityEngine.Object.DestroyImmediate(misplaced);
        if(overlay.GetComponent<ConsumableQuickBarUI>()==null) overlay.gameObject.AddComponent<ConsumableQuickBarUI>();
        var inventory=Add("Panel_-_Inventory","Panel - Inventory",false);
        if(inventory.GetComponent<InventoryPanelUI>()==null) inventory.AddComponent<InventoryPanelUI>();
        var character=Add("Panel_-_Character","Panel - Character",false);
        var overlayData=new SerializedObject(overlay);
        var settings=(GameObject)overlayData.FindProperty("settingsPanel").objectReferenceValue;
        settings.name="Panel - Settings";
        var hotkeys=overlay.GetComponent<Cainos.PixelArtTopDown_Basic.HubMenuHotkeys>();
        if(hotkeys==null) hotkeys=overlay.gameObject.AddComponent<Cainos.PixelArtTopDown_Basic.HubMenuHotkeys>();
        var data=new SerializedObject(hotkeys);
        data.FindProperty("inventoryPanel").objectReferenceValue=inventory;
        data.FindProperty("characterPanel").objectReferenceValue=character;
        data.FindProperty("settingsPanel").objectReferenceValue=settings;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Sprite[] ImportSheet(Sheet sheet)
    {
        AssetDatabase.ImportAsset(sheet.path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(sheet.path);
        string signature = "CryptCombat:v1:" + sheet.sha256 + ":" + sheet.ppu;
        if (importer.userData != signature)
        {
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = sheet.ppu; importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true; importer.maxTextureSize = 4096;
            var factories = new SpriteDataProviderFactories(); factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer); provider.InitSpriteEditorDataProvider();
            var rects = new List<SpriteRect>(); var pairs = new List<SpriteNameFileIdPair>();
            foreach (var f in sheet.frames)
            {
                string id;
                using (var md5 = MD5.Create()) id = BitConverter.ToString(md5.ComputeHash(Encoding.UTF8.GetBytes(sheet.path + "/" + f.name))).Replace("-", "").ToLowerInvariant();
                var guid = new GUID(id);
                rects.Add(new SpriteRect { name = f.name, spriteID = guid, rect = new Rect(f.x, sheet.height-f.y-f.h, f.w, f.h),
                    alignment = SpriteAlignment.Custom, pivot = new Vector2(f.pivotX, f.pivotY) });
                pairs.Add(new SpriteNameFileIdPair(f.name, guid));
            }
            provider.SetSpriteRects(rects.ToArray()); provider.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(pairs);
            provider.Apply(); importer.userData = signature; importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAllAssetsAtPath(sheet.path).OfType<Sprite>().ToArray();
    }

    private static EnemyBrain BuildEnemy(CryptEnemyDefinition enemy, Sheet[] sheets, Dictionary<string, Sprite[]> imported)
    {
        var clips = new Dictionary<string, Sprite[]>();
        foreach (var sheet in sheets)
        foreach (var group in sheet.frames.GroupBy(f => f.state + "_" + f.direction))
            clips[group.Key] = group.OrderBy(f => f.index).Select(f => imported[sheet.path].Single(s => s.name == f.name)).ToArray();
        var go = new GameObject(enemy.displayName);
        try
        {
            var visual = go.AddComponent<SpriteRenderer>(); visual.sprite = clips["idle_down".Replace("idle", clips.ContainsKey("idle_down") ? "idle" : "walk")][0];
            var body = go.AddComponent<Rigidbody2D>(); body.gravityScale = 0f; body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate; body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var collider = go.AddComponent<CircleCollider2D>(); collider.radius = enemy.radius; collider.offset = Vector2.zero;
            var animator = go.AddComponent<EnemySpriteAnimator>(); var animation = new SerializedObject(animator);
            foreach (string state in new[] { "idle", "walk", "attack", "hurt", "special", "death" })
            foreach (var direction in new[] { ("Down","down"), ("Left","left"), ("Side","right"), ("Up","up") })
            {
                Sprite[] source;
                if (state == "special" && enemy.tier < CryptEnemyTier.MiniBoss) source = Array.Empty<Sprite>();
                else if (!clips.TryGetValue(state + "_" + direction.Item2, out source))
                {
                    if (!clips.TryGetValue((state == "idle" ? "walk" : "idle") + "_" + direction.Item2, out source)) source = new[] { visual.sprite };
                }
                var property = animation.FindProperty(state + direction.Item1); property.arraySize = source.Length;
                for (int i = 0; i < source.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = source[i];
            }
            animation.ApplyModifiedPropertiesWithoutUndo();
            var brain = go.AddComponent<EnemyBrain>(); var data = new SerializedObject(brain);
            data.FindProperty("enemyId").stringValue = enemy.id; data.FindProperty("maxHealth").intValue = enemy.health;
            data.FindProperty("damage").intValue = enemy.damage; data.FindProperty("moveSpeed").floatValue = enemy.speed;
            data.FindProperty("startsIdle").boolValue = true; data.ApplyModifiedPropertiesWithoutUndo();
            go.AddComponent<CryptEnemyCombat>(); go.AddComponent<CryptReadability>(); go.AddComponent<CryptDepthSorting>();
            var bar = new GameObject("HP"); bar.transform.SetParent(go.transform, false);
            bar.transform.localPosition = new Vector3(0f, Mathf.Clamp(visual.sprite.bounds.size.y * .85f, .8f, 3.4f), 0f);
            bar.AddComponent<CryptReadability>().Radius = .8f;
            var frame = SpriteBox("Frame", bar.transform, visual.sprite, new Color(.12f,.04f,.08f), new Vector2(1f,.12f));
            var fill = SpriteBox("Fill", bar.transform, visual.sprite, enemy.tier == CryptEnemyTier.Elite ? Color.yellow : Color.red, new Vector2(.9f,.08f));
            var hp = bar.AddComponent<EnemyHealthBar>(); var hpData = new SerializedObject(hp); hpData.FindProperty("fill").objectReferenceValue = fill; hpData.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(go, PrefabRoot + "/" + enemy.id + ".prefab").GetComponent<EnemyBrain>();
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }

    private static SpriteRenderer SpriteBox(string name, Transform parent, Sprite unused, Color color, Vector2 size)
    {
        // Reuse the existing white HP pixel, not the character's silhouette.
        var old = AssetDatabase.LoadAssetAtPath<EnemyBrain>(CryptEnemyTestSetup.PrefabRoot + "/CrowArcher.prefab");
        var pixel = old.GetComponentsInChildren<SpriteRenderer>(true).First(s => s.name == "Fill").sprite;
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        var renderer = go.AddComponent<SpriteRenderer>(); renderer.sprite = pixel; renderer.color = color;
        go.transform.localScale = new Vector3(size.x / pixel.bounds.size.x, size.y / pixel.bounds.size.y, 1f); return renderer;
    }

    private static CryptEnemyDefinition E(string id, string name, CryptEnemyTier tier, int hp, int damage, float speed, float cooldown, bool ranged = false)
        => new CryptEnemyDefinition { id=id, displayName=name, tier=tier, health=hp, damage=damage, speed=speed, cooldown=cooldown, ranged=ranged,
            experience=tier==CryptEnemyTier.Regular?3:tier==CryptEnemyTier.Elite?8:tier==CryptEnemyTier.MiniBoss?15:40,
            gold=tier==CryptEnemyTier.Regular?2:tier==CryptEnemyTier.Elite?8:tier==CryptEnemyTier.MiniBoss?15:60,
            radius=tier==CryptEnemyTier.FinalBoss?.7f:tier==CryptEnemyTier.MiniBoss?.55f:tier==CryptEnemyTier.Elite?.45f:.3f,
            tint=id=="poison_toad"?Color.green:ranged?new Color(.4f,.7f,1f):new Color(.9f,.3f,.7f) };
    private static CryptEnemyDefinition[] EnemyDefinitions() => new[] {
        E("bone_rat","Chuột Xương",CryptEnemyTier.Regular,32,8,2.8f,1.4f),
        E("crypt_acolyte","Tín Đồ Hầm Mộ",CryptEnemyTier.Regular,45,10,2.2f,1.6f),
        E("crow_archer","Quạ Xạ Thủ",CryptEnemyTier.Regular,38,9,2f,1.8f,true),
        E("bat_mage","Dơi Pháp Sư",CryptEnemyTier.Regular,34,10,2.4f,2f,true),
        E("corpse_maggot","Giòi Nuốt Xác",CryptEnemyTier.Regular,42,10,2.3f,1.6f),
        E("poison_toad","Cóc Độc",CryptEnemyTier.Regular,50,11,1.6f,2f,true),
        E("blood_spider","Nhện Chúa Máu",CryptEnemyTier.Elite,110,14,2.6f,1.7f),
        E("hellhound","Sói Địa Ngục",CryptEnemyTier.Elite,110,15,3.1f,1.6f),
        E("evil_eye","Nhãn Ma",CryptEnemyTier.Regular,45,12,1.8f,2f,true),
        E("chain_executioner","Đao Phủ Xiềng Xích",CryptEnemyTier.MiniBoss,180,14,2f,1.8f),
        E("night_witch","Dạ Nữ Vu",CryptEnemyTier.MiniBoss,200,12,1.8f,1.9f,true),
        E("venom_serpent_priestess","Xà Nữ Độc",CryptEnemyTier.MiniBoss,220,14,2.1f,1.8f),
        E("four_armed_demon","Ma Vương Bốn Tay",CryptEnemyTier.MiniBoss,240,16,1.8f,2f),
        E("abyss_overlord","Lãnh Chúa Vực Thẳm",CryptEnemyTier.FinalBoss,650,18,2.2f,1.8f)
    };
    private static CryptGateDefinition Gate(string id, Vector2 p, Vector2 size, int opens, int a, int b)
        => new CryptGateDefinition { id=id, center=p, size=size, opensAfterZone=opens, sideA=a, sideB=b };
    private static CryptSpawn S(string id, int x, int y) => new CryptSpawn { enemyId=id, cell=new Vector2Int(x,y) };
    private static CryptWave W(float delay, bool interact, params CryptSpawn[] enemies) => new CryptWave { delay=delay, needsInteraction=interact, enemies=enemies };
    private static CryptZone[] Zones(Manifest manifest)
    {
        var zones = new[] {
            new CryptZone { displayName="Lối vào", sealName="Ấn Cổng", rewardItem="I127", triggerCell=new Vector2Int(6,-12), triggerSize=new Vector2(10.2f,1.2f), sealCell=new Vector2Int(7,-18),
                waves=new[] { W(0f,false,S("bone_rat",6,-14),S("bone_rat",8,-14)), W(1.5f,false,S("bone_rat",8,-14),S("crypt_acolyte",5,-17)), W(2f,false,S("chain_executioner",9,-19),S("bone_rat",5,-17),S("crypt_acolyte",7,-18)) } },
            new CryptZone { displayName="Hành lang cổ", sealName="Ấn Bóng", rewardItem="I130", triggerCell=new Vector2Int(17,-12), triggerSize=new Vector2(10.2f,2.2f), sealCell=new Vector2Int(19,-17),
                waves=new[] { W(0f,false,S("crow_archer",16,-10),S("bat_mage",17,-13)), W(1.5f,false,S("crow_archer",19,-17),S("bat_mage",20,-18)), W(2f,false,S("night_witch",19,-17)) } },
            new CryptZone { displayName="Phòng nguyền rủa", sealName="Ấn Nguyền", rewardItem="I127", triggerCell=new Vector2Int(20,-21), triggerSize=new Vector2(6f,1.2f), sealCell=new Vector2Int(22,-24),
                waves=new[] { W(.8f,false,S("corpse_maggot",18,-23),S("corpse_maggot",22,-22),S("poison_toad",24,-23)), W(1.5f,false,S("blood_spider",27,-24),S("poison_toad",24,-23)), W(2f,false,S("venom_serpent_priestess",22,-24)) } },
            new CryptZone { displayName="Điện thờ cổ", sealName="Ấn Điện", rewardItem="I127", triggerCell=new Vector2Int(31,-10), triggerSize=new Vector2(2f,2f), sealCell=new Vector2Int(33,-9),
                waves=new[] { W(0f,false,S("crypt_acolyte",31,-10),S("evil_eye",28,-9)), W(1.5f,true,S("hellhound",28,-9),S("evil_eye",33,-9)), W(2f,false,S("four_armed_demon",32,-6),S("evil_eye",34,-7)) } },
            new CryptZone { displayName="Phòng Boss", triggerCell=new Vector2Int(44,-12), triggerSize=new Vector2(2f,2f), waves=Array.Empty<CryptWave>() }
        };
        Vector2Int[][] markers = {
            new[] { new Vector2Int(6,-14),new Vector2Int(8,-14),new Vector2Int(5,-17),new Vector2Int(9,-19),new Vector2Int(7,-18),new Vector2Int(6,-20) },
            new[] { new Vector2Int(16,-10),new Vector2Int(17,-13),new Vector2Int(19,-17),new Vector2Int(20,-18),new Vector2Int(18,-10),new Vector2Int(19,-18) },
            new[] { new Vector2Int(18,-23),new Vector2Int(24,-23),new Vector2Int(27,-24),new Vector2Int(21,-20),new Vector2Int(22,-24),new Vector2Int(22,-22) },
            new[] { new Vector2Int(28,-9),new Vector2Int(32,-6),new Vector2Int(36,-8),new Vector2Int(31,-10),new Vector2Int(33,-9),new Vector2Int(34,-7) },
            new[] { new Vector2Int(45,-10),new Vector2Int(48,-12),new Vector2Int(46,-15),new Vector2Int(49,-7),new Vector2Int(46,-12),new Vector2Int(47,-14) }
        };
        for (int i=0;i<zones.Length;i++) { zones[i].markers=markers[i]; zones[i].floorCells=manifest.zones[i].cells; }
        return zones;
    }
}
