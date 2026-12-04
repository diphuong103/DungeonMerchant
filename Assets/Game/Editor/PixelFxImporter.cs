using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using DungeonMerchant.Player;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public sealed class PixelFxImporter : AssetPostprocessor
{
    public const string Root = "Assets/Game/Resources/PixelFX";
    [Serializable] public sealed class RectData { public int x, y, w, h; }
    [Serializable] public sealed class FrameData { public string filename; public RectData frame; public int duration; }
    [Serializable] public sealed class FxData { public float fps; public bool loop; public float[] pivot; public float width; }
    [Serializable] public sealed class MetaData { public RectData size; public FxData pixelfx; }
    [Serializable] public sealed class Sheet { public FrameData[] frames; public MetaData meta; }
    private static bool scheduled;

    private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] old)
    {
        if (scheduled || !imported.Any(p => p.StartsWith(Root + "/", StringComparison.Ordinal) && (p.EndsWith(".png") || p.EndsWith(".json")))) return;
        scheduled = true;
        EditorApplication.delayCall += () => { scheduled = false; ImportAll(); };
    }

    [MenuItem("Dungeon Merchant/Skills/Import PixelFX Sheets")]
    public static void ImportAll()
    {
        if (!Directory.Exists(Root)) return;
        foreach (string path in Directory.GetFiles(Root, "*.png")) ImportSheet(path.Replace('\\', '/'));
    }
    public static void ImportSheet(string path)
    {
        string jsonPath = Path.ChangeExtension(path, ".json");
        if (!File.Exists(jsonPath)) return;
        string json = File.ReadAllText(jsonPath);
        Sheet sheet = JsonUtility.FromJson<Sheet>(json);
        if (sheet?.frames == null || sheet.meta?.pixelfx?.pivot == null) throw new InvalidDataException(jsonPath);
        string hash;
        using (var md5 = MD5.Create()) hash = BitConverter.ToString(md5.ComputeHash(Encoding.UTF8.GetBytes(json))).Replace("-", "");
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) { AssetDatabase.ImportAsset(path); importer = AssetImporter.GetAtPath(path) as TextureImporter; }
        if (importer.userData == "PixelFX:" + hash) return;
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.filterMode = FilterMode.Point; importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
        importer.spritePixelsPerUnit = 80f; importer.maxTextureSize = 4096;
        importer.wrapMode = TextureWrapMode.Clamp;
        var factories = new SpriteDataProviderFactories(); factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer); provider.InitSpriteEditorDataProvider();
        var rects = new List<SpriteRect>();
        var pairs = new List<SpriteNameFileIdPair>();
        for (int i = 0; i < sheet.frames.Length; i++)
        {
            var f = sheet.frames[i].frame;
            string name = Path.GetFileNameWithoutExtension(path) + "_" + i.ToString("D4");
            string id;
            using (var md5 = MD5.Create()) id = BitConverter.ToString(md5.ComputeHash(Encoding.UTF8.GetBytes(path + "/" + name))).Replace("-", "").ToLowerInvariant();
            var guid = new GUID(id);
            rects.Add(new SpriteRect { name = name, spriteID = guid,
                rect = new Rect(f.x, sheet.meta.size.h - f.y - f.h, f.w, f.h), alignment = SpriteAlignment.Custom,
                pivot = new Vector2(sheet.meta.pixelfx.pivot[0] / f.w, 1f - sheet.meta.pixelfx.pivot[1] / f.h) });
            pairs.Add(new SpriteNameFileIdPair(name, guid));
        }
        provider.SetSpriteRects(rects.ToArray());
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(pairs);
        provider.Apply(); importer.userData = "PixelFX:" + hash; importer.SaveAndReimport();
    }

    private static SkillVfxClip Clip(string name, float width = 0f, int order = 2)
    {
        var frames = AssetDatabase.LoadAllAssetsAtPath(Root + "/" + name + ".png").OfType<Sprite>().OrderBy(f => f.name, StringComparer.Ordinal).ToArray();
        var sheet = JsonUtility.FromJson<Sheet>(File.ReadAllText(Root + "/" + name + ".json"));
        return new SkillVfxClip { frames = frames, fps = sheet.meta.pixelfx.fps,
            width = width > 0f ? width : sheet.meta.pixelfx.width, orderOffset = order };
    }
    private static SkillVfxClip Legacy(string name, float fps, float width = 0f, int order = 2)
    {
        var frames = Resources.LoadAll<Sprite>(name);
        Array.Sort(frames, (a, b) => SkillVfxLibrary.CompareFrameNames(a.name, b.name));
        return new SkillVfxClip { frames = frames, fps = fps, width = width, orderOffset = order };
    }
    [MenuItem("Dungeon Merchant/Skills/Rebuild Presentation Catalog")]
    public static void RebuildCatalog()
    {
        ImportAll();
        const string path = "Assets/Game/Resources/SkillPresentationCatalog.asset";
        var catalog = AssetDatabase.LoadAssetAtPath<SkillPresentationCatalog>(path);
        if (catalog == null) { catalog = ScriptableObject.CreateInstance<SkillPresentationCatalog>(); AssetDatabase.CreateAsset(catalog, path); }
        var database = Resources.Load<PlayerWeaponVisualDatabase>("PlayerWeaponVisualDatabase");
        var profiles = new List<SkillPresentationProfile>();
        foreach (var def in SpellCatalog.Spells)
        {
            var p = new SkillPresentationProfile { spellId = def.id,
                characterFrames = def.IsPhysical ? Legacy("SkillFX/Character/" + def.id + "_char", 13f).frames : database.baseCast,
                characterFps = def.IsPhysical ? def.id == "sword_whirlwind" ? 16f : 13f : 10f,
                releaseFrame = def.id == "sword_soul_wave" ? 6 : def.id == "sword_dash" || def.id == "bow_backstep" || def.id == "sword_whirlwind" ? 0 : 4,
                impact = Clip("sword_hit"), strongImpact = def.id == "shockwave" || def.id == "sword_cleave" || def.id == "flame_nova" };
            switch (def.id)
            {
                case "fireball":
                    p.projectile = Clip("fireball"); p.impact = Clip("fire_explosion"); p.impactOnExpire = true;
                    p.projectileOriginOffset = new Vector2(0f, -0.08f); p.characterMaterial = FireballCastMaterial(); break;
                case "ice_shard": p.projectile = Clip("ice_lance"); p.impact = Clip("ice_hit"); break;
                case "arcane_barrier": p.auraStart = Clip("shield_start",1.35f); p.auraLoop = Clip("shield_front",1.35f); p.auraEnd = Clip("shield_end",1.35f); p.ground = Clip("shield_back", 1.15f, -1); break;
                case "shockwave": p.cast = Clip("shockwave", order:-1); p.impact = Clip("fire_hit"); break;
                case "shadow_bolt": p.projectile = Clip("shadow_bolt"); p.impact = Clip("shadow_hit"); break;
                case "wind_haste":
                    p.useOriginalVfx = true; p.impact = null;
                    p.auraStart = Legacy("SpellFX/wind_haste_cast", 14f); p.auraLoop = Legacy("SpellFX/wind_haste_loop", 12f); break;
                case "flame_nova": p.cast = Clip("flame_nova", order:-1); p.projectile = Clip("fireball", 0.95f); p.impact = Clip("fire_hit"); p.centerBurst = Clip("fire_explosion",0.85f); break;
                case "soul_vortex":
                    p.cast = Clip("soul_vortex", order:-1); p.cast.offset = new Vector2(0f,-0.45f);
                    p.impact = Clip("soul_impact"); p.soulReturn = Clip("soul_wisp"); break;
                case "sword_cleave": p.ground = Clip("sword_dust", order:-1); break;
                case "sword_dash": p.cast = Clip("dash_streak"); break;
                case "sword_whirlwind": p.ground = Clip("sword_dust", order:-1); break;
                case "sword_soul_wave":
                    p.useOriginalVfx = true; p.projectile = Legacy("SkillFX/FX/fx_sword_soul_wave_proj", 12f); p.impact = null; break;
                case "bow_multishot": p.projectile = Clip("arrow_green"); p.alternateProjectile = Clip("arrow_cream"); p.impact = Clip("arrow_hit"); break;
                case "bow_backstep": p.projectile = Clip("arrow_cream"); p.cast = Legacy("SkillFX/FX/fx_bow_backstep_chevron", 14f); p.impact = Clip("arrow_hit"); break;
                case "bow_pierce":
                    p.useOriginalVfx = true; p.projectile = Legacy("SkillFX/FX/fx_bow_pierce_arrow", 12f);
                    p.impact = Legacy("SkillFX/FX/fx_bow_pierce_ring", 14f); break;
                case "bow_soul_rain":
                    p.useOriginalVfx = true; p.projectile = Legacy("SkillFX/FX/fx_bow_soul_rain_falling_arrow_cyan", 12f);
                    p.alternateProjectile = Legacy("SkillFX/FX/fx_bow_soul_rain_falling_arrow_violet", 12f);
                    p.ground = Legacy("SkillFX/FX/fx_bow_soul_rain_ground_ring", 8f);
                    p.impact = Legacy("SkillFX/FX/fx_bow_soul_rain_impact", 16f); break;
            }
            if (def.id == "arcane_barrier")
            {
                p.auraStart.offset = p.auraLoop.offset = p.auraEnd.offset = new Vector2(0f,-0.4f);
                if (def.id == "arcane_barrier") p.ground.offset = new Vector2(0f,-0.4f);
            }
            if (def.id == "shockwave" || def.id == "flame_nova" || def.id == "sword_dash")
                p.cast.offset = new Vector2(0f,-0.35f);
            if (def.id == "sword_cleave" || def.id == "sword_whirlwind") p.ground.offset = new Vector2(0f,-0.35f);
            profiles.Add(p);
        }
        catalog.profiles = profiles.ToArray(); EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        Debug.Log("[SkillVFX] Built " + catalog.profiles.Length + " presentation profiles.");
    }

    private static Material FireballCastMaterial()
    {
        const string folder = "Assets/Game/Resources/SkillMaterials";
        const string path = folder + "/FireballCast.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("DungeonMerchant/Skill Cast Fire");
        if (shader == null) throw new InvalidDataException("Missing fireball cast shader");
        if (material == null)
        {
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Game/Resources", "SkillMaterials");
            material = new Material(shader); AssetDatabase.CreateAsset(material, path);
        }
        else if (material.shader != shader) { material.shader = shader; EditorUtility.SetDirty(material); }
        return material;
    }
}
