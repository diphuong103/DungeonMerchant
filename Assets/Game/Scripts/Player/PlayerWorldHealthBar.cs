using UnityEngine;

namespace DungeonMerchant.Player
{
    /// <summary>Small world-space health bar for the player in compact sample scenes.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerWorldHealthBar : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer fill;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField, Min(0)] private int sortingOrder = 30;

        private Vector3 fullFillScale;
        private float fullFillWidth;

        private void Awake()
        {
            if (playerHealth == null) playerHealth = GetComponentInParent<PlayerHealth>();
            if (fill == null)
            {
                Transform fillTransform = transform.Find("Fill");
                if (fillTransform != null) fill = fillTransform.GetComponent<SpriteRenderer>();
            }

            if (fill != null)
            {
                fullFillScale = fill.transform.localScale;
                fullFillWidth = fill.sprite != null ? fill.sprite.bounds.size.x * fullFillScale.x : 0f;
                fill.sortingOrder = sortingOrder + 1;
            }

            Transform frame = transform.Find("Frame");
            if (frame != null && frame.TryGetComponent(out SpriteRenderer frameRenderer))
                frameRenderer.sortingOrder = sortingOrder;
        }

        private void LateUpdate()
        {
            if (playerHealth == null || fill == null || fullFillWidth <= 0f) return;
            float ratio = playerHealth.MaxHealth > 0
                ? Mathf.Clamp01((float)playerHealth.CurrentHealth / playerHealth.MaxHealth)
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
