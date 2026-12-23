using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonMerchant.Player
{
    public static class SkillVfxLibrary
    {
        private static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>(StringComparer.OrdinalIgnoreCase);
        private static readonly Stack<SpriteEffectRunner> pool = new Stack<SpriteEffectRunner>();
        private static readonly HashSet<SpriteEffectRunner> active = new HashSet<SpriteEffectRunner>();
        private static Transform root;
        public static int ActiveCount => active.Count;
        public static int PooledCount => pool.Count;
        public static int SortingOrder(SpriteRenderer reference)
        {
            if (reference == null) return 0;
            var group = reference.GetComponentInParent<SortingGroup>();
            return group != null ? group.sortingOrder : reference.sortingOrder;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { cache.Clear(); pool.Clear(); active.Clear(); root = null; }

        public static int CompareFrameNames(string a, string b)
        {
            int ai = a.LastIndexOf('_'), bi = b.LastIndexOf('_');
            if (ai >= 0 && bi >= 0 && string.Equals(a.Substring(0, ai), b.Substring(0, bi), StringComparison.Ordinal)
                && int.TryParse(a.Substring(ai + 1), out int an) && int.TryParse(b.Substring(bi + 1), out int bn))
                return an.CompareTo(bn);
            return string.CompareOrdinal(a, b);
        }
        public static Sprite[] GetFrames(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return Array.Empty<Sprite>();
            if (cache.TryGetValue(resourcePath, out Sprite[] frames)) return frames;
            Sprite[] loaded = Resources.LoadAll<Sprite>(resourcePath);
            Array.Sort(loaded, (a, b) => CompareFrameNames(a.name, b.name));
            cache[resourcePath] = loaded; return loaded;
        }
        internal static SpriteEffectRunner Rent(Vector3 position, int layer, int order, float angle = 0f, bool flip = false)
        {
            if (root == null) root = new GameObject("Skill VFX Pool").transform;
            SpriteEffectRunner runner = null;
            while (pool.Count > 0 && runner == null) runner = pool.Pop();
            if (runner == null)
            {
                GameObject go = new GameObject("Skill VFX", typeof(SpriteRenderer));
                go.transform.SetParent(root, false);
                runner = go.AddComponent<SpriteEffectRunner>();
            }
            runner.ResetForLease(position, layer, order, angle, flip);
            active.Add(runner); runner.gameObject.SetActive(true); return runner;
        }
        internal static void Return(SpriteEffectRunner runner)
        {
            if (!active.Remove(runner) || runner == null) return;
            runner.gameObject.SetActive(false);
            if (pool.Count < 128) pool.Push(runner);
            else UnityEngine.Object.Destroy(runner.gameObject);
        }
        internal static void Forget(SpriteEffectRunner runner) { active.Remove(runner); }
        public static void ReleaseOwned(Transform owner)
        {
            var copy = new List<SpriteEffectRunner>(active);
            foreach (var runner in copy) if (runner != null && runner.Owner == owner) runner.Stop(false);
        }
        public static SpriteEffectRunner SpawnClip(SkillVfxClip clip, Vector3 position, SpriteRenderer reference,
            Transform owner = null, Transform follow = null, float angle = 0f, float width = 0f, float duration = 0f)
        {
            if (clip == null || !clip.IsValid) return null;
            var runner = Rent(position + (Vector3)clip.offset, reference != null ? reference.sortingLayerID : 0,
                SortingOrder(reference) + clip.orderOffset, angle);
            if (duration > 0f) runner.InitializePhased(null, clip.fps, clip.frames, clip.fps, null, clip.fps, duration, follow, clip.offset);
            else runner.InitializeOneShot(clip.frames, clip.fps, follow, clip.offset);
            runner.Owner = owner; runner.SetWidth(width > 0f ? width : clip.width); return runner;
        }
        public static SpriteEffectRunner SpawnOneShot(string resourcePath, Vector3 position, float fps,
            int sortingLayerId, int sortingOrder, float angleDeg = 0f, bool flipX = false,
            Transform followTarget = null, Vector3 followOffset = default)
        {
            Sprite[] frames = GetFrames(resourcePath); if (frames.Length == 0) return null;
            var runner = Rent(followTarget != null ? followTarget.position + followOffset : position, sortingLayerId, sortingOrder, angleDeg, flipX);
            runner.InitializeOneShot(frames, fps, followTarget, followOffset); runner.Owner = followTarget; return runner;
        }
        public static SpriteEffectRunner SpawnPhasedAura(string startPath, float startFps, string loopPath,
            float loopFps, string endPath, float endFps, float loopDuration, Transform followTarget,
            Vector3 positionOrOffset, int sortingLayerId, int sortingOrder)
        {
            var start = GetFrames(startPath); var loop = GetFrames(loopPath); var end = GetFrames(endPath);
            if (start.Length == 0 && loop.Length == 0) return null;
            var runner = Rent(followTarget != null ? followTarget.position + positionOrOffset : positionOrOffset, sortingLayerId, sortingOrder);
            runner.InitializePhased(start, startFps, loop, loopFps, end, endFps, loopDuration, followTarget, followTarget != null ? positionOrOffset : Vector3.zero);
            runner.Owner = followTarget; return runner;
        }
        public static SpriteEffectRunner SpawnGhostFrame(string resourcePath, int frameIndex, Vector3 position,
            float lifetime, int sortingLayerId, int sortingOrder, bool flipX = false)
        {
            Sprite[] frames = GetFrames(resourcePath); if (frames.Length == 0) return null;
            var runner = Rent(position, sortingLayerId, sortingOrder, 0f, flipX);
            runner.SetSprite(frames[Mathf.Clamp(frameIndex, 0, frames.Length - 1)]); runner.InitializeFade(lifetime); return runner;
        }
        /// <summary>Unlit fading afterimage of a sprite, e.g. the trail behind a travelling sword wave.</summary>
        public static SpriteEffectRunner SpawnAfterimage(Sprite sprite, Vector3 position, float angleDeg, float scale,
            float lifetime, Color color, int sortingLayerId, int sortingOrder)
        {
            if (sprite == null) return null;
            var runner = Rent(position, sortingLayerId, sortingOrder, angleDeg);
            runner.SetSprite(sprite); runner.transform.localScale = Vector3.one * scale;
            runner.InitializeFade(lifetime, color, false); return runner;
        }
    }
}
