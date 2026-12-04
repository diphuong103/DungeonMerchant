#if UNITY_EDITOR
using UnityEngine;

namespace DungeonMerchant.Player
{
    // Mirrors the former allocate/play/destroy VFX path for an isolated benchmark.
    public sealed class SkillVfxBenchmarkEffect : MonoBehaviour
    {
        public Sprite[] frames;
        public float fps;
        private float elapsed;
        private SpriteRenderer view;
        private void Awake() { view = GetComponent<SpriteRenderer>(); }
        private void Update()
        {
            elapsed += Time.deltaTime;
            int frame = Mathf.FloorToInt(elapsed * fps);
            if (frame >= frames.Length) { Destroy(gameObject); return; }
            view.sprite = frames[frame];
        }
    }
}
#endif
