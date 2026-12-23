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
        private sealed class Slot { public OutdoorCampDefinition camp; public OutdoorEnemyDefinition enemy; public OutdoorEnemy actor; public float readyAt; public int index; public EnemyBrain brain; public System.Action<EnemyBrain> onDied; }
        private readonly List<Slot> slots=new List<Slot>();
        private static readonly Dictionary<string,float> sessionCooldowns=new Dictionary<string,float>();
        // Mô tả: Unity tự gọi khi bắt đầu chạy game: xóa thời gian hồi sinh đã nhớ của các bãi quái.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() => sessionCooldowns.Clear();
        private readonly Collider2D[] overlaps=new Collider2D[32];
        private readonly RaycastHit2D[] hits=new RaycastHit2D[32];
        private float nextTick;
        private float respawnAt;
        private Camera mainCamera;
        // Mô tả: Bãi quái tạm dừng khi game dừng (timeScale = 0) hoặc đang mở bảng UI chặn input.
        public bool Paused => Time.timeScale<=0 || DungeonMerchant.Core.WorldInputGate.Blocked;
        // Mô tả: Tạo các 'ô' (slot) quái cho từng bãi theo dữ liệu; khôi phục thời gian hồi sinh đã nhớ trong phiên chơi (đổi scene không reset).
        void Start()
        {
            if(definition==null)return;
            foreach(var camp in definition.camps)for(int i=0;i<camp.enemies.Length;i++)
                slots.Add(new Slot {camp=camp,enemy=definition.enemies[camp.enemies[i]],index=i,
                    readyAt=sessionCooldowns.TryGetValue(camp.id+":"+i,out float ready)?ready:0});
            mainCamera=Camera.main;
        }
        // Mô tả: Chạy 0.4 giây một lần (tiết kiệm CPU):
        //   - Tìm người chơi; ẩn quái ở bãi quá xa (despawnDistance); đếm số quái thường/tinh anh đang hoạt động.
        //   - Người chơi chết ngoài trời: sau 2 giây lưu game và tải lại scene Gameplay.
        //   - Sinh/hồi sinh quái cho ô đã hết thời gian chờ khi người chơi ở gần bãi, trong giới hạn số lượng (budget),
        //   tại điểm hợp lệ ngoài tầm nhìn camera; lần đầu thì Instantiate và đăng ký sự kiện chết.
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
                if(Time.time>=respawnAt && !DungeonMerchant.Core.SceneLoader.IsLoading && PlayerSaveAgent.SaveBeforeTransition())
                    DungeonMerchant.Core.SceneLoader.Load("Gameplay");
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
                    slot.brain=brain;
                    slot.onDied=_=>OnDeath(captured);
                    brain.Died+=slot.onDied;
                }
                slot.actor.transform.position=point;slot.actor.gameObject.SetActive(true);slot.actor.Initialize(this,slot.enemy,slot.camp.center);
                if(slot.enemy.elite)ActiveEliteCount++;else ActiveRegularCount++;
            }
        }
        // Mô tả: Hủy đăng ký sự kiện Died của mọi quái khi bãi quái bị xóa.
        void OnDestroy()
        {
            // Named handlers so each enemy's Died subscription is released with the camp.
            foreach(var slot in slots)
                if(slot.brain!=null && slot.onDied!=null)slot.brain.Died-=slot.onDied;
        }
        // Mô tả: Quái ngoài trời chết: đặt thời gian hồi sinh (respawnSeconds) và nhớ cho cả phiên, rơi vật phẩm tại chỗ chết,
        //   báo nhiệm vụ "kill:outdoor", "kill:outdoor:<miền>" và "elite:<miền>" nếu là tinh anh.
        void OnDeath(Slot slot)
        {
            // [TÌM] hồi sinh quái ngoài trời | bãi quái
            // [TIM] hoi sinh quai ngoai troi | bai quai
            // [BC-LEVEL][BC-AI] Bãi quái ngoài trời: quái chết sẽ hồi sinh sau respawnSeconds.
            slot.readyAt=Time.time+slot.camp.respawnSeconds;
            sessionCooldowns[slot.camp.id+":"+slot.index]=slot.readyAt;
            Vector2 point=slot.actor.transform.position;
            if(!Walkable(point,.2f,slot.actor.transform))FindWalkable(slot.camp.center,slot.index,out point);
            SpawnEnemyLootDrops(slot,point);
            var quests=Player!=null?Player.GetComponent<PlayerQuestLog>():null;
            if(quests!=null){quests.NotifyEvent("kill:outdoor");quests.NotifyEvent("kill:outdoor:"+slot.enemy.region);if(slot.enemy.elite)quests.NotifyEvent("elite:"+slot.enemy.region);}
        }
        // Mô tả: Rơi chiến lợi phẩm theo bảng loot của quái: mỗi dòng tung xác suất riêng, số lượng ngẫu nhiên min..max,
        //   các món rải quanh điểm chết theo góc vàng 137.5° để không chồng nhau. Không có bảng thì rơi nguyên liệu mặc định.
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
                    Vector2 candidate=basePoint+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*.75f;
                    if(Walkable(candidate,.2f,slot.actor.transform))dropPoint=candidate;
                }
                if(OutdoorPickup.Create(this,dropPoint,entry.itemId.Trim(),qty,displaySeconds)!=null)dropped++;
            }
        }
        // Mô tả: Tìm điểm sinh quái quanh tâm bãi (thử 40 điểm theo xoắn ốc góc vàng): phải đi được và không trong tầm nhìn người chơi.
        bool FindSpawn(Vector2 center,int seed,out Vector2 point)
        {
            for(int i=0;i<40;i++)
            {
                float angle=(i*137.5f+seed*97)*Mathf.Deg2Rad;
                float radius=4f+(seed%5)*1.25f+i*.35f;
                point=center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
                if(CanSpawnAt(point) && Walkable(point,.7f))return true;
            }
            point=center;return false;
        }
        // Mô tả: Điểm sinh hợp lệ: đủ xa người chơi, nằm ngoài khung hình camera (để quái không hiện ra trước mặt) và ngoài vùng an toàn của Sảnh.
        public bool CanSpawnAt(Vector2 point)
        {
            if(Player==null || Vector2.Distance(Player.position,point)<definition.minimumSpawnDistance)return false;
            if(mainCamera!=null){var v=mainCamera.WorldToViewportPoint(point);if(v.z>0 && v.x>-.15f && v.x<1.15f && v.y>-.15f && v.y<1.15f)return false;}
            return !SeasonalDiscoveryProgress.InSafeHub(point);
        }
        // Mô tả: Tìm điểm đi được gần tâm cho trước (xoắn ốc dần ra ngoài); dùng để đặt vật phẩm rơi.
        public bool FindWalkable(Vector2 center,int seed,out Vector2 point)
        {
            for(int i=0;i<40;i++){float a=(i*137.5f+seed*97)*Mathf.Deg2Rad;point=center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(i*.2f);if(Walkable(point,.35f))return true;}
            point=center;return false;
        }
        // Mô tả: Tạo bộ lọc va chạm dùng layer mặc định và cài đặt trigger của Physics2D.
        // Same results as the obsolete *NonAlloc queries: default raycast layers, project trigger setting.
        static ContactFilter2D LegacyQueryFilter(){var f=new ContactFilter2D();f.SetLayerMask(Physics2D.DefaultRaycastLayers);f.useTriggers=Physics2D.queriesHitTriggers;return f;}
        // Mô tả: Kiểm tra một điểm đi được: trong vùng bản đồ ngoài trời, ngoài vùng an toàn và không chạm collider rắn nào (OverlapCircle).
        public bool Walkable(Vector2 point,float radius,Transform ignore=null)
        {
            if(!definition.Contains(point) || SeasonalDiscoveryProgress.InSafeHub(point))return false;
            int n=Physics2D.OverlapCircle(point,radius,LegacyQueryFilter(),overlaps);
            if(n==overlaps.Length)return false;
            for(int i=0;i<n;i++){var c=overlaps[i];if(c==null || c.isTrigger || (ignore!=null && (c.transform==ignore || c.transform.IsChildOf(ignore))))continue;return false;}
            return true;
        }
        // Mô tả: Kiểm tra tầm nhìn giữa 2 điểm bằng Raycast: bỏ qua trigger, người chơi, quái và đối tượng 'ignore'; chạm vật cản khác thì bị che.
        public bool HasSight(Vector2 start,Vector2 end,Transform ignore=null)
        {
            var delta=end-start;int n=Physics2D.Raycast(start,delta.normalized,LegacyQueryFilter(),hits,delta.magnitude);
            if(n==hits.Length)return false;
            for(int i=0;i<n;i++){var c=hits[i].collider;if(c==null || c.isTrigger || c.CompareTag("Player") || c.GetComponentInParent<EnemyBrain>()!=null || (ignore!=null && c.transform.IsChildOf(ignore)))continue;return false;}
            return true;
        }
        // Mô tả: Xóa mọi viên đạn ngoài trời do một con quái cụ thể bắn ra (khi nó chết, quay về hoặc bị tắt).
        public void ClearProjectiles(OutdoorEnemy owner)
        {foreach(var p in GetComponentsInChildren<OutdoorProjectile>())if(p.Owner==owner)Destroy(p.gameObject);}
    }
}
