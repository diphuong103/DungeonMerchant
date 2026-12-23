using UnityEngine;

namespace DungeonMerchant.Enemies
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(SpriteRenderer))]
    public sealed class EnemyProjectile : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private AnimatedSpriteEffect hitEffectPrefab;
        [SerializeField, Min(0.1f)] private float framesPerSecond = 10f;
        [SerializeField, Min(0.1f)] private float lifetime = 5f;
        private Vector2 direction;
        private float speed;
        private int damage;
        private float age;
        private SpriteRenderer spriteRenderer;
        private Collider2D hitCollider;
        private Rigidbody2D body;
        // Mô tả: Khởi tạo viên đạn của quái khi lấy ra từ pool: hướng bay, tốc độ, sát thương; xoay sprite theo hướng bay và bật đối tượng.
        public void Initialize(Vector2 heading, float moveSpeed, int hitDamage)
        {
            direction = heading.normalized; speed = moveSpeed; damage = hitDamage;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            age = 0f;
            if (frames != null && frames.Length > 0) spriteRenderer.sprite = frames[0];
            gameObject.SetActive(true);
        }
        // Mô tả: Lấy component; Rigidbody2D đặt Kinematic, gravity 0 (đạn tự di chuyển bằng code); collider là trigger để chỉ phát hiện va chạm.
        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            hitCollider = GetComponent<Collider2D>();
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            hitCollider.isTrigger = true;
        }
        // Mô tả: Tăng tuổi viên đạn, đổi frame hình động; quá thời gian sống (lifetime) thì trả đạn về pool.
        private void Update()
        {
            age += Time.deltaTime;
            if (frames != null && frames.Length > 0) spriteRenderer.sprite = frames[Mathf.FloorToInt(age * framesPerSecond) % frames.Length];
            if (age >= lifetime) DungeonMerchant.Core.PrefabPool.Release(gameObject);
        }
        // Mô tả: Khi đạn được bật lại từ pool: đặt lại tuổi và vận tốc về 0.
        // Pooled instances are reused: anything a previous flight left behind is cleared on enable.
        private void OnEnable()
        {
            age = 0f;
            if (body != null) body.linearVelocity = Vector2.zero;
        }
        // Mô tả: Đạn chạm mục tiêu hoặc tường: sinh hiệu ứng nổ (lấy từ pool) rồi trả viên đạn về pool.
        //   Kiểm tra activeSelf vì một bước vật lý có thể báo nhiều va chạm cùng lúc.
        private void Impact()
        {
            if (!gameObject.activeSelf) return; // several contacts can arrive in one physics step
            if (hitEffectPrefab != null) DungeonMerchant.Core.PrefabPool.Spawn(hitEffectPrefab, transform.position, Quaternion.identity);
            DungeonMerchant.Core.PrefabPool.Release(gameObject);
        }
        // Mô tả: Di chuyển đạn theo hướng bay mỗi bước vật lý bằng Rigidbody2D.MovePosition.
        private void FixedUpdate() { body.MovePosition(body.position + direction * speed * Time.fixedDeltaTime); }
        // [TÌM] đạn quái gây sát thương
        // [TIM] dan quai gay sat thuong
        // [BC-COMBAT][BC-PHYSICS] Đạn của quái: va chạm trigger với người chơi -> gây sát thương; chạm tường -> biến mất.
        // Mô tả: Xử lý va chạm: bỏ qua quái khác (không bắn trúng đồng đội).
        //   Trúng người chơi -> gây sát thương, đẩy lùi 1.5 rồi nổ; chạm vật cản thật (không phải trigger) -> nổ.
        private void OnTriggerEnter2D(Collider2D other)
        {
            // Enemy attacks must never treat another enemy as a valid damage target,
            // even if a child collider happens to carry the Player tag.
            if (other.GetComponentInParent<EnemyBrain>() != null) return;

            if (other.CompareTag("Player"))
            {
                var health = other.GetComponentInParent<DungeonMerchant.Player.PlayerHealth>();
                if (health != null) health.TakeDamage(damage, direction, 1.5f);
                Impact();
            }
            else if (!other.isTrigger)
            {
                Impact();
            }
        }
    }
}
