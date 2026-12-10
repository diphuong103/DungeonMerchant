// ============================================================================
//  FourSeasonsMapBuilder.cs   (đặt trong Assets/Editor/FourSeasons/)
//  Menu:  Tools > Four Seasons > Build World Map
//
//  Mở rộng scene Gameplay với 4 vùng đất Xuân / Hạ / Thu / Đông theo ảnh minimap:
//   - nền theo mùa + vùng chuyển tiếp (dither), bãi đất trống
//   - sông (autotile 47), suối, hồ, 4 cây cầu gỗ, đường mòn, vách đá
//   - cây lớn/nhỏ, bụi, đá, hoa cỏ, vật trang trí theo mùa (kèm bóng đổ)
//   - collider cho nước / vách đá / thân cây / biên map (tuỳ chọn)
//  Không ghi đè bất kỳ tile nào của khu quảng trường hiện có.
//  Có thể chạy lại nhiều lần: mỗi lần chạy sẽ xoá "FourSeasons World" cũ rồi dựng lại.
// ============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace FourSeasonsWorld
{
    public class FourSeasonsMapBuilder : EditorWindow
    {
        const string RootName = "FourSeasons World";

        // ---- cài đặt hiển thị trong cửa sổ
        string assetRoot = "Assets/FourSeasons";
        string tileFolder = "Assets/FourSeasonsWorld/Tiles";
        string artFolder = "Assets/FourSeasonsWorld/Art";          // chứa FS_PathAutotile_Sand/Dirt/Snow.png
        bool softPaths = true, animatedWater = true, addAmbient = true;
        float waterFps = 3f;
        GenSettings gen = new GenSettings();
        bool addTrees = true, addBushes = true, addRocks = true, addCover = true;
        bool addShadows = true, addColliders = true, centerUsesPlazaGrass = true, setYSort = true, addWind = true;
        Vector2 scroll;

        [MenuItem("Tools/Four Seasons/Build World Map")]
        static void Open()
        {
            var w = GetWindow<FourSeasonsMapBuilder>("Four Seasons Map");
            w.minSize = new Vector2(420, 560);
            w.AutoDetectAssetRoot();
            w.Show();
        }

        // ---------------------------------------------------------------- GUI
        void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("Four Seasons – Mở rộng map gameplay", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Mở scene Gameplay rồi bấm Build. Tool sẽ tạo object \"" + RootName + "\" chứa toàn bộ phần mở rộng. " +
                "Khu quảng trường hiện tại không bị chỉnh sửa. Hãy lưu/commit scene trước khi build; nút Remove sẽ xoá toàn bộ phần mở rộng.",
                MessageType.Info);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Thư mục asset", EditorStyles.boldLabel);
            assetRoot = EditorGUILayout.TextField("Bộ asset FourSeasons", assetRoot);
            if (!AssetDatabase.IsValidFolder(assetRoot))
                EditorGUILayout.HelpBox("Không tìm thấy thư mục này. Hãy kéo thư mục FourSeasons (đã giải nén) vào Assets/ rồi nhập đúng đường dẫn.", MessageType.Warning);
            if (GUILayout.Button("Tự dò thư mục FourSeasons")) AutoDetectAssetRoot();
            tileFolder = EditorGUILayout.TextField("Nơi lưu Tile asset", tileFolder);
            artFolder = EditorGUILayout.TextField("Thư mục Art (đường mòn mềm)", artFolder);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Nâng cấp hình ảnh", EditorStyles.boldLabel);
            softPaths = EditorGUILayout.Toggle("Đường mòn mềm (autotile, bo viền, bóng)", softPaths);
            animatedWater = EditorGUILayout.Toggle("Nước động (RiverBank f0..f3)", animatedWater);
            waterFps = EditorGUILayout.Slider("   Tốc độ nước (khung/giây)", waterFps, 1f, 8f);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Kích thước & ngẫu nhiên", EditorStyles.boldLabel);
            gen.worldSize = Mathf.Clamp(EditorGUILayout.IntField("Số ô mỗi cạnh toàn map", gen.worldSize), 100, 400);
            EditorGUILayout.LabelField("   (200 ≈ mỗi vùng 100×100 ô)", EditorStyles.miniLabel);
            gen.seed = EditorGUILayout.IntField("Seed", gen.seed);
            gen.centerX = EditorGUILayout.IntField("Tâm quảng trường X", gen.centerX);
            gen.centerY = EditorGUILayout.IntField("Tâm quảng trường Y", gen.centerY);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Địa hình", EditorStyles.boldLabel);
            gen.generateWater = EditorGUILayout.Toggle("Sông / suối / hồ", gen.generateWater);
            gen.generateBridges = EditorGUILayout.Toggle("Cầu", gen.generateBridges);
            gen.generatePaths = EditorGUILayout.Toggle("Đường mòn", gen.generatePaths);
            gen.generateCliffs = EditorGUILayout.Toggle("Vách đá", gen.generateCliffs);
            centerUsesPlazaGrass = EditorGUILayout.Toggle("Cỏ quanh quảng trường dùng tile cỏ cũ", centerUsesPlazaGrass);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Vật thể", EditorStyles.boldLabel);
            addTrees = EditorGUILayout.Toggle("Cây", addTrees);
            gen.treeDensity = EditorGUILayout.Slider("   Mật độ cây", gen.treeDensity, 0.2f, 2f);
            addBushes = EditorGUILayout.Toggle("Bụi / gốc cây", addBushes);
            gen.bushDensity = EditorGUILayout.Slider("   Mật độ bụi", gen.bushDensity, 0.2f, 2f);
            addRocks = EditorGUILayout.Toggle("Đá", addRocks);
            gen.rockDensity = EditorGUILayout.Slider("   Mật độ đá", gen.rockDensity, 0.2f, 2f);
            addCover = EditorGUILayout.Toggle("Hoa cỏ / trang trí nền", addCover);
            gen.grassClumps = EditorGUILayout.Toggle("   Rải cỏ thành cụm", gen.grassClumps);
            gen.generateBiomes = EditorGUILayout.Toggle("Biome phụ: rừng sâu, đầm lầy, đồng cỏ, phế tích, cổ thụ, điểm thu thập", gen.generateBiomes);
            gen.biomeDensity = EditorGUILayout.Slider("   Mật độ biome phụ", gen.biomeDensity, 0.3f, 2f);
            addAmbient = EditorGUILayout.Toggle("   Đom đóm + vùng zone (FSZone, FSFireflies)", addAmbient);
            gen.coverDensity = EditorGUILayout.Slider("   Mật độ hoa cỏ", gen.coverDensity, 0.2f, 2f);
            addShadows = EditorGUILayout.Toggle("Bóng đổ (_shadow.png)", addShadows);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Va chạm & sắp xếp", EditorStyles.boldLabel);
            addColliders = EditorGUILayout.Toggle("Collider (nước, vách đá, thân cây, biên map)", addColliders);
            setYSort = EditorGUILayout.Toggle("Bật Y-sort (Transparency Sort Axis = 0,1,0)", setYSort);
            addWind = EditorGUILayout.Toggle("Gió + cỏ nghiêng khi đi qua + tán mờ (FSWindSystem)", addWind);

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(!AssetDatabase.IsValidFolder(assetRoot)))
            {
                if (GUILayout.Button("BUILD WORLD MAP", GUILayout.Height(34))) Build();
            }
            if (GUILayout.Button("Xuất ảnh xem trước bố cục (PNG)")) ExportPreview();
            if (GUILayout.Button("Remove (xoá phần mở rộng khỏi scene)")) RemoveWorld(true);
            EditorGUILayout.EndScrollView();
        }

        void AutoDetectAssetRoot()
        {
            foreach (var guid in AssetDatabase.FindAssets("FourSeasons t:Folder"))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileName(p) == "FourSeasons" && AssetDatabase.IsValidFolder(p + "/01_Spring_Xuan")) { assetRoot = p; return; }
            }
        }

        // ------------------------------------------------------------ caches
        readonly Dictionary<string, Dictionary<string, Sprite>> sheetCache = new Dictionary<string, Dictionary<string, Sprite>>();
        readonly Dictionary<string, Sprite> singleCache = new Dictionary<string, Sprite>();
        readonly Dictionary<Sprite, TileBase> tileCache = new Dictionary<Sprite, TileBase>();
        readonly HashSet<string> missing = new HashSet<string>();

        Sprite Sheet(string sheetRel, int index) { return SheetAt(assetRoot + "/" + sheetRel, index); }

        // Sheet theo đường dẫn đầy đủ (không đuôi .png)
        Sprite SheetAt(string fullNoExt, int index)
        {
            string sheetRel = fullNoExt;
            string path = fullNoExt + ".png";
            Dictionary<string, Sprite> d;
            if (!sheetCache.TryGetValue(path, out d))
            {
                d = new Dictionary<string, Sprite>();
                foreach (var s in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()) d[s.name] = s;
                sheetCache[path] = d;
            }
            string nm = Path.GetFileNameWithoutExtension(path) + "_" + index.ToString("D4");
            Sprite sp;
            if (d.TryGetValue(nm, out sp)) return sp;
            missing.Add(sheetRel + "#" + index);
            return null;
        }

        Sprite Single(string rel, bool report = true)
        {
            Sprite sp;
            if (singleCache.TryGetValue(rel, out sp)) return sp;
            string path = assetRoot + "/" + rel + ".png";
            sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp == null) sp = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
            if (sp == null && report) missing.Add(rel);
            singleCache[rel] = sp;
            return sp;
        }

        TileBase TileFor(Sprite sp)
        {
            if (sp == null) return null;
            TileBase t;
            if (tileCache.TryGetValue(sp, out t)) return t;
            string path = tileFolder + "/" + sp.name + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = sp;
                tile.colliderType = Tile.ColliderType.None;
                AssetDatabase.CreateAsset(tile, path);
            }
            else if (tile.sprite != sp) { tile.sprite = sp; EditorUtility.SetDirty(tile); }
            tileCache[sp] = tile;
            return tile;
        }

        // ------------------------------------------------------------ asset mới
        const string PlantsSheet = "00_Common/MultiSeason_Plants/ResurrectedRPG_Plants_5Seasons";
        Dictionary<string, Sprite> plantSprites;

        // Chuẩn hoá import cho sprite lẻ trong Art/Props: Sprite, Single, 32 PPU, Point, pivot dưới-giữa (bóng thì giữa)
        void PrepareArt()
        {
            string dir = artFolder + "/Props";
            if (!AssetDatabase.IsValidFolder(dir)) return;
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { dir });
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var g in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(g);
                    var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (ti == null) continue;
                    bool isShadow = Path.GetFileNameWithoutExtension(path) == "FS_Shadow";
                    int align = (int)(isShadow ? SpriteAlignment.Center : SpriteAlignment.BottomCenter);
                    var st = new TextureImporterSettings(); ti.ReadTextureSettings(st);
                    bool ok = ti.textureType == TextureImporterType.Sprite && ti.spriteImportMode == SpriteImportMode.Single && Mathf.Approximately(ti.spritePixelsPerUnit, 32f)
                              && ti.filterMode == FilterMode.Point && st.spriteAlignment == align && ti.textureCompression == TextureImporterCompression.Uncompressed;
                    if (ok) continue;
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.spritePixelsPerUnit = 32f;
                    ti.filterMode = FilterMode.Point;
                    ti.mipmapEnabled = false;
                    ti.alphaIsTransparency = true;
                    ti.textureCompression = TextureImporterCompression.Uncompressed;
                    ti.ReadTextureSettings(st);
                    st.spriteAlignment = align;
                    ti.SetTextureSettings(st);
                    ti.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh();
        }

        // Sheet cây ResurrectedRPG_Plants_5Seasons: đặt pivot dưới-giữa để Y-sort và lay gió đúng gốc cây
        void PreparePlants()
        {
            string path = assetRoot + "/" + PlantsSheet + ".png";
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return;
#pragma warning disable 618
            var sheet = ti.spritesheet;
            bool need = false;
            for (int i = 0; i < sheet.Length; i++) if (sheet[i].alignment != (int)SpriteAlignment.BottomCenter) { need = true; break; }
            if (!need) return;
            for (int i = 0; i < sheet.Length; i++) { sheet[i].alignment = (int)SpriteAlignment.BottomCenter; sheet[i].pivot = new Vector2(0.5f, 0f); }
            ti.spritesheet = sheet;
#pragma warning restore 618
            ti.SaveAndReimport();
            Debug.Log("[FourSeasons] Đã đặt pivot dưới-giữa cho " + path);
        }

        Sprite PlantSprite(int n)
        {
            if (plantSprites == null)
            {
                plantSprites = new Dictionary<string, Sprite>();
                foreach (var s in AssetDatabase.LoadAllAssetsAtPath(assetRoot + "/" + PlantsSheet + ".png").OfType<Sprite>()) plantSprites[s.name] = s;
            }
            Sprite sp;
            if (plantSprites.TryGetValue("ResurrectedRPG_Plants_5Seasons_object_" + n.ToString("D3"), out sp)) return sp;
            missing.Add("@plants/" + n);
            return null;
        }

        // Giải key của generator: "@art/Tên", "@plants/N" hoặc đường dẫn tương đối trong bộ asset
        Sprite ResolveSprite(string key, bool report = true)
        {
            if (string.IsNullOrEmpty(key)) return null;
            Sprite sp;
            if (singleCache.TryGetValue(key, out sp)) return sp;
            if (key.StartsWith("@art/"))
            {
                sp = AssetDatabase.LoadAssetAtPath<Sprite>(artFolder + "/Props/" + key.Substring(5) + ".png");
                if (sp == null && report) missing.Add(key);
            }
            else if (key.StartsWith("@plants/"))
            {
                int n; sp = int.TryParse(key.Substring(8), out n) ? PlantSprite(n) : null;
            }
            else return Single(key, report);
            singleCache[key] = sp;
            return sp;
        }

        // Tile có tô màu tối (nền rừng sâu / đầm lầy)
        static readonly Color[] ShadeColors = { Color.white, new Color(0.74f, 0.84f, 0.80f), new Color(0.62f, 0.76f, 0.62f) };
        readonly Dictionary<string, TileBase> tintCache = new Dictionary<string, TileBase>();
        TileBase TintedTile(TileBase tb, int shade, int kind)
        {
            var tl = tb as Tile;
            if (tl == null || tl.sprite == null || shade < 42 || kind < 1 || kind > 2) return tb;
            int lvl = shade < 110 ? 1 : (shade < 190 ? 2 : 3);
            string name = tl.sprite.name + "_k" + kind + lvl;
            TileBase res;
            if (tintCache.TryGetValue(name, out res)) return res;
            string path = tileFolder + "/" + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<Tile>(path);
            Color c = Color.Lerp(Color.white, ShadeColors[kind], lvl / 3f);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<Tile>();
                asset.sprite = tl.sprite; asset.colliderType = Tile.ColliderType.None;
                asset.flags = TileFlags.None; asset.color = c;
                AssetDatabase.CreateAsset(asset, path);
            }
            tintCache[name] = asset;
            return asset;
        }

        // Slice sheet dạng lưới đều nếu chưa được cắt (ví dụ RiverBank f1..f3 hoặc atlas đường mòn mới copy vào)
        bool EnsureSliced(string assetPath, int cols, int rows, int cell, int ppu)
        {
            if (!File.Exists(assetPath)) return false;
            if (AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().Count() >= cols * rows) return true;
            var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) return false;
            string baseName = Path.GetFileNameWithoutExtension(assetPath);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Multiple;
            ti.spritePixelsPerUnit = ppu;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
