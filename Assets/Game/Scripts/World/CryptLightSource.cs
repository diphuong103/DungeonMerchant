using UnityEngine;

namespace DungeonMerchant.World
{
    [DisallowMultipleComponent]
    public sealed class CryptLightSource : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float radius = 2.2f;
        [SerializeField] private Vector2 localOffset = new Vector2(0f, 0.25f);
        [SerializeField] private Color tint = new Color(1f, 0.95f, 0.86f);
        [SerializeField, Range(0f, 1f)] private float intensity = 0.7f;
        [SerializeField, Range(0.05f, 0.95f)] private float edgeSoftness = 0.65f;
        [SerializeField, Range(0f, 0.1f)] private float flicker = 0.025f;

        public Vector2 Position => transform.TransformPoint(localOffset);
        public float Radius => radius;
        public Color Tint => tint;
        public float EdgeSoftness => edgeSoftness;
        public float Intensity
        {
            get
            {
                float seed = transform.position.x * 1.37f + transform.position.y * 0.73f;
                float pulse = Mathf.Sin(Time.time * 4f + seed) * 0.6f + Mathf.Sin(Time.time * 9f + seed * 2f) * 0.4f;
                return intensity * (1f + pulse * flicker);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = tint;
            Gizmos.DrawWireSphere(Position, radius);
        }
    }
}
