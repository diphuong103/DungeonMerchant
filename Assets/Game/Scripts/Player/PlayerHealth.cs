using UnityEngine;
using UnityEngine.Events;
using DungeonMerchant.Combat;

namespace DungeonMerchant.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] private float invulnerabilitySeconds = 0.45f;
        [SerializeField] private UnityEvent<int, int> onHealthChanged;
        private PlayerStats stats;
        private PlayerEquipment equipment;
        private float invulnerableUntil;
        private Rigidbody2D body;

        public int CurrentHealth => stats != null ? stats.CurrentHealth : 0;
        public int MaxHealth => stats != null ? stats.MaxHealth : 0;
        public bool IsDead => CurrentHealth <= 0;
        public event System.Action Died;
        public event System.Action<Vector2> Damaged;
        public event System.Action<int, int> HealthChanged;

        private void Awake()
        {
            stats = GetComponent<PlayerStats>();
            if (stats == null) stats = gameObject.AddComponent<PlayerStats>();
            stats.Initialize();
            stats.HealthChanged += OnStatsHealthChanged;
            equipment = GetComponent<PlayerEquipment>();
            body = GetComponent<Rigidbody2D>();
            if (GetComponent<PlayerConsumableUse>() == null) gameObject.AddComponent<PlayerConsumableUse>();
            if (GetComponent<PlayerQuestLog>() == null) gameObject.AddComponent<PlayerQuestLog>();
            if (GetComponent<PlayerSpellbook>() == null) gameObject.AddComponent<PlayerSpellbook>();
            if (GetComponent<PlayerSaveAgent>() == null) gameObject.AddComponent<PlayerSaveAgent>();
            OnStatsHealthChanged(CurrentHealth, MaxHealth);
        }

        private void OnDestroy()
        {
            if (stats != null) stats.HealthChanged -= OnStatsHealthChanged;
        }

        private void OnStatsHealthChanged(int current, int maximum)
        {
            onHealthChanged?.Invoke(current, maximum);
            HealthChanged?.Invoke(current, maximum);
        }

        public void TakeDamage(int amount, Vector2 hitDirection, float knockback = 0f)
        {
            if (gameObject.scene.name == "Gameplay" && FourSeasonsWorld.SeasonalDiscoveryProgress.InSafeHub(transform.position)) return;
            if (IsDead || Time.time < invulnerableUntil || amount <= 0) return;
            stats.ApplyPhysicalDamage(amount);
            if (equipment != null) equipment.ConsumeArmorDurability(1);
            invulnerableUntil = Time.time + invulnerabilitySeconds;
            if (body != null && knockback > 0f)
                body.AddForce(hitDirection.normalized * knockback, ForceMode2D.Impulse);
            DungeonMerchant.Core.AudioService.Cue(IsDead ? "death" : "hurt");
            if (IsDead)
            {
                Died?.Invoke();
                gameObject.SendMessage("OnPlayerDeath", SendMessageOptions.DontRequireReceiver);
            }
            else
            {
                Damaged?.Invoke(hitDirection);
            }
        }

        public bool RestoreHealth(int amount)
        {
            return stats != null && stats.RestoreHealth(amount);
        }

        public bool ReviveAtCheckpoint()
        {
            if (!IsDead || stats == null) return false;
            stats.ReviveAtCheckpoint();
            invulnerableUntil = Time.time + 1.25f;
            if (body != null) body.linearVelocity = Vector2.zero;
            gameObject.SendMessage("OnPlayerRevived", SendMessageOptions.DontRequireReceiver);
            return true;
        }
    }
}