#pragma warning disable 618
            var list = new List<SpriteMetaData>();
            for (int i = 0; i < cols * rows; i++)
                list.Add(new SpriteMetaData
                {
                    name = baseName + "_" + i.ToString("D4"),
                    rect = new Rect((i % cols) * cell, (rows - 1 - i / cols) * cell, cell, cell),
                    alignment = (int)SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f)
                });
            ti.spritesheet = list.ToArray();
#pragma warning restore 618
            ti.SaveAndReimport();
            sheetCache.Remove(assetPath);
            Debug.Log("[FourSeasons] Đã slice " + assetPath + " (" + cols + "x" + rows + " ô " + cell + "px).");
            return true;
        }

        static Type FindType(string fullName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var ty = asm.GetType(fullName, false);
                if (ty != null) return ty;
            }
            return null;
        }

        readonly Dictionary<string, TileBase> waterCache = new Dictionary<string, TileBase>();
        Type animTileType; bool animWarned;

        // Tile nước: động nếu có FSAnimatedTile + đủ 4 khung hình, ngược lại tĩnh
        TileBase WaterTile(bool spring, int idx)
        {
            string set = spring ? "Spring" : "Summer";
            string key = set + idx;
            TileBase cached;
            if (waterCache.TryGetValue(key, out cached)) return cached;

            string folder = spring ? "01_Spring_Xuan" : "02_Summer_Ha";
            string f0 = folder + "/RiverBank/RiverBank_" + set + "_f0";
            Sprite s0 = Sheet(f0, idx);
            TileBase result = TileFor(s0);

            if (animatedWater && s0 != null)
            {
                if (animTileType == null) animTileType = FindType("FourSeasonsWorld.FSAnimatedTile");
                if (animTileType == null)
                {
                    if (!animWarned) { animWarned = true; Debug.LogWarning("[FourSeasons] Chưa có FSAnimatedTile.cs (ngoài thư mục Editor) nên nước sẽ đứng yên."); }
                }
                else
                {
                    var frames = new List<Sprite> { s0 };
                    for (int k = 1; k <= 3; k++)
                    {
                        var sk = Sheet(folder + "/RiverBank/Anim_Frames/RiverBank_" + set + "_f" + k, idx);
                        if (sk != null) frames.Add(sk);
                    }
                    if (frames.Count == 4)
                    {
                        string path = tileFolder + "/FSWater_" + set + "_" + idx.ToString("D2") + ".asset";
                        var at = AssetDatabase.LoadAssetAtPath(path, animTileType) as TileBase;
                        if (at == null)
                        {
                            at = (TileBase)ScriptableObject.CreateInstance(animTileType);
                            AssetDatabase.CreateAsset(at, path);
                        }
                        animTileType.GetField("sprites").SetValue(at, frames.ToArray());
                        animTileType.GetField("speed").SetValue(at, waterFps);
                        EditorUtility.SetDirty(at);
                        result = at;
                    }
                }
            }
            waterCache[key] = result;
            return result;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        // ---------------------------------------------------------- remove
        void RemoveWorld(bool report)
        {
            var go = GameObject.Find(RootName);
            int guard = 0;
            while (go != null && guard++ < 8) { DestroyImmediate(go); go = GameObject.Find(RootName); }
            if (report)
            {
                var sc = SceneManager.GetActiveScene();
                if (sc.IsValid()) EditorSceneManager.MarkSceneDirty(sc);
                Debug.Log("[FourSeasons] Đã xoá " + RootName + ".");
            }
        }

        static bool IsPath(WorldData d, int ix, int iy)
        {
            return ix >= 0 && iy >= 0 && ix < d.w && iy < d.h && (d.path[ix, iy] || d.bridge[ix, iy] || d.water[ix, iy] != 0);
        }

        // ----------------------------------------------------------- build
        Tilemap MakeTilemap(Transform grid, string name, int order, int layerId, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(grid, false);
            var tm = go.AddComponent<Tilemap>();
            var tr = go.AddComponent<TilemapRenderer>();
            tr.sortingLayerID = layerId;
            tr.sortingOrder = order;
            if (mat != null) tr.sharedMaterial = mat;
            return tm;
        }

        void Build()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded) { EditorUtility.DisplayDialog("Four Seasons", "Hãy mở scene Gameplay trước.", "OK"); return; }
            if (!AssetDatabase.IsValidFolder(assetRoot + "/01_Spring_Xuan"))
            {
                EditorUtility.DisplayDialog("Four Seasons", "Thư mục \"" + assetRoot + "\" không chứa bộ asset FourSeasons (thiếu 01_Spring_Xuan).", "OK");
                return;
            }

            sheetCache.Clear(); singleCache.Clear(); tileCache.Clear(); waterCache.Clear(); tintCache.Clear(); plantSprites = null; missing.Clear(); animTileType = null; animWarned = false;
            RemoveWorld(false);
            EnsureFolder(tileFolder);

            try
            {
                EditorUtility.DisplayProgressBar("Four Seasons", "Đọc scene hiện tại…", 0.02f);

                // --- tilemap có sẵn: lấy vùng đã dùng, layer, material, tile cỏ nền
                var existing = new List<Tilemap>();
#if UNITY_2022_2_OR_NEWER
                foreach (var tm in UnityEngine.Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None)) existing.Add(tm);
