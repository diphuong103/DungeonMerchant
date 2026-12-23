using System;
using UnityEngine;
using DungeonMerchant.World;

namespace DungeonMerchant.Player
{
    [DisallowMultipleComponent]
    public sealed class SpriteEffectRunner : MonoBehaviour
    {
        private enum Mode { OneShot, Phased, Fade, Travel }
        private Mode mode;
        private SpriteRenderer sr;
        private Transform followTarget, owner;
        private bool following, owned;
        private Vector3 followOffset;
        private Vector3 travelStart;
        private Sprite[] startFrames, loopFrames, endFrames;
        private float startFps, loopFps, endFps, elapsed, phaseElapsed, expiresAt, fadeDuration;
        private int phase;
        private Color fadeColor = Color.white;
        private Func<float> remaining;
        private SkillLightEmitter skillLight;
        public uint Lease { get; private set; }
        public Transform Owner { get => owner; set { owner = value; owned = value != null; } }
        private void Awake() { sr = GetComponent<SpriteRenderer>(); }
        internal void ResetForLease(Vector3 position, int layer, int order, float angle, bool flip)
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            if (skillLight != null) skillLight.enabled = false;
            sr.sprite = null;
            Lease++;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
            transform.localScale = Vector3.one;
            sr.color = Color.white; sr.flipX = flip; sr.sortingLayerID = layer; sr.sortingOrder = order;
            owner = followTarget = null; owned = following = false; remaining = null;
            startFrames = loopFrames = endFrames = null;
            elapsed = phaseElapsed = 0f; phase = 0;
            fadeColor = Color.white;
        }
        public void SetSprite(Sprite sprite) { sr.sprite = sprite; }
        public void SetWidth(float width)
        {
            if (width > 0f && sr.sprite != null) transform.localScale = Vector3.one * (width / sr.sprite.bounds.size.x);
        }
        public void InitializeOneShot(Sprite[] frames, float fps, Transform follow, Vector3 offset)
        {
            mode = Mode.OneShot; startFrames = frames; startFps = Mathf.Max(1f, fps);
            followTarget = follow; following = follow != null; followOffset = offset;
            elapsed = 0f; if (frames != null && frames.Length > 0) sr.sprite = frames[0];
            BeginLight();
        }
        public void InitializeTravel(Sprite[] frames, float fps, Transform target, float duration, Vector3 offset)
        {
            mode = Mode.Travel; startFrames = frames; startFps = Mathf.Max(1f, fps);
            followTarget = target; following = target != null; followOffset = offset;
            travelStart = transform.position; fadeDuration = Mathf.Max(0.01f, duration); elapsed = 0f;
            if (frames != null && frames.Length > 0) sr.sprite = frames[0];
            BeginLight();
        }
        // Duration includes the start phase, so the aura ends with its gameplay buff.
        public void InitializePhased(Sprite[] start, float sFps, Sprite[] loop, float lFps, Sprite[] end,
            float eFps, float duration, Transform follow, Vector3 offset)
        {
            mode = Mode.Phased; startFrames = start; loopFrames = loop; endFrames = end;
            startFps = Mathf.Max(1f, sFps); loopFps = Mathf.Max(1f, lFps); endFps = Mathf.Max(1f, eFps);
            followTarget = follow; following = follow != null; followOffset = offset;
            phase = start != null && start.Length > 0 ? 0 : 1;
            elapsed = phaseElapsed = 0f; expiresAt = Time.time + Mathf.Max(0.01f, duration);
            var first = phase == 0 ? start : loop;
            if (first != null && first.Length > 0) sr.sprite = first[0];
            BeginLight();
        }
        public void BindRemaining(Func<float> getRemaining) { remaining = getRemaining; }
        public void Refresh(float duration)
        {
            expiresAt = Time.time + Mathf.Max(0f, duration);
            if ((mode == Mode.Fade || phase == 2) && loopFrames != null && loopFrames.Length > 0)
            { mode = Mode.Phased; phase = 1; phaseElapsed = 0f; sr.color = Color.white; }
        }
        private void BeginLight() { skillLight = SkillLightEmitter.Attach(sr); }
        public void InitializeFade(float duration) => InitializeFade(duration, Color.white, true);
        /// <summary>Fades from <paramref name="color"/> to transparent; afterimages pass light=false to stay cheap.</summary>
        public void InitializeFade(float duration, Color color, bool light)
        {
            mode = Mode.Fade; fadeDuration = Mathf.Max(0.01f, duration); elapsed = 0f; fadeColor = color;
            sr.color = color;
            if (light && (skillLight == null || !skillLight.enabled)) BeginLight();
        }
        public void Stop(bool playEnd = true)
        {
            remaining = null;
            if (playEnd && mode == Mode.Phased && phase != 2)
            {
                phase = 2; phaseElapsed = 0f;
                if (endFrames == null || endFrames.Length == 0) InitializeFade(0.15f);
            }
            else SkillVfxLibrary.Return(this);
        }
        private void Update()
        {
            if ((owned && owner == null) || (following && followTarget == null)) { Stop(false); return; }
            if (following && mode != Mode.Travel) transform.position = followTarget.position + followOffset;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            elapsed += dt;
            if (mode == Mode.Travel)
            {
                if (!following || startFrames == null || startFrames.Length == 0) { Stop(false); return; }
                float u = Mathf.Clamp01(elapsed / fadeDuration);
                Vector3 end = followTarget.position + followOffset;
                Vector3 previous = transform.position;
                transform.position = Vector3.Lerp(travelStart, end, u * u * (3f - 2f * u)) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * 0.16f);
                Vector3 direction = transform.position - previous;
                if (direction.sqrMagnitude > 0.00001f) transform.rotation = Quaternion.Euler(0f,0f,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
                sr.sprite = startFrames[Mathf.FloorToInt(elapsed * startFps) % startFrames.Length];
                sr.color = new Color(1f,1f,1f,Mathf.Clamp01((1f-u)*5f));
                if (u >= 1f) Stop(false);
                return;
            }
            if (mode == Mode.Fade)
            {
                sr.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, fadeColor.a * Mathf.Clamp01(1f - elapsed / fadeDuration));
                if (elapsed >= fadeDuration) Stop(false);
                return;
            }
            if (mode == Mode.OneShot)
            {
                int index = Mathf.FloorToInt(elapsed * startFps);
                if (startFrames == null || index >= startFrames.Length) { Stop(false); return; }
                sr.sprite = startFrames[index]; return;
            }
            phaseElapsed += dt;
            if (phase != 2 && (remaining != null ? remaining() <= 0f : Time.time >= expiresAt))
            { Stop(); if (mode == Mode.Fade || !gameObject.activeSelf) return; }
            if (phase == 0 && phaseElapsed >= startFrames.Length / startFps)
            { phaseElapsed -= startFrames.Length / startFps; phase = 1; }
            Sprite[] frames = phase == 0 ? startFrames : phase == 1 ? loopFrames : endFrames;
            float fps = phase == 0 ? startFps : phase == 1 ? loopFps : endFps;
            if (frames == null || frames.Length == 0) { Stop(false); return; }
            int frame = Mathf.FloorToInt(phaseElapsed * fps);
            if (phase == 2 && frame >= frames.Length) { Stop(false); return; }
            sr.sprite = frames[phase == 1 ? frame % frames.Length : Mathf.Min(frame, frames.Length - 1)];
        }
        private void OnDestroy() { SkillVfxLibrary.Forget(this); }
    }
}
