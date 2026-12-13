using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FourSeasonsWorld
{
    public static class SeasonalMinimapBaker
    {
        [MenuItem("Tools/Four Seasons/Bake Scene Minimap")]
        public static void Bake()
        {
            if(EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="Gameplay")throw new System.InvalidOperationException("Open Gameplay in Edit Mode");
            var go=new GameObject("Minimap Bake Camera");var camera=go.AddComponent<Camera>();
            var target=new RenderTexture(2048,2048,24);var texture=new Texture2D(2048,2048,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            var hidden=new System.Collections.Generic.List<Renderer>();
            try
            {
                var player=GameObject.FindGameObjectWithTag("Player");
                if(player!=null)foreach(var renderer in player.GetComponentsInChildren<Renderer>())if(renderer.enabled){renderer.enabled=false;hidden.Add(renderer);}
                camera.orthographic=true;camera.orthographicSize=100;camera.aspect=1;camera.transform.position=new Vector3(-1,3,-100);
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.16f,.18f);camera.cullingMask=~(1<<5);camera.targetTexture=target;
                camera.Render();RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,2048,2048),0,0);texture.Apply();
                const string path="Assets/Game/UI/WorldMap/SeasonalTerrain.png";File.WriteAllBytes(path,texture.EncodeToPNG());AssetDatabase.ImportAsset(path);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Default;importer.mipmapEnabled=false;importer.wrapMode=TextureWrapMode.Clamp;importer.maxTextureSize=2048;importer.SaveAndReimport();
                var root=GameObject.Find("Seasonal Minimap");if(root==null){root=new GameObject("Seasonal Minimap");Undo.RegisterCreatedObjectUndo(root,"Create minimap");}
                var map=root.GetComponent<SeasonalMinimap>();if(map==null)map=Undo.AddComponent<SeasonalMinimap>(root);Undo.RecordObject(map,"Set minimap texture");map.terrain=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                EditorSceneManager.MarkSceneDirty(root.scene);
            }
            finally{foreach(var renderer in hidden)if(renderer!=null)renderer.enabled=true;RenderTexture.active=previous;Object.DestroyImmediate(go);Object.DestroyImmediate(texture);target.Release();Object.DestroyImmediate(target);}
        }
    }
}
