using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonMerchant.Player
{
    /// <summary>Loads, caches, and spawns pixel-art sprite animations for all 8 magic spells and 8 sword/bow skills.</summary>
    public static class SkillVfxLibrary
    {
        private static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>(StringComparer.OrdinalIgnoreCase);

        public static Sprite[] GetFrames(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;
            if (cache.TryGetValue(resourcePath, out Sprite[] frames))
                return frames;

            Sprite[] loaded = Resources.LoadAll<Sprite>(resourcePath);
            if (loaded != null && loaded.Length > 1)
                Array.Sort(loaded, (a, b) => string.CompareOrdinal(a.name, b.name));

            cache[resourcePath] = loaded;
            return loaded;
        }

        public static SpriteEffectRunner SpawnOneShot(
            string resourcePath,
            Vector3 position,
            float fps,
            int sortingLayerId,
            int sortingOrder,
            float angleDeg = 0f,
            bool flipX = false,
            Transform followTarget = null,
            Vector3 followOffset = default)
        {
            Sprite[] frames = GetFrames(resourcePath);
            if (frames == null || frames.Length == 0) return null;

            GameObject go = new GameObject("VFX_" + resourcePath);
            go.transform.position = followTarget != null ? followTarget.position + followOffset : position;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0];
            sr.flipX = flipX;
            sr.sortingLayerID = sortingLayerId;
            sr.sortingOrder = sortingOrder;

            SpriteEffectRunner runner = go.AddComponent<SpriteEffectRunner>();
            runner.InitializeOneShot(frames, fps, followTarget, followOffset);
            return runner;
        }

        public static SpriteEffectRunner SpawnPhasedAura(
            string startPath,
            float startFps,
            string loopPath,
            float loopFps,
            string endPath,
            float endFps,
            float loopDuration,
            Transform followTarget,
            Vector3 positionOrOffset,
            int sortingLayerId,
            int sortingOrder)
        {
            Sprite[] startFrames = GetFrames(startPath);
            Sprite[] loopFrames = GetFrames(loopPath);
            Sprite[] endFrames = GetFrames(endPath);
            if ((startFrames == null || startFrames.Length == 0) && (loopFrames == null || loopFrames.Length == 0))
                return null;

            GameObject go = new GameObject("VFX_Aura_" + (loopPath ?? startPath));
            go.transform.position = followTarget != null ? followTarget.position + positionOrOffset : positionOrOffset;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = (startFrames != null && startFrames.Length > 0) ? startFrames[0] : loopFrames[0];
            sr.sortingLayerID = sortingLayerId;
            sr.sortingOrder = sortingOrder;

            SpriteEffectRunner runner = go.AddComponent<SpriteEffectRunner>();
            runner.InitializePhased(startFrames, startFps, loopFrames, loopFps, endFrames, endFps, loopDuration, followTarget, positionOrOffset);
            return runner;
        }

        public static SpriteEffectRunner SpawnGhostFrame(
            string resourcePath,
            int frameIndex,
            Vector3 position,
            float lifetime,
            int sortingLayerId,
            int sortingOrder,
            bool flipX = false)
        {
            Sprite[] frames = GetFrames(resourcePath);
            if (frames == null || frames.Length == 0) return null;

            int idx = Mathf.Clamp(frameIndex, 0, frames.Length - 1);
            GameObject go = new GameObject("VFX_Ghost");
            go.transform.position = position;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = frames[idx];
            sr.flipX = flipX;
            sr.sortingLayerID = sortingLayerId;
            sr.sortingOrder = sortingOrder;

            SpriteEffectRunner runner = go.AddComponent<SpriteEffectRunner>();
            runner.InitializeFade(lifetime);
            return runner;
        }
    }

    /// <summary>Drives one-shot, phased (start->loop->end), or fade-out sprite VFX.</summary>
    [DisallowMultipleComponent]
    public sealed class SpriteEffectRunner : MonoBehaviour
    {
        private enum Mode { OneShot, Phased, Fade }

        private Mode mode;
        private SpriteRenderer sr;
        private Transform followTarget;
        private Vector3 followOffset;

        private Sprite[] startFrames;
        private float startFps;
        private Sprite[] loopFrames;
        private float loopFps;
        private Sprite[] endFrames;
        private float endFps;
        private float loopDuration;

        private int phase; // 0 = start, 1 = loop, 2 = end
        private float elapsed;
        private float fadeDuration;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
        }

        public void InitializeOneShot(Sprite[] frames, float fps, Transform follow, Vector3 offset)
        {
            mode = Mode.OneShot;
            startFrames = frames;
            startFps = Mathf.Max(1f, fps);
            followTarget = follow;
            followOffset = offset;
            elapsed = 0f;
        }

        public void InitializePhased(
            Sprite[] start, float sFps,
            Sprite[] loop, float lFps,
            Sprite[] end, float eFps,
            float duration, Transform follow, Vector3 offset)
        {
            mode = Mode.Phased;
            startFrames = start;
            startFps = Mathf.Max(1f, sFps);
            loopFrames = loop;
            loopFps = Mathf.Max(1f, lFps);
            endFrames = end;
            endFps = Mathf.Max(1f, eFps);
            loopDuration = Mathf.Max(0.1f, duration);
            followTarget = follow;
            followOffset = offset;
            phase = (startFrames != null && startFrames.Length > 0) ? 0 : 1;
            elapsed = 0f;
        }

        public void InitializeFade(float duration)
        {
            mode = Mode.Fade;
            fadeDuration = Mathf.Max(0.05f, duration);
            elapsed = 0f;
        }

        private void Update()
        {
            if (followTarget != null)
                transform.position = followTarget.position + followOffset;

            elapsed += Time.deltaTime;

            if (mode == Mode.Fade)
            {
                if (sr != null)
                {
                    Color c = sr.color;
                    c.a = Mathf.Clamp01(1f - elapsed / fadeDuration);
                    sr.color = c;
                }
                if (elapsed >= fadeDuration) Destroy(gameObject);
                return;
            }

            if (mode == Mode.OneShot)
            {
                if (startFrames == null || startFrames.Length == 0) { Destroy(gameObject); return; }
                int idx = Mathf.FloorToInt(elapsed * startFps);
                if (idx >= startFrames.Length) { Destroy(gameObject); return; }
                if (sr != null) sr.sprite = startFrames[idx];
                return;
            }

            // Phased: Start -> Loop -> End
            if (phase == 0)
            {
                int idx = Mathf.FloorToInt(elapsed * startFps);
                if (idx >= startFrames.Length)
                {
                    phase = (loopFrames != null && loopFrames.Length > 0) ? 1 : 2;
                    elapsed = 0f;
                }
                else if (sr != null) sr.sprite = startFrames[idx];
            }
            else if (phase == 1)
            {
                if (elapsed >= loopDuration)
                {
                    if (endFrames != null && endFrames.Length > 0)
                    {
                        phase = 2;
                        elapsed = 0f;
                    }
                    else
                    {
                        Destroy(gameObject);
                    }
                }
                else if (sr != null && loopFrames != null && loopFrames.Length > 0)
                {
                    int idx = Mathf.FloorToInt(elapsed * loopFps) % loopFrames.Length;
                    sr.sprite = loopFrames[idx];
                }
            }
            else
            {
                if (endFrames == null || endFrames.Length == 0) { Destroy(gameObject); return; }
                int idx = Mathf.FloorToInt(elapsed * endFps);
                if (idx >= endFrames.Length) { Destroy(gameObject); return; }
                if (sr != null) sr.sprite = endFrames[idx];
            }
        }
    }
}
