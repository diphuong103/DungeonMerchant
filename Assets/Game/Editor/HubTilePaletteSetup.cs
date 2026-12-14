using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class HubTilePaletteSetup
{
    const string Root="Assets/Game/Art/Environments/CentralHubV2";
    [Serializable] class Entry {public string id,category,sorting_layer;}
    [Serializable] class Manifest {public Entry[] assets;}
    [MenuItem("Tools/Central Hub/Create Tile Palettes")]
    public static void Create()
    {
        var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(Root+"/assets_manifest.json"));
        var sprites=AssetDatabase.FindAssets("t:Texture2D",new[]{Root+"/sheets"}).Select(AssetDatabase.GUIDToAssetPath).SelectMany(p=>AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>()).ToDictionary(s=>s.name);
        if(!AssetDatabase.IsValidFolder(Root+"/Palettes"))AssetDatabase.CreateFolder(Root,"Palettes");
        if(!AssetDatabase.IsValidFolder(Root+"/Tiles"))AssetDatabase.CreateFolder(Root,"Tiles");
        string[] layers={"Ground","GroundOverlay","GroundDecal"};
        string[] names={"Hub 01 - Paving Grass Dirt","Hub 02 - Transitions","Hub 03 - Ground Details"};
        int total=0;
        for(int group=0;group<3;group++)
        {
            string path=Root+"/Palettes/"+names[group]+".prefab";
            var palette=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(palette==null)palette=GridPaletteUtility.CreateNewPalette(Root+"/Palettes",names[group],GridLayout.CellLayout.Rectangle,GridPalette.CellSizing.Manual,new Vector3(1,1,0),GridLayout.CellSwizzle.XYZ);
            var contents=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var map=contents.GetComponentInChildren<Tilemap>();map.ClearAllTiles();
                var entries=manifest.assets.Where(e=>e.category=="Ground_Tiles"&&e.sorting_layer==layers[group]).ToArray();
                int i=0;foreach(var entry in entries)
                {
                    string tilePath=Root+"/Tiles/"+entry.id+".asset";
                    var tile=AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
                    if(tile==null){tile=ScriptableObject.CreateInstance<Tile>();tile.sprite=sprites[entry.id];tile.colliderType=Tile.ColliderType.None;AssetDatabase.CreateAsset(tile,tilePath);}
                    int stride=group==2?8:1;int cols=group==2?3:8;
                    map.SetTile(new Vector3Int((i%cols)*stride,-(i/cols)*stride,0),tile);i++;total++;
                }
                map.CompressBounds();PrefabUtility.SaveAsPrefabAsset(contents,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(contents);}
        }
        AssetDatabase.SaveAssets();AssetDatabase.Refresh();
        if(total!=59)throw new InvalidOperationException("Expected 59 ground tiles, found "+total);
        OpenPaving();Debug.Log("Hub Tile Palettes ready: 59 tiles across 3 palettes.");
    }
    [MenuItem("Tools/Central Hub/Paint Paving")]
    public static void OpenPaving()=>Select(0,"Paving");
    [MenuItem("Tools/Central Hub/Paint Grass and Earth")]
    public static void OpenTransitions()=>Select(1,"Grass and earth");
    [MenuItem("Tools/Central Hub/Paint Ground Details")]
    public static void OpenDetails()=>Select(2,"Ground details");
    static void Select(int index,string target)
    {
        string[] names={"Hub 01 - Paving Grass Dirt","Hub 02 - Transitions","Hub 03 - Ground Details"};
        var palette=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Palettes/"+names[index]+".prefab");
        var go=GameObject.Find("MAP_CANVAS/01_HUB/Central Hub V2/Grid/"+target);
        if(palette==null||go==null){Debug.LogWarning("Open Gameplay with Hub V2 and create the palettes first.");return;}
        EditorApplication.ExecuteMenuItem("Window/2D/Tile Palette");
        GridPaintingState.palette=palette;GridPaintingState.scenePaintTarget=go;Selection.activeGameObject=go;
    }
}
