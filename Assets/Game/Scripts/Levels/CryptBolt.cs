using UnityEngine;

namespace DungeonMerchant.Levels
{
    public sealed class CryptBolt : MonoBehaviour
    {
        public CryptLevelController Run;
        public Vector2 Direction;
        public int Damage;
        private float age;
        private void FixedUpdate()
        {
            if (Run == null || !Run.CombatActive) { Destroy(gameObject); return; }
            Vector2 start = transform.position, step = Direction * (4.5f * Time.fixedDeltaTime);
            if (!Run.HasSight(start, start + step)) { Destroy(gameObject); return; }
            if (Vector2.Distance(start + step, Run.Player.position) < 0.5f)
            { Run.PlayerHealth.TakeDamage(Damage, Direction); Destroy(gameObject); return; }
            transform.position = start + step; age += Time.fixedDeltaTime;
            if (age >= 5f) Destroy(gameObject);
        }
        private void OnDestroy() { if (Run != null) Run.RemoveBolt(this); }
    }
}
