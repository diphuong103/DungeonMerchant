using UnityEngine;

namespace DungeonMerchant.Levels
{
    [DisallowMultipleComponent]
    public sealed class Level02AmbientPulse : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float scaleAmount = 0.045f;
        [SerializeField, Min(0.1f)] private float speed = 1.6f;
        private Vector3 baseScale;

        private void Start() => baseScale = transform.localScale;

        private void Update()
        {
            float pulse = 1f + Mathf.Sin(Time.time * speed + transform.position.x * 0.37f) * scaleAmount;
            transform.localScale = new Vector3(baseScale.x * pulse, baseScale.y * pulse, baseScale.z);
        }
    }
}