#else
                existing.AddRange(UnityEngine.Object.FindObjectsOfType<Tilemap>());
#endif
                var used = new HashSet<Vector2Int>();
                Tilemap grassMap = null;
                foreach (var tm in existing)
                {
                    if (tm.gameObject.scene != scene) continue;
                    if (grassMap == null && tm.name.ToLower().Contains("grass")) grassMap = tm;
                    foreach (var p in tm.cellBounds.allPositionsWithin)
                        if (tm.HasTile(p)) used.Add(new Vector2Int(p.x, p.y));
                }
                if (grassMap == null && existing.Count > 0) grassMap = existing[0];

                int groundLayerId = 0; Material groundMat = null; Transform gridParent = null; TileBase plazaGrass = null;
                if (grassMap != null)
                {
                    var r = grassMap.GetComponent<TilemapRenderer>();
                    if (r != null) { groundLayerId = r.sortingLayerID; groundMat = r.sharedMaterial; }
                    var g = grassMap.layoutGrid;
                    if (g != null) gridParent = g.transform.parent;
                    // tile phổ biến nhất của lớp cỏ = tile cỏ nền quảng trường
                    var counts = new Dictionary<TileBase, int>();
                    foreach (var p in grassMap.cellBounds.allPositionsWithin)
                    {
                        var t = grassMap.GetTile(p); if (t == null) continue;
                        int c; counts.TryGetValue(t, out c); counts[t] = c + 1;
                    }
                    if (counts.Count > 0) plazaGrass = counts.OrderByDescending(kv => kv.Value).First().Key;
                }
                // layer & material cho object (theo Player / nhân vật có sẵn)
                int objLayerId = groundLayerId; Material objMat = null;
                SpriteRenderer playerSr = null;
                foreach (var nm in new[] { "Player", "hooded_walk_dilen", "hooded_walk_sangphai" })
                {
                    var go = GameObject.Find(nm);
                    if (go != null) { playerSr = go.GetComponentInChildren<SpriteRenderer>(true); if (playerSr != null) break; }
                }
                if (playerSr != null) { objLayerId = playerSr.sortingLayerID; objMat = playerSr.sharedMaterial; }
                else if (groundMat != null) objMat = groundMat;

                // --- sinh dữ liệu
                EditorUtility.DisplayProgressBar("Four Seasons", "Sinh bố cục thế giới…", 0.08f);
                var data = new WorldGenerator().Generate(gen);
                EditorUtility.DisplayProgressBar("Four Seasons", "Chuẩn hoá sprite mới (Art/Props, Plants)…", 0.1f);
                if (gen.generateBiomes) { PrepareArt(); PreparePlants(); }

                // --- hierarchy
                var root = new GameObject(RootName);
                if (gridParent != null) root.transform.SetParent(gridParent, false);
                var gridGo = new GameObject("Grid");
                gridGo.transform.SetParent(root.transform, false);
                var grid = gridGo.AddComponent<Grid>(); grid.cellSize = new Vector3(1, 1, 0);

                // slice frame nước f1..f3 + atlas đường mòn nếu cần
                bool softReady = false;
                if (animatedWater)
                    foreach (var set in new[] { "01_Spring_Xuan/RiverBank/Anim_Frames/RiverBank_Spring_f", "02_Summer_Ha/RiverBank/Anim_Frames/RiverBank_Summer_f" })
                        for (int k = 1; k <= 3; k++) EnsureSliced(assetRoot + "/" + set + k + ".png", 8, 7, 32, 32);
                string[] atlasNames = { "Sand", "Dirt", "Snow" };
                if (softPaths)
                {
                    softReady = true;
                    foreach (var an in atlasNames)
                        if (!EnsureSliced(artFolder + "/FS_PathAutotile_" + an + ".png", 8, 7, 32, 32)) softReady = false;
                    if (!softReady) Debug.LogWarning("[FourSeasons] Không thấy FS_PathAutotile_*.png trong \"" + artFolder + "\" nên dùng đường mòn phẳng. Hãy copy thư mục Art vào đó.");
                }

                var ground = MakeTilemap(gridGo.transform, "Ground", 0, groundLayerId, groundMat);
                ground.animationFrameRate = 1f;
                var pathMap = MakeTilemap(gridGo.transform, "Paths", 1, groundLayerId, groundMat);
                var cliffMap = MakeTilemap(gridGo.transform, "Cliffs", 2, groundLayerId, groundMat);
                var bridgeMap = MakeTilemap(gridGo.transform, "Bridges", 3, groundLayerId, groundMat);

                // ---------------- Ground
                EditorUtility.DisplayProgressBar("Four Seasons", "Đặt tile nền / sông / đường…", 0.15f);
                var pos = new List<Vector3Int>(data.w * data.h);
                var tiles = new List<TileBase>(data.w * data.h);

                // Bảng mask -> index
                var maskToIdx = new Dictionary<int, int>();
                for (int i = 0; i < WorldGenerator.RiverMasks.Length; i++) maskToIdx[WorldGenerator.RiverMasks[i]] = i;

                Func<int, int, bool> isW = (x, y) => data.InB(x, y) && data.water[x - data.minX, y - data.minY] != 0;

                string springSheet = "01_Spring_Xuan/RiverBank/RiverBank_Spring_f0";
                string summerSheet = "02_Summer_Ha/RiverBank/RiverBank_Summer_f0";
                string pathSheet = "00_Common/Ground_And_Paths/ResurrectedRPG_GrassDetails_And_Paths";
                string autumnSheet = "03_Autumn_Thu/Ground_Tilesets/autumn_tileset";
                string winterSheet = "04_Winter_Dong/Ground_Tilesets/winter_tileset";

                for (int ix = 0; ix < data.w; ix++)
                    for (int iy = 0; iy < data.h; iy++)
                    {
                        int x = ix + data.minX, y = iy + data.minY;
                        if (used.Contains(new Vector2Int(x, y))) continue;      // không đụng vào quảng trường
                        Season s = data.season[ix, iy];
                        float r = data.rnd[ix, iy] / 255f;
                        bool clear = data.clearing[ix, iy] != 0;
                        TileBase tile = null;

                        byte wid = data.water[ix, iy];
                        if (wid != 0)
                        {
                            int mask = WorldGenerator.WaterMask(isW, x, y);
                            int idx; if (!maskToIdx.TryGetValue(mask, out idx)) idx = 46;
                            tile = WaterTile(wid == 1, idx);
                        }
                        else if (data.path[ix, iy] && !softReady)
                        {
                            {
                            // viền đường dùng tông đậm hơn (401) để có cảm giác bờ đường; ruột đường dùng 395
                            bool edge = !IsPath(data, ix + 1, iy) || !IsPath(data, ix - 1, iy) || !IsPath(data, ix, iy + 1) || !IsPath(data, ix, iy - 1);
                            tile = TileFor(Sheet(pathSheet, edge || data.rnd[ix, iy] < 40 ? 401 : 395));
                        }
                        }
                        else
                        {
                            switch (s)
                            {
                                case Season.Center:
                                    {
                                        float dx = Mathf.Max(0, Mathf.Max(gen.plazaMinX - x, x - gen.plazaMaxX));
                                        float dy = Mathf.Max(0, Mathf.Max(gen.plazaMinY - y, y - gen.plazaMaxY));
                                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                                        bool usePlaza = centerUsesPlazaGrass && plazaGrass != null && r < Mathf.Clamp01(1.2f - dist / 9f);
                                        if (usePlaza) tile = plazaGrass;
                                        else tile = TileFor(Sheet(springSheet, r > 0.94f ? 48 + (data.rnd[ix, iy] % 4) : 47));
                                        break;
                                    }
                                case Season.Spring:
                                    tile = TileFor(Sheet(springSheet, r < (clear ? 0.30f : 0.10f) ? 48 + (data.rnd[ix, iy] % 4) : 47)); break;
                                case Season.Summer:
                                    tile = TileFor(Sheet(summerSheet, r < (clear ? 0.20f : 0.05f) ? 48 + (data.rnd[ix, iy] % 4) : 47)); break;
                                case Season.Autumn:
                                    {
                                        bool inMeadow = data.meadow[ix, iy] > 90;
                                        int idx = (clear && !inMeadow) ? (data.rnd[ix, iy] % 8) : (16 + (data.rnd[ix, iy] % 8));
                                        tile = TileFor(Sheet(autumnSheet, idx)); break;
                                    }
                                default:
                                    tile = TileFor(Sheet(winterSheet, data.rnd[ix, iy] % 8)); break;
                            }
                        }
                        if (tile != null && wid == 0 && data.shade[ix, iy] > 0) tile = TintedTile(tile, data.shade[ix, iy], data.shadeKind[ix, iy]);
                        if (tile != null) { pos.Add(new Vector3Int(x, y, 0)); tiles.Add(tile); }
                    }
                ground.SetTiles(pos.ToArray(), tiles.ToArray());

                // ---------------- Paths (autotile mềm phủ lên nền)
                if (softReady)
                {
                    var pp = new List<Vector3Int>(); var pt = new List<TileBase>();
                    Func<int, int, bool> isP = (x, y) => data.InB(x, y) && (data.path[x - data.minX, y - data.minY] || data.bridge[x - data.minX, y - data.minY]);
                    for (int ix = 0; ix < data.w; ix++)
                        for (int iy = 0; iy < data.h; iy++)
                        {
                            if (!data.path[ix, iy]) continue;
                            int x = ix + data.minX, y = iy + data.minY;
                            if (used.Contains(new Vector2Int(x, y))) continue;
                            int mask = WorldGenerator.WaterMask(isP, x, y);
                            int idx; if (!maskToIdx.TryGetValue(mask, out idx)) idx = 46;
                            Season ps = data.season[ix, iy];
                            string atlas = ps == Season.Autumn ? "Dirt" : (ps == Season.Winter ? "Snow" : "Sand");
                            var tl = TileFor(SheetAt(artFolder + "/FS_PathAutotile_" + atlas, idx));
                            if (tl != null) { pp.Add(new Vector3Int(x, y, 0)); pt.Add(tl); }
                        }
                    pathMap.SetTiles(pp.ToArray(), pt.ToArray());
                }

                // ---------------- Cliffs
                var cp = new List<Vector3Int>(); var ct = new List<TileBase>();
                string cliffSheet = "00_Common/Ground_And_Paths/ValleyRuin_RockCliff_IceTint";
                foreach (var c in data.cliffs)
                {
                    if (used.Contains(new Vector2Int(c.x, c.y))) continue;
                    var top = TileFor(Sheet(cliffSheet, 6 + c.part));
                    var bot = TileFor(Sheet(cliffSheet, 9 + c.part));
                    if (top != null) { cp.Add(new Vector3Int(c.x, c.y + 1, 0)); ct.Add(top); }
                    if (bot != null) { cp.Add(new Vector3Int(c.x, c.y, 0)); ct.Add(bot); }
                }
                cliffMap.SetTiles(cp.ToArray(), ct.ToArray());

                // ---------------- Bridges (4 hàng: lan can 22 / ván 26 / ván 26 / lan can 24)
                var bp = new List<Vector3Int>(); var bt = new List<TileBase>();
                string bridgeSheet = "00_Common/Bridges/Bridges_Sheet";
                int[] mids = { 19, 20, 21, 22, 23 };
                foreach (var b in data.bridges)
                {
                    for (int x = b.xl; x <= b.xr; x++)
                    {
                        int col = (x == b.xl) ? 17 : (x == b.xr ? 24 : mids[Mathf.Abs(x * 7 + b.y) % mids.Length]);
                        int[] rows = { 22, 26, 26, 24 };           // từ trên xuống: y+2, y+1, y, y-1
                        for (int k = 0; k < 4; k++)
                        {
                            var tl = TileFor(Sheet(bridgeSheet, rows[k] * 41 + col));
                            if (tl == null) continue;
                            bp.Add(new Vector3Int(x, b.y + 2 - k, 0)); bt.Add(tl);
                        }
                    }
                }
                bridgeMap.SetTiles(bp.ToArray(), bt.ToArray());

                // ---------------- Collision
                if (addColliders)
                {
                    EditorUtility.DisplayProgressBar("Four Seasons", "Tạo collider…", 0.5f);
                    string colPath = tileFolder + "/FS_Collider.asset";
                    var colTile = AssetDatabase.LoadAssetAtPath<Tile>(colPath);
                    if (colTile == null)
                    {
                        colTile = ScriptableObject.CreateInstance<Tile>();
                        colTile.colliderType = Tile.ColliderType.Grid;
                        AssetDatabase.CreateAsset(colTile, colPath);
                    }
                    var colGo = new GameObject("Collision");
                    colGo.transform.SetParent(gridGo.transform, false);
                    var colMap = colGo.AddComponent<Tilemap>();
                    var colRen = colGo.AddComponent<TilemapRenderer>(); colRen.enabled = false;
                    var colPos = new List<Vector3Int>();
                    for (int ix = 0; ix < data.w; ix++)
                        for (int iy = 0; iy < data.h; iy++)
                        {
                            int x = ix + data.minX, y = iy + data.minY;
                            bool block = data.water[ix, iy] != 0 || data.cliff[ix, iy];
                            if (!block) continue;
                            if (data.bridge[ix, iy])
                            {
                                // chỉ chừa lối đi ở 2 hàng ván của cầu
                                bool walk = false;
                                foreach (var b in data.bridges) if (x >= b.xl && x <= b.xr && (y == b.y || y == b.y + 1)) { walk = true; break; }
                                if (walk) continue;
                            }
                            colPos.Add(new Vector3Int(x, y, 0));
                        }
                    var arr = new TileBase[colPos.Count]; for (int i = 0; i < arr.Length; i++) arr[i] = colTile;
                    colMap.SetTiles(colPos.ToArray(), arr);
                    var rb = colGo.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Static;
                    var tc = colGo.AddComponent<TilemapCollider2D>();
#if UNITY_2022_2_OR_NEWER
                    tc.compositeOperation = Collider2D.CompositeOperation.Merge;
#else
                    tc.usedByComposite = true;
#endif
                    colGo.AddComponent<CompositeCollider2D>();

                    // biên map
                    var bGo = new GameObject("World Bounds"); bGo.transform.SetParent(root.transform, false);
                    var ec = bGo.AddComponent<EdgeCollider2D>();
                    float x0 = data.minX, y0 = data.minY, x1 = data.minX + data.w, y1 = data.minY + data.h;
                    ec.points = new[] { new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1), new Vector2(x0, y0) };
                }

                // ---------------- Props
                var propsRoot = new GameObject("Props"); propsRoot.transform.SetParent(root.transform, false);
                var seasonRoots = new Dictionary<Season, Transform>();
                var classRoots = new Dictionary<int, Transform>();
                string[] clsNames = { "Trees", "Bushes", "Rocks", "Cover", "Decor", "Forage" };
                var forageType = FindType("FourSeasonsWorld.FSForageable");
                int forageMade = 0; bool forageWarned = false;
                foreach (Season s in Enum.GetValues(typeof(Season)))
                {
                    var g = new GameObject(s == Season.Center ? "Center" : s.ToString()); g.transform.SetParent(propsRoot.transform, false);
                    seasonRoots[s] = g.transform;
                }
                var chunks = new Dictionary<long, Transform>();
                int made = 0, total = data.props.Count;
                for (int i = 0; i < total; i++)
                {
                    var p = data.props[i];
                    if (p.cls == PropClass.Tree && !addTrees) continue;
                    if (p.cls == PropClass.Bush && !addBushes) continue;
                    if (p.cls == PropClass.Rock && !addRocks) continue;
                    if ((p.cls == PropClass.Cover || p.cls == PropClass.Decor) && !addCover) continue;
                    if (used.Contains(new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y)))) continue;
                    var sp = ResolveSprite(p.key);
                    if (sp == null) continue;

                    int ccx = Mathf.FloorToInt(p.x / 32f), ccy = Mathf.FloorToInt(p.y / 32f);
                    int crKey = (int)p.season * 8 + (int)p.cls;
                    Transform classRoot;
                    if (!classRoots.TryGetValue(crKey, out classRoot))
                    {
                        var crg = new GameObject(clsNames[(int)p.cls]);
                        crg.transform.SetParent(seasonRoots[p.season], false);
                        classRoot = crg.transform; classRoots[crKey] = classRoot;
                    }
                    long ck = ((long)crKey << 40) ^ ((long)(ccx + 1000) << 20) ^ (long)(ccy + 1000);
                    Transform chunk;
                    if (!chunks.TryGetValue(ck, out chunk))
                    {
                        var cg = new GameObject("Chunk " + ccx + "," + ccy);
                        cg.transform.SetParent(classRoot, false);
                        chunk = cg.transform; chunks[ck] = chunk;
                    }
                    var go = new GameObject(sp.name);
                    go.transform.SetParent(chunk, false);
                    go.transform.position = new Vector3(p.x, p.y, 0f);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = sp; sr.sortingLayerID = objLayerId; sr.sortingOrder = p.order;
                    if (objMat != null) sr.sharedMaterial = objMat;
                    if (!Mathf.Approximately(p.scale, 1f)) go.transform.localScale = new Vector3(p.scale, p.scale, 1f);
                    if (p.shade > 0 && p.shadeKind >= 1 && p.shadeKind <= 2) sr.color = Color.Lerp(Color.white, ShadeColors[p.shadeKind], p.shade / 255f);
                    if (addShadows && p.softShadow > 0f)
                    {
                        var soft = ResolveSprite("@art/FS_Shadow", false);
                        if (soft != null)
                        {
                            var sgo = new GameObject("Shadow"); sgo.transform.SetParent(go.transform, false);
                            float w = sp.bounds.size.x * p.softShadow;                 // bề rộng bóng (đơn vị thế giới)
                            float k = w / Mathf.Max(0.1f, soft.bounds.size.x) / Mathf.Max(0.1f, p.scale);
                            sgo.transform.localScale = new Vector3(k, k, 1f);
                            sgo.transform.localPosition = new Vector3(0f, 0.05f / Mathf.Max(0.1f, p.scale), 0f);
                            var ssr = sgo.AddComponent<SpriteRenderer>();
                            ssr.sprite = soft; ssr.sortingLayerID = objLayerId; ssr.sortingOrder = p.order - 1;
                            if (objMat != null) ssr.sharedMaterial = objMat;
                        }
                    }
                    else if (addShadows && (p.cls == PropClass.Tree || p.cls == PropClass.Bush))
                    {
                        var sh = Single(p.key + "_shadow", false);
                        if (sh != null)
                        {
                            var sgo = new GameObject("Shadow"); sgo.transform.SetParent(go.transform, false);
                            var ssr = sgo.AddComponent<SpriteRenderer>();
                            ssr.sprite = sh; ssr.sortingLayerID = objLayerId; ssr.sortingOrder = -1;
                            if (objMat != null) ssr.sharedMaterial = objMat;
                        }
                    }
                    if (addColliders && p.colliderR > 0f)
                    {
                        var cc = go.AddComponent<CircleCollider2D>();
                        float inv = 1f / Mathf.Max(0.1f, p.scale);
                        cc.radius = p.colliderR * inv; cc.offset = new Vector2(0f, p.colliderR * 0.9f * inv);
                    }
                    if (p.cls == PropClass.Forage)
                    {
                        if (forageType == null) { if (!forageWarned) { forageWarned = true; Debug.LogWarning("[FourSeasons] Chưa có FSForageable.cs (ngoài thư mục Editor) nên điểm thu thập chỉ là hình trang trí."); } }
                        else
                        {
                            var fc = go.AddComponent(forageType);
                            forageType.GetField("itemId").SetValue(fc, p.item);
                            forageType.GetField("amount").SetValue(fc, p.amount);
                            forageType.GetField("respawnSeconds").SetValue(fc, p.respawn);
                            if (!string.IsNullOrEmpty(p.depleted)) forageType.GetField("depletedSprite").SetValue(fc, ResolveSprite(p.depleted, false));
                            forageMade++;
                        }
                    }
                    made++;
                    if ((made & 511) == 0) EditorUtility.DisplayProgressBar("Four Seasons", "Đặt cây & vật thể… " + made + "/" + total, 0.55f + 0.4f * i / Mathf.Max(1, total));
                }

                // ---------------- Zones + đom đóm
                if (addAmbient && data.zones.Count > 0)
                {
                    var zoneType = FindType("FourSeasonsWorld.FSZone");
                    var fireType = FindType("FourSeasonsWorld.FSFireflies");
                    if (zoneType == null) Debug.LogWarning("[FourSeasons] Chưa có FSZone.cs / FSFireflies.cs (ngoài thư mục Editor) nên bỏ qua zone và đom đóm.");
                    else
                    {
                        var zroot = new GameObject("Zones"); zroot.transform.SetParent(root.transform, false);
                        int zi = 0;
                        foreach (var z in data.zones)
                        {
                            var zg = new GameObject(z.type + "_" + (++zi)); zg.transform.SetParent(zroot.transform, false);
                            zg.transform.position = new Vector3(z.x, z.y, 0f);
                            var zc = zg.AddComponent(zoneType);
                            zoneType.GetField("zoneType").SetValue(zc, z.type);
                            zoneType.GetField("radiusX").SetValue(zc, z.rx);
                            zoneType.GetField("radiusY").SetValue(zc, z.ry);
                        }
                        if (fireType != null) root.AddComponent(fireType);
                    }
                }

                // ---------------- Hệ thống gió / phản ứng khi đi qua (runtime)
                if (addWind)
                {
                    var windType = FindType("FourSeasonsWorld.FSWindSystem");
                    if (windType == null)
                        Debug.LogWarning("[FourSeasons] Chưa có FSWindSystem.cs (ngoài thư mục Editor) nên cây cỏ sẽ không chuyển động. Copy Runtime/FSWindSystem.cs vào Assets/Scripts/FourSeasons/ rồi chạy lại Build.");
                    else root.AddComponent(windType);
                }

                // ---------------- Y-sort
                if (setYSort)
                {
                    GraphicsSettings.transparencySortMode = TransparencySortMode.CustomAxis;
                    GraphicsSettings.transparencySortAxis = new Vector3(0f, 1f, 0f);
                    var cam = Camera.main;
                    if (cam != null) { cam.transparencySortMode = TransparencySortMode.CustomAxis; cam.transparencySortAxis = new Vector3(0f, 1f, 0f); }
                }

                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                Selection.activeGameObject = root;
                EditorGUIUtility.PingObject(root);

                string msg = "[FourSeasons] Xong. Nền: " + pos.Count + " ô, vách đá: " + data.cliffs.Count + ", cầu: " + data.bridges.Count +
                             ", vật thể: " + made + " (điểm thu thập: " + forageMade + "). Phạm vi: x " + data.minX + ".." + (data.minX + data.w - 1) + ", y " + data.minY + ".." + (data.minY + data.h - 1) + ".";
                Debug.Log(msg);
                if (missing.Count > 0)
                    Debug.LogWarning("[FourSeasons] Không tìm thấy " + missing.Count + " sprite (đã bỏ qua):\n" + string.Join("\n", missing.Take(40).ToArray()));
                if (playerSr == null)
                    Debug.LogWarning("[FourSeasons] Không tìm thấy Player trong scene nên cây/vật thể dùng Sorting Layer của tilemap cỏ. Hãy chỉnh Sorting Layer của các Chunk nếu nhân vật bị che sai.");
            }
            catch (Exception e)
            {
                Debug.LogError("[FourSeasons] Lỗi khi dựng map: " + e);
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        // ---------------------------------------------------------- preview
        void ExportPreview()
        {
            var d = new WorldGenerator().Generate(gen);
            int S = 4, n = d.w; var tex = new Texture2D(n * S, n * S, TextureFormat.RGBA32, false);
            var col = new Dictionary<Season, Color32> {
                { Season.Center, new Color32(150,190,90,255) }, { Season.Spring, new Color32(140,190,80,255) }, { Season.Summer, new Color32(90,165,60,255) },
                { Season.Autumn, new Color32(200,150,60,255) }, { Season.Winter, new Color32(225,235,245,255) } };
            var px = new Color32[n * S * n * S];
            for (int x = 0; x < n; x++)
                for (int y = 0; y < n; y++)
                {
                    Color32 c = col[d.season[x, y]];
                    if (d.water[x, y] != 0) c = new Color32(50, 140, 200, 255);
                    if (d.path[x, y]) c = new Color32(225, 205, 150, 255);
                    if (d.cliff[x, y]) c = new Color32(120, 125, 140, 255);
                    if (d.bridge[x, y] && d.water[x, y] != 0) c = new Color32(150, 100, 60, 255);
                    for (int sx = 0; sx < S; sx++) for (int sy = 0; sy < S; sy++) px[(y * S + sy) * n * S + (x * S + sx)] = c;
                }
            tex.SetPixels32(px); tex.Apply();
            EnsureFolder("Assets/FourSeasonsWorld");
            string path = "Assets/FourSeasonsWorld/world_layout_preview.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            Debug.Log("[FourSeasons] Đã xuất " + path);
        }
    }
}
