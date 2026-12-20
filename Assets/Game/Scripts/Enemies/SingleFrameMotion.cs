using UnityEngine;

namespace DungeonMerchant.Enemies
{
    /// <summary>
    /// Gives enemies drawn with one sprite a readable idle, walk, attack, hurt and death.
    /// Only a child copy of the sprite moves; the body, collider and sorting stay untouched.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemySpriteAnimator), typeof(SpriteRenderer))]
    public sealed class SingleFrameMotion : MonoBehaviour
    {
        [SerializeField, Range(0.2f, 3f), Tooltip("Softness of the body. Slimes use a high value, armoured enemies a low one.")]
        private float squash = 1f;
        [SerializeField, Min(0f), Tooltip("How far the sprite lunges when attacking, in sprite units.")]
        private float lunge = 0.45f;
        [SerializeField, Min(0.1f)] private float stepsPerSecond = 2.6f;

        private EnemySpriteAnimator animator;
        private SpriteRenderer source, view;
        private EnemyMotionState state;
        private float stateTime, phase;

        private void Awake()
        {
            animator = GetComponent<EnemySpriteAnimator>();
            source = GetComponent<SpriteRenderer>();
            var child = new GameObject("Animated Sprite");
            child.transform.SetParent(transform, false);
            view = child.AddComponent<SpriteRenderer>();
            view.sharedMaterial = source.sharedMaterial;
            phase = Random.value * 10f;
        }

        private void OnEnable() { if (view != null) { view.enabled = true; source.enabled = false; } stateTime = 0f; }
        private void OnDisable() { if (view != null) { view.enabled = false; source.enabled = true; } }

        private void LateUpdate()
        {
            if (animator.State != state) { state = animator.State; stateTime = 0f; }
            stateTime += Time.deltaTime;
            phase += Time.deltaTime;

            view.sprite = source.sprite;
            view.flipX = source.flipX;
            view.sortingLayerID = source.sortingLayerID;
            view.sortingOrder = source.sortingOrder;
            Color color = source.color;

            Vector2 offset = Vector2.zero;
            float tilt = 0f, stretch = 0f;
            float side = source.flipX ? -1f : 1f;
            switch (state)
            {
                case EnemyMotionState.Patrol:
                case EnemyMotionState.Chase:
                    float step = phase * stepsPerSecond * Mathf.PI;
                    offset.y = Mathf.Abs(Mathf.Sin(step)) * 0.12f;
                    stretch = Mathf.Cos(step * 2f) * -0.05f;
                    tilt = Mathf.Sin(step) * 4f;
                    break;
                case EnemyMotionState.Attack:
                    // Short wind-up, fast strike, then recover.
                    float t = Mathf.Clamp01(stateTime / 0.5f);
                    float reach = t < 0.3f ? -0.25f * (t / 0.3f) : t < 0.5f ? Mathf.Lerp(-0.25f, 1f, (t - 0.3f) / 0.2f) : 1f - (t - 0.5f) / 0.5f;
                    offset = animator.Facing.normalized * (lunge * reach);
                    stretch = reach * 0.08f;
                    tilt = -8f * reach * side;
                    break;
                case EnemyMotionState.Hurt:
                    float fade = Mathf.Clamp01(1f - stateTime / 0.22f);
                    offset.x = Mathf.Sin(stateTime * 70f) * 0.12f * fade;
                    stretch = -0.14f * fade;
                    break;
                case EnemyMotionState.Special:
                    offset.x = Mathf.Sin(phase * 45f) * 0.03f;
                    stretch = 0.08f;
                    break;
                case EnemyMotionState.Dead:
                    float fall = Mathf.Clamp01(stateTime / 0.35f);
                    // Solid bodies topple; soft ones like slimes collapse instead.
                    tilt = -80f * fall * side / Mathf.Max(1f, squash * squash);
                    stretch = -0.25f * fall;
                    color.a *= 1f - Mathf.Clamp01((stateTime - 0.2f) / 0.25f);
                    break;
                default:
                    stretch = Mathf.Sin(phase * 2.4f) * 0.03f;
                    break;
            }

            stretch *= squash;
            float feet = source.sprite != null ? source.sprite.bounds.min.y : 0f;
            var scale = new Vector3(1f - stretch, 1f + stretch, 1f);
            // Scale and tilt around the feet so the enemy stays planted on the floor.
            Quaternion rotation = Quaternion.Euler(0f, 0f, tilt);
            Vector3 pivot = new Vector3(0f, feet, 0f);
            view.transform.localRotation = rotation;
            view.transform.localScale = scale;
            view.transform.localPosition = (Vector3)offset + pivot - rotation * Vector3.Scale(scale, pivot);
            view.color = color;
        }
    }
}
