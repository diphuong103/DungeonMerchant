using UnityEngine;

namespace DungeonMerchant.Player
{
    // Project the sword trails onto the ground plane. The empty centre keeps the body readable;
    // separate halves put the far trail behind the player and the near trail in front of the feet.
    public static class SwordSkillVfx
    {
        public const float RotationDuration = 0.32f;
        private const int FrameCount = 16;
        private static Sprite[] backFrames, frontFrames;

        public static SpriteEffectRunner SpawnWhirlwind(SpriteRenderer reference, Transform owner,
            float radius, float duration, Vector2 facing, bool front)
        {
            EnsureFrames();
            var source = front ? frontFrames : backFrames;
            var frames = new Sprite[FrameCount];
            int phase = Mathf.RoundToInt(-Mathf.Atan2(facing.y, facing.x) / (Mathf.PI * 2f) * FrameCount);
            for (int i = 0; i < FrameCount; i++) frames[i] = source[(i + phase + FrameCount) % FrameCount];
            var offset = new Vector3(0f, -0.35f);
            var runner = SkillVfxLibrary.Rent(owner.position + offset, reference != null ? reference.sortingLayerID : 0,
                SkillVfxLibrary.SortingOrder(reference) + (front ? 1 : -1));
            runner.Owner = owner;
            float fps = FrameCount / RotationDuration;
            runner.InitializePhased(null, fps, frames, fps, null, fps, duration, owner, offset);
            runner.SetWidth(radius * 2f);
            return runner;
        }

        private static void EnsureFrames()
        {
            if (frontFrames != null && frontFrames[0] != null) return;
            backFrames = new Sprite[FrameCount]; frontFrames = new Sprite[FrameCount];
            const int width = 128, height = 64;
            for (int frame = 0; frame < FrameCount; frame++)
            {
                var back = new Color32[width * height]; var front = new Color32[width * height];
                float head = -frame * Mathf.PI * 2f / FrameCount;
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float px = (x + 0.5f - width * 0.5f) / (width * 0.5f);
                    float py = (y + 0.5f - height * 0.5f) / (height * 0.5f);
                    float r = Mathf.Sqrt(px * px + py * py);
                    if (r < 0.82f || r > 0.98f) continue;
                    float angle = Mathf.Atan2(py, px);
                    float trail = Mathf.Repeat(angle - head, Mathf.PI);
                    if (trail > 1.9f) continue;
                    float taper = 1f - trail / 1.9f;
                    if (Mathf.Abs(r - 0.90f) > 0.07f * taper) continue;
                    bool silver = Mathf.Repeat(angle - head, Mathf.PI * 2f) > Mathf.PI;
                    Color c = silver ? new Color(0.83f, 0.95f, 1f) : new Color(1f, 0.65f, 0.25f);
                    if (Mathf.Abs(r - 0.90f) < 0.018f * taper) c = Color.Lerp(c, Color.white, 0.75f);
                    c.a = taper * 0.85f;
                    (py < 0f ? front : back)[y * width + x] = c;
                }
                backFrames[frame] = CreateFrame(back, width, height, "Sword Whirlwind Back " + frame);
                frontFrames[frame] = CreateFrame(front, width, height, "Sword Whirlwind Front " + frame);
            }
        }

        private static Sprite CreateFrame(Color32[] pixels, int width, int height, string name)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixels32(pixels); texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 64f,
                0, SpriteMeshType.FullRect);
            sprite.name = name; sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
