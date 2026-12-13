using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace FourSeasonsWorld
{
    public sealed class SeasonalPackPlacer : EditorWindow
    {
        public const string LayoutPath="Assets/Game/Settings/SeasonalLayout.asset";
        public const string RootPath="MAP_CANVAS/05_SEASONAL_LANDMARKS";
        private SeasonalLayoutData layout;
        private FilterMode filter=FilterMode.Point;
        private string status;

        [MenuItem("Tools/Four Seasons/Place Seasonal Illustrated Pack")]
        public static void Open() => GetWindow<SeasonalPackPlacer>("Seasonal Pack");
        void OnGUI()
        {
            layout=(SeasonalLayoutData)EditorGUILayout.ObjectField("Layout",layout,typeof(SeasonalLayoutData),false);
            filter=(FilterMode)EditorGUILayout.EnumPopup("Filter",filter);
            if(GUILayout.Button("1. Prepare Sprites and Build 69 Prefabs")) { SeasonalPackSetupTool.Prepare(filter); layout=GetLayout(); }
            if(GUILayout.Button("2. Resolve and Validate Coordinates")) status=ResolveAndValidate(layout!=null?layout:GetLayout(),true);
            if(GUILayout.Button("3. Place All")) status=Place(null);
            foreach(string season in new[]{"Spring","Summer","Autumn","Winter"}) if(GUILayout.Button("Place "+season)) status=Place(season);
            if(GUILayout.Button("4. Hide Overlapping Old Props (Undo)")) status=HideOverlaps();
            if(GUILayout.Button("5. Sync Scene Positions to Layout")) SyncFromScene();
            if(GUILayout.Button("6. Remove Placed Pack (Restore Props, Undo)")) Remove();
            EditorGUILayout.HelpBox(status??"Keeps existing walkable tilemap bridges. Four bridge prefabs are prepared but not placed.",MessageType.Info);
        }
        public static SeasonalLayoutData GetLayout()
        {
            var result=AssetDatabase.LoadAssetAtPath<SeasonalLayoutData>(LayoutPath);
            if(result!=null) return result;
            Directory.CreateDirectory(Path.GetDirectoryName(LayoutPath));
            result=CreateInstance<SeasonalLayoutData>(); result.PopulateDefaults(); AssetDatabase.CreateAsset(result,LayoutPath);
            return result;
        }
        static void RequireScene()
        {
            if(EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="Gameplay" || GameObject.Find("FourSeasons World")==null)
                throw new InvalidOperationException("Open Gameplay in Edit Mode first.");
        }
        static GameObject Prefab(SeasonalPlacement p) => AssetDatabase.LoadAssetAtPath<GameObject>(SeasonalPackSetupTool.PrefabRoot+"/"+p.group+"/"+p.season+"/"+p.assetName+".prefab");
        static Rect Footprint(SeasonalPlacement p,Vector2 position)
        {
            var prefab=Prefab(p);
            if(prefab==null) throw new InvalidOperationException("Missing prefab: "+p.assetName);
            var box=prefab.GetComponent<BoxCollider2D>();
            float scale=prefab.transform.localScale.x*p.scale;
            if(box!=null) return new Rect(position+(box.offset-box.size*.5f)*scale,box.size*scale);
            float r=p.group=="Buildings" ? 2.3f : prefab.GetComponent<CircleCollider2D>()!=null ? .6f : .35f;
            return new Rect(position-Vector2.one*r,Vector2.one*r*2);
        }
        static bool Safe(SeasonalPlacement p,Vector2 point,WorldData data,List<Rect> occupied)
        {
            Rect rect=Footprint(p,point); rect.xMin-=.5f;rect.xMax+=.5f;rect.yMin-=.5f;rect.yMax+=.5f;
            if(rect.Overlaps(Rect.MinMaxRect(-19,-17,17,23))) return false;
            foreach(var used in occupied) if(rect.Overlaps(used)) return false;
            foreach(Vector2 portal in new[]{new Vector2(-76.1f,90.6f),new Vector2(75,84),new Vector2(75.5f,-67),new Vector2(-58,-58)})
                if(Vector2.Distance(rect.center,portal)<6) return false;
            for(int x=Mathf.FloorToInt(rect.xMin);x<=Mathf.CeilToInt(rect.xMax);x++)
            for(int y=Mathf.FloorToInt(rect.yMin);y<=Mathf.CeilToInt(rect.yMax);y++)
            {
                if(!data.InB(x,y)) return false;
                int ix=x-data.minX, iy=y-data.minY;
                if(data.water[ix,iy]!=0 || data.path[ix,iy] || data.cliff[ix,iy] || data.bridge[ix,iy]) return false;
                if(data.season[ix,iy].ToString()!=p.season) return false;
            }
            // Check current scene collision as well as deterministic generated terrain.
            var collision=GameObject.Find("FourSeasons World/Grid/Collision");
            var map=collision!=null?collision.GetComponent<Tilemap>():null;
            if(map!=null)
                for(float x=rect.xMin;x<=rect.xMax;x+=.5f) for(float y=rect.yMin;y<=rect.yMax;y+=.5f)
                    if(map.HasTile(map.WorldToCell(new Vector3(x,y,0)))) return false;
            return true;
        }
        public static string ResolveAndValidate(SeasonalLayoutData data,bool relocate)
        {
            RequireScene();
            var world=new WorldGenerator().Generate(new GenSettings()); var occupied=new List<Rect>();
            int moved=0,invalid=0; var report=new List<string>();
            Undo.RecordObject(data,"Resolve seasonal layout");
            foreach(var p in data.placements)
            {
                Vector2 original=p.position; bool valid=Safe(p,p.position,world,occupied);
                if(!valid && relocate)
                    for(int radius=1;radius<=16 && !valid;radius++)
                        for(int step=0;step<32 && !valid;step++)
                        {
                            float angle=step*Mathf.PI/16; Vector2 candidate=original+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
                            if(Safe(p,candidate,world,occupied)) {p.position=candidate;valid=true;moved++;}
                        }
                if(!valid) {invalid++;report.Add("INVALID "+p.assetName+" at "+p.position);}
                else occupied.Add(Footprint(p,p.position));
                if(p.position!=original) report.Add("Moved "+p.assetName+" "+original+" -> "+p.position);
            }
            EditorUtility.SetDirty(data);AssetDatabase.SaveAssets();
            string summary=$"Placements: {data.placements.Count}; moved: {moved}; invalid: {invalid}.";
            Directory.CreateDirectory("Artifacts/TaskCompletion");
            File.WriteAllText("Artifacts/TaskCompletion/seasonal-placement-validation.txt",summary+"\n"+string.Join("\n",report));
            if(invalid>0) throw new InvalidOperationException(summary+" Review validation report before placing.");
            return summary;
        }
        static Transform Child(Transform parent,string name)
        {
            var child=parent.Find(name);if(child!=null)return child;
            var go=new GameObject(name);Undo.RegisterCreatedObjectUndo(go,"Create seasonal group");go.transform.SetParent(parent,false);return go.transform;
        }
        public static string Place(string season)
        {
            RequireScene(); var data=GetLayout(); ResolveAndValidate(data,false);
            var canvas=GameObject.Find("MAP_CANVAS");if(canvas==null)throw new InvalidOperationException("MAP_CANVAS missing");
            var root=Child(canvas.transform,"05_SEASONAL_LANDMARKS");
            if(root.GetComponent<SeasonalPlacedContent>()==null) Undo.AddComponent<SeasonalPlacedContent>(root.gameObject);
            foreach(string s in new[]{"Spring","Summer","Autumn","Winter"})
            {
                if(season!=null && season!=s)continue;
                var old=root.Find(s);if(old!=null)Undo.DestroyObjectImmediate(old.gameObject);
                var group=Child(root,s);
                int index=0;
                foreach(var p in data.placements)
                {
                    if(p.season!=s)continue;
                    var go=(GameObject)PrefabUtility.InstantiatePrefab(Prefab(p),Child(group,p.group));
                    Undo.RegisterCreatedObjectUndo(go,"Place seasonal asset");
                    go.name=p.assetName+"__"+index++;go.transform.position=p.position;go.transform.localScale*=p.scale;
                    go.GetComponent<SpriteRenderer>().flipX=p.flipX;
                }
            }
            EditorSceneManager.MarkSceneDirty(canvas.scene);
            return "Placed "+(season??"all seasons")+". "+HideOverlaps();
        }
        public static string HideOverlaps()
        {
            RequireScene();var root=GameObject.Find(RootPath);if(root==null)return "Nothing placed.";
            var record=root.GetComponent<SeasonalPlacedContent>();Undo.RecordObject(record,"Record hidden props");
            var props=GameObject.Find("FourSeasons World/Props"); if(props==null)return "No old props.";
            int count=0;
            foreach(var sr in props.GetComponentsInChildren<SpriteRenderer>())
            {
                if(!sr.gameObject.activeSelf || sr.transform.childCount>0)continue;
                foreach(var p in GetLayout().placements)
                {
                    if(p.clearRadius<=0 || Vector2.Distance(sr.transform.position,p.position)>p.clearRadius)continue;
                    Undo.RecordObject(sr.gameObject,"Hide overlapping old prop"); sr.gameObject.SetActive(false);
                    if(!record.hiddenProps.Contains(sr.gameObject))record.hiddenProps.Add(sr.gameObject); count++;break;
                }
            }
            EditorUtility.SetDirty(record);EditorSceneManager.MarkSceneDirty(root.scene);return "Hidden old props: "+count;
        }
        public static void Remove()
        {
            RequireScene(); var root=GameObject.Find(RootPath);if(root==null)return;
            var record=root.GetComponent<SeasonalPlacedContent>();
            if(record!=null)foreach(var go in record.hiddenProps)if(go!=null){Undo.RecordObject(go,"Restore old prop");go.SetActive(true);}
            Undo.DestroyObjectImmediate(root);EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }
        static void SyncFromScene()
        {
            RequireScene();var root=GameObject.Find(RootPath);if(root==null)return;
            var data=GetLayout();Undo.RecordObject(data,"Sync seasonal layout");
            foreach(string season in new[]{"Spring","Summer","Autumn","Winter"})
            {int index=0;foreach(var p in data.placements)if(p.season==season){var t=root.transform.Find(season+"/"+p.group+"/"+p.assetName+"__"+index++);if(t!=null){p.position=t.position;p.scale=t.localScale.x/Prefab(p).transform.localScale.x;p.flipX=t.GetComponent<SpriteRenderer>().flipX;}}}
            EditorUtility.SetDirty(data);AssetDatabase.SaveAssets();
        }
    }
}
