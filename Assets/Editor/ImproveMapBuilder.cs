#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public class ImproveMapBuilder : EditorWindow
{
    /// <summary>
    /// Writes the slice rects through the Sprite Editor data provider (TextureImporter.spritesheet is obsolete).
    /// Existing sprites keep their IDs by name so scene and prefab references survive a re-slice.
    /// </summary>
    static void ApplySpriteRects(TextureImporter importer, List<SpriteMetaData> metas)
    {
        var factory = new UnityEditor.U2D.Sprites.SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var existing = new Dictionary<string, GUID>();
        foreach (var rect in provider.GetSpriteRects()) existing[rect.name] = rect.spriteID;
        var rects = new List<UnityEditor.SpriteRect>();
        var ids = new List<UnityEditor.SpriteNameFileIdPair>();
        foreach (var meta in metas)
        {
            GUID id = existing.TryGetValue(meta.name, out GUID kept) ? kept : GUID.Generate();
            rects.Add(new UnityEditor.SpriteRect
            {
                name = meta.name, rect = meta.rect, alignment = (SpriteAlignment)meta.alignment,
                pivot = meta.pivot, border = meta.border, spriteID = id
            });
            ids.Add(new UnityEditor.SpriteNameFileIdPair(meta.name, id));
        }
        provider.SetSpriteRects(rects.ToArray());
        var names = provider.GetDataProvider<UnityEditor.U2D.Sprites.ISpriteNameFileIdDataProvider>();
        if (names != null) names.SetNameFileIdPairs(ids);
        provider.Apply();
    }

    [MenuItem("Tools/Improve Map/Slice All Assets")]
    static void SliceAll()
    {
        string root = "Assets/Game/Art/Environments/Level01_Crypt/ImproveMapLv1";
        var pngs = Directory.GetFiles(root, "*.png", SearchOption.AllDirectories);
        int sliced = 0, skipped = 0;
        foreach (var pngPath in pngs)
        {
            if (pngPath.EndsWith("_meta.png")) continue;
            string jsonPath = Path.ChangeExtension(pngPath, ".json");
            if (!File.Exists(jsonPath)) { Debug.LogWarning("Thiếu JSON: " + pngPath); skipped++; continue; }

            var imp = (TextureImporter)AssetImporter.GetAtPath(pngPath);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritePixelsPerUnit = 32;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;

            string json = File.ReadAllText(jsonPath);
            var sheet = JsonUtility.FromJson<SheetData>(json);
            var metas = new List<SpriteMetaData>();
            foreach (var s in sheet.sprites)
            {
                metas.Add(new SpriteMetaData {
                    name = s.name,
                    rect = new Rect(s.x, sheet.height - s.y - s.h, s.w, s.h),
                    alignment = (int)SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f)
                });
            }
            ApplySpriteRects(imp, metas);
            imp.SaveAndReimport();
            Debug.Log("Sliced " + metas.Count + " sprites: " + pngPath);
            sliced++;
        }
        Debug.Log($"ImproveMap slice done: {sliced} sliced, {skipped} skipped");
    }

    [MenuItem("Tools/Improve Map/Create New Map Scene")]
    static void CreateMapScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);

        var gridGO = new GameObject("Dungeon Grid");
        var grid = gridGO.AddComponent<Grid>();
        grid.cellSize = new Vector3(1, 1, 1);

        var groundGO = new GameObject("Ground");
        groundGO.transform.SetParent(gridGO.transform);
        groundGO.AddComponent<Tilemap>();
        groundGO.AddComponent<TilemapRenderer>();

        var wallsGO = new GameObject("Walls");
        wallsGO.transform.SetParent(gridGO.transform);
        wallsGO.AddComponent<Tilemap>();
        var wallsRenderer = wallsGO.AddComponent<TilemapRenderer>();
        wallsRenderer.sortingOrder = 1;
        wallsGO.AddComponent<TilemapCollider2D>();

        var propsGO = new GameObject("Props");
        propsGO.transform.SetParent(gridGO.transform);
        propsGO.AddComponent<Tilemap>();
        var propsRenderer = propsGO.AddComponent<TilemapRenderer>();
        propsRenderer.sortingOrder = 2;

        EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("Created new map scene with Grid + Tilemaps");
    }

    const string PackRoot = "Assets/Game/Art/Environments/Level01_Crypt/ImproveMapLv1";

    [MenuItem("Tools/Improve Map/Build Map From Layout")]
    public static void BuildMapFromLayout()
    {
        // Inclusive [left, top, right, bottom], in image coordinates (Y down).
        // JsonUtility cannot deserialize jagged arrays.
        var layout = Newtonsoft.Json.JsonConvert.DeserializeObject<MapLayout>(
            File.ReadAllText(PackRoot + "/map_layout.json"));
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var gridGO = System.Array.Find(scene.GetRootGameObjects(), g => g.name == "Dungeon Grid");
        if (gridGO == null) throw new System.InvalidOperationException("Active scene needs Dungeon Grid.");
        var sprites = new Dictionary<string, Sprite>();
        LoadAllSprites(sprites);
        foreach (var p in layout.placements)
            if (!sprites.ContainsKey(p.sprite)) throw new System.InvalidOperationException("Missing sprite: " + p.sprite);
        var ground = gridGO.transform.Find("Ground").GetComponent<Tilemap>();
        var walls = gridGO.transform.Find("Walls").GetComponent<Tilemap>();
        var props = gridGO.transform.Find("Props");
        Undo.RegisterFullObjectHierarchyUndo(gridGO, "Repair crypt layout");
        ground.ClearAllTiles();
        walls.ClearAllTiles();
        var floor = new HashSet<Vector2Int>();
        foreach (var rect in layout.floorRects)
            for (int x = rect[0]; x <= rect[2]; x++)
                for (int y = rect[1]; y <= rect[3]; y++) floor.Add(new Vector2Int(x, y));
        var tiles = new Dictionary<string, Tile>();
        foreach (var cell in floor)
        {
            int variation = (cell.x * 73 + cell.y * 37) % 23;
            string name = ((cell.x + cell.y) % 2 == 0) ? "Floor_Stone_A" : "Floor_Dark_A";
            if (variation == 0) name = "Floor_Cracked_A";
            else if (variation == 1) name = "Floor_Mossy_A";
            ground.SetTile(new Vector3Int(cell.x, -cell.y - 1, 0), StoredTile(name, sprites, tiles));
        }
        var shell = new HashSet<Vector2Int>();
        foreach (var cell in floor)
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -2; dy <= 2; dy++)
                {
                    var next = cell + new Vector2Int(dx, dy);
                    if (!floor.Contains(next)) shell.Add(next);
                }
        foreach (var cell in shell)
        {
            string name = "Wall_Fill_A";
            if (floor.Contains(cell + Vector2Int.down)) name = "Wall_S_Cap";
            else if (floor.Contains(cell + Vector2Int.down * 2)) name = "Wall_S_Face";
            else if (floor.Contains(cell + Vector2Int.up)) name = "Wall_N_Face";
            else if (floor.Contains(cell + Vector2Int.up * 2)) name = "Wall_N_Cap";
            else if (floor.Contains(cell + Vector2Int.right)) name = "Wall_W_Cap";
            else if (floor.Contains(cell + Vector2Int.left)) name = "Wall_E_Cap";
            walls.SetTile(new Vector3Int(cell.x, -cell.y - 1, 0), StoredTile(name, sprites, tiles));
        }
        var existing = new Dictionary<string, Queue<GameObject>>();
        foreach (Transform child in props)
        {
            if (!existing.ContainsKey(child.name)) existing[child.name] = new Queue<GameObject>();
            existing[child.name].Enqueue(child.gameObject);
        }
        foreach (var p in layout.placements)
        {
            var sprite = sprites[p.sprite];
            if (p.kind == "ground" && sprite.rect.width == 32 && sprite.rect.height == 32)
            {
                ground.SetTile(new Vector3Int(p.col, -p.row - 1, 0), StoredTile(p.sprite, sprites, tiles));
                continue;
            }
            GameObject go;
            Queue<GameObject> queue;
            if (existing.TryGetValue(p.sprite, out queue) && queue.Count > 0) go = queue.Dequeue();
            else
            {
                go = new GameObject(p.sprite);
                Undo.RegisterCreatedObjectUndo(go, "Create layout detail");
                go.transform.SetParent(props, false);
            }
            var sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            // Layout positions are top-left sprite coordinates.
            go.transform.localPosition = new Vector3(p.col + sprite.pivot.x / sprite.pixelsPerUnit,
                -p.row - (sprite.rect.height - sprite.pivot.y) / sprite.pixelsPerUnit, 0);
            sr.sortingOrder = p.kind == "ground" ? 2 : 10 + p.row * 10;
            if (p.kind == "object") CryptDecorationPhysics.Configure(sr);
        }
        foreach (var entry in existing)
            if (System.Array.Exists(layout.placements, p => p.sprite == entry.Key))
                while (entry.Value.Count > 0) Undo.DestroyObjectImmediate(entry.Value.Dequeue());
        ground.CompressBounds();
        walls.CompressBounds();
        CryptStairBuilder.Apply();
        CryptFloorAppearance.Apply();
        EditorUtility.SetDirty(ground);
        EditorUtility.SetDirty(walls);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Crypt rebuilt: {floor.Count} floor cells, {shell.Count} wall cells, {layout.placements.Length} placements.");
    }

    static Tile StoredTile(string name, Dictionary<string, Sprite> sprites, Dictionary<string, Tile> cache)
    {
        Tile tile;
        if (cache.TryGetValue(name, out tile)) return tile;
        string folder = PackRoot + "/Unity/Tiles";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(PackRoot + "/Unity", "Tiles");
        string path = folder + "/" + name + ".asset";
        tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, path);
        }
        tile.sprite = sprites[name];
        tile.colliderType = name.StartsWith("Wall_") ? Tile.ColliderType.Grid : Tile.ColliderType.None;
        EditorUtility.SetDirty(tile);
        cache[name] = tile;
        return tile;
    }

    static void LoadAllSprites(Dictionary<string, Sprite> cache)
    {
        string root = "Assets/Game/Art/Environments/Level01_Crypt/ImproveMapLv1";
        var pngs = Directory.GetFiles(root, "*.png", SearchOption.AllDirectories);
        foreach (var pngPath in pngs)
        {
            if (pngPath.EndsWith("_meta.png")) continue;
            var assets = AssetDatabase.LoadAllAssetsAtPath(pngPath);
            foreach (var a in assets)
            {
                var sp = a as Sprite;
                if (sp != null && !cache.ContainsKey(sp.name))
                    cache[sp.name] = sp;
            }
        }
        Debug.Log($"Loaded {cache.Count} sprites into cache");
    }

    static Sprite GetSprite(string name, Dictionary<string, Sprite> cache)
    {
        if (cache.TryGetValue(name, out var s)) return s;
        return null;
    }

    static Tile CreateTile(Sprite sprite)
    {
        var tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = sprite;
        return tile;
    }

    static void CreatePropGameObject(string spriteName, Sprite sprite, Vector3Int cellPos, GameObject parent)
    {
        var go = new GameObject(spriteName);
        if (parent != null) go.transform.SetParent(parent.transform);
        var gridGO = GameObject.Find("Dungeon Grid");
        if (gridGO != null)
        {
            var grid = gridGO.GetComponent<Grid>();
            go.transform.position = grid.CellToWorld(cellPos);
        }
        else
        {
            go.transform.position = new Vector3(cellPos.x, cellPos.y, 0);
        }
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 2;
    }

    [System.Serializable] class SpriteData { public string name; public int x, y, w, h; }
    [System.Serializable] class SheetData { public string sheet; public int cellSize, width, height; public List<SpriteData> sprites; }

    [System.Serializable] class MapLayout
    {
        public int[] grid;
        public int tile;
        public int[][] floorRects;
        public Placement[] placements;
    }

    [System.Serializable] class Placement
    {
        public string kind;
        public string sprite;
        public int col;
        public int row;
    }
}
#endif
