using UnityEngine;

namespace DungeonMerchant.Levels
{
    public sealed class CryptPoisonPool : MonoBehaviour
    {
        public CryptLevelController Run;
        public CryptEnemyCombat Owner;
        private float expiresAt, nextTick;
        private CryptTelegraph shape;
        private void Start() { shape = GetComponent<CryptTelegraph>(); expiresAt = Time.time + 3f; nextTick = Time.time; shape.ShowVisuals(); shape.SetActiveColor(Color.green); }
        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (Run == null || !Run.CombatActive || Owner == null || Owner.Health.IsDead || Time.time >= expiresAt)
            { Destroy(gameObject); return; }
            if (Time.time >= nextTick && shape.Contains(Run.Player.position) && Run.HasSight(transform.position, Run.Player.position))
            { nextTick = Time.time + 1f; Run.PoisonDamage(Owner.ScaledDamage(6)); }
        }
    }
}
