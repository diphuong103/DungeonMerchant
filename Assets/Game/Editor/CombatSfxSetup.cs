using System.Collections.Generic;
using System.Linq;
using DungeonMerchant.Core;
using UnityEditor;
using UnityEngine;

// [BC-EDITOR][BC-AUDIO] Gán âm thanh chiến đấu vào GameAudioCatalog bằng menu (Dungeon Merchant > Audio).
/// <summary>
/// Upserts the combat cues of GameAudioCatalog with the CC0 clips in Assets/Game/Audio/SFX/Combat
/// (sources in CREDITS.txt there). Other cues are left untouched, so the menu can be re-run safely.
/// </summary>
public static class CombatSfxSetup
{
    private const string CatalogPath = "Assets/Game/Resources/GameAudioCatalog.asset";
    private const string Folder = "Assets/Game/Audio/SFX/Combat/";

    private sealed class Spec
    {
        public string id; public string[] files; public float volume, cooldown, pitch = 1f, jitter;
    }

    private static readonly Spec[] Specs =
    {
        new Spec { id = "attack", files = new[] { "SFX_SwordSwing_01", "SFX_SwordSwing_02", "SFX_SwordSwing_03" }, volume = .55f, cooldown = .06f, jitter = .08f },
        new Spec { id = "attack-heavy", files = new[] { "SFX_SwordHeavy" }, volume = .65f, cooldown = .06f, jitter = .05f },
        new Spec { id = "punch", files = new[] { "SFX_Punch_01", "SFX_Punch_02", "SFX_Punch_03" }, volume = .5f, cooldown = .05f, jitter = .1f },
        new Spec { id = "bow", files = new[] { "SFX_BowShot" }, volume = .6f, cooldown = .05f, jitter = .06f },
        new Spec { id = "impact", files = new[] { "SFX_HitFlesh_01", "SFX_HitFlesh_02", "SFX_HitFlesh_03", "SFX_HitFlesh_04" }, volume = .55f, cooldown = .04f, jitter = .1f },
        new Spec { id = "hurt", files = new[] { "SFX_PlayerHurt_01", "SFX_PlayerHurt_02", "SFX_PlayerHurt_03" }, volume = .6f, cooldown = .2f, jitter = .06f },
        new Spec { id = "weapon-skill", files = new[] { "SFX_SwordSkill_01", "SFX_SwordSkill_02" }, volume = .6f, cooldown = .08f, jitter = .05f },
        new Spec { id = "bow-skill", files = new[] { "SFX_BowSkill" }, volume = .7f, cooldown = .08f, jitter = .05f },
        new Spec { id = "magic-skill", files = new[] { "SFX_Magic_01", "SFX_Magic_02" }, volume = .5f, cooldown = .08f, jitter = .05f },
        new Spec { id = "skill-ice_shard", files = new[] { "SFX_IceSpell" }, volume = .6f, cooldown = .08f, jitter = .05f },
        new Spec { id = "enemy-swing", files = new[] { "SFX_SwordSwing_01", "SFX_SwordSwing_02", "SFX_SwordSwing_03" }, volume = .35f, cooldown = .08f, pitch = .82f, jitter = .06f },
        new Spec { id = "enemy-cast", files = new[] { "SFX_Magic_01" }, volume = .3f, cooldown = .12f, pitch = 1.25f, jitter = .05f },
        new Spec { id = "enemy-death", files = new[] { "SFX_EnemyDeath_01", "SFX_EnemyDeath_02", "SFX_EnemyDeath_03", "SFX_EnemyDeath_04" }, volume = .5f, cooldown = .06f, jitter = .08f },
    };

    public static IEnumerable<string> CueIds => Specs.Select(s => s.id);

    [MenuItem("Dungeon Merchant/Audio/Apply Combat SFX")]
    public static void Apply()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>(CatalogPath);
        if (catalog == null) { Debug.LogError("Missing " + CatalogPath); return; }
        Undo.RecordObject(catalog, "Apply Combat SFX");
        var cues = new List<AudioCatalog.CueEntry>(catalog.cues);
        int missing = 0;
        foreach (var spec in Specs)
        {
            var clips = spec.files.Select(f => AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + f + ".wav")).ToArray();
            missing += clips.Count(c => c == null);
            var entry = cues.Find(c => c.id == spec.id);
            if (entry == null) { entry = new AudioCatalog.CueEntry { id = spec.id }; cues.Add(entry); }
            entry.clip = clips[0];
            entry.variations = clips.Skip(1).Where(c => c != null).ToArray();
            entry.ui = false;
            entry.volume = spec.volume; entry.cooldown = spec.cooldown;
            entry.pitch = spec.pitch; entry.pitchJitter = spec.jitter;
        }
        catalog.cues = cues.ToArray();
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssetIfDirty(catalog);
        if (missing > 0) Debug.LogError("Combat SFX: " + missing + " clip(s) missing in " + Folder);
        else Debug.Log("Combat SFX applied: " + Specs.Length + " cues.");
    }

    [MenuItem("Dungeon Merchant/Audio/Import Settings For Combat SFX")]
    public static void ConfigureImport()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Folder.TrimEnd('/') }))
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            importer.forceToMono = true;
            importer.loadInBackground = false;
            var settings = importer.defaultSampleSettings;
            // Short, frequently played one-shots: decompress on load so playback has no decode latency.
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = .7f;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
    }
}
