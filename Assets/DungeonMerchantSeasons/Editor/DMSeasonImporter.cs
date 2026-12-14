using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class DMSeasonImporter
{
    [System.Serializable] class Clip { public string name; public int row, frames, fps; public bool loop; }
    [System.Serializable] class Sheet { public string file; public int cellW, cellH, ppu, border; public float pivotX, pivotY; public bool animator; public Clip[] clips; }
    [System.Serializable] class Manifest { public Sheet[] sheets; }
    const string Root = "Assets/DungeonMerchantSeasons";

    [MenuItem("Tools/Dungeon Merchant/Import Season Assets")]
    static void Run()
    {
        var m = JsonUtility.FromJson<Manifest>(File.ReadAllText(Root + "/Data/manifest.json"));
        foreach (var s in m.sheets)
        {
            Setup(s);
            if (s.clips.Length > 0) Animate(s);
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Dungeon Merchant: đã import {m.sheets.Length} sheet.");
    }

    static void Setup(Sheet s)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath($"{Root}/{s.file}");
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = s.clips.Length > 0 ? SpriteImportMode.Multiple : SpriteImportMode.Single;
        var st = new TextureImporterSettings();
        imp.ReadTextureSettings(st);
        st.spritePixelsPerUnit = s.ppu;
        st.spriteAlignment = (int)SpriteAlignment.Custom;
        st.spritePivot = new Vector2(s.pivotX, s.pivotY);
        st.spriteBorder = Vector4.one * s.border;
        st.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(st);
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.maxTextureSize = 4096;
        imp.SaveAndReimport();
        if (s.clips.Length == 0) return;

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dp = factory.GetSpriteEditorDataProviderFromObject(imp);
        dp.InitSpriteEditorDataProvider();
        var old = dp.GetSpriteRects().GroupBy(r => r.name).ToDictionary(g => g.Key, g => g.First().spriteID);
        int rows = s.clips.Max(c => c.row) + 1;
        string stem = Path.GetFileNameWithoutExtension(s.file);
        var rects = new List<SpriteRect>();
        foreach (var c in s.clips)
            for (int i = 0; i < c.frames; i++)
            {
                string n = $"{stem}_{c.name}_{i}";
                rects.Add(new SpriteRect
                {
                    name = n,
                    spriteID = old.TryGetValue(n, out var id) ? id : GUID.Generate(),
                    rect = new Rect(i * s.cellW, (rows - 1 - c.row) * s.cellH, s.cellW, s.cellH),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(s.pivotX, s.pivotY)
                });
            }
        dp.SetSpriteRects(rects.ToArray());
        dp.GetDataProvider<ISpriteNameFileIdDataProvider>()
          .SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
        dp.Apply();
        imp.SaveAndReimport();
    }

    static void Animate(Sheet s)
    {
        string path = $"{Root}/{s.file}", stem = Path.GetFileNameWithoutExtension(s.file);
        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(x => x.name);
        string dir = $"{Root}/Animations/{stem}";
        Directory.CreateDirectory(dir);
        AssetDatabase.Refresh();
        var clips = new Dictionary<string, AnimationClip>();
        foreach (var c in s.clips)
        {
            string cp = $"{dir}/{stem}_{c.name}.anim";
            var ac = AssetDatabase.LoadAssetAtPath<AnimationClip>(cp);
            if (ac == null) { ac = new AnimationClip(); AssetDatabase.CreateAsset(ac, cp); }
            ac.frameRate = c.fps;
            var keys = Enumerable.Range(0, c.frames).Select(i => new ObjectReferenceKeyframe
                { time = i / (float)c.fps, value = sprites[$"{stem}_{c.name}_{i}"] }).ToArray();
            AnimationUtility.SetObjectReferenceCurve(ac, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
            var set = AnimationUtility.GetAnimationClipSettings(ac);
            set.loopTime = c.loop;
            AnimationUtility.SetAnimationClipSettings(ac, set);
            clips[c.name] = ac;
        }
        if (s.animator) Controller($"{dir}/{stem}.controller", clips);
    }

    static void Controller(string path, Dictionary<string, AnimationClip> clips)
    {
        if (File.Exists(path)) return; // giữ nguyên controller bạn đã chỉnh
        var ctl = AnimatorController.CreateAnimatorControllerAtPath(path);
        ctl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctl.AddParameter("Dead", AnimatorControllerParameterType.Bool);
        var sm = ctl.layers[0].stateMachine;
        var st = clips.ToDictionary(k => k.Key, k => { var x = sm.AddState(k.Key); x.motion = k.Value; return x; });
        var home = st.ContainsKey("idle") ? st["idle"] : st.Values.First();
        sm.defaultState = st.ContainsKey("appear") ? st["appear"] : home;
        if (st.ContainsKey("appear")) Back(st["appear"], home);
        if (st.ContainsKey("move"))
        {
            var a = home.AddTransition(st["move"]); a.hasExitTime = false; a.duration = 0;
            a.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            var b = st["move"].AddTransition(home); b.hasExitTime = false; b.duration = 0;
            b.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        }
        foreach (var (state, trigger) in new[] { ("attack", "Attack"), ("hurt", "Hurt"), ("special", "Special") })
        {
            if (!st.ContainsKey(state)) continue;
            ctl.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
            var t = sm.AddAnyStateTransition(st[state]); t.hasExitTime = false; t.duration = 0;
            t.AddCondition(AnimatorConditionMode.If, 0, trigger);
            t.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");
            Back(st[state], home);
        }
        if (st.ContainsKey("death"))
        {
            var t = sm.AddAnyStateTransition(st["death"]); t.hasExitTime = false; t.duration = 0; t.canTransitionToSelf = false;
            t.AddCondition(AnimatorConditionMode.If, 0, "Dead");
        }
    }

    static void Back(AnimatorState from, AnimatorState to)
    {
        var t = from.AddTransition(to); t.hasExitTime = true; t.exitTime = 1; t.duration = 0;
    }
}
