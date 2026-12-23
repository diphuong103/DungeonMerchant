using UnityEngine;
using DungeonMerchant.Enemies;

namespace FourSeasonsWorld
{
    public sealed class OutdoorProjectile : MonoBehaviour
    {
        public OutdoorEnemy Owner {get;private set;}
        private OutdoorCampController world;
        private Vector2 direction;
        private int damage;
        private float age;
        private readonly RaycastHit2D[] hits=new RaycastHit2D[32];
        public static void Create(OutdoorCampController world,OutdoorEnemy owner,Vector2 point,Vector2 direction,int damage,Color color)
        {
            var go=new GameObject("Outdoor projectile");go.transform.SetParent(world.transform);go.transform.position=point;
            var sr=go.AddComponent<SpriteRenderer>();var item=Resources.Load<PlayerSaveSettings>("PlayerSaveSettings").ItemDatabase.Get("I102");sr.sprite=item.Icon;sr.color=color;sr.sortingLayerName="Layer 3";sr.sortingOrder=3;
            if(sr.sprite!=null)go.transform.localScale=Vector3.one*(.3f/Mathf.Max(sr.sprite.bounds.size.x,sr.sprite.bounds.size.y));
            var p=go.AddComponent<OutdoorProjectile>();p.world=world;p.Owner=owner;p.direction=direction.normalized;p.damage=damage;
        }
        // Same results as the obsolete *NonAlloc queries: default raycast layers, project trigger setting.
        static ContactFilter2D LegacyQueryFilter(){var f=new ContactFilter2D();f.SetLayerMask(Physics2D.DefaultRaycastLayers);f.useTriggers=Physics2D.queriesHitTriggers;return f;}
        void FixedUpdate()
        {
            if(world==null || Owner==null || Owner.Health.IsDead || world.PlayerHealth==null || world.PlayerHealth.IsDead){Destroy(gameObject);return;}
            if(world.Paused)return;
            Vector2 start=transform.position;float length=5*Time.fixedDeltaTime;
            int n=Physics2D.CircleCast(start,.12f,direction,LegacyQueryFilter(),hits,length);
            if(n==hits.Length){Destroy(gameObject);return;}
            // Hit the nearest solid or player; never damage through a wall.
            float nearest=float.MaxValue;Collider2D target=null;
            for(int i=0;i<n;i++){var c=hits[i].collider;if(c==null || c.GetComponentInParent<EnemyBrain>()!=null || (c.isTrigger && !c.CompareTag("Player")))continue;if(hits[i].distance<nearest){nearest=hits[i].distance;target=c;}}
            if(target!=null){var hp=target.GetComponentInParent<DungeonMerchant.Player.PlayerHealth>();if(hp!=null)hp.TakeDamage(damage,direction,1);Destroy(gameObject);return;}
            transform.position=start+direction*length;age+=Time.fixedDeltaTime;
            if(age>=4 || !world.definition.Contains(transform.position) || SeasonalDiscoveryProgress.InSafeHub(transform.position))Destroy(gameObject);
        }
    }
}
