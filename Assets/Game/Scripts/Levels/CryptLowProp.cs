using UnityEngine;

namespace DungeonMerchant.Levels
{
    /// <summary>
    /// Marks a solid, knee-high prop (brazier, altar, chest, skull pile): it blocks movement and
    /// enemy pathing but not line of sight, so beams and ranged attacks still pass over it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CryptLowProp : MonoBehaviour
    {
        /// <summary>Adds a solid footprint at the bottom of the object's sprite, sized in world units.</summary>
        public static BoxCollider2D AddFootprint(GameObject target, float width, float height)
        {
            var box = target.GetComponent<BoxCollider2D>();
            if (box == null) box = target.AddComponent<BoxCollider2D>();
            box.isTrigger = false;
            Vector3 scale = target.transform.lossyScale;
            float sx = Mathf.Approximately(scale.x, 0f) ? 1f : Mathf.Abs(scale.x);
            float sy = Mathf.Approximately(scale.y, 0f) ? 1f : Mathf.Abs(scale.y);
            var sprite = target.GetComponent<SpriteRenderer>();
            float bottom = sprite != null && sprite.sprite != null ? sprite.sprite.bounds.min.y : -height * 0.5f / sy;
            box.size = new Vector2(width / sx, height / sy);
            box.offset = new Vector2(0f, bottom + box.size.y * 0.5f + 0.1f / sy);
            if (target.GetComponent<CryptLowProp>() == null) target.AddComponent<CryptLowProp>();
            return box;
        }
    }
}
