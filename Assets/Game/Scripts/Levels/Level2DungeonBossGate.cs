using DungeonMerchant.Enemies;
using UnityEngine;

namespace DungeonMerchant.Levels
{
    /// <summary>Opens the northern iron gate after the Level 2 boss dies.</summary>
    [DisallowMultipleComponent]
    public sealed class Level2DungeonBossGate : MonoBehaviour
    {
        [SerializeField] private EnemyBrain boss;
        [SerializeField] private Level2DungeonSpriteAnimation openingAnimation;
        [SerializeField] private Collider2D blockingCollider;
        private bool opened;

        // Mô tả: Gán boss canh cổng, animation mở cổng và collider chặn đường. Được gọi bởi công cụ dựng map.
        public void Configure(EnemyBrain guardedBoss, Level2DungeonSpriteAnimation animation, Collider2D gateCollider)
        {
            boss = guardedBoss;
            openingAnimation = animation;
            blockingCollider = gateCollider;
        }

        // Mô tả: Đăng ký nghe sự kiện Died của boss: boss chết thì tự mở cổng.
        private void OnEnable()
        {
            if (boss == null) return;
            boss.Died += Open;
        }

        // Mô tả: Trường hợp boss đã chết sẵn (vd tải lại scene) thì mở cổng ngay.
        private void Start()
        {
            // EnemyBrain initializes its health in OnEnable; wait until Start before
            // checking IsDead so its default serialized health of zero cannot open the gate.
            if (boss != null && boss.IsDead) Open(boss);
        }

        // Mô tả: Hủy đăng ký các sự kiện để tránh gọi vào đối tượng đã bị tắt.
        private void OnDisable()
        {
            if (boss != null) boss.Died -= Open;
            if (openingAnimation != null) openingAnimation.Completed -= FinishOpening;
        }

        // [TÌM] mở cổng thoát màn 2
        // [TIM] mo cong thoat man 2
        // Mô tả: Mở cổng thoát sau khi boss màn 2 bị hạ (chỉ chạy 1 lần): phát animation mở cổng,
        //   khi animation xong thì gọi FinishOpening. Không có animation thì mở ngay.
        private void Open(EnemyBrain defeatedBoss)
        {
            if (opened) return;
            opened = true;
            if (openingAnimation == null)
            {
                FinishOpening();
                return;
            }
            openingAnimation.Completed += FinishOpening;
            openingAnimation.Play();
        }

        // Mô tả: Tắt collider chặn đường và ẩn hình cánh cổng để người chơi đi qua.
        private void FinishOpening()
        {
            if (blockingCollider != null) blockingCollider.enabled = false;
            // Reveal the exit portal placed behind the iron gate after the boss falls.
            SpriteRenderer gateVisual = GetComponent<SpriteRenderer>();
            if (gateVisual != null) gateVisual.enabled = false;
        }
    }
}
