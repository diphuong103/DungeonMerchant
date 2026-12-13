using System.IO;
using UnityEditor;
using UnityEngine;

namespace FourSeasonsWorld
{
    public static class SeasonalPackSetupTool
    {
        public const string ArtRoot="Assets/Game/Art/Environments/Seasonal_Illustrated_Pack";
        public const string PrefabRoot="Assets/Game/Prefabs/SeasonalIllustrated";
        public static bool GroundPlant(string name) => name.Contains("flowers") || name.Contains("dandelion") || name.Contains("rose") || name.Contains("fern") || name.Contains("sunflower") || name.Contains("reeds") || name.Contains("mushroom") || name.Contains("wheat") || name.Contains("pumpkin") || name.Contains("snowdrop") || name.Contains("holly");
        public static float Scale(string name, bool building)
        {
            if(building) return name.Contains("hero_") || name.Contains("windmill") || name.Contains("treehouse") || name.Contains("ice_cave") || name.Contains("forge") ? .85f : .68f;
            if(name=="FS_L_SakuraAncient") return .8f;
            if(GroundPlant(name) || name.Contains("crystals") || name.Contains("bamboo")) return .3f;
            if(name.Contains("medium") || name.Contains("sapling") || name.Contains("small") || name.Contains("wisteria") || name.Contains("fruit") || name.Contains("persimmon") || name.Contains("gold")) return .45f;
            return .62f;
        }
        [MenuItem("Tools/Four Seasons/Prepare Seasonal Sprites and Prefabs")]
        public static void Prepare() => Prepare(FilterMode.Point);
        public static void Prepare(FilterMode filter)
        {
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/MapAmbience/MapSpritesLit.mat");
            if(material==null) throw new System.InvalidOperationException("MapSpritesLit material missing");
            foreach(string group in new[]{"Buildings","Plants"})
            foreach(string file in Directory.GetFiles(ArtRoot+"/"+group,"*.png",SearchOption.AllDirectories))
            {
                string path=file.Replace('\\','/'), name=Path.GetFileNameWithoutExtension(path), season=Path.GetFileName(Path.GetDirectoryName(path));
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                var settings=new TextureImporterSettings(); importer.ReadTextureSettings(settings);
                settings.spriteAlignment=(int)SpriteAlignment.Custom; settings.spritePivot=new Vector2(.5f,.1f);
                importer.SetTextureSettings(settings);
                importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Single;
                importer.spritePixelsPerUnit=32; importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency=true; importer.mipmapEnabled=false; importer.filterMode=filter;
                importer.SaveAndReimport();
                var go=new GameObject(name);
                try
                {
                    bool building=group=="Buildings";
                    float scale=Scale(name,building); go.transform.localScale=Vector3.one*scale;
                    var sr=go.AddComponent<SpriteRenderer>(); sr.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    sr.sharedMaterial=material; sr.sortingLayerName="Layer 3"; sr.spriteSortPoint=SpriteSortPoint.Pivot;
                    if(building && !name.Contains("bridge") && !name.Contains("stone_circle"))
                    {
                        var box=go.AddComponent<BoxCollider2D>(); box.size=new Vector2(sr.sprite.bounds.size.x*.62f,sr.sprite.bounds.size.y*.22f);
                        box.offset=new Vector2(0,box.size.y*.5f);
                    }
                    else if(!building && !GroundPlant(name)) { var circle=go.AddComponent<CircleCollider2D>(); circle.radius=.34f/scale; }
                    string folder=PrefabRoot+"/"+group+"/"+season; Directory.CreateDirectory(folder);
                    PrefabUtility.SaveAsPrefabAsset(go,folder+"/"+name+".prefab");
                }
                finally { Object.DestroyImmediate(go); }
            }
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        }
    }
}
