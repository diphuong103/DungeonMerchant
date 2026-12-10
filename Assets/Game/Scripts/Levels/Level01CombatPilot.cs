#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonMerchant.Levels
{
    // Automated combat feasibility probe, not a human playtest. Never grants damage, HP or invulnerability.
    public sealed class Level01CombatPilot : MonoBehaviour
    {
        [Serializable] private sealed class Attempt
        {
            public string weapon, result, diagnostic;
            public int level, spawned, health, experience, gold, durability;
            public float seconds;
        }
        [Serializable] private sealed class Report
        {
            public string method="Automated input driving real movement, attacks, skills and damage; no teleport, simulated kills or healing cheats. Not human playtesting.";
            public List<Attempt> attempts=new List<Attempt>();
        }
        private readonly string[] weapons={"I111","I111","I111","I115","I115","I115","I112","I116","I113","I117","I114","I118"};
        private readonly Report report=new Report();
        private CryptLevelController run;
        private TopDownCharacterController controller;
        private PlayerEquipment equipment;
        private PlayerSkillCaster caster;
        private PlayerConsumableUse consumables;
        private float began, lastPathAt, lastProgressAt, nextDecisionAt, nextSkillAt;
        private Vector2 lastProgress;
        private Vector2 waypoint;
        private readonly Dictionary<Vector2Int,int> zones=new Dictionary<Vector2Int,int>();
        private int attempt=-1;
        private bool loading;
        private int departingRunId;
        public bool Done { get; private set; }
        public string Status { get; private set; }
        private void Start()
        {
            DontDestroyOnLoad(gameObject); NextAttempt();
        }
        private void NextAttempt()
        {
            attempt++;
            if(attempt>=weapons.Length){Done=true;Time.timeScale=1f;return;}
            var previous=CryptLevelController.Instance;
            departingRunId=previous!=null?previous.GetInstanceID():0;
            if(previous!=null && previous.Player!=null) previous.Player.GetComponent<PlayerSaveAgent>().enabled=false;
            var database=Resources.Load<PlayerSaveSettings>("PlayerSaveSettings").ItemDatabase;
            var item=database.Get(weapons[attempt]);
            var rows=JsonUtility.FromJson<PlayerProgressionTable>(Resources.Load<TextAsset>("PlayerProgression").text).levels;
            var row=rows[item.RequiredLevel-1];
            foreach(var id in weapons.Distinct())
            { PlayerPrefs.DeleteKey("DungeonMerchant.Durability."+id); PlayerPrefs.DeleteKey("DungeonMerchant.MaxDurability."+id); }
            var data=new PlayerSaveData{version=1,totalExperience=row.TotalEXP,health=row.MaxHP,mana=row.MaxMana,inventoryCapacity=20,
                inventory=new List<SavedItemStack>{new SavedItemStack{itemId="I127",quantity=1},new SavedItemStack{itemId="I130",quantity=1},
                    new SavedItemStack{itemId=PlayerInventory.GoldItemId,quantity=item.ItemId=="I115"?150-item.BuyPrice:150}},
                equipment=new[]{item.ItemId,item.ItemId=="I115"?"I111":null,null,null,null},quickSlots=new[]{"I127","I130",null,null},statAllocations=new int[6]};
            File.WriteAllText(PlayerSaveAgent.SavePath,JsonUtility.ToJson(data,true));
            loading=true;run=null;Time.timeScale=1f;SceneManager.LoadScene("Level01_Crypt");
        }
        private void Initialize(CryptLevelController owner)
        {
            run=owner;controller=run.Player.GetComponent<TopDownCharacterController>();
            equipment=run.Player.GetComponent<PlayerEquipment>();caster=run.Player.GetComponent<PlayerSkillCaster>();consumables=run.Player.GetComponent<PlayerConsumableUse>();
            controller.EditorInputEnabled=true;controller.EditorMovement=Vector2.zero;controller.EditorAttackHeld=false;
            zones.Clear();
            for(int i=0;i<4;i++)foreach(var cell in run.Definition.zones[i].floorCells)zones[cell]=i+1;
            // Boss cells use the same authored ground and collision checks.
            began=Time.time;lastProgress=run.Player.position;lastProgressAt=Time.time;lastPathAt=0f;nextDecisionAt=0f;nextSkillAt=0f;
            Time.timeScale=4f;loading=false;
        }
        private void Update()
        {
            if(Done)return;
            if(loading)
            {
                var owner=CryptLevelController.Instance;
                if(owner!=null && owner.GetInstanceID()!=departingRunId && owner.Player!=null)Initialize(owner);
                return;
            }
            if(run==null)return;
            Status=weapons[attempt]+" #"+(attempt+1)+" zone "+run.CurrentZone+" wave "+run.CurrentWave+" HP "+run.PlayerHealth.CurrentHealth+" time "+(Time.time-began).ToString("0");
            if(run.Victory || run.Failed || Time.time-began>600f || Time.time-lastProgressAt>60f)
            { FinishAttempt(run.Victory?"victory":run.Failed?"death":"stalled"); return; }
            if(Vector2.Distance(lastProgress,run.Player.position)>.2f || controller.IsBusy)
            {lastProgress=run.Player.position;lastProgressAt=Time.time;}
            if(Time.time<nextDecisionAt)return;
            nextDecisionAt=Time.time+.06f;
            controller.EditorAttackHeld=false;
            if(run.PlayerHealth.CurrentHealth<run.PlayerHealth.MaxHealth-25)consumables.UseItem("I127");
            if(run.Stats.CurrentMana<run.Stats.MaxMana-15)consumables.UseItem("I130");
            if(!run.InEncounter)
            {
                for(int i=0;i<2;i++)run.UseRest(i);
                if(run.Seals[2])run.OpenChest();
                if(run.PendingSealPosition.HasValue){MoveToward(run.PendingSealPosition.Value);return;}
                if(run.Seals.All(s=>s))
                { if(!run.TryBeginRitual())MoveToward(run.World(run.Definition.ritualCell));return; }
                int zone=Enumerable.Range(0,4).First(i=>!run.Seals[i]);
                MoveToward(run.World(run.Definition.zones[zone].triggerCell));return;
            }
            var target=run.Actors.Where(a=>a!=null && !a.Health.IsDead).OrderBy(a=>Vector2.Distance(a.transform.position,run.Player.position)).FirstOrDefault();
            if(target==null)
            {
                if(run.PendingSpawns>0)
                    MoveToward(run.World(run.CurrentZone<=4 ? run.Definition.zones[run.CurrentZone-1].triggerCell : run.Definition.bossCell));
                else controller.EditorMovement=Vector2.zero;
                return;
            }
            Vector2 point=run.Player.position,delta=(Vector2)target.transform.position-point;
            controller.EditorAimPoint=target.transform.position;
            bool bow=controller.CurrentWeaponKind==PlayerWeaponKind.Bow;
            bool sight=run.HasSight(point,target.transform.position);
            float distance=delta.magnitude;
            Vector2 goal=target.transform.position;
            float ideal=bow?4.2f:.95f;
            if(sight && distance<ideal-.1f)goal=point-delta.normalized*1.5f;
            else if(sight && distance<=ideal+.2f)goal=point;
            if(Time.time>=nextSkillAt && !controller.IsBusy)
            {
                var book=run.Player.GetComponent<PlayerSpellbook>();
                for(int slot=0;slot<4;slot++)
                {
                    var def=book.GetEquippedSpell(slot);
                    if(def==null || (def.castType=="BarrierHeal" && run.PlayerHealth.CurrentHealth>run.PlayerHealth.MaxHealth-20))continue;
                    if(def.castType=="AreaShockwave" && distance>3f)continue;
                    if(!sight)continue;
                    bool cast=SpellCatalog.IsGroundTargeted(def)?caster.TryCastSkillAt(slot,target.transform.position):caster.TryCastSkill(slot);
                    if(cast){nextSkillAt=Time.time+1f;break;}
                }
            }
            var threats=run.Effects.GetComponentsInChildren<CryptTelegraph>();
            var bolts=run.Effects.GetComponentsInChildren<CryptBolt>();
            Vector2 intended=(goal-point).normalized;
            float best=float.NegativeInfinity;Vector2 chosen=Vector2.zero;
            foreach(var step in new[]{intended,Vector2.zero,Vector2.up,Vector2.down,Vector2.left,Vector2.right,
                new Vector2(1,1).normalized,new Vector2(-1,1).normalized,new Vector2(1,-1).normalized,new Vector2(-1,-1).normalized})
            {
                Vector2 candidate=point+step*.9f;
                if(!CanWalk(candidate) || !run.HasSight(point,candidate))continue;
                float score=-Vector2.Distance(candidate,goal);
                foreach(var threat in threats)if(threat.Contains(candidate))score-=30f;
                foreach(var bolt in bolts)
                    if(Vector2.Distance(candidate,(Vector2)bolt.transform.position+bolt.Direction*.5f)<.9f)score-=12f;
                if(score>best){best=score;chosen=step;}
            }
            if(!sight)MoveToward(goal);else controller.EditorMovement=chosen;
            bool dangerAtPlayer=threats.Any(t=>t.Contains(point));
            if (!controller.IsBusy && sight && distance < (bow ? 3f : 2f))
                caster.TryUseWeaponAction();
            controller.EditorAttackHeld=sight && !target.Health.Invulnerable && distance< (bow?6f:1.4f)
                && !dangerAtPlayer && (bow || chosen.sqrMagnitude<.2f)
                && !bolts.Any(b=>Vector2.Distance(b.transform.position,point)<1.4f);
        }
        private bool CanWalk(Vector2 point)
        {
            var cell=run.Cell(point);
            if(zones.TryGetValue(cell,out int zone))return run.Walkable(point,.32f,zone);
            return run.Walkable(point,.32f,5);
        }
        private void MoveToward(Vector2 goal)
        {
            Vector2 point=run.Player.position;
            if(Time.time>=lastPathAt || Vector2.Distance(point,waypoint)<.15f)
            {waypoint=FindWaypoint(point,goal);lastPathAt=Time.time+.4f;}
            controller.EditorMovement=Vector2.ClampMagnitude(waypoint-point,1f);
            controller.EditorAimPoint=goal;
        }
        private Vector2 FindWaypoint(Vector2 from,Vector2 goal)
        {
            if(run.HasSight(from,goal) && CanWalk(from+Vector2.ClampMagnitude(goal-from,.7f)))return goal;
            var start=run.Cell(from);var end=run.Cell(goal);
            var queue=new Queue<Vector2Int>();var parents=new Dictionary<Vector2Int,Vector2Int>();
            queue.Enqueue(start);parents[start]=start;var best=start;float min=(from-goal).sqrMagnitude;
            while(queue.Count>0 && parents.Count<3000)
            {
                var cell=queue.Dequeue();var world=run.World(cell);float distance=(world-goal).sqrMagnitude;
                if(distance<min){best=cell;min=distance;}if(cell==end){best=cell;break;}
                foreach(var direction in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right})
                {
                    var next=cell+direction;var position=run.World(next);
                    if(parents.ContainsKey(next) || !CanWalk(position) || !run.HasSight(world,position))continue;
                    parents[next]=cell;queue.Enqueue(next);
                }
            }
            if(best==start)return from;
            while(parents[best]!=start)best=parents[best];
            return run.World(best);
        }
        private void FinishAttempt(string result)
        {
            var item=run.Inventory.Database.Get(weapons[attempt]);
            report.attempts.Add(new Attempt{weapon=item.ItemId,result=result,level=item.RequiredLevel,spawned=run.TotalSpawned,
                seconds=Time.time-began,health=run.PlayerHealth.CurrentHealth,experience=run.Stats.TotalExperience,
                gold=run.Inventory.Gold,durability=equipment.GetEquipped(EquipmentSlot.MainHand)==item?equipment.GetDurability(item):0,
                diagnostic=Status+" player="+run.Player.position+" pending="+run.PendingSpawns+" seal="+run.PendingSealPosition
                    +" actors="+string.Join(";",run.Actors.Where(a=>a!=null).Select(a=>a.Definition.id+" hp="+a.Health.CurrentHealth+" at="+a.transform.position))});
            Directory.CreateDirectory("Artifacts/Level01Validation");
            File.WriteAllText("Artifacts/Level01Validation/combat-pilot.json",JsonUtility.ToJson(report,true));
            controller.EditorAttackHeld=false;controller.EditorMovement=Vector2.zero;
            Debug.Log("[CombatPilot] "+Status+": "+result);
            NextAttempt();
        }
    }
}
#endif
