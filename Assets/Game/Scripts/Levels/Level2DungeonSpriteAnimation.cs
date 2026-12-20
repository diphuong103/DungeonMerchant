using System;
using UnityEngine;

namespace DungeonMerchant.Levels
{
    /// <summary>Small sprite-sheet player for the supplied dungeon environment strips.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class Level2DungeonSpriteAnimation : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames = Array.Empty<Sprite>();
        [SerializeField, Min(1f)] private float framesPerSecond = 8f;
        [SerializeField] private bool loop = true;
        [SerializeField] private bool playOnEnable = true;

        private SpriteRenderer spriteRenderer;
        private float elapsed;
        private bool playing;
        public event Action Completed;

        private void Awake() => spriteRenderer = GetComponent<SpriteRenderer>();

        private void OnEnable()
        {
            if (playOnEnable) Play();
            else if (frames != null && frames.Length > 0 && spriteRenderer != null)
                spriteRenderer.sprite = frames[0];
        }

        public void Play()
        {
            if (frames == null || frames.Length == 0) return;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            elapsed = 0f;
            playing = true;
            spriteRenderer.sprite = frames[0];
        }

        private void Update()
        {
            if (!playing || frames == null || frames.Length == 0) return;
            elapsed += Time.deltaTime;
            int frame = Mathf.FloorToInt(elapsed * framesPerSecond);
            if (loop)
            {
                spriteRenderer.sprite = frames[frame % frames.Length];
                return;
            }

            if (frame >= frames.Length)
            {
                spriteRenderer.sprite = frames[frames.Length - 1];
                playing = false;
                Completed?.Invoke();
                return;
            }
            spriteRenderer.sprite = frames[frame];
        }
    }
}
