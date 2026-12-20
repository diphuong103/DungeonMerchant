using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>Bulk importer for the JSON-described top-down RPG atlas files.</summary>
public static class TopDownAssetPipeline
{
    private const string Root = "Assets/Art/Sheets/";
    private const string MapPath = "Assets/Art/Maps/main_map.png";
    private const float Ppu = 100f;
    private sealed class Frame { public string name; public RectInt rect; }
    private sealed class Sheet { public string name; public int width, height, cellW, cellH; public string anchor; public List<Frame> frames; }

    [MenuItem("Tools/Top Down RPG/Build Complete Asset Pipeline")]
    public static void BuildCompletePipeline()
    {
        try
        {
            EnsureFolders();
            EnsureSortingLayers();
            var tiles = ProcessSheet("tiles_sheet", "center-center");
            var props = ProcessSheet("props_sheet", "bottom-center");
            var characters = ProcessSheet("characters_sheet", "bottom-center");
            var items = ProcessSheet("items_sheet", "center-center");
            CreateTileAssets(tiles);
            CreatePrefabAssets(props, "Props", "Obstacles", true);
            CreatePrefabAssets(items, "Items", "Decoration", false);
            CreateCharacterTemplate(characters);
            LogAnimationGroups(characters);
            ConfigureYSort();
            CreateSampleScene(tiles);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"TopDownAssetPipeline complete. PPU={Ppu}; sprites: tiles={tiles.frames.Count}, props={props.frames.Count}, characters={characters.frames.Count}, items={items.frames.Count}. Reused existing player prefab where available.");
        }
        catch (Exception e) { Debug.LogError("TopDownAssetPipeline failed: " + e); }
    }

    private static void EnsureFolders()
    {
        foreach (var path in new[] { "Assets/Tiles", "Assets/Prefabs", "Assets/Prefabs/Props", "Assets/Prefabs/Items", "Assets/Prefabs/Characters", "Assets/Scenes" })
            if (!AssetDatabase.IsValidFolder(path)) { var parent = Path.GetDirectoryName(path).Replace('\\', '/'); AssetDatabase.CreateFolder(parent, Path.GetFileName(path)); }
    }

    private static Sheet ProcessSheet(string name, string forcedAnchor)
    {
        var jsonPath = Root + name + ".json";
        var texturePath = Root + name + ".png";
        if (!File.Exists(jsonPath) || !File.Exists(texturePath)) throw new FileNotFoundException("Expected PNG and JSON in " + Root + " for " + name);
        var sheet = ParseSheet(File.ReadAllText(jsonPath), name);
        var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Texture importer unavailable for " + texturePath);
        var texture = new Texture2D(2, 2);
        var bytes = File.ReadAllBytes(texturePath);
        if (!ImageConversion.LoadImage(texture, bytes)) throw new InvalidDataException("Could not read " + texturePath);
        sheet.width = texture.width; sheet.height = texture.height; UnityEngine.Object.DestroyImmediate(texture);
        int maxSize = 1; while (maxSize < Math.Max(sheet.width, sheet.height)) maxSize <<= 1;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = maxSize;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spritePixelsPerUnit = Ppu;
        importer.alphaIsTransparency = true;
        var pivot = forcedAnchor == "bottom-center" ? new Vector2(.5f, 0f) : new Vector2(.5f, .5f);
        var rects = sheet.frames.Select(f => new SpriteRect {
            name = f.name,
            rect = new Rect(f.rect.x, sheet.height - f.rect.y - f.rect.height, f.rect.width, f.rect.height),
            alignment = SpriteAlignment.Custom,
            pivot = pivot,
            spriteID = GUID.Generate()
        }).ToArray();
        var factories = new SpriteDataProviderFactories(); factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        if (provider != null)
        {
            provider.InitSpriteEditorDataProvider();
            provider.SetSpriteRects(rects);
            provider.Apply();
        }
        else
        {
#pragma warning disable CS0618
            importer.spritesheet = sheet.frames.Select(f => new SpriteMetaData { name=f.name, rect=new Rect(f.rect.x, sheet.height-f.rect.y-f.rect.height, f.rect.width, f.rect.height), alignment=(int)SpriteAlignment.Custom, pivot=pivot }).ToArray();
#pragma warning restore CS0618
        }
        EditorUtility.SetDirty(importer); importer.SaveAndReimport();
        Debug.Log($"Imported {name}: {sheet.width}x{sheet.height}, maxTextureSize={maxSize}, PPU={Ppu}, filter=Point, frames={sheet.frames.Count}, anchor={forcedAnchor}.");
        return sheet;
    }

    // Small strict JSON reader: handles objects, arrays, strings, numbers, booleans and null;
    // avoids JsonUtility's inability to represent the dynamic frame-name dictionary.
    private sealed class JsonReader
    {
        private readonly string s; private int i;
        public JsonReader(string text) { s = text; }
        private void Ws() { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
        private char Peek { get { Ws(); return i < s.Length ? s[i] : '\0'; } }
        private void Need(char c) { Ws(); if (i >= s.Length || s[i++] != c) throw new FormatException("Invalid JSON near character " + i); }
        private string String()
        {
            Need('"'); var b = new StringBuilder();
            while (i < s.Length) { char c = s[i++]; if (c == '"') return b.ToString(); if (c != '\\') { b.Append(c); continue; }
                if (i >= s.Length) break; c = s[i++]; switch (c) { case '"': case '\\': case '/': b.Append(c); break; case 'b': b.Append('\b'); break; case 'f': b.Append('\f'); break; case 'n': b.Append('\n'); break; case 'r': b.Append('\r'); break; case 't': b.Append('\t'); break; case 'u': if (i + 4 > s.Length) throw new FormatException("Bad unicode escape"); b.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break; default: throw new FormatException("Bad escape"); }
            } throw new FormatException("Unterminated JSON string");
        }
        public object Value()
        {
            var c = Peek;
            if (c == '{') { Need('{'); var d = new Dictionary<string, object>(); if (Peek == '}') { Need('}'); return d; } while (true) { var k = String(); Need(':'); d[k] = Value(); if (Peek == '}') { Need('}'); return d; } Need(','); } }
            if (c == '[') { Need('['); var a = new List<object>(); if (Peek == ']') { Need(']'); return a; } while (true) { a.Add(Value()); if (Peek == ']') { Need(']'); return a; } Need(','); } }
            if (c == '"') return String();
            int start = i; while (i < s.Length && ",]} \r\n\t".IndexOf(s[i]) < 0) i++; var token = s.Substring(start, i - start);
            if (token == "true") return true; if (token == "false") return false; if (token == "null") return null;
            if (double.TryParse(token, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var n)) return n;
            throw new FormatException("Unexpected JSON token near character " + start);
        }
    }
    private static Dictionary<string, object> Obj(object o) => o as Dictionary<string, object> ?? throw new FormatException("Expected JSON object");
    private static int Num(Dictionary<string, object> d, string k) => Convert.ToInt32(d[k], System.Globalization.CultureInfo.InvariantCulture);
    private static Sheet ParseSheet(string json, string name)
    {
        var root = Obj(new JsonReader(json).Value()); var size = Obj(root["size"]); var cell = Obj(root["cell"]); var frames = Obj(root["frames"]);
        var result = new Sheet { name=name, width=Num(size,"w"), height=Num(size,"h"), cellW=Num(cell,"w"), cellH=Num(cell,"h"), anchor=Convert.ToString(root["anchor"]), frames=new List<Frame>() };
        foreach (var entry in frames) { var f = Obj(Obj(entry.Value)["frame"]); var x=Num(f,"x"); var y=Num(f,"y"); var w=Num(f,"w"); var h=Num(f,"h"); if (x<0||y<0||w<=0||h<=0||x+w>result.width||y+h>result.height) throw new FormatException($"Frame {entry.Key} exceeds declared image bounds"); result.frames.Add(new Frame { name=entry.Key, rect=new RectInt(x,y,w,h) }); }
        if (result.frames.Count == 0) throw new FormatException("No frames in " + name);
        return result;
    }

    private static Sprite[] Sprites(Sheet sheet) => AssetDatabase.LoadAllAssetsAtPath(Root + sheet.name + ".png").OfType<Sprite>().ToArray();
    private static void CreateTileAssets(Sheet sheet)
    {
        var sprites = Sprites(sheet);
        foreach (var frame in sheet.frames) { var sprite=sprites.FirstOrDefault(s=>s.name==frame.name); if(sprite==null) continue; var path="Assets/Tiles/"+frame.name+".asset"; var tile=AssetDatabase.LoadAssetAtPath<Tile>(path); if(tile==null) { tile=ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile,path); } tile.name=frame.name; tile.sprite=sprite; tile.colliderType=Tile.ColliderType.None; EditorUtility.SetDirty(tile); }
        AssetDatabase.SaveAssets();
    }
    private static void CreatePrefabAssets(Sheet sheet, string folder, string sortingLayer, bool prop)
    {
        var sprites=Sprites(sheet);
        foreach(var frame in sheet.frames)
        {
            var sprite=sprites.FirstOrDefault(s=>s.name==frame.name); if(sprite==null) continue;
            var go=new GameObject(frame.name); var sr=go.AddComponent<SpriteRenderer>(); sr.sprite=sprite; sr.sortingLayerName=sortingLayer;
            if(prop) { var box=go.AddComponent<BoxCollider2D>(); box.size=new Vector2(Mathf.Max(.12f,sprite.bounds.size.x*.45f),Mathf.Max(.08f,sprite.bounds.size.y*.10f)); box.offset=new Vector2(0,box.size.y*.5f); }
            else { var c=go.AddComponent<CircleCollider2D>(); c.isTrigger=true; c.radius=Mathf.Max(.12f,Mathf.Min(sprite.bounds.size.x,sprite.bounds.size.y)*.35f); }
            PrefabUtility.SaveAsPrefabAsset(go,$"Assets/Prefabs/{folder}/{frame.name}.prefab"); UnityEngine.Object.DestroyImmediate(go);
        }
    }
    private static void CreateCharacterTemplate(Sheet sheet)
    {
        var sprite=Sprites(sheet).FirstOrDefault(s=>s.name==sheet.frames[0].name);
        if(sprite==null) return;
        var go=new GameObject("CharacterSheetTemplate");
        var sr=go.AddComponent<SpriteRenderer>(); sr.sprite=sprite; sr.sortingLayerName="Obstacles";
        var body=go.AddComponent<Rigidbody2D>(); body.gravityScale=0; body.constraints=RigidbodyConstraints2D.FreezeRotation;
        var capsule=go.AddComponent<CapsuleCollider2D>(); capsule.size=new Vector2(.42f,.42f); capsule.offset=new Vector2(0,.21f);
        PrefabUtility.SaveAsPrefabAsset(go,"Assets/Prefabs/Characters/CharacterSheetTemplate.prefab");
        UnityEngine.Object.DestroyImmediate(go);
    }
    private static void LogAnimationGroups(Sheet sheet)
    {
        var groups=sheet.frames.Select(f=>Regex.Match(f.name,@"^(.*?)[_-]\d+$")).Where(m=>m.Success).GroupBy(m=>m.Groups[1].Value).Where(g=>g.Count()>1).OrderBy(g=>g.Key);
        foreach(var g in groups) Debug.Log("Animation frame group '"+g.Key+"': "+string.Join(", ",g.Select(m=>m.Value)));
    }
    private static void EnsureSortingLayers()
    {
        var manager=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]); var prop=manager.FindProperty("m_SortingLayers");
        var names=new List<string>(); for(int i=0;i<prop.arraySize;i++) names.Add(prop.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue);
        foreach(var name in new[]{"Ground","Decoration","Obstacles","Overhead"}) if(!names.Contains(name)) { int ix=prop.arraySize; prop.InsertArrayElementAtIndex(ix); var e=prop.GetArrayElementAtIndex(ix); e.FindPropertyRelative("name").stringValue=name; e.FindPropertyRelative("uniqueID").intValue=Guid.NewGuid().GetHashCode() & 0x7fffffff; e.FindPropertyRelative("locked").boolValue=false; }
        manager.ApplyModifiedProperties();
    }
    private static void ConfigureYSort() { GraphicsSettings.transparencySortMode=TransparencySortMode.CustomAxis; GraphicsSettings.transparencySortAxis=new Vector3(0,1,0); }
    private static void CreateSampleScene(Sheet tiles)
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var gridGo=new GameObject("Grid"); var grid=gridGo.AddComponent<Grid>(); grid.cellSize=new Vector3(tiles.cellW/Ppu,tiles.cellH/Ppu,0);
        foreach(var name in new[]{"Ground","Decoration","Collision","Overhead"}) { var go=new GameObject(name); go.transform.SetParent(gridGo.transform,false); go.AddComponent<Tilemap>(); var renderer=go.AddComponent<TilemapRenderer>(); renderer.sortingLayerName=name=="Collision"?"Obstacles":name; if(name=="Collision") { var rb=go.AddComponent<Rigidbody2D>(); rb.bodyType=RigidbodyType2D.Static; var col=go.AddComponent<TilemapCollider2D>(); col.compositeOperation=Collider2D.CompositeOperation.Merge; go.AddComponent<CompositeCollider2D>(); } }
        // Use the supplied painted map as a single background image when present. Do not repeat
        // atlas frames as a fake map: these cells are modular walls/water features, not a seamless floor.
        var mapImporter=AssetImporter.GetAtPath(MapPath) as TextureImporter;
        if(mapImporter!=null)
        {
            mapImporter.textureType=TextureImporterType.Sprite; mapImporter.spriteImportMode=SpriteImportMode.Single;
            mapImporter.npotScale=TextureImporterNPOTScale.None; mapImporter.filterMode=FilterMode.Bilinear;
            mapImporter.spritePixelsPerUnit=Ppu; mapImporter.maxTextureSize=8192; mapImporter.SaveAndReimport();
            var mapSprite=AssetDatabase.LoadAssetAtPath<Sprite>(MapPath);
            if(mapSprite!=null) { var mapGo=new GameObject("Map Background"); var mapRenderer=mapGo.AddComponent<SpriteRenderer>(); mapRenderer.sprite=mapSprite; mapRenderer.sortingLayerName="Ground"; mapRenderer.sortingOrder=-100; }
        }
        var spawn=new GameObject("PlayerSpawn"); spawn.transform.position=Vector3.zero;
        var oldPlayer=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Characters/Player.prefab"); if(oldPlayer!=null) { var player=(GameObject)PrefabUtility.InstantiatePrefab(oldPlayer,scene); player.name="Player (existing character asset)"; player.transform.position=new Vector3(0,0,0); }
        foreach(var placement in new[]{("rock_02",new Vector3(-3f,1.3f,0)),("plant_02",new Vector3(3f,1.7f,0)),("mushroom_glow_02",new Vector3(-4f,-2f,0)),("chest_closed",new Vector3(4f,-2f,0))})
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Props/{placement.Item1}.prefab");
            if(prefab!=null) { var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene); instance.transform.position=placement.Item2; }
        }
        var camera=new GameObject("Main Camera"); camera.tag="MainCamera"; camera.transform.position=new Vector3(0,0,-10); var cam=camera.AddComponent<Camera>(); cam.orthographic=true; cam.orthographicSize=9; cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(.12f,.16f,.12f);
        var sceneMap=GameObject.Find("Map Background"); if(sceneMap!=null) { var mr=sceneMap.GetComponent<SpriteRenderer>(); var b=mr.sprite.bounds; cam.orthographicSize=Mathf.Max(b.size.y*.5f,b.size.x/(2f*1.7778f)); }
        // Preserve world/UI separation: world sprites use sorting layers, while Screen Space Overlay
        // canvases (when added by the game) render above the camera automatically.
        var playerRoot=GameObject.Find("Player (existing character asset)"); if(playerRoot!=null) foreach(var r in playerRoot.GetComponentsInChildren<SpriteRenderer>(true)) r.sortingLayerName="Obstacles";
        var light=new GameObject("Directional Light"); light.transform.rotation=Quaternion.Euler(50,-30,0); light.AddComponent<Light>().type=LightType.Directional;
        EditorSceneManager.SaveScene(scene,"Assets/Scenes/MainRPGMap.unity");
    }
}
