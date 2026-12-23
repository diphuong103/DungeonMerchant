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
        private float poisonWardUntil;
        private Rigidbody2D body;
        private Cainos.PixelArtTopDown_Basic.TopDownCharacterController controller;

        public int CurrentHealth => stats != null ? stats.CurrentHealth : 0;
        public int MaxHealth => stats != null ? stats.MaxHealth : 0;
        public bool IsDead => CurrentHealth <= 0;
        /// <summary>True while an antidote ward blocks poison damage and new poison stacks.</summary>
        public bool IsPoisonWarded => Time.time < poisonWardUntil;
        public bool IsInvulnerable => Time.time < invulnerableUntil || (controller != null && controller.IsDodging);
        public event System.Action Died;
        public event System.Action<Vector2> Damaged;
        public event System.Action<int, int> HealthChanged;

        // Mô tả: Lấy (hoặc thêm) PlayerStats, đăng ký sự kiện máu thay đổi; lấy trang bị, Rigidbody2D, controller.
        //   Tự thêm các component còn thiếu cho Player: dùng vật phẩm, nhiệm vụ, sách phép, save, hiệu ứng lên cấp.
        private void Awake()
        {
            stats = GetComponent<PlayerStats>();
            if (stats == null) stats = gameObject.AddComponent<PlayerStats>();
            stats.Initialize();
            stats.HealthChanged += OnStatsHealthChanged;
            equipment = GetComponent<PlayerEquipment>();
            body = GetComponent<Rigidbody2D>();
            controller = GetComponent<Cainos.PixelArtTopDown_Basic.TopDownCharacterController>();
            // [TÌM] tự thêm component người chơi
            // [TIM] tu them component nguoi choi
            // [BC-COMPONENT] GameObject Player tự gắn các component còn thiếu (dùng thuốc, nhiệm vụ, sách phép, save, hiệu ứng lên cấp) -> mỗi scene chỉ cần đặt Player có Rigidbody2D + Collider + controller.
            if (GetComponent<PlayerConsumableUse>() == null) gameObject.AddComponent<PlayerConsumableUse>();
            if (GetComponent<PlayerQuestLog>() == null) gameObject.AddComponent<PlayerQuestLog>();
            if (GetComponent<PlayerSpellbook>() == null) gameObject.AddComponent<PlayerSpellbook>();
            if (GetComponent<PlayerSaveAgent>() == null) gameObject.AddComponent<PlayerSaveAgent>();
            if (GetComponent<LevelUpFeedback>() == null) gameObject.AddComponent<LevelUpFeedback>();
            OnStatsHealthChanged(CurrentHealth, MaxHealth);
        }

        // Mô tả: Hủy đăng ký sự kiện của PlayerStats.
        private void OnDestroy()
        {
            if (stats != null) stats.HealthChanged -= OnStatsHealthChanged;
        }

        // Mô tả: Chuyển tiếp sự kiện máu thay đổi từ PlayerStats ra UnityEvent (gán trong Inspector) và C# event HealthChanged cho HUD.
        private void OnStatsHealthChanged(int current, int maximum)
        {
            onHealthChanged?.Invoke(current, maximum);
            HealthChanged?.Invoke(current, maximum);
        }

        // [TÌM] người chơi nhận sát thương | người chơi mất máu | người chơi chết
        // [TIM] nguoi choi nhan sat thuong | nguoi choi mat mau | nguoi choi chet
        // [BC-COMBAT] Người chơi nhận đòn: trừ theo phòng thủ (DamageMath), miễn khi đang lướt né, bị đẩy lùi, hiện số sát thương; hết máu -> chết.
        // Mô tả: Người chơi nhận sát thương (cài đặt IDamageable):
        //   - Không nhận đòn khi ở vùng an toàn của Sảnh, đã chết, sát thương <= 0 hoặc đang bất tử (vừa trúng đòn / đang lướt né).
        //   - Trừ máu theo phòng thủ (PlayerStats.ApplyPhysicalDamage), trừ độ bền giáp, bất tử 0.45 giây, bị đẩy lùi.
        //   - Hiện số sát thương màu đỏ, rung camera, phát âm thanh.
        //   - Hết máu: phát sự kiện Died (màn chơi xử lý thua/hồi sinh); còn sống: hit-stop ngắn và sự kiện Damaged.
        public void TakeDamage(int amount, Vector2 hitDirection, float knockback = 0f)
        {
            if (gameObject.scene.name == "Gameplay" && FourSeasonsWorld.SeasonalDiscoveryProgress.InSafeHub(transform.position)) return;
            if (IsDead || amount <= 0 || IsInvulnerable) return;
            int before = CurrentHealth;
            stats.ApplyPhysicalDamage(amount);
            if (equipment != null) equipment.ConsumeArmorDurability(1);
            invulnerableUntil = Time.time + invulnerabilitySeconds;
            if (knockback > 0f && hitDirection.sqrMagnitude > 0.0001f)
            {
                // The controller drives velocity every FixedUpdate, so an AddForce impulse would be
                // overwritten on the next step. Hand the push to the controller instead.
                if (controller != null) controller.ApplyKnockback(hitDirection, knockback);
                else if (body != null) body.AddForce(hitDirection.normalized * knockback, ForceMode2D.Impulse);
            }
            int taken = Mathf.Max(0, before - CurrentHealth);
            DungeonMerchant.Combat.CombatFeedback.DamageNumber(transform.position + Vector3.up * 0.9f * Mathf.Abs(transform.lossyScale.y) * 0.5f, taken, false, true, SortingLayerId());
            DungeonMerchant.Combat.CombatFeedback.Shake(IsDead ? 3.5f : 2.2f, IsDead ? 0.2f : 0.12f);
            DungeonMerchant.Core.AudioService.Cue(IsDead ? "death" : "hurt");
            if (IsDead)
            {
                Died?.Invoke();
                gameObject.SendMessage("OnPlayerDeath", SendMessageOptions.DontRequireReceiver);
            }
            else
            {
                DungeonMerchant.Combat.CombatFeedback.HitStop(0.04f);
                Damaged?.Invoke(hitDirection);
            }
        }

        // Mô tả: Nhận sát thương độc (không đẩy lùi); bỏ qua nếu đang được bảo vệ khỏi độc sau khi dùng thuốc giải.
        /// <summary>Damage-over-time from poison. Does nothing while an antidote ward is active.</summary>
        public void TakePoisonDamage(int amount)
        {
            if (IsPoisonWarded) return;
            TakeDamage(amount, Vector2.zero);
        }

        // Mô tả: Giải độc: xóa mọi hiệu ứng độc đang dính và miễn độc thêm 'wardSeconds' giây.
        /// <summary>Removes every poison stack and blocks new poison for the given time.</summary>
        public void CleansePoison(float wardSeconds)
        {
            foreach (DaCatPoisonEffect poison in GetComponents<DaCatPoisonEffect>())
                Destroy(poison);
            poisonWardUntil = Mathf.Max(poisonWardUntil, Time.time + Mathf.Max(0f, wardSeconds));
        }

        // Mô tả: Cho người chơi bất tử trong 'seconds' giây (vật phẩm bất tử tạm thời).
        public void GrantInvulnerability(float seconds)
        {
            if (seconds > 0f) invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + seconds);
        }

        // Mô tả: Lấy sorting layer của nhân vật để số sát thương được vẽ cùng lớp.
        private int SortingLayerId()
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            return sr != null ? sr.sortingLayerID : 0;
        }

        // Mô tả: Hồi 'amount' máu qua PlayerStats; trả về false nếu máu đã đầy.
        public bool RestoreHealth(int amount)
        {
            return stats != null && stats.RestoreHealth(amount);
        }

        // Mô tả: Hồi sinh người chơi (chỉ khi đã chết): hồi máu, bất tử 1.25 giây, dừng chuyển động, báo OnPlayerRevived cho các script khác.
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
