using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class HubV2Integration
{
    const string Art="Assets/Game/Art/Environments/CentralHubV2";
    static Dictionary<string,Sprite> sprites;
    static Dictionary<string,Tile> tiles=new Dictionary<string,Tile>();
    static Transform root;
    static Material material;
    static readonly Vector2[] stations={new Vector2(.96f,6.94f),new Vector2(-3.96f,-.88f),new Vector2(10.76f,13.41f),new Vector2(13.12f,6.21f),new Vector2(4.64f,16.43f),new Vector2(9.19f,-.41f),new Vector2(6,-5)};
    static readonly Vector2[] exits={new Vector2(-17,16),new Vector2(16,18),new Vector2(-17,-10),new Vector2(16,-11)};
    [MenuItem("Tools/Central Hub/Build Hub V2")]
    public static void Build()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying || scene.path!="Assets/Game/Scenes/Gameplay/Gameplay.unity")throw new InvalidOperationException("Open Gameplay in Edit Mode.");
        var hub=GameObject.Find("MAP_CANVAS/01_HUB");
        if(hub==null || hub.transform.Find("Central Hub V2")!=null)throw new InvalidOperationException("Missing Hub or V2 already exists. Undo before rebuilding.");
        HubAssetImporter.Import();
        sprites=AssetDatabase.FindAssets("t:Texture2D",new[]{Art+"/sheets"}).Select(AssetDatabase.GUIDToAssetPath).SelectMany(p=>AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>()).ToDictionary(s=>s.name);
        if(sprites.Count!=138)throw new InvalidOperationException("Expected 138 sprites, found "+sprites.Count);
        var matGuid=AssetDatabase.FindAssets("MapSpritesLit t:Material").First();material=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(matGuid));
        Directory.CreateDirectory("Artifacts/HubV2");
        EditorSceneManager.SaveScene(scene,"Artifacts/HubV2/Gameplay-before.unity",true);
        Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Build Central Hub V2");
        root=new GameObject("Central Hub V2").transform;root.SetParent(hub.transform,false);Undo.RegisterCreatedObjectUndo(root.gameObject,"Build Hub V2");
        if(!AssetDatabase.IsValidFolder(Art+"/Tiles"))AssetDatabase.CreateFolder(Art,"Tiles");
        var grid=new GameObject("Grid",typeof(Grid));grid.transform.SetParent(root,false);
        var ground=Map(grid.transform,"Paving",42);var blend=Map(grid.transform,"Grass and earth",43);var details=Map(grid.transform,"Ground details",44);
        for(int y=-15;y<22;y++)for(int x=-17;x<16;x++)
        {
            var p=new Vector2(x+.5f,y+.5f);if(!Inside(p))continue;int h=Hash(x,y);
            ground.SetTile(new Vector3Int(x,y,0),GetTile("slab_"+(h%12).ToString("00")));
            int mask=(Grass(new Vector2(x,y+1))?8:0)|(Grass(new Vector2(x+1,y+1))?4:0)|(Grass(new Vector2(x,y))?2:0)|(Grass(new Vector2(x+1,y))?1:0);
            if(mask!=0)blend.SetTile(new Vector3Int(x,y,0),GetTile(mask==15?"grass_"+(h%4).ToString("00"):"trans_grass_"+mask.ToString("00")));
            else
            {
                int dirt=(Dirt(new Vector2(x,y+1))?8:0)|(Dirt(new Vector2(x+1,y+1))?4:0)|(Dirt(new Vector2(x,y))?2:0)|(Dirt(new Vector2(x+1,y))?1:0);
                if(dirt!=0)blend.SetTile(new Vector3Int(x,y,0),GetTile(dirt==15?"dirt_"+(h%4).ToString("00"):"trans_dirt_"+dirt.ToString("00")));
                if(h%23==0 && Route(p)>2)details.SetTile(new Vector3Int(x,y,0),GetTile("fragments_"+(h%3)));
            }
        }
        // Only replace hub visuals. FourSeasons World is also a child of 01_HUB.
        var oldGrid=hub.transform.Find("Grid_Hub");
        foreach(string n in new[]{"Layer 1 - Stone Ground","TM_Hub_Platform_ContactShadow","TM_Hub_Platform_EdgeOverlay"})
        {var t=oldGrid.Find(n);if(t!=null){Undo.RecordObject(t.gameObject,"Hide old paving");t.gameObject.SetActive(false);}}
        foreach(string n in new[]{"Hub Seasonal Gardens","Hub Micro Props","03_Furniture"})
        {var t=hub.transform.Find(n);if(t==null)continue;foreach(Transform c in t)if(Inside(c.position)&&c.name!="forge"){Undo.RecordObject(c.gameObject,"Replace decoration");c.gameObject.SetActive(false);}}
        for(int x=-12;x<=11;x++){Prop("wall_h_"+(Hash(x,21)%4),x+.5f,21.5f,true);Prop("wall_h_"+(Hash(x,-15)%4),x+.5f,-14.5f,true);}
        for(int y=-11;y<=18;y++)
        {if(Mathf.Abs(y-16)>3&&Mathf.Abs(y+10)>3)Prop("wall_v_1",-16.5f,y,true);if(Mathf.Abs(y-18)>3&&Mathf.Abs(y+11)>3)Prop("wall_v_1",15.5f,y,true);}
        foreach(var g in exits){Prop("post_lamp",g.x,g.y-3,true);Prop("post_lamp",g.x,g.y+3,true);}
        Prop("gazebo_base",-9,15,true,new Vector2(4.6f,1));Prop("gazebo_roof",-9,15,false,null,2);
        Prop("column_broken",-12,11,true);Prop("column_short",-6,11,true);
        Prop("bench",-9,19,true,new Vector2(2.1f,.55f));Prop("bench",-9,-12,true,new Vector2(2.1f,.55f));
        Prop("urn",-12,19,true);Prop("pot_blue",-6,19,true);Prop("pot_pink",-12,8,true);Prop("pot_orange",-7,8,true);
        Prop("tree_round_a",-14,3,true);Prop("tree_blossom",-12,18,true);Prop("tree_gnarled",-12,-5,true);Prop("tree_round_b",12,-12,true);
        Prop("bush_flowering",-10,3,false);Prop("bush_round",-13,-2,true);Prop("bush_round",11,20,true);Prop("pot_bush",1,19,true);
        var rng=new System.Random(613);for(int i=0;i<80;i++){var p=new Vector2(rng.Next(-14,14)+.5f,rng.Next(-13,20)+.5f);if(!Grass(p)||Route(p)<2.5f||stations.Any(s=>Vector2.Distance(p,s)<3))continue;Prop(new[]{"grass_tuft_0","grass_tuft_1","flowers_pink","flowers_yellow","weeds_0"}[i%5],p.x,p.y,false);}
        Undo.CollapseUndoOperations(undo);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);Debug.Log("Hub V2 built, seven interactables preserved.");
    }
    static Tilemap Map(Transform parent,string name,int order){var go=new GameObject(name,typeof(Tilemap),typeof(TilemapRenderer));go.transform.SetParent(parent,false);var r=go.GetComponent<TilemapRenderer>();r.sortingLayerName="Layer 1";r.sortingOrder=order;r.sharedMaterial=material;return go.GetComponent<Tilemap>();}
    static Tile GetTile(string id){if(tiles.TryGetValue(id,out var t)&&t!=null)return t;string path=Art+"/Tiles/"+id+".asset";t=AssetDatabase.LoadAssetAtPath<Tile>(path);if(t==null){t=ScriptableObject.CreateInstance<Tile>();t.sprite=sprites[id];t.colliderType=Tile.ColliderType.None;AssetDatabase.CreateAsset(t,path);}tiles[id]=t;return t;}
    static void Prop(string id,float x,float y,bool solid,Vector2? size=null,int order=0){var go=new GameObject(id);go.transform.SetParent(root,false);go.transform.position=new Vector3(x,y);go.layer=3;var r=go.AddComponent<SpriteRenderer>();r.sprite=sprites[id];r.sharedMaterial=material;r.sortingLayerName="Layer 3";r.sortingOrder=order;r.spriteSortPoint=SpriteSortPoint.Pivot;if(solid){var c=go.AddComponent<BoxCollider2D>();c.size=size??new Vector2(.75f,.5f);c.offset=new Vector2(0,.2f);}}
    static int Hash(int x,int y)=>unchecked(((x+101)*73856093^(y+103)*19349663)&int.MaxValue);
    static bool Inside(Vector2 p)=>p.x>=-17&&p.x<16&&p.y>=-15&&p.y<22&&Mathf.Abs(p.x+.5f)+Mathf.Abs(p.y-3.5f)<31;
    static float Segment(Vector2 p,Vector2 b)=>Vector2.Distance(p,b*Mathf.Clamp01(Vector2.Dot(p,b)/b.sqrMagnitude));
    static float Route(Vector2 p){float d=100;foreach(var g in exits)d=Mathf.Min(d,Segment(p,g));foreach(var s in stations)d=Mathf.Min(d,Segment(p,s));return d;}
    static bool Dirt(Vector2 p)=>Route(p)<1.3f&&stations.All(s=>Vector2.Distance(p,s)>3.3f);
    static bool Grass(Vector2 p){if(!Inside(p))return true;if(Route(p)<2||stations.Any(s=>Vector2.Distance(p,s)<3.1f))return false;return Mathf.Abs(p.x+.5f)>12||p.y>19||p.y<-12||Vector2.Distance(p,new Vector2(-10,4))<4||Vector2.Distance(p,new Vector2(-9,16))<5||Vector2.Distance(p,new Vector2(5,8))<2.4f||Vector2.Distance(p,new Vector2(0,-10))<2.7f;}
}
