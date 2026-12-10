#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Cainos.PixelArtTopDown_Basic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace DungeonMerchant.Player
{
    // Run only in the disposable SkillVfxValidation sample scene; no save agents are created.
    public sealed class SkillGroundTargetingValidation : MonoBehaviour
    {
        public static bool Done { get; private set; }
        public static string Result { get; private set; }
        private readonly List<string> checks = new List<string>();
        private readonly List<GameObject> fixtures = new List<GameObject>();
        private bool failed, previousCooldowns, previousCosts;
        private float previousCapture, previousScale;
        private int previousVsync, previousFps;
        private SkillTestingSettings settings;
        private Tile tile;
        private Tilemap floor;
        private static readonly BindingFlags Flags = BindingFlags.Instance|BindingFlags.NonPublic;
        private static void Set(object obj,string name,object value) => obj.GetType().GetField(name,Flags).SetValue(obj,value);
        private void Check(bool ok,string message) {checks.Add((ok?"PASS ":"FAIL ")+message);failed|=!ok;}
        private GameObject New(string name) {var go=new GameObject(name);fixtures.Add(go);return go;}
        private PlayerSkillCaster Player(string id,int level)
        {
            var go=New("Ground targeting fixture");go.SetActive(false);go.transform.localScale=new Vector3(2,2,1);
            go.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder=1000;
            go.AddComponent<SpriteRenderer>();go.AddComponent<Rigidbody2D>();go.AddComponent<Animator>();
            var stats=go.AddComponent<PlayerStats>();var book=go.AddComponent<PlayerSpellbook>();var controller=go.AddComponent<TopDownCharacterController>();Set(controller,"bypassSkillWeaponRequirementsForTest",true);go.SetActive(true);
            book.Restore(new List<SavedSpellProgress>{new SavedSpellProgress{spellId=id,level=level}},new[]{id,null,null,null});
            Set(stats,"currentMana",10000);Set(stats,"currentStamina",10000f);
            return go.GetComponent<PlayerSkillCaster>();
        }
        private SkillVfxValidationTarget Target(Vector2 position)
        {
            var go=New("Ground target receiver");go.transform.position=position;go.AddComponent<CircleCollider2D>().radius=0.15f;
            return go.AddComponent<SkillVfxValidationTarget>();
        }
        private void ClearActors()
        {
            foreach(var arrow in FindObjectsByType<PlayerArrowProjectile>(FindObjectsSortMode.None))Destroy(arrow.gameObject);
            for(int i=fixtures.Count-1;i>=1;i--) {if(fixtures[i]!=null)Destroy(fixtures[i]);fixtures.RemoveAt(i);}
        }
        private IEnumerator Start()
        {
            Done=false;Result="Running";
            settings=Resources.Load<SkillTestingSettings>("SkillTestingSettings");previousCooldowns=settings.disableSkillCooldowns;previousCosts=settings.disableSkillResourceCosts;
            previousScale=Time.timeScale;previousCapture=Time.captureDeltaTime;previousVsync=QualitySettings.vSyncCount;previousFps=Application.targetFrameRate;
            settings.disableSkillCooldowns=false;settings.disableSkillResourceCosts=false;
            Time.timeScale=1;Time.captureDeltaTime=1f/60f;QualitySettings.vSyncCount=0;Application.targetFrameRate=240;
            var grid=New("Targeting test floor");grid.AddComponent<Grid>();var map=new GameObject("Ground",typeof(Tilemap));map.transform.SetParent(grid.transform,false);floor=map.GetComponent<Tilemap>();
            tile=ScriptableObject.CreateInstance<Tile>();for(int x=-8;x<=8;x++)for(int y=-8;y<=8;y++)floor.SetTile(new Vector3Int(x,y,0),tile);
            yield return null;
            foreach(string id in new[]{"soul_vortex","bow_soul_rain","flame_nova"})
            foreach(int level in new[]{1,3,5})
            {
                var caster=Player(id,level);var stats=caster.GetComponent<PlayerStats>();var controller=caster.GetComponent<TopDownCharacterController>();var targeting=caster.GetComponent<PlayerGroundTargeting>();var def=SpellCatalog.Get(id);
                int mana=stats.CurrentMana;float stamina=stats.CurrentStamina;int releases=0;float releasedAt=-1;
                caster.Released+=_=>{releases++;releasedAt=Time.time;};
                Vector2 point=Vector2.right*5f;
                Check(caster.TryCastSkill(0)&&targeting.IsTargeting,id+" L"+level+" enters aiming");
                Check(stats.CurrentMana==mana&&stats.CurrentStamina==stamina&&caster.GetCooldownRemaining(0)==0f,id+" aiming has no charge/cooldown");
                targeting.SetTarget(Vector2.right*8f);Check(!targeting.TargetValid&&!targeting.ConfirmAt(Vector2.right*8f),id+" rejects out-of-range confirmation");
                Check(stats.CurrentMana==mana&&stats.CurrentStamina==stamina,id+" invalid confirmation has no cost");
                targeting.SetTarget(point);
                var marker=caster.GetComponentInChildren<SkillTargetIndicator>();
                Check(marker!=null&&Mathf.Abs(marker.GetComponent<MeshRenderer>().bounds.size.x-PlayerGroundTargeting.Radius(def,level)*2f)<0.01f,id+" ring matches radius at 2x player scale");
                float start=Time.time;
                Check(targeting.ConfirmAt(point)&&!targeting.IsTargeting,id+" confirms and closes marker");
                Check(stats.CurrentMana==mana-def.manaCost&&Mathf.Abs(stats.CurrentStamina-(stamina-def.staminaCost))<0.01f,id+" charges once on confirmation");
                Check(caster.GetCooldownRemaining(0)>0f&&!caster.TryCastSkillAt(0,point),id+" cooldown starts on confirmation and blocks duplicate");
                Check(PlayerGroundTargeting.BlocksPrimaryAttack,id+" confirmation consumes attack click");
                targeting.SetTarget(Vector2.left*5f);
                float release=4f/(id=="bow_soul_rain"?13f:10f);
                SkillVfxValidationTarget target=null,near=null;
                if(id!="flame_nova"){target=Target(point);near=Target(Vector2.zero);target.gameObject.AddComponent<BoxCollider2D>().size=Vector2.one*0.2f;Physics2D.SyncTransforms();}
                yield return new WaitForSeconds(Mathf.Max(0.01f,release-0.05f));
                Check(releases==0,id+" waits for release frame");
                yield return new WaitForSeconds(0.10f);
                Check(releases==1&&releasedAt-start>=release-0.02f,id+" releases once at correct frame");
                if(id=="flame_nova")
                {
                    var arrows=FindObjectsByType<PlayerArrowProjectile>(FindObjectsSortMode.None);
                    Check(arrows.Length==SpellCatalog.GetProjectileCount(def,level),id+" preserves radial projectile count");
                    foreach(var arrow in arrows)Check(Vector2.Distance(arrow.transform.position,point)<2f,id+" projectile starts at selected center");
                    foreach(var arrow in arrows)Check(arrow.transform.Find("Visual").GetComponent<SpriteRenderer>().sortingOrder>=1000,id+" projectile respects actor sorting group");
                }
                else
                {
                    int expected=id=="soul_vortex"?1:Mathf.Max(3,SpellCatalog.GetProjectileCount(def,level));
                    if(id=="bow_soul_rain")
                    {
                        Check(target.hitAmounts.Count==0,"Rain does not damage before landing");
                        yield return new WaitForSeconds(0.38f+(expected-1)*0.26f+0.15f);
                    }
                    Check(target.hitAmounts.Count==expected,id+" hits locked target with correct wave count");
                    Check(near.hitAmounts.Count==0,id+" does not damage at caster position");
                }
                ClearActors();yield return null;
            }
            var c=Player("soul_vortex",1);var t=c.GetComponent<PlayerGroundTargeting>();var s=c.GetComponent<PlayerStats>();int before=s.CurrentMana;
            c.TryCastSkill(0);t.CancelFromInput(true);
            Check(!t.IsTargeting&&PlayerGroundTargeting.EscapeConsumedThisFrame&&PlayerGroundTargeting.BlocksPrimaryAttack,"Escape cancels before menu/attack input");
            Check(s.CurrentMana==before&&c.GetCooldownRemaining(0)==0,"Cancel has no resource/cooldown cost");
            var wall=New("Targeting wall");wall.transform.position=Vector2.right*2.5f;var collider=wall.AddComponent<BoxCollider2D>();collider.size=new Vector2(0.3f,2f);Physics2D.SyncTransforms();
            Check(!t.CanPlaceAt(Vector2.right*5f,out _),"Solid wall blocks line of sight");Check(!t.CanPlaceAt(Vector2.right*2.5f,out _),"Cannot place inside a wall");
            collider.isTrigger=true;Check(t.CanPlaceAt(Vector2.right*5f,out _),"Triggers do not obstruct targeting");
            floor.SetTile(new Vector3Int(0,6,0),null);Check(!t.CanPlaceAt(new Vector2(0,6),out _),"Cannot target missing floor");
            c.TryCastSkill(0);Time.timeScale=0;t.SendMessage("Update");Check(!t.IsTargeting,"Pause clears targeting");Time.timeScale=1;
            c.TryCastSkill(0);c.GetComponent<TopDownCharacterController>().SendMessage("OnPlayerDamaged",Vector2.left);t.SendMessage("Update");Check(!t.IsTargeting,"Hurt clears targeting");
            c.GetComponent<TopDownCharacterController>().CancelCurrentAction();c.TryCastSkill(0);c.enabled=false;Check(!t.IsTargeting,"Disable clears targeting");
            c.enabled=true;c.GetComponent<TopDownCharacterController>().CancelCurrentAction();c.TryCastSkill(0);
            c.GetComponent<PlayerSpellbook>().Restore(new List<SavedSpellProgress>{new SavedSpellProgress{spellId="soul_vortex",level=2}},new[]{"soul_vortex",null,null,null});
            Check(!t.ConfirmAt(Vector2.up*4f)&&!t.IsTargeting&&s.CurrentMana==before,"Changed spell level cannot confirm stale targeting");
            ClearActors();yield return null;
            var ordinary=Player("fireball",1);Check(ordinary.TryCastSkill(0)&&ordinary.TargetingSlot==-1,"Ordinary fireball still casts directly");
            ordinary.GetComponent<TopDownCharacterController>().CancelCurrentAction();Check(!ordinary.TryCastSkillAt(0,Vector2.right),"Ground API rejects ordinary projectile spells");
            ClearActors();yield return null;
            var legacy=Player("flame_nova",1);legacy.UseLegacyVisuals=true;
            Check(legacy.TryCastSkillAt(0,Vector2.right*5f),"Legacy nova presentation accepts selected center");
            yield return new WaitForSeconds(0.45f);
            var legacyArrows=FindObjectsByType<PlayerArrowProjectile>(FindObjectsSortMode.None);
            Check(legacyArrows.Length==SpellCatalog.GetProjectileCount(SpellCatalog.Get("flame_nova"),1),"Legacy nova keeps projectile count");
            foreach(var arrow in legacyArrows)Check(Vector2.Distance(arrow.transform.position,Vector2.right*5f)<2f,"Legacy nova also spawns at selected center");
            ClearActors();yield return null;
            Restore();Done=true;Result=(failed?"FAIL: ":"PASS: ")+checks.Count+" ground-targeting assertions";
            Directory.CreateDirectory("Artifacts/SkillVfx");File.WriteAllText("Artifacts/SkillVfx/ground-targeting-validation.txt",Result+"\n"+string.Join("\n",checks));Debug.Log(Result);
        }
        private void Restore()
        {
            if(settings!=null){settings.disableSkillCooldowns=previousCooldowns;settings.disableSkillResourceCosts=previousCosts;}
            Time.timeScale=previousScale;Time.captureDeltaTime=previousCapture;QualitySettings.vSyncCount=previousVsync;Application.targetFrameRate=previousFps;
        }
        private void OnDestroy()
        {
            if(settings!=null)Restore();foreach(var go in fixtures)if(go!=null)Destroy(go);if(tile!=null)Destroy(tile);
        }
    }
}
#endif
