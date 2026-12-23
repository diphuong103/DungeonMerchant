using DungeonMerchant.Enemies;
using DungeonMerchant.World;
using UnityEngine;

namespace DungeonMerchant.Levels
{
    /// <summary>
    /// Level 2 enemies can leave a health potion and/or a mana potion on the floor when they die.
    /// Drops use the shared ground-loot look so they read clearly against the swamp floor.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CircleCollider2D), typeof(SpriteRenderer))]
    public sealed class Level2HealthPotionDrop : MonoBehaviour
    {
        private const string HealthPotionId = "I127";
        private const string ManaPotionId = "I130";
        private const float LootLifetime = 60f;

        [SerializeField, Range(0f, 1f)] private float dropChance = 0.55f;
        [SerializeField, Range(0f, 1f)] private float manaDropChance = 0.35f;
        [SerializeField, Min(1)] private int maxAmount = 2;
        private EnemyBrain owner;

        // Mô tả: Lấy EnemyBrain của chính con quái này.
        private void Awake() { owner = GetComponent<EnemyBrain>(); }
        // Mô tả: Đăng ký sự kiện Died của quái để rơi bình khi nó chết.
        private void OnEnable() { if (owner != null) owner.Died += OnOwnerDied; }
        // Mô tả: Hủy đăng ký sự kiện khi component bị tắt.
        private void OnDisable() { if (owner != null) owner.Died -= OnOwnerDied; }

        // [TÌM] quái màn 2 rơi bình máu
        // [TIM] quai man 2 roi binh mau
        // Mô tả: Khi quái màn 2 chết: tung xác suất rơi bình máu (55%) và bình mana (35%) độc lập với nhau.
        //   Rơi cả hai thì đặt lệch trái/phải để không chồng lên nhau.
        private void OnOwnerDied(EnemyBrain dead)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            var inventory = player != null ? player.GetComponent<PlayerInventory>() : null;
            if (inventory == null || inventory.Database == null) return;
            bool health = Random.value <= dropChance;
            bool mana = Random.value <= manaDropChance;
            if (health) Spawn(inventory.Database.Get(HealthPotionId), mana ? Vector3.left * 0.45f : Vector3.zero);
            if (mana) Spawn(inventory.Database.Get(ManaPotionId), health ? Vector3.right * 0.45f : Vector3.zero);
        }

        // Mô tả: Tạo vật phẩm rơi trên mặt đất: GameObject có SpriteRenderer (icon), CircleCollider2D trigger, Rigidbody2D Kinematic,
        //   số lượng ngẫu nhiên 1..maxAmount, tự biến mất sau 60 giây (HealthPotionPickup).
        private void Spawn(ItemData item, Vector3 offset)
        {
            if (item == null || item.Icon == null) return;
            int amount = Random.Range(1, Mathf.Max(1, maxAmount) + 1);
            var go = new GameObject("Rơi " + item.ItemName, typeof(SpriteRenderer), typeof(CircleCollider2D), typeof(Rigidbody2D));
            go.transform.position = transform.position + Vector3.up * 0.2f + offset;
            var sr = go.GetComponent<SpriteRenderer>(); sr.sprite = item.Icon; sr.sortingOrder = 120;
            var col = go.GetComponent<CircleCollider2D>(); col.isTrigger = true; col.radius = 0.5f;
            var body = go.GetComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic; body.gravityScale = 0f;
            GroundLootVisual.Apply(go, item, amount);
            go.AddComponent<HealthPotionPickup>().Initialize(item.ItemId, item.ItemName, amount, LootLifetime);
        }
    }

    public sealed class HealthPotionPickup : MonoBehaviour
    {
        private string itemId = "I127";
        private string itemName;
        private int amount = 1;
        private bool taken;

        // Mô tả: Khởi tạo mặc định: 1 bình máu (I127), tự hủy sau 20 giây.
        public void Initialize() => Initialize("I127", null, 1, 20f);

        // Mô tả: Khởi tạo vật phẩm rơi: id, tên hiển thị, số lượng (tối thiểu 1) và hẹn giờ tự hủy sau 'lifetime' giây.
        public void Initialize(string id, string displayName, int quantity, float lifetime)
        {
            itemId = id; itemName = displayName; amount = Mathf.Max(1, quantity);
            Destroy(gameObject, lifetime);
        }

        // Mô tả: Người chơi vừa chạm vào vật phẩm rơi -> thử nhặt.
        private void OnTriggerEnter2D(Collider2D other) => TryCollect(other);
        // Mô tả: Người chơi đứng trên vật phẩm (vd lúc trước túi đầy) -> thử nhặt lại mỗi frame.
        // A full bag may free up while the player is still standing on the drop.
        private void OnTriggerStay2D(Collider2D other) => TryCollect(other);

        // Mô tả: Nhặt vật phẩm rơi: chỉ người chơi; thêm vào túi (túi đầy thì thôi), phát âm thanh,
        //   hiện chữ "+số lượng tên" bay lên, hiện gợi ý lần đầu rồi xóa vật phẩm.
        private void TryCollect(Collider2D other)
        {
            if (taken || !other.CompareTag("Player")) return;
            var inventory = other.GetComponent<PlayerInventory>();
            if (inventory == null || !inventory.AddItem(itemId, amount)) return;
            taken = true;
            DungeonMerchant.Core.AudioService.Cue("pickup");
            DungeonMerchant.UI.FirstTimeHints.Show("pickup-item");
            FourSeasonsWorld.FSFloatingText.Spawn(transform.position + Vector3.up * 0.4f,
                "+" + amount + " " + (string.IsNullOrEmpty(itemName) ? itemId : itemName),
                new Color(0.72f, 1f, 0.82f), GetComponent<SpriteRenderer>().sortingLayerID);
            Destroy(gameObject);
        }
    }
}
