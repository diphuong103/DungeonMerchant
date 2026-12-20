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

        public void Configure(EnemyBrain guardedBoss, Level2DungeonSpriteAnimation animation, Collider2D gateCollider)
        {
            boss = guardedBoss;
            openingAnimation = animation;
            blockingCollider = gateCollider;
        }

        private void OnEnable()
        {
            if (boss == null) return;
            boss.Died += Open;
        }

        private void Start()
        {
            // EnemyBrain initializes its health in OnEnable; wait until Start before
            // checking IsDead so its default serialized health of zero cannot open the gate.
            if (boss != null && boss.IsDead) Open(boss);
        }

        private void OnDisable()
        {
            if (boss != null) boss.Died -= Open;
            if (openingAnimation != null) openingAnimation.Completed -= FinishOpening;
        }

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

        private void FinishOpening()
        {
            if (blockingCollider != null) blockingCollider.enabled = false;
            // Reveal the exit portal placed behind the iron gate after the boss falls.
            SpriteRenderer gateVisual = GetComponent<SpriteRenderer>();
            if (gateVisual != null) gateVisual.enabled = false;
        }
    }
}
