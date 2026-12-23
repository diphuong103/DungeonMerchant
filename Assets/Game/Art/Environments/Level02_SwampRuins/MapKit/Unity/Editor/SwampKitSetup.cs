// Swamp Map Kit - cong cu thiet lap tu dong (Unity 2021.3+, can package 2D Sprite + 2D Tilemap Editor).
// Cach dung: copy ca thu muc swamp_map_kit vao  Assets/SwampMapKit  (giu nguyen cau truc), roi chay menu "Swamp Kit" theo thu tu 1 -> 5.
// Luu y: script chua duoc chay thu tren Unity that; neu phien ban Unity cua ban bao loi API, doc README.md muc "Lam tay".
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

public static class SwampKitSetup
{
    const string Root = "Assets/SwampMapKit";
    const string Gen = Root + "/Generated";

    [Serializable] class Piece { public string name; public int cx, cy, nx, ny; public string collider; }
    [Serializable] class Sheet { public string name, path, sortingLayer; public int w, h, cell; public Piece[] pieces; }
    [Serializable] class Asset { public string name, layer, path, sortingLayer; public int w, h, colW, colH; public float pivotX, pivotY; }
    [Serializable] class Anim { public string name, path, sortingLayer; public int frames, cellW, cellH, colW, colH; public float fps; public bool loop; }
    [Serializable] class Manifest { public int ppu; public string[] sortingLayers; public Sheet[] sheets; public Asset[] assets; public Anim[] animations; }

    static Manifest Load()
    {
        var p = Root + "/Unity/manifest_unity.json";
        var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(p);
        if (ta == null) throw new Exception("Khong tim thay " + p + " - hay copy kit vao " + Root);
        return JsonUtility.FromJson<Manifest>(ta.text);
    }

    // ---------------------------------------------------------------- 1
    [MenuItem("Swamp Kit/1. Setup project (Sorting Layers + Y-sort)")]
    public static void SetupProject()
    {
        var m = Load();
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tm.FindProperty("m_SortingLayers");
        foreach (var name in m.sortingLayers)
        {
            bool found = false;
            for (int i = 0; i < layers.arraySize; i++)
                if (layers.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == name) found = true;
            if (found) continue;
            layers.InsertArrayElementAtIndex(layers.arraySize);
            var e = layers.GetArrayElementAtIndex(layers.arraySize - 1);
            e.FindPropertyRelative("name").stringValue = name;
            e.FindPropertyRelative("uniqueID").uintValue = (uint)Mathf.Abs(name.GetHashCode());
            e.FindPropertyRelative("locked").boolValue = false;
        }
        tm.ApplyModifiedProperties();
        // Sprite dung sau thi ve sau: truc sap xep = Y
        GraphicsSettings.transparencySortMode = TransparencySortMode.CustomAxis;
        GraphicsSettings.transparencySortAxis = new Vector3(0f, 1f, 0f);
        Debug.Log("[SwampKit] Da them Sorting Layers va bat Custom Axis (0,1,0).");
    }

    // ---------------------------------------------------------------- 2
    [MenuItem("Swamp Kit/2. Import textures (PPU 48, Point, slice)")]
    public static void ImportTextures()
    {
        var m = Load();
        foreach (var a in m.assets) ConfigureSingle(Root + "/" + a.path, new Vector2(a.pivotX, a.pivotY), m.ppu);
        foreach (var s in m.sheets) ConfigureGrid(Root + "/" + s.path, s.w, s.h, s.cell, s.name, m.ppu);
        foreach (var an in m.animations) ConfigureAnim(Root + "/" + an.path, an, m.ppu);
        AssetDatabase.Refresh();
        Debug.Log("[SwampKit] Import xong.");
    }

