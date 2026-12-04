using System.IO;
using DungeonMerchant.Player;
using Cainos.PixelArtTopDown_Basic;
using UnityEngine;

public static class SkillGroundTargetingReview
{
    // Captures the world without entering Play mode or touching the player's save.
    public static string Capture(string id, bool valid = true)
    {
        var player=Object.FindFirstObjectByType<TopDownCharacterController>();var camera=Camera.main;
        if(player==null||camera==null)return "Scene has no player/camera";
        var group=player.GetComponent<UnityEngine.Rendering.SortingGroup>();int originalOrder=group!=null?group.sortingOrder:0;
        var depth=player.GetComponent<DungeonMerchant.World.CryptDepthSorting>();if(depth!=null)depth.RefreshOrder();
        var canvases=Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);var enabled=new bool[canvases.Length];
        for(int i=0;i<canvases.Length;i++)enabled[i]=canvases[i].enabled;
        var root=new GameObject("Targeting review"){hideFlags=HideFlags.HideAndDontSave};root.layer=player.gameObject.layer;root.transform.position=player.transform.position;
        root.transform.SetParent(player.transform,true);
        var validator=root.AddComponent<PlayerGroundTargeting>();
        var def=SpellCatalog.Get(id);Vector2 origin=player.transform.position;Vector2 point=origin;
        foreach(var direction in new[]{Vector2.right,Vector2.up,Vector2.left,Vector2.down,new Vector2(1,1).normalized,new Vector2(-1,1).normalized})
        {var candidate=origin+direction*4f;if(validator.CanPlaceAt(candidate,out _)){point=candidate;break;}}
        var marker=root.AddComponent<SkillTargetIndicator>();marker.Configure(PlayerGroundTargeting.Radius(def,1),def.GetAccentColor(),player.GetComponent<SpriteRenderer>());marker.Show(point,origin,PlayerGroundTargeting.CastRange,valid);
        var target=camera.targetTexture;var active=RenderTexture.active;var position=camera.transform.position;float size=camera.orthographicSize;
        var rt=new RenderTexture(1024,576,24);var image=new Texture2D(1024,576,TextureFormat.RGB24,false);
        try
        {
            for(int i=0;i<canvases.Length;i++)canvases[i].enabled=false;
            camera.targetTexture=rt;camera.orthographicSize=5.5f;
            Vector2 middle=(origin+point)*0.5f;camera.transform.position=new Vector3(middle.x,middle.y,position.z);
            UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();
            camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1024,576),0,0);image.Apply();
            string folder="Artifacts/SkillVfx/Targeting";Directory.CreateDirectory(folder);
            string path=folder+"/"+UnityEngine.SceneManagement.SceneManager.GetActiveScene().name+"-"+id+(valid?"-valid":"-invalid")+".png";
            File.WriteAllBytes(path,image.EncodeToPNG());return path+"; point="+point;
        }
        finally
        {
            for(int i=0;i<canvases.Length;i++)if(canvases[i]!=null)canvases[i].enabled=enabled[i];
            camera.targetTexture=target;camera.transform.position=position;camera.orthographicSize=size;RenderTexture.active=active;
            Object.DestroyImmediate(root);rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(image);
            if(group!=null)group.sortingOrder=originalOrder;
            UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();
        }
    }
}
