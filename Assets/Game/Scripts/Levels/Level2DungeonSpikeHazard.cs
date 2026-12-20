using DungeonMerchant.Player;
using UnityEngine;

namespace DungeonMerchant.Levels
{
    /// <summary>Damage trigger for the optional spike panels in the Level 2 dungeon.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class Level2DungeonSpikeHazard : MonoBehaviour
    {
        [SerializeField, Min(1)] private int damage = 12;
        [SerializeField, Min(0.2f)] private float damageCooldown = 0.9f;
        private float nextDamageAt;

        private void Awake()
        {
            Collider2D trigger = GetComponent<Collider2D>();
            trigger.isTrigger = true;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (Time.time < nextDamageAt) return;
            PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
            if (health == null || health.IsDead) return;
            nextDamageAt = Time.time + damageCooldown;
            Vector2 direction = ((Vector2)health.transform.position - (Vector2)transform.position).normalized;
            health.TakeDamage(damage, direction);
        }
    }
}
