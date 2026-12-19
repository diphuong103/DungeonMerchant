using UnityEngine;

namespace DungeonMerchant.Levels
{
    [DisallowMultipleComponent]
    public sealed class Level02AmbientWalker : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] private float driftDistance = 0.55f;
        [SerializeField, Min(0.05f)] private float driftSpeed = 0.65f;
        private Animator animator;
        private SpriteRenderer spriteRenderer;
        private Vector3 origin;

        private void Start()
        {
            origin = transform.position;
            animator = GetComponent<Animator>();
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            float phase = Time.time * driftSpeed;
            float offset = Mathf.Sin(phase) * driftDistance;
            transform.position = origin + new Vector3(offset, Mathf.Abs(Mathf.Sin(phase * 0.5f)) * 0.12f, 0f);
            if (animator != null) animator.SetBool("Walking", Mathf.Abs(Mathf.Cos(phase)) > 0.18f);
            if (spriteRenderer != null) spriteRenderer.flipX = Mathf.Cos(phase) < 0f;
        }
    }
}
