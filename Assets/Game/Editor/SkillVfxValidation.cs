using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using DungeonMerchant.Player;
using UnityEditor;
using UnityEngine;

public static class SkillVfxValidation
{
    [MenuItem("Dungeon Merchant/Skills/Validate Presentation")]
    public static void ValidateMenu() { Validate(); }

    public static string Validate()
    {
        var checks = new List<string>();
        Action<bool, string> check = (ok, message) => { if (!ok) throw new InvalidOperationException(message); checks.Add(message); };
        var catalog = Resources.Load<SkillPresentationCatalog>("SkillPresentationCatalog");
        check(catalog != null && catalog.profiles.Length == 16, "16 presentation profiles");
        check(catalog.profiles.Select(p => p.spellId).Distinct().Count() == 16, "Unique spell IDs");
        foreach (var def in SpellCatalog.Spells)
        {
            var p = catalog.Find(def.id);
            check(p != null, def.id + ": valid character animation and release frame");
            if (!def.IsPhysical) check(p.releaseFrame == 4 && p.characterFps == 10f, def.id + ": magic timing");
            foreach (var clip in new[] { p.cast, p.projectile, p.alternateProjectile, p.impact, p.auraStart, p.auraLoop, p.auraEnd, p.ground, p.soulReturn, p.centerBurst })
                if (clip != null && clip.frames != null && clip.frames.Length > 0)
                    check(clip.IsValid && clip.fps > 0f, def.id + ": clip references resolve");
            if (new[] { "SingleProjectile", "PiercingProjectile", "FanProjectile", "RadialNova", "SwordWaveProjectile", "BowFanVolley", "BowBackstepShot", "BowPiercingShot", "BowArrowRain" }.Contains(def.castType))
                check(p.projectile != null && p.projectile.IsValid, def.id + ": projectile clip");
        }
        foreach (string path in new[] { "SpellFX/fireball_projectile", "SkillFX/Character/sword_soul_wave_char", "SpellFX/flame_nova_burst" })
        {
            var frames = SkillVfxLibrary.GetFrames(path);
            check(frames.Length > 0, path + ": frames exist");
            for (int i = 0; i < frames.Length; i++)
                check(int.Parse(frames[i].name.Substring(frames[i].name.LastIndexOf('_') + 1)) == i, path + ": numeric frame " + i);
        }
        var names = Enumerable.Range(0, 101).Select(i => "frame_" + i).Reverse().ToArray();
        Array.Sort(names, SkillVfxLibrary.CompareFrameNames);
        check(names[10] == "frame_10" && names[100] == "frame_100", "Unpadded 101-frame sequence sorts numerically");
        foreach (var file in Directory.GetFiles(PixelFxImporter.Root, "*.png"))
        {
            var path = file.Replace('\\', '/');
            var before = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name, s => LocalId(s));
            // Force the importer to execute again, rather than only exercising its unchanged-data shortcut.
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.userData = "";
            PixelFxImporter.ImportSheet(path);
            var after = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            check(after.Length == before.Count && after.All(s => before[s.name] == LocalId(s)), Path.GetFileName(path) + ": stable sprite file IDs after reimport");
            check(importer.filterMode == FilterMode.Point && !importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.Uncompressed,
                Path.GetFileName(path) + ": pixel texture settings");
        }
        Directory.CreateDirectory("Artifacts/SkillVfx");
        string report = "PASS: " + checks.Count + " editor assertions\n" + string.Join("\n", checks);
        File.WriteAllText("Artifacts/SkillVfx/editor-validation.txt", report);
        Debug.Log(report.Split('\n')[0]);
        return report.Split('\n')[0];
    }
    private static long LocalId(UnityEngine.Object value)
    { AssetDatabase.TryGetGUIDAndLocalFileIdentifier(value, out string guid, out long id); return id; }
}
