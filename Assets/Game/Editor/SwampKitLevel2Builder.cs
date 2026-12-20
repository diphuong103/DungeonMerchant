using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class SwampKitLevel2Builder
{
    const string Root = "Assets/Game/Art/Environments/Level02_SwampRuins/MapKit";
    const string Palette = "Assets/Game/Art/Tile Palette/TP Swamp Kit.prefab";
    const string ScenePath = "Assets/Game/Scenes/Gameplay/Level 2.unity";
    const int Ppu = 48;
    [Serializable] class Piece { public string name; public int cx,cy,nx,ny; public string collider; }
    [Serializable] class Sheet { public string name,path,sortingLayer; public int w,h,cell; public Piece[] pieces; }
    [Serializable] class Obj { public string name,layer,path,sortingLayer; public int w,h,colW,colH; public float pivotX,pivotY; }
    [Serializable] class Manifest { public int ppu,tileSize; public Sheet[] sheets; public Obj[] objects; }
    static Manifest Read() => JsonUtility.FromJson<Manifest>(File.ReadAllText(Root+"/manifest.json"));
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        var m=Read();
        foreach(var o in m.objects) ImportSingle(Root+"/"+o.path,new Vector2(o.pivotX,o.pivotY));
        foreach(var s in m.sheets) SliceSheet(s);
        AssetDatabase.Refresh();
        var tiles=CreateTiles(m);
        BuildPalette(tiles);
        var slash=CreateAttackEffect();
        BuildScene(m,tiles,slash);
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        Debug.Log("[Level 2] Swamp Map Kit palette + layered dungeon layout built.");
    }
    static void ImportSingle(string path,Vector2 pivot)
    {
        var imp=AssetImporter.GetAtPath(path) as TextureImporter; if(imp==null) throw new FileNotFoundException(path);
        imp.textureType=TextureImporterType.Sprite; imp.spriteImportMode=SpriteImportMode.Single; imp.spritePixelsPerUnit=Ppu;
        imp.filterMode=FilterMode.Point; imp.textureCompression=TextureImporterCompression.Uncompressed; imp.mipmapEnabled=false; imp.alphaIsTransparency=true;
        var set=new TextureImporterSettings(); imp.ReadTextureSettings(set); set.spriteAlignment=(int)SpriteAlignment.Custom; set.spritePivot=pivot; imp.SetTextureSettings(set); imp.SaveAndReimport();
    }
    static void SliceSheet(Sheet s)
    {
        string path=Root+"/"+s.path; var imp=AssetImporter.GetAtPath(path) as TextureImporter; if(imp==null) throw new FileNotFoundException(path);
        imp.textureType=TextureImporterType.Sprite; imp.spriteImportMode=SpriteImportMode.Multiple; imp.spritePixelsPerUnit=Ppu; imp.filterMode=FilterMode.Point;
        imp.textureCompression=TextureImporterCompression.Uncompressed; imp.mipmapEnabled=false; imp.alphaIsTransparency=true;
        var f=new SpriteDataProviderFactories(); f.Init(); var dp=f.GetSpriteEditorDataProviderFromObject(imp); dp.InitSpriteEditorDataProvider();
        var rects=new List<SpriteRect>();
        for(int y=0;y<s.h/s.cell;y++) for(int x=0;x<s.w/s.cell;x++) rects.Add(new SpriteRect { name=$"{s.name}_{x}_{y}",rect=new Rect(x*s.cell,s.h-(y+1)*s.cell,s.cell,s.cell),alignment=SpriteAlignment.Center,pivot=new Vector2(.5f,.5f),spriteID=GUID.Generate() });
        dp.SetSpriteRects(rects.ToArray()); dp.Apply(); imp.SaveAndReimport();
    }
    static Dictionary<string,Tile> CreateTiles(Manifest m)
    {
        string dir="Assets/Game/Art/Environments/Level02_SwampRuins/MapKit/Generated/Tiles"; EnsureFolder(dir);
        var result=new Dictionary<string,Tile>();
        foreach(var s in m.sheets)
        {
            var sprites=AssetDatabase.LoadAllAssetsAtPath(Root+"/"+s.path).OfType<Sprite>().ToDictionary(x=>x.name);
            foreach(var p in s.pieces) for(int y=0;y<p.ny;y++) for(int x=0;x<p.nx;x++)
            { string key=s.name+"_"+(p.cx+x)+"_"+(p.cy+y); if(sprites.TryGetValue(key,out var sp)) result[key]=MakeTile(dir,p.name+"_"+x+"_"+y,sp,p.collider=="Grid"); }
        }
        foreach(var o in m.objects)
        {
            var sp=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/"+o.path); if(sp==null) continue;
            result[o.name]=MakeTile(dir,o.name,sp,false);
        }
        return result;
    }
    static Tile MakeTile(string dir,string name,Sprite sp,bool collider)
    {
        var path=dir+"/"+name+".asset"; var t=AssetDatabase.LoadAssetAtPath<Tile>(path); if(t==null){t=ScriptableObject.CreateInstance<Tile>();t.name=name;AssetDatabase.CreateAsset(t,path);}
        t.sprite=sp;t.colliderType=collider?Tile.ColliderType.Grid:Tile.ColliderType.None;EditorUtility.SetDirty(t);return t;
    }
    static void BuildPalette(Dictionary<string,Tile> all)
    {
        EnsureFolder("Assets/Game/Art/Tile Palette");
        if(AssetDatabase.LoadAssetAtPath<GameObject>(Palette)==null)
            GridPaletteUtility.CreateNewPalette("Assets/Game/Art/Tile Palette","TP Swamp Kit",GridLayout.CellLayout.Rectangle,GridPalette.CellSizing.Manual,Vector3.one,GridLayout.CellSwizzle.XYZ);
        var root=PrefabUtility.LoadPrefabContents(Palette);
        try
        {
            root.GetComponent<Grid>().cellSize=Vector3.one;
            var original=root.GetComponentInChildren<Tilemap>(true); original.gameObject.name="Ground";
            var maps=new Dictionary<string,Tilemap>{{"Ground",original}};
            foreach(var n in new[]{"Water","GroundDetail","Walls","Overlay"})
            {var child=root.transform.Find(n);GameObject g=child?child.gameObject:new GameObject(n,typeof(Tilemap),typeof(TilemapRenderer));if(child==null)g.transform.SetParent(root.transform,false);maps[n]=g.GetComponent<Tilemap>();}
            foreach(var pair in maps) pair.Value.ClearAllTiles();
            string[] details={"fern_a","fern_b","lily_pad","lily_pad_small","lotus_flower","mushroom_glow_a","mushroom_glow_b","mushroom_glow_c","mushroom_purple","skull"};
            string[] waters={"water_lily_patch","water_lotus","water_rock_a","water_rock_b","water_shore_corner_a","water_shore_corner_b","water_stepping_stones","water_stones_small"};
            int y=0;
            foreach(var category in new[]{"Ground","Water","GroundDetail","Walls","Overlay"})
            {
                var entries=all.Where(k=>category=="Ground"?(k.Key.StartsWith("Ground_")||k.Key.StartsWith("ground_stone_")):category=="Water"?(k.Key.StartsWith("Water_")||waters.Contains(k.Key)):category=="GroundDetail"?details.Contains(k.Key):category=="Walls"?(k.Key.StartsWith("Walls_")||k.Key.StartsWith("wall_")):k.Key=="hanging_moss").OrderBy(k=>k.Key,StringComparer.Ordinal).ToArray();
                for(int i=0;i<entries.Length;i++)maps[category].SetTile(new Vector3Int(i%12,-y-i/12,0),entries[i].Value);
                y+=Math.Max(1,(entries.Length+11)/12)+1;
            }
            foreach(var pair in maps){pair.Value.CompressBounds();var renderer=pair.Value.GetComponent<TilemapRenderer>();renderer.sortingLayerName=pair.Key=="Ground"?"Ground":pair.Key=="Water"?"Water":pair.Key=="GroundDetail"?"Decoration":pair.Key=="Walls"?"Obstacles":"Overhead";renderer.sortingOrder=pair.Key=="Ground"?-100:pair.Key=="Water"?-90:pair.Key=="GroundDetail"?-50:pair.Key=="Walls"?-30:20;if(pair.Key=="Walls"||pair.Key=="Overlay")renderer.mode=TilemapRenderer.Mode.Individual;}
            PrefabUtility.SaveAsPrefabAsset(root,Palette);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
    }
    static void BuildScene(Manifest m,Dictionary<string,Tile> t,DungeonMerchant.Enemies.AnimatedSpriteEffect slash)
    {
        var scene=SceneManager.GetSceneByPath(ScenePath);bool opened=!scene.IsValid()||!scene.isLoaded;if(opened)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
        try
        {
            foreach(var stale in scene.GetRootGameObjects().Where(x=>x.name=="Level 2 Swamp Tilemap"||x.name=="Level 2 Swamp Kit Dungeon").ToArray()) UnityEngine.Object.DestroyImmediate(stale);
            var root=new GameObject("Level 2 Swamp Kit Dungeon",typeof(Grid));SceneManager.MoveGameObjectToScene(root,scene);root.GetComponent<Grid>().cellSize=Vector3.one;
            Tilemap Layer(string n,string sorting,int order,TilemapRenderer.Mode mode=TilemapRenderer.Mode.Chunk)
            {var g=new GameObject(n,typeof(Tilemap),typeof(TilemapRenderer));g.transform.SetParent(root.transform,false);var r=g.GetComponent<TilemapRenderer>();r.sortingLayerName=sorting;r.sortingOrder=order;r.mode=mode;return g.GetComponent<Tilemap>();}
            var ground=Layer("Ground - Stone Floor","Ground",-100);
            var water=Layer("Water - Pools and Channels","Water",-90); water.gameObject.AddComponent<Rigidbody2D>().bodyType=RigidbodyType2D.Static; water.gameObject.AddComponent<TilemapCollider2D>();
            var detail=Layer("Ground Detail - Non Blocking","Decoration",-50,TilemapRenderer.Mode.Individual);
            var walls=Layer("Walls - Solid Dungeon Boundary","Obstacles",-30,TilemapRenderer.Mode.Individual); walls.gameObject.AddComponent<Rigidbody2D>().bodyType=RigidbodyType2D.Static; walls.gameObject.AddComponent<TilemapCollider2D>();
            var overlay=Layer("Overlay - Hanging Moss","Overhead",20,TilemapRenderer.Mode.Individual);
            // 30x22 stone floor with a navigable central cross, four connected chambers, and two side pools.
            for(int y=-10;y<=11;y++) for(int x=-15;x<=14;x++)
            {
                Tile tile=t.ContainsKey("Ground_2_0")?t["Ground_2_0"]:t.Values.First();
                if((x*7+y*11)%31==0 && t.ContainsKey("Ground_4_0"))tile=t["Ground_4_0"];
                ground.SetTile(new Vector3Int(x,y,0),tile);
            }
            // Rune sanctuary in center and north exit platform.
            if(t.TryGetValue("Ground_3_0",out var rune)) foreach(var p in new[]{new Vector3Int(0,0,0),new Vector3Int(0,1,0),new Vector3Int(0,2,0),new Vector3Int(1,0,0),new Vector3Int(1,1,0),new Vector3Int(1,2,0)}) ground.SetTile(p,rune);
            // Pools in side alcoves; clear safe stepping aisles through each pool.
            PlacePool(water,t,-12,-6); PlacePool(water,t,9,4);
            // Ground details sit on the floor and never block movement.
            Scatter(detail,t,"fern_a",new[]{(-13,-8),(-12,-8),(-13,7),(13,8),(12,8),(13,-7)});
            Scatter(detail,t,"mushroom_glow_a",new[]{(-8,6),(8,-7),(-7,-1),(7,2)});
            Scatter(detail,t,"skull",new[]{(-5,-7),(6,7)});
            // Solid walls form rooms and corridors; entrances at south and north stay open.
            FillWallH(walls,t,-15,-10,14); FillWallH(walls,t,-15,11,14);
            FillWallV(walls,t,-15,-9,10); FillWallV(walls,t,14,-9,10);
            // Internal partitions leave wide walkways and connect the side chambers.
            FillWallH(walls,t,-9,-6,-4); FillWallH(walls,t,4,-6,9);
            FillWallH(walls,t,-9,6,-4); FillWallH(walls,t,4,6,9);
            // walls tile collider per cell; carve entrances in outer edge and central room passages.
            for(int x=-1;x<=1;x++){walls.SetTile(new Vector3Int(x,-10,0),null);walls.SetTile(new Vector3Int(x,11,0),null);}
            // The north exit keeps its existing boss lock; the kit arch frames that route.
            if(t.TryGetValue("Walls_3_0",out var archLeft)) walls.SetTile(new Vector3Int(-1,5,0),archLeft);
            if(t.TryGetValue("Walls_4_0",out var archRight)) walls.SetTile(new Vector3Int(0,5,0),archRight);
            // Water cells block; stepping stones overlay visual path, no collision, so carve holes in the pool collider.
            AddSteppingStones(water,t);
            // Top hanging moss layer keeps art above actors where appropriate.
            Scatter(overlay,t,"hanging_moss",new[]{(-6,10),(0,10),(6,10)});
            // Particular landmark props and readable route markers with footprint-sized colliders.
            PlaceProp(root.transform,"pillar_glow",t,new Vector2(0,1.3f),true);
            PlaceProp(root.transform,"wall_arch_tunnel",t,new Vector2(0,9.4f),false);
            PlaceProp(root.transform,"brazier_green",t,new Vector2(-2.8f,.1f),true);
            PlaceProp(root.transform,"chest_gold",t,new Vector2(8.8f,7.6f),true);
            PlaceProp(root.transform,"rock_pile",t,new Vector2(-12.4f,-8.8f),true);
            PlaceProp(root.transform,"stump_hollow",t,new Vector2(12.4f,-8.8f),true);
            // Keep existing combat characters, move them to open chambers and slow their chase.
            var pack=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(x=>x.name=="Level2_DaCat_Pack");
            if(pack!=null){ Set(pack,"Mushroom Critter",new Vector3(10,6,0));Set(pack,"Bog Toad",new Vector3(10,-6,0));Set(pack,"Muck Elemental",new Vector3(-10,-6,0));Set(pack,"Water Leech",new Vector3(-10,6,0));Set(pack,"Cự Thần Đầm Lầy - North Exit Guard",new Vector3(0,3.5f,0));TuneEnemies(pack,slash); }
            // camera bounds now use floor renderer and map remains framed for whole play space.
            var cam=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Camera>(true)).FirstOrDefault(x=>x.name=="Main Camera");
            if(cam!=null){var cc=cam.GetComponent<Cainos.PixelArtTopDown_Basic.DungeonCameraController>();if(cc!=null){var so=new SerializedObject(cc);so.FindProperty("boundsRenderer").objectReferenceValue=ground.GetComponent<TilemapRenderer>();so.FindProperty("clampToMapBounds").boolValue=true;so.ApplyModifiedPropertiesWithoutUndo();}}
            EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new IOException("Save failed for Level 2.");
        }
        finally{if(opened)EditorSceneManager.CloseScene(scene,true);}
    }
    static DungeonMerchant.Enemies.AnimatedSpriteEffect CreateAttackEffect()
    {
        string folder="Assets/Game/Art/Environments/Level02_SwampRuins/MapKit/Generated";EnsureFolder(folder);
        var go=new GameObject("L2 Enemy Slash Telegraph");var sr=go.AddComponent<SpriteRenderer>();sr.enabled=false;
        var line=go.AddComponent<LineRenderer>();line.useWorldSpace=false;line.loop=false;line.positionCount=9;line.startWidth=.09f;line.endWidth=.025f;
        line.startColor=new Color(1f,.88f,.35f,.95f);line.endColor=new Color(1f,.32f,.08f,.15f);line.numCapVertices=2;line.sortingLayerName="Obstacles";line.sortingOrder=30;
        var shader=Shader.Find("Sprites/Default");if(shader!=null)line.sharedMaterial=new Material(shader);
        for(int i=0;i<9;i++){float a=Mathf.Lerp(-72f,72f,i/8f)*Mathf.Deg2Rad;line.SetPosition(i,new Vector3(.22f+Mathf.Cos(a)*.62f,Mathf.Sin(a)*.62f,0));}
        var fx=go.AddComponent<DungeonMerchant.Enemies.AnimatedSpriteEffect>();var so=new SerializedObject(fx);so.FindProperty("frames").arraySize=0;so.FindProperty("lifetime").floatValue=.32f;so.ApplyModifiedPropertiesWithoutUndo();
        var prefab=PrefabUtility.SaveAsPrefabAsset(go,folder+"/PF_L2_EnemyAttackVfx.prefab");UnityEngine.Object.DestroyImmediate(go);return prefab.GetComponent<DungeonMerchant.Enemies.AnimatedSpriteEffect>();
    }    static void TuneEnemies(Transform root,DungeonMerchant.Enemies.AnimatedSpriteEffect slash)
    {
        foreach(var brain in root.GetComponentsInChildren<DungeonMerchant.Enemies.EnemyBrain>(true))
        { var so=new SerializedObject(brain);var speed=so.FindProperty("moveSpeed");if(speed!=null)speed.floatValue=Mathf.Clamp(speed.floatValue*.65f,.65f,1.15f);var effect=so.FindProperty("attackEffectPrefab");if(effect!=null)effect.objectReferenceValue=slash;so.ApplyModifiedPropertiesWithoutUndo(); }
    }
    static void Set(Transform root,string n,Vector3 p){var x=root.Find(n);if(x!=null)x.position=p;}
    static void Scatter(Tilemap tm,Dictionary<string,Tile> t,string key,(int x,int y)[] ps){if(!t.TryGetValue(key,out var tile))return;foreach(var p in ps)tm.SetTile(new Vector3Int(p.x,p.y,0),tile);}
    static void FillWallH(Tilemap tm,Dictionary<string,Tile> t,int x0,int y,int x1){for(int x=x0;x<=x1;x++){var key=(x-x0)%2==0?"Walls_1_0":"Walls_2_0";if(t.TryGetValue(key,out var tile))tm.SetTile(new Vector3Int(x,y,0),tile);}}
    static void FillWallV(Tilemap tm,Dictionary<string,Tile> t,int x,int y0,int y1){for(int y=y0;y<=y1;y+=2){if(t.TryGetValue("Walls_0_1",out var lower))tm.SetTile(new Vector3Int(x,y,0),lower);if(y+1<=y1&&t.TryGetValue("Walls_0_0",out var upper))tm.SetTile(new Vector3Int(x,y+1,0),upper);}}
    static void Fill(Tilemap tm,Dictionary<string,Tile> t,string key,int x0,int y0,int x1,int y1){if(!t.TryGetValue(key,out var tile))tile=t.Values.First();for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)tm.SetTile(new Vector3Int(x,y,0),tile);}
    static void PlacePool(Tilemap water,Dictionary<string,Tile> t,int x0,int y0){for(int by=0;by<2;by++)for(int bx=0;bx<2;bx++)for(int y=0;y<2;y++)for(int x=0;x<2;x++){var key=$"Water_{x}_{y}";if(t.TryGetValue(key,out var tile))water.SetTile(new Vector3Int(x0+bx*2+x,y0+by*2+(1-y),0),tile);}}
    static void AddSteppingStones(Tilemap water,Dictionary<string,Tile> t){if(!t.TryGetValue("Water_2_0",out var tile))return;foreach(var p in new[]{new Vector3Int(-11,-6,0),new Vector3Int(-11,-5,0),new Vector3Int(-11,-4,0),new Vector3Int(10,4,0),new Vector3Int(11,5,0),new Vector3Int(11,6,0)})water.SetTile(p,tile);}
    static void PlaceProp(Transform parent,string name,Dictionary<string,Tile> t,Vector2 pos,bool solid)
    {
        string file=FindObjectPath(name);if(string.IsNullOrEmpty(file))return;var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/"+file);if(sprite==null)return;
        var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.position=pos;var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sortingLayerName="Obstacles";sr.sortingOrder=10;sr.spriteSortPoint=SpriteSortPoint.Pivot;
        if(solid){var def=Read().objects.FirstOrDefault(x=>x.name==name);if(def!=null&&def.colW>0&&def.colH>0){var col=go.AddComponent<BoxCollider2D>();col.size=new Vector2(def.colW/(float)Ppu,def.colH/(float)Ppu);col.offset=new Vector2(0,def.colH/(2f*Ppu));}}
    }
    static string FindObjectPath(string name){var m=Read();var o=m.objects.FirstOrDefault(x=>x.name==name);return o?.path;}
    static void EnsureFolder(string path){if(AssetDatabase.IsValidFolder(path))return;var parent=Path.GetDirectoryName(path).Replace('\\','/');EnsureFolder(parent);AssetDatabase.CreateFolder(parent,Path.GetFileName(path));}
}
















