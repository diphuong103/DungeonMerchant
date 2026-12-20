using DungeonMerchant.Enemies;
using UnityEngine;

namespace DungeonMerchant.Levels
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CircleCollider2D), typeof(SpriteRenderer))]
    public sealed class Level2HealthPotionDrop : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float dropChance = 0.35f;
        private EnemyBrain owner;
        private Sprite icon;
        private float expiresAt;
        private Vector3 home;

        private void Awake() { owner = GetComponent<EnemyBrain>(); }
        private void OnEnable() { if (owner != null) owner.Died += OnOwnerDied; }
        private void OnDisable() { if (owner != null) owner.Died -= OnOwnerDied; }
        private void Start() { home = transform.position; }

        private void Update()
        {
            if (icon == null) return;
            transform.position = home + Vector3.up * (0.10f + Mathf.Sin(Time.time * 3f) * 0.08f);
            if (Time.time >= expiresAt) Destroy(gameObject);
        }

        private void OnOwnerDied(EnemyBrain dead)
        {
            if (Random.value > dropChance) return;
            var player = GameObject.FindGameObjectWithTag("Player");
            var inventory = player != null ? player.GetComponent<PlayerInventory>() : null;
            var item = inventory != null && inventory.Database != null ? inventory.Database.Get("I127") : null;
            if (item == null || item.Icon == null) return;
            var go = new GameObject("Rơi Bình Máu Cường Hóa", typeof(SpriteRenderer), typeof(CircleCollider2D), typeof(Rigidbody2D));
            go.transform.position = transform.position + Vector3.up * 0.2f;
            var sr = go.GetComponent<SpriteRenderer>(); sr.sprite = item.Icon; sr.sortingOrder = 120;
            var col = go.GetComponent<CircleCollider2D>(); col.isTrigger = true; col.radius = 0.42f;
            var body = go.GetComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic; body.gravityScale = 0f;
            var pickup = go.AddComponent<HealthPotionPickup>(); pickup.Initialize();
        }
    }

    public sealed class HealthPotionPickup : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            var inventory = other.GetComponent<PlayerInventory>();
            if (inventory == null || !inventory.AddItem("I127", 1)) return;
            DungeonMerchant.Core.AudioService.Cue("pickup");
            Destroy(gameObject);
        }
        public void Initialize() { Destroy(gameObject, 20f); }
    }
}