    static TextureImporter Base(string path, int ppu, bool multiple)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        if (imp == null) { Debug.LogWarning("Thieu file: " + path); return null; }
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = multiple ? SpriteImportMode.Multiple : SpriteImportMode.Single;
        imp.spritePixelsPerUnit = ppu;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        return imp;
    }

    static void ConfigureSingle(string path, Vector2 pivot, int ppu)
    {
        var imp = Base(path, ppu, false); if (imp == null) return;
        var s = new TextureImporterSettings(); imp.ReadTextureSettings(s);
        s.spriteAlignment = (int)SpriteAlignment.Custom; s.spritePivot = pivot;   // giua day
        imp.SetTextureSettings(s);
        imp.SaveAndReimport();
    }

    static void Slice(TextureImporter imp, List<SpriteRect> rects)
    {
        var f = new SpriteDataProviderFactories(); f.Init();
        var dp = f.GetSpriteEditorDataProviderFromObject(imp);
        dp.InitSpriteEditorDataProvider();
        dp.SetSpriteRects(rects.ToArray());
        dp.Apply();
        imp.SaveAndReimport();
    }

    static void ConfigureGrid(string path, int w, int h, int cell, string sheetName, int ppu)
    {
        var imp = Base(path, ppu, true); if (imp == null) return;
        var rects = new List<SpriteRect>();
        for (int cy = 0; cy < h / cell; cy++)
            for (int cx = 0; cx < w / cell; cx++)
                rects.Add(new SpriteRect { name = sheetName + "_" + cx + "_" + cy, rect = new Rect(cx * cell, h - (cy + 1) * cell, cell, cell),
                    alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f), spriteID = GUID.Generate() });
        Slice(imp, rects);
    }

    static void ConfigureAnim(string path, Anim a, int ppu)
    {
        var imp = Base(path, ppu, true); if (imp == null) return;
        var rects = new List<SpriteRect>();
        for (int i = 0; i < a.frames; i++)
            rects.Add(new SpriteRect { name = a.name + "_" + i, rect = new Rect(i * a.cellW, 0, a.cellW, a.cellH),
                alignment = SpriteAlignment.Custom, pivot = new Vector2(0.5f, 0f), spriteID = GUID.Generate() });
        Slice(imp, rects);
    }

    // ---------------------------------------------------------------- 3
    [MenuItem("Swamp Kit/3. Create Tiles + Palette + Prefabs + Animations")]
    public static void CreateAssets()
    {
        var m = Load();
        Directory.CreateDirectory(Gen + "/Tiles"); Directory.CreateDirectory(Gen + "/Prefabs"); Directory.CreateDirectory(Gen + "/Anim");

        // ---- Tiles (collider dung theo tung manh) + Palette giu nguyen bo cuc luoi
        var palGo = new GameObject("TP Swamp 48px");
        palGo.AddComponent<Grid>().cellSize = Vector3.one;
        var palMap = new GameObject("Layer1"); palMap.transform.SetParent(palGo.transform);
        var tmap = palMap.AddComponent<Tilemap>(); palMap.AddComponent<TilemapRenderer>();
        int yOffset = 0;
        foreach (var s in m.sheets)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(Root + "/" + s.path).OfType<Sprite>().ToDictionary(x => x.name);
            Directory.CreateDirectory(Gen + "/Tiles/" + s.name);
            foreach (var p in s.pieces)
                for (int dy = 0; dy < p.ny; dy++)
                    for (int dx = 0; dx < p.nx; dx++)
                    {
                        int cx = p.cx + dx, cy = p.cy + dy; string key = s.name + "_" + cx + "_" + cy;
                        if (!sprites.TryGetValue(key, out var spr)) continue;
                        var tile = ScriptableObject.CreateInstance<Tile>();
                        tile.sprite = spr;
                        tile.colliderType = p.collider == "Grid" ? Tile.ColliderType.Grid : Tile.ColliderType.None;
                        AssetDatabase.CreateAsset(tile, Gen + "/Tiles/" + s.name + "/" + p.name + "_" + dx + "_" + dy + ".asset");
                        tmap.SetTile(new Vector3Int(cx, -(cy + yOffset), 0), tile);
                    }
            yOffset += s.h / s.cell + 1;
        }
        var palPath = Gen + "/TP Swamp 48px.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(palGo, palPath);
        UnityEngine.Object.DestroyImmediate(palGo);
        var gp = ScriptableObject.CreateInstance<GridPalette>(); gp.name = "Palette Settings";
        AssetDatabase.AddObjectToAsset(gp, prefab);
        AssetDatabase.SaveAssets();

        // ---- Prefab cho object / detail / overlay (pivot day, collider o chan)
        foreach (var a in m.assets)
        {
            var spr = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/" + a.path); if (spr == null) continue;
            var go = new GameObject(a.name);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = spr; sr.sortingLayerName = a.sortingLayer;
            if (a.colW > 0)
            {
                var bc = go.AddComponent<BoxCollider2D>();
                bc.size = new Vector2(a.colW / (float)m.ppu, a.colH / (float)m.ppu);
                bc.offset = new Vector2(0f, a.colH / 2f / m.ppu);
            }
            Directory.CreateDirectory(Gen + "/Prefabs/" + a.layer);
            PrefabUtility.SaveAsPrefabAsset(go, Gen + "/Prefabs/" + a.layer + "/" + a.name + ".prefab");
            UnityEngine.Object.DestroyImmediate(go);
        }

        // ---- Animation: clip + controller + prefab
        foreach (var an in m.animations)
        {
            var frames = AssetDatabase.LoadAllAssetsAtPath(Root + "/" + an.path).OfType<Sprite>()
                .OrderBy(x => int.Parse(x.name.Substring(x.name.LastIndexOf('_') + 1))).ToArray();
            if (frames.Length == 0) continue;
            var clip = new AnimationClip { frameRate = an.fps, name = an.name };
            var binding = new EditorCurveBinding { type = typeof(SpriteRenderer), path = "", propertyName = "m_Sprite" };
            var keys = new ObjectReferenceKeyframe[frames.Length + 1];
            for (int i = 0; i < frames.Length; i++) keys[i] = new ObjectReferenceKeyframe { time = i / an.fps, value = frames[i] };
            keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / an.fps, value = frames[frames.Length - 1] };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            var st = AnimationUtility.GetAnimationClipSettings(clip); st.loopTime = an.loop; AnimationUtility.SetAnimationClipSettings(clip, st);
            AssetDatabase.CreateAsset(clip, Gen + "/Anim/" + an.name + ".anim");
            var ctrl = AnimatorController.CreateAnimatorControllerAtPathWithClip(Gen + "/Anim/" + an.name + ".controller", clip);

            var go = new GameObject(an.name);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = frames[0]; sr.sortingLayerName = an.sortingLayer;
            go.AddComponent<Animator>().runtimeAnimatorController = ctrl;
            if (an.colW > 0)
            {
                var bc = go.AddComponent<BoxCollider2D>();
                bc.size = new Vector2(an.colW / (float)m.ppu, an.colH / (float)m.ppu); bc.offset = new Vector2(0f, an.colH / 2f / m.ppu);
            }
            PrefabUtility.SaveAsPrefabAsset(go, Gen + "/Prefabs/Objects/anim_" + an.name + ".prefab");
            UnityEngine.Object.DestroyImmediate(go);
        }
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        Debug.Log("[SwampKit] Da tao Tiles, Palette (" + palPath + "), Prefabs, Animations trong " + Gen);
    }

    // ---------------------------------------------------------------- 4
    [MenuItem("Swamp Kit/4. Create map scene skeleton")]
    public static void CreateScene()
    {
        var grid = new GameObject("Grid"); grid.AddComponent<Grid>().cellSize = Vector3.one;
        // ten, sortingLayer, collider, che do render
        var defs = new (string n, string layer, bool col, bool individual)[]
        {
            ("Ground", "Ground", false, false), ("Water", "Water", true, false), ("GroundDetail", "GroundDetail", false, false),
            ("Walls", "Walls", true, true), ("Overlay", "Overlay", false, true)
        };
        foreach (var d in defs)
        {
            var go = new GameObject(d.n); go.transform.SetParent(grid.transform);
            go.AddComponent<Tilemap>();
            var tr = go.AddComponent<TilemapRenderer>(); tr.sortingLayerName = d.layer;
            if (d.individual) tr.mode = TilemapRenderer.Mode.Individual;   // moi o tu sap xep theo Y
            if (d.col)
            {
                var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Static;
                var tc = go.AddComponent<TilemapCollider2D>(); tc.compositeOperation = Collider2D.CompositeOperation.Merge;
                go.AddComponent<CompositeCollider2D>();
            }
        }
        new GameObject("Objects").transform.SetParent(null);   // keo prefab vat the vao day
        Debug.Log("[SwampKit] Da tao Grid + Tilemap. Mo Window > 2D > Tile Palette, chon 'TP Swamp 48px' roi ve theo thu tu Ground > Water > Walls.");
    }

    // ---------------------------------------------------------------- 5
    [MenuItem("Swamp Kit/5. Create player template")]
    public static void CreatePlayer()
    {
        var go = new GameObject("Player");
        var sr = go.AddComponent<SpriteRenderer>(); sr.sortingLayerName = "Objects";   // cung lop voi cay/da -> tu sap xep theo Y
        var rb = go.AddComponent<Rigidbody2D>(); rb.gravityScale = 0; rb.freezeRotation = true;
        var bc = go.AddComponent<BoxCollider2D>(); bc.size = new Vector2(0.35f, 0.16f); bc.offset = new Vector2(0f, 0.08f);  // chi o ban chan
        go.AddComponent<SwampPlayerController>();
        Selection.activeGameObject = go;
        Debug.Log("[SwampKit] Gan sprite nhan vat (pivot = giua day) vao SpriteRenderer.");
    }
}
#endif

