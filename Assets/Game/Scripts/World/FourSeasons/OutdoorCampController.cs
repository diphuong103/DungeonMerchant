using System.Collections.Generic;
using UnityEngine;
using DungeonMerchant.Player;
using DungeonMerchant.Enemies;

namespace FourSeasonsWorld
{
    public sealed class OutdoorCampController : MonoBehaviour
    {
        public OutdoorWorldDefinition definition;
        public Transform Player {get;private set;}
        public PlayerHealth PlayerHealth {get;private set;}
        public readonly List<OutdoorEnemy> Actors=new List<OutdoorEnemy>();
        public int ActiveRegularCount {get;private set;}
        public int ActiveEliteCount {get;private set;}
        private sealed class Slot { public OutdoorCampDefinition camp; public OutdoorEnemyDefinition enemy; public OutdoorEnemy actor; public float readyAt; public int index; }
        private readonly List<Slot> slots=new List<Slot>();
        private static readonly Dictionary<string,float> sessionCooldowns=new Dictionary<string,float>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() => sessionCooldowns.Clear();
        private readonly Collider2D[] overlaps=new Collider2D[32];
        private readonly RaycastHit2D[] hits=new RaycastHit2D[32];
        private float nextTick;
        private float respawnAt;
        private Camera mainCamera;
        public bool Paused => Time.timeScale<=0 || Cainos.PixelArtTopDown_Basic.HubMenuHotkeys.WorldInputBlocked;
        void Start()
        {
            if(definition==null)return;
            foreach(var camp in definition.camps)for(int i=0;i<camp.enemies.Length;i++)
                slots.Add(new Slot {camp=camp,enemy=definition.enemies[camp.enemies[i]],index=i,
                    readyAt=sessionCooldowns.TryGetValue(camp.id+":"+i,out float ready)?ready:0});
            mainCamera=Camera.main;
        }
        void Update()
        {
            if(definition==null || Paused || Time.time<nextTick)return;
            nextTick=Time.time+.4f;
            if(Player==null){var p=GameObject.FindGameObjectWithTag("Player");if(p!=null){Player=p.transform;PlayerHealth=p.GetComponent<PlayerHealth>();}}
            if(Player==null || PlayerHealth==null)return;
            ActiveRegularCount=ActiveEliteCount=0;
            foreach(var slot in slots)
            {
                if(slot.actor==null || !slot.actor.gameObject.activeSelf)continue;
                if(Vector2.Distance(Player.position,slot.camp.center)>definition.despawnDistance)
                { slot.actor.gameObject.SetActive(false);continue; }
                if(slot.actor.Health.IsDead)continue;
                if(slot.enemy.elite)ActiveEliteCount++;else ActiveRegularCount++;
            }
            if(PlayerHealth.IsDead)
            {
                if(respawnAt<=0)respawnAt=Time.time+2;
                if(Time.time>=respawnAt && PlayerSaveAgent.SaveBeforeTransition())
                    UnityEngine.SceneManagement.SceneManager.LoadScene("Gameplay");
                return;
            }
            respawnAt=0;
            foreach(var slot in slots)
            {
                if(slot.actor!=null && slot.actor.gameObject.activeSelf)continue;
                if(Time.time<slot.readyAt || Vector2.Distance(Player.position,slot.camp.center)>definition.activateDistance)continue;
                if(slot.enemy.elite ? ActiveEliteCount>=definition.eliteBudget : ActiveRegularCount>=definition.regularBudget)continue;
                Vector2 point;
                if(!FindSpawn(slot.camp.center,slot.index,out point))continue;
                if(slot.actor==null)
                {
                    var brain=Instantiate(slot.enemy.prefab,point,Quaternion.identity,transform);
                    brain.name=slot.enemy.displayName;
                    slot.actor=brain.gameObject.AddComponent<OutdoorEnemy>();Actors.Add(slot.actor);
                    var captured=slot;
                    brain.Died+=_=>OnDeath(captured);
                }
                slot.actor.transform.position=point;slot.actor.gameObject.SetActive(true);slot.actor.Initialize(this,slot.enemy,slot.camp.center);
                if(slot.enemy.elite)ActiveEliteCount++;else ActiveRegularCount++;
            }
        }
        void OnDeath(Slot slot)
        {
            slot.readyAt=Time.time+slot.camp.respawnSeconds;
            sessionCooldowns[slot.camp.id+":"+slot.index]=slot.readyAt;
            Vector2 point=slot.actor.transform.position;
            if(!Walkable(point,.2f,slot.actor.transform))FindWalkable(slot.camp.center,slot.index,out point);
            SpawnEnemyLootDrops(slot,point);
            var quests=Player!=null?Player.GetComponent<PlayerQuestLog>():null;
            if(quests!=null){quests.NotifyEvent("kill:outdoor");quests.NotifyEvent("kill:outdoor:"+slot.enemy.region);if(slot.enemy.elite)quests.NotifyEvent("elite:"+slot.enemy.region);}
        }
        void SpawnEnemyLootDrops(Slot slot,Vector2 basePoint)
        {
            float displaySeconds=definition!=null?definition.lootDisplaySeconds:120f;
            var table=slot.enemy.lootTable;
            if(table==null || table.Length==0)
            {
                OutdoorPickup.Create(this,basePoint,slot.enemy.materialId,slot.enemy.lootQuantity,displaySeconds);
                return;
            }
            int dropped=0;
            for(int i=0;i<table.Length;i++)
            {
                var entry=table[i];
                if(entry==null || string.IsNullOrWhiteSpace(entry.itemId) || entry.chance<=0f)continue;
                if(entry.chance<1f && Random.value>entry.chance)continue;
                int minQ=Mathf.Max(1,entry.minQuantity);
                int maxQ=Mathf.Max(minQ,entry.maxQuantity);
                int qty=minQ==maxQ?minQ:Random.Range(minQ,maxQ+1);
                Vector2 dropPoint=basePoint;
                if(dropped>0)
                {
                    float angle=(dropped*137.5f)*Mathf.Deg2Rad;
                    Vector2 candidate=basePoint+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*.45f;
                    if(Walkable(candidate,.2f,slot.actor.transform))dropPoint=candidate;
                }
                if(OutdoorPickup.Create(this,dropPoint,entry.itemId.Trim(),qty,displaySeconds)!=null)dropped++;
            }
        }
        bool FindSpawn(Vector2 center,int seed,out Vector2 point)
        {
            for(int i=0;i<40;i++)
            {
                float angle=(i*137.5f+seed*97)*Mathf.Deg2Rad;float radius=.8f+i*.22f;
                point=center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
                if(CanSpawnAt(point) && Walkable(point,.7f))return true;
            }
            point=center;return false;
        }
        public bool CanSpawnAt(Vector2 point)
        {
            if(Player==null || Vector2.Distance(Player.position,point)<definition.minimumSpawnDistance)return false;
            if(mainCamera!=null){var v=mainCamera.WorldToViewportPoint(point);if(v.z>0 && v.x>-.15f && v.x<1.15f && v.y>-.15f && v.y<1.15f)return false;}
            return !SeasonalDiscoveryProgress.InSafeHub(point);
        }
        public bool FindWalkable(Vector2 center,int seed,out Vector2 point)
        {
            for(int i=0;i<40;i++){float a=(i*137.5f+seed*97)*Mathf.Deg2Rad;point=center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(i*.2f);if(Walkable(point,.35f))return true;}
            point=center;return false;
        }
        public bool Walkable(Vector2 point,float radius,Transform ignore=null)
        {
            if(!definition.Contains(point) || SeasonalDiscoveryProgress.InSafeHub(point))return false;
            int n=Physics2D.OverlapCircleNonAlloc(point,radius,overlaps);
            if(n==overlaps.Length)return false;
            for(int i=0;i<n;i++){var c=overlaps[i];if(c==null || c.isTrigger || (ignore!=null && (c.transform==ignore || c.transform.IsChildOf(ignore))))continue;return false;}
            return true;
        }
        public bool HasSight(Vector2 start,Vector2 end,Transform ignore=null)
        {
            var delta=end-start;int n=Physics2D.RaycastNonAlloc(start,delta.normalized,hits,delta.magnitude);
            if(n==hits.Length)return false;
            for(int i=0;i<n;i++){var c=hits[i].collider;if(c==null || c.isTrigger || c.CompareTag("Player") || c.GetComponentInParent<EnemyBrain>()!=null || (ignore!=null && c.transform.IsChildOf(ignore)))continue;return false;}
            return true;
        }
        public void ClearProjectiles(OutdoorEnemy owner)
        {foreach(var p in GetComponentsInChildren<OutdoorProjectile>())if(p.Owner==owner)Destroy(p.gameObject);}
    }
}
