using UnityEngine;

namespace DungeonMerchant.Enemies
{
    /// <summary>World-space health bar that follows an EnemyBrain through its prefab hierarchy.</summary>
    [DisallowMultipleComponent]
    public sealed class EnemyHealthBar : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer fill;
        [SerializeField, Min(0)] private int sortingOrder = 20;
        [Tooltip("Draw just above the owner's sprite (scenes that sort enemies with large per-enemy orders).")]
        [SerializeField] private bool followOwnerSorting;
        private SpriteRenderer ownerRenderer, frameRenderer;

        private EnemyBrain enemy;
        private Vector3 fullFillScale;
        private float fullFillWidth;

        private void Awake()
        {
            enemy = GetComponentInParent<EnemyBrain>();
            if (fill == null)
                fill = transform.Find("Fill") != null ? transform.Find("Fill").GetComponent<SpriteRenderer>() : null;

            if (fill != null)
            {
                fullFillScale = fill.transform.localScale;
                fullFillWidth = fill.sprite != null ? fill.sprite.bounds.size.x * fullFillScale.x : 0f;
                fill.sortingOrder = sortingOrder + 1;
            }

            var frame = transform.Find("Frame");
            if (frame != null)
            {
                frameRenderer = frame.GetComponent<SpriteRenderer>();
                if (frameRenderer != null) frameRenderer.sortingOrder = sortingOrder;
            }
            if (enemy != null) ownerRenderer = enemy.GetComponent<SpriteRenderer>();
        }

        private void FollowOwnerSorting()
        {
            if (!followOwnerSorting || ownerRenderer == null) return;
            int order = ownerRenderer.sortingOrder + 2;
            if (frameRenderer != null) { frameRenderer.sortingLayerID = ownerRenderer.sortingLayerID; frameRenderer.sortingOrder = order; }
            if (fill != null) { fill.sortingLayerID = ownerRenderer.sortingLayerID; fill.sortingOrder = order + 1; }
        }

        private void LateUpdate()
        {
            if (enemy == null || fill == null || fullFillWidth <= 0f) return;
            FollowOwnerSorting();
            // Hide the bar once the enemy is dead so it does not float over the corpse.
            bool alive = enemy.CurrentHealth > 0;
            if (frameRenderer != null) frameRenderer.enabled = alive;

            float ratio = enemy.MaxHealth > 0
                ? Mathf.Clamp01((float)enemy.CurrentHealth / enemy.MaxHealth)
                : 0f;

            Vector3 scale = fullFillScale;
            scale.x *= ratio;
            fill.transform.localScale = scale;

            Vector3 position = fill.transform.localPosition;
            position.x = -fullFillWidth * (1f - ratio) * 0.5f;
            fill.transform.localPosition = position;
            fill.enabled = ratio > 0f;
        }
    }
}
