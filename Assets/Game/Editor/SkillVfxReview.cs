using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using DungeonMerchant.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SkillVfxReview
{
    private static GameObject New(string name, Scene scene)
    { var go = new GameObject(name); go.layer = 31; SceneManager.MoveGameObjectToScene(go, scene); return go; }
    private static SpriteRenderer Sprite(Scene scene, string name, Vector3 pos, int order)
    { var go = New(name, scene); go.transform.position = pos; var r = go.AddComponent<SpriteRenderer>(); r.sortingOrder = order; return r; }
    private static void Caption(Scene scene, string title, Vector3 position)
    {
        var go = New(title, scene); go.transform.position = position;
        var text = go.AddComponent<TextMesh>(); text.text = title; text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 36; text.characterSize = 0.11f; text.anchor = TextAnchor.MiddleCenter; text.color = new Color(0.8f, 0.87f, 0.85f);
        go.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
    }
    private static SkillVfxClip OldClip(string path, float fps, float width = 0f)
    {
        var frames = Resources.LoadAll<Sprite>(path); Array.Sort(frames, (a,b) => string.CompareOrdinal(a.name,b.name));
        return new SkillVfxClip { frames = frames, fps = fps, width = width };
    }
    private static void Show(SpriteRenderer view, SkillVfxClip clip, float age, bool loop)
    {
        view.enabled = clip != null && clip.IsValid && age >= 0f && (loop || age * clip.fps < clip.frames.Length);
        if (!view.enabled) return;
        if (view.gameObject.name != "Character") view.sortingOrder=clip.orderOffset;
        int frame = Mathf.FloorToInt(age * clip.fps);
        view.sprite = clip.frames[loop ? frame % clip.frames.Length : Mathf.Min(frame, clip.frames.Length-1)];
        view.transform.localScale = Vector3.one * (clip.width > 0 ? clip.width / view.sprite.bounds.size.x : 1f);
    }
    private static SkillVfxClip PreviousSoulDisk(List<UnityEngine.Object> temporary)
    {
        const string path = "Library/SkillVfxBaseline/SoulVortexDisk/soul_vortex";
        if (!File.Exists(path+".png") || !File.Exists(path+".json")) return null;
        var sheet = JsonUtility.FromJson<PixelFxImporter.Sheet>(File.ReadAllText(path+".json"));
        var texture = new Texture2D(2,2,TextureFormat.RGBA32,false); texture.LoadImage(File.ReadAllBytes(path+".png"));
        texture.filterMode = FilterMode.Point; temporary.Add(texture);
        var frames = new List<Sprite>();
        foreach (var frame in sheet.frames)
        {
            var f=frame.frame;
            var sprite=UnityEngine.Sprite.Create(texture,new Rect(f.x,sheet.meta.size.h-f.y-f.h,f.w,f.h),
                new Vector2(sheet.meta.pixelfx.pivot[0]/f.w,1f-sheet.meta.pixelfx.pivot[1]/f.h),80f);
            frames.Add(sprite); temporary.Add(sprite);
        }
        return new SkillVfxClip { frames=frames.ToArray(),fps=sheet.meta.pixelfx.fps,width=6f,orderOffset=-1 };
    }
    public static string Capture(string id)
    {
        var def = SpellCatalog.Get(id); var p = SkillPresentationCatalog.Current.Find(id);
        var scene = EditorSceneManager.NewPreviewScene();
        RenderTexture rt = null; Texture2D image = null; var previous = RenderTexture.active;
        var temporary = new List<UnityEngine.Object>();
        try
        {
            var camera = New("Review Camera", scene).AddComponent<Camera>();
            camera.scene = scene;
            camera.transform.position = new Vector3(0f,0.65f,-10f); camera.orthographic = true; camera.orthographicSize = 2f;
            if(id=="soul_vortex") camera.orthographicSize=2.75f;
            camera.cullingMask = 1 << 31; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.055f,0.075f,0.09f);
            rt = new RenderTexture(960,400,24); camera.targetTexture = rt; image = new Texture2D(960,400,TextureFormat.RGB24,false);
            Caption(scene, id.Replace('_',' ').ToUpperInvariant(), new Vector3(0,2.3f,0));
            float labelX=id=="soul_vortex"?3.3f:2.4f;
            Caption(scene,"BEFORE",new Vector3(-labelX,1.9f,0)); Caption(scene,"AFTER",new Vector3(labelX,1.9f,0));
            string legacyProjectile=null, legacyCast=null, legacyImpact=null, legacyAura=null;
            switch(id)
            {
                case "fireball": legacyProjectile="SpellFX/fireball_projectile"; legacyImpact="SpellFX/fireball_impact"; break;
                case "ice_shard": legacyProjectile="SpellFX/ice_shard_projectile"; legacyImpact="SpellFX/ice_shard_impact"; break;
                case "arcane_barrier": legacyAura="SpellFX/arcane_barrier_loop"; break;
                case "shockwave": legacyCast="SpellFX/shockwave_burst"; break;
                case "shadow_bolt": legacyProjectile="SpellFX/shadow_bolt_projectile"; legacyImpact="SpellFX/shadow_bolt_impact"; break;
                case "wind_haste": legacyAura="SpellFX/wind_haste_loop"; break;
                case "flame_nova": legacyCast="SpellFX/flame_nova_burst"; legacyProjectile="SpellFX/flame_nova_ball"; legacyImpact="SpellFX/flame_nova_ball_impact"; break;
                case "soul_vortex": legacyAura="SpellFX/soul_vortex_loop"; break;
                case "sword_dash": legacyCast="SkillFX/FX/fx_sword_dash_streak"; break;
                case "sword_soul_wave": legacyProjectile="SkillFX/FX/fx_sword_soul_wave_proj"; break;
                case "bow_multishot": legacyProjectile="SkillFX/FX/fx_bow_multishot_arrow_green"; break;
                case "bow_backstep": legacyProjectile="SkillFX/FX/fx_bow_backstep_arrow"; break;
                case "bow_pierce": legacyProjectile="SkillFX/FX/fx_bow_pierce_arrow"; legacyImpact="SkillFX/FX/fx_bow_pierce_ring"; break;
                case "bow_soul_rain": legacyProjectile="SkillFX/FX/fx_bow_soul_rain_falling_arrow_cyan"; legacyCast="SkillFX/FX/fx_bow_soul_rain_ground_ring"; legacyImpact="SkillFX/FX/fx_bow_soul_rain_impact"; break;
            }
            var oldP = legacyProjectile != null ? OldClip(legacyProjectile,12f) : null;
            var oldC = legacyCast != null ? OldClip(legacyCast,14f) : null;
            var oldI = legacyImpact != null ? OldClip(legacyImpact,14f) : null;
            var oldA = legacyAura != null ? OldClip(legacyAura,10f) : null;
            if(id=="soul_vortex") { var disk=PreviousSoulDisk(temporary); if(disk!=null) {oldC=disk;oldA=null;} }
            if (id == "wind_haste") oldA.fps = 12f;
            if (id == "bow_soul_rain") { oldC.fps = 8f; oldI.fps = 16f; }
            var oldChar = def.IsPhysical ? OldClip("SkillFX/Character/"+id+"_char",13f) : new SkillVfxClip { frames=p.characterFrames,fps=10f };
            var chars = new SpriteRenderer[2]; var casts = new SpriteRenderer[2]; var projectiles = new SpriteRenderer[2]; var impacts = new SpriteRenderer[2]; var auras = new SpriteRenderer[2]; var grounds = new SpriteRenderer[2];
            var soulWisps = new SpriteRenderer[3];
            for(int i=0;i<3;i++) soulWisps[i]=Sprite(scene,"Soul Return",Vector3.zero,2);
            for(int side=0;side<2;side++)
            {
                float x=side==0?-3.2f:1.6f;
                chars[side]=Sprite(scene,"Character",new Vector3(x,0.1f),0);
                casts[side]=Sprite(scene,"Cast",new Vector3(x,0.1f),-1);
                grounds[side]=Sprite(scene,"Ground",new Vector3(x,0.1f),-2);
                projectiles[side]=Sprite(scene,"Projectile",new Vector3(x,0.35f),2);
                impacts[side]=Sprite(scene,"Impact",new Vector3(x+1.8f,0.35f),3);
                auras[side]=Sprite(scene,"Aura",new Vector3(x,0.1f),2);
            }
            string folder="Library/SkillVfxReviewFrames/"+id; Directory.CreateDirectory(folder);
            Directory.CreateDirectory("Artifacts/SkillVfx/Comparisons");
            for(int f=0;f<48;f++)
            {
                float t=f/24f;
                for(int side=0;side<2;side++)
                {
                    bool after=side==1; float x=after?1.6f:-3.2f;
                    if(id=="soul_vortex") {x=after?3.3f:-3.3f;chars[side].transform.position=new Vector3(x,0.1f);}
                    bool updatedVfx=after&&!p.useOriginalVfx;
                    casts[side].transform.position=new Vector3(x,0.1f)+(updatedVfx&&p.cast!=null?(Vector3)p.cast.offset:Vector3.zero);
                    auras[side].transform.position=new Vector3(x,0.1f)+(updatedVfx&&p.auraLoop!=null?(Vector3)p.auraLoop.offset:Vector3.zero);
                    grounds[side].transform.position=new Vector3(x,0.1f)+(updatedVfx&&p.ground!=null?(Vector3)p.ground.offset:Vector3.zero);
                    if(id=="soul_vortex"&&!after) casts[side].transform.position=new Vector3(x,-0.25f);
                    var character=after?new SkillVfxClip{frames=p.characterFrames,fps=p.characterFps}:oldChar;
                    Show(chars[side],character,Mathf.Min(t,(character.frames.Length-1)/character.fps),false);
                    if (id == "fireball" || id == "soul_vortex")
                    {
                        chars[side].transform.localScale = Vector3.one * 2f;
                        if (updatedVfx && p.characterMaterial != null) chars[side].sharedMaterial = p.characterMaterial;
                    }
                    float release=after?p.releaseFrame/p.characterFps:0f, age=t-release;
                    Show(casts[side],updatedVfx?p.cast:oldC,age,(id=="soul_vortex"&&!updatedVfx)||id=="bow_soul_rain");
                    Show(grounds[side],updatedVfx?p.ground:null,age,id=="sword_whirlwind"||id=="bow_soul_rain");
                    if(id=="flame_nova"&&updatedVfx)
                    {
                        casts[side].transform.position=new Vector3(x,0.1f);
                        Show(grounds[side],p.centerBurst,age,false);
                    }
                    Show(auras[side],updatedVfx?p.auraLoop:oldA,age,true);
                    var projectile=updatedVfx?p.projectile:oldP;
                    if(id=="bow_soul_rain")
                    {
                        float flight=(age-0.18f)%0.26f;
                        projectiles[side].transform.position=new Vector3(x+1.6f+0.8f*(1f-flight/0.2f),0.15f+1.6f*(1f-flight/0.2f));
                        projectiles[side].transform.rotation=updatedVfx?Quaternion.Euler(0,0,-115f):Quaternion.identity;
                        Show(projectiles[side],projectile,age>=0.18f&&flight<0.2f?flight:-1f,true);
                        Show(impacts[side],updatedVfx?p.impact:oldI,age>0.38f?(age-0.38f)%0.26f:-1f,false);
                    }
                    else
                    {
                        projectiles[side].transform.position=new Vector3(x+Mathf.Clamp01(age/0.45f)*1.8f,0.35f);
                        if (id == "fireball" && updatedVfx)
                        {
                            Vector3 origin = new Vector3(x,0.1f) + (Vector3)(p.projectileOriginOffset + Vector2.right * 0.4f);
                            projectiles[side].transform.position = origin + Vector3.right * (Mathf.Clamp01(age/0.45f)*1.8f);
                            impacts[side].transform.position = origin + Vector3.right * 1.8f;
                        }
                        Show(projectiles[side],projectile,age>=0f&&age<0.45f?age:-1f,true);
                        Show(impacts[side],def.castType=="BarrierHeal"||def.castType=="WindBuff"?null:updatedVfx?p.impact:oldI,projectile!=null&&projectile.IsValid?age-0.45f:age,false);
                        if(id=="soul_vortex"&&updatedVfx)
                        {
                            impacts[side].transform.position=new Vector3(x+1.8f,-0.1f);
                            for(int i=0;i<3;i++)
                            {
                                float u=Mathf.Clamp01(age/0.45f);
                                Vector3 start=new Vector3(x+(i==1?-1.8f:1.8f),i==2?-1f:0.25f);
                                Vector3 end=new Vector3(x,0f);
                                soulWisps[i].transform.position=Vector3.Lerp(start,end,u*u*(3f-2f*u))+Vector3.up*(Mathf.Sin(u*Mathf.PI)*0.16f);
                                var delta=end-start;
                                soulWisps[i].transform.rotation=Quaternion.Euler(0f,0f,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
                                Show(soulWisps[i],p.soulReturn,age>=0f&&age<0.45f?age:-1f,true);
                                soulWisps[i].color=new Color(1f,1f,1f,Mathf.Clamp01((1f-u)*5f));
                            }
                        }
                    }
                }
                camera.Render(); RenderTexture.active=rt; image.ReadPixels(new Rect(0,0,960,400),0,0); image.Apply();
                byte[] png=image.EncodeToPNG(); File.WriteAllBytes(folder+"/"+f.ToString("D3")+".png",png);
                if(f==15) File.WriteAllBytes("Artifacts/SkillVfx/Comparisons/"+id+".png",png);
                if(id=="fireball" && f==9) File.WriteAllBytes("Artifacts/SkillVfx/Comparisons/fireball-cast.png",png);
                if(id=="fireball" && f==25) File.WriteAllBytes("Artifacts/SkillVfx/Comparisons/fireball-impact.png",png);
                if(id=="soul_vortex" && f==11) File.WriteAllBytes("Artifacts/SkillVfx/Comparisons/soul_vortex-release.png",png);
            }
            return id+": 48 comparison frames";
        }
        finally
        {
            RenderTexture.active=previous;
            foreach (var camera in scene.GetRootGameObjects().SelectMany(go=>go.GetComponentsInChildren<Camera>())) camera.targetTexture=null;
            if(rt!=null) { rt.Release(); UnityEngine.Object.DestroyImmediate(rt); }
            if(image!=null) UnityEngine.Object.DestroyImmediate(image);
            EditorSceneManager.ClosePreviewScene(scene);
            for(int i=temporary.Count-1;i>=0;i--) UnityEngine.Object.DestroyImmediate(temporary[i]);
        }
    }
}
