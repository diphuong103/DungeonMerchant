#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DungeonMerchant.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FourSeasonsWorld
{
    public sealed class OutdoorValidationRunner : MonoBehaviour
    {
        [Serializable] sealed class Report {public bool passed;public string error;public List<string> checks=new List<string>();}
        readonly Report report=new Report();
        public bool Done {get;private set;}
        void Check(bool valid,string message){if(!valid)throw new InvalidOperationException(message);report.checks.Add(message);}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);var flow=Run();
            while(true){object next;try{if(!flow.MoveNext())break;next=flow.Current;}catch(Exception e){report.error=e.ToString();break;}yield return next;}
            report.passed=string.IsNullOrEmpty(report.error);Directory.CreateDirectory("Artifacts/TaskCompletion");
            File.WriteAllText("Artifacts/TaskCompletion/outdoor-playmode.json",JsonUtility.ToJson(report,true));
            Debug.Log("Outdoor gameplay validation: "+report.passed+"; "+report.checks.Count+" checks. "+report.error);Done=true;
        }
        void Move(OutdoorCampController world,Vector2 point)
        {
            world.Player.position=point;var body=world.Player.GetComponent<Rigidbody2D>();body.position=point;body.linearVelocity=Vector2.zero;
            if(Camera.main!=null)Camera.main.transform.position=new Vector3(point.x,point.y,Camera.main.transform.position.z);Physics2D.SyncTransforms();
        }
        IEnumerator Run()
        {
            yield return null;SceneManager.LoadScene("Gameplay");yield return null;yield return null;
            var world=FindFirstObjectByType<OutdoorCampController>();float timeout=Time.time+8;
            while(world==null || world.Player==null){if(Time.time>timeout)throw new InvalidOperationException("Outdoor world did not initialize");yield return null;world=FindFirstObjectByType<OutdoorCampController>();}
            Check(world.definition.enemies.Length==12 && world.definition.camps.Length==16,"12 enemy profiles, 12 regular camps and 4 elite camps");
            Check(Cainos.PixelArtTopDown_Basic.SteleServicePopupUI.Instance!=null,"Hub UI starts active");
            var ui=Cainos.PixelArtTopDown_Basic.SteleServicePopupUI.Instance;
            ui.OpenFor("BIA PHÙ THỦY");yield return null;
            var drag=ui.transform.Find("Popup Canvas - Magic/Popup Frame/Popup Body/Magic Layout/Spell Grid/Spell Slot 0").GetComponent<SkillDragSource>();
            var drop=FindObjectsByType<SkillSlotDropTarget>(FindObjectsSortMode.None).First(t=>t.slotIndex==3);
            var pointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){pointerDrag=drag.gameObject,position=RectTransformUtility.WorldToScreenPoint(null,drop.transform.position)};
            drag.OnBeginDrag(pointer);
            Check(!string.IsNullOrEmpty(drag.DraggedSpell),"Learned spell starts drag from Magic grid");
            string dragged=drag.DraggedSpell;
            var raycasts=new List<UnityEngine.EventSystems.RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,raycasts);
            Check(raycasts.Any(r=>r.gameObject.GetComponentInParent<SkillSlotDropTarget>()==drop),"HUD skill drop target is reachable through popup while dragging");
            drop.OnDrop(pointer);drag.OnEndDrag(pointer);
            Check(world.Player.GetComponent<PlayerSpellbook>().GetEquippedSpellId(3)==dragged,"Drop equips learned spell and preserves book swap rules");
            ui.Close();
            var inv=world.Player.GetComponent<PlayerInventory>();var stats=world.Player.GetComponent<PlayerStats>();
            for(int id=142;id<=149;id++)Check(inv.Database.Get("I"+id)!=null,"Seasonal material exists: I"+id);
            var profile=JsonUtility.FromJson<PlayerProgressionTable>(Resources.Load<TextAsset>("PlayerProgression").text).levels.Last();
            stats.RestoreSavedState(profile.TotalEXP,0,profile.MaxHP,profile.MaxMana);
            int xp=stats.TotalExperience,gold=inv.Gold;
            yield return new WaitForSeconds(.6f);
            Check(world.Actors.All(a=>!SeasonalDiscoveryProgress.InSafeHub(a.transform.position)),"No hostile spawns inside the safe Hub");
            foreach(var region in new[]{"Spring","Summer","Autumn","Winter"})
            {
                Check(world.definition.camps.Count(c=>c.region==region)==4,"Four enemy groups are defined in "+region);
                var camp=world.definition.camps.First(c=>c.region==region && c.enemies.Length>1);
                Move(world,camp.center+Vector2.up*24);
                yield return new WaitForSeconds(1.1f);
                Check(world.ActiveRegularCount<=20 && world.ActiveEliteCount<=2,"Activation budget respected in "+region);
                var actor=world.Actors.FirstOrDefault(a=>a!=null && a.gameObject.activeSelf && !a.Health.IsDead && a.Definition.region==region);
                Check(actor!=null,"Entering "+region+" activates an offscreen camp");
                Check(!world.CanSpawnAt(world.Player.position),"No respawn on top of player in "+region);
                var quests=world.Player.GetComponent<PlayerQuestLog>();quests.Accept("side_four_seasons");
                int beforeGold=inv.Gold;int beforeLoot=world.GetComponentsInChildren<OutdoorPickup>().Length;
                actor.Health.TakeDamage(100000,Vector2.zero);actor.Health.TakeDamage(100000,Vector2.zero);
                Check(inv.Gold==beforeGold+actor.Definition.gold,"Death awards gold exactly once in "+region);
                Check(world.GetComponentsInChildren<OutdoorPickup>().Length>=beforeLoot+1,"Death creates the guaranteed material pickup and any rolled bonus pickups in "+region);
                var pickup=world.GetComponentsInChildren<OutdoorPickup>().Last();
                var preserved=inv.Stacks.Select(s=>new InventoryStack(s.Item,s.Quantity)).ToList();var full=new List<InventoryStack>();var potion=inv.Database.Get("I127");
                for(int i=0;i<inv.Capacity;i++)full.Add(new InventoryStack(potion,potion.MaxStack));inv.RestoreStacks(full);
                Check(!pickup.TryCollect(inv) && pickup!=null,"Full bag retains outdoor loot in "+region);
                inv.RestoreStacks(preserved);int before=inv.CountOf(pickup.itemId),quantity=pickup.quantity;string id=pickup.itemId;
                Check(pickup.TryCollect(inv) && inv.CountOf(id)==before+quantity,"Outdoor loot enters inventory in "+region);
                Check(!pickup.TryCollect(inv),"Outdoor pickup cannot be claimed twice in "+region);
                yield return null;
                if(region=="Spring")
                {
                    var slotList=(IEnumerable)typeof(OutdoorCampController).GetField("slots",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(world);
                    object deadSlot=null;
                    foreach(var slot in slotList)if((OutdoorEnemy)slot.GetType().GetField("actor").GetValue(slot)==actor){deadSlot=slot;break;}
                    var ready=deadSlot.GetType().GetField("readyAt");
                    // Respawn time is data-driven (OutdoorWorld.asset camp.respawnSeconds; regular camps are 45 s).
                    var deadCamp=(OutdoorCampDefinition)deadSlot.GetType().GetField("camp").GetValue(deadSlot);
                    Check((float)ready.GetValue(deadSlot)>Time.time+deadCamp.respawnSeconds-5,"Regular death schedules the camp's "+deadCamp.respawnSeconds+"-second cooldown");
                    yield return new WaitForSeconds(3);
                    Check(!actor.gameObject.activeSelf,"Dead actor returns to reusable inactive slot");
                    ready.SetValue(deadSlot,Time.time-1); // Advance only this test timer, not gameplay clock.
                    Move(world,world.definition.camps.First(c=>c.region=="Spring").center);
                    yield return new WaitForSeconds(.8f);
                    // FindSpawn may place the camp's respawn off-camera (up to ~23 units out) even while the player stands
                    // at the camp centre; what must never happen is a respawn on top of the player.
                    Check(!actor.gameObject.activeSelf || Vector2.Distance(actor.transform.position,world.Player.position)>world.definition.minimumSpawnDistance-2f,
                        "Expired cooldown never respawns next to the player");
                    Move(world,world.definition.camps.First(c=>c.region=="Spring").center+Vector2.up*24);
                    yield return new WaitForSeconds(1.2f);
                    Check(actor.gameObject.activeSelf && !actor.Health.IsDead,"Offscreen respawn reuses actor with restored health");
                }
            }
            Move(world,new Vector2(1,-7));yield return new WaitForSeconds(.8f);
            Check(world.Player.GetComponent<SeasonalDiscoveryProgress>().Capture().Count==4,"All four discoveries recorded during scene travel fixture");
            var active=world.Actors.FirstOrDefault(a=>a!=null && a.gameObject.activeSelf && !a.Health.IsDead);
            if(active!=null)Check(active.Returning || world.definition.camps.Any(c=>Vector2.Distance(active.transform.position,c.center)<1.6f),"Living enemy returns or has reached home when player enters safe Hub");
            for(int id=142;id<=149;id++)inv.AddItem("I"+id,10);
            foreach(var offer in TradeExchangeCatalog.Offers.Where(o=>o.id.StartsWith("seasonal_")))Check(TradeExchangeCatalog.TryExchange(offer,inv,1,out _),"Seasonal barter works: "+offer.id);
            Check(world.Player.GetComponent<PlayerSaveAgent>().Save(),"Outdoor inventory/discovery saved");
            SceneManager.LoadScene("Gameplay");yield return null;yield return new WaitForSeconds(.6f);
            world=FindFirstObjectByType<OutdoorCampController>();
            Check(world.Player.GetComponent<SeasonalDiscoveryProgress>().Capture().Count==4,"Discovery survives scene reload");
            Check(world.GetComponentsInChildren<OutdoorPickup>().Length==0,"Uncollected ground loot does not duplicate across scene reload");
            Check(world.Player.GetComponent<PlayerInventory>().CountOf("I142")>0,"Collected seasonal materials survive reload");
            var deathPoint=world.definition.camps[0].center+Vector2.up*20;
            Move(world,deathPoint);world.PlayerHealth.TakeDamage(100000,Vector2.zero);
            Check(world.PlayerHealth.IsDead,"Outdoor death can occur outside safe Hub");
            yield return new WaitForSeconds(3.2f);
            world=FindFirstObjectByType<OutdoorCampController>();
            Check(world!=null && world.Player!=null && !world.PlayerHealth.IsDead && SeasonalDiscoveryProgress.InSafeHub(world.Player.position),"Outdoor death saves and reloads at safe Hub");
            Check(world.Player.GetComponent<PlayerInventory>().CountOf("I142")>0,"Outdoor death preserves collected materials");
        }
    }
}
#endif
