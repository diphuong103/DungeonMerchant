using System.Collections.Generic;
using UnityEngine;

namespace DungeonMerchant.World
{
    // Uses the crypt's sprite darkness mask, including for unlit projectile sprites.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public sealed class SkillLightEmitter : MonoBehaviour
    {
        private static readonly HashSet<SkillLightEmitter> active = new HashSet<SkillLightEmitter>();
        internal static IEnumerable<SkillLightEmitter> Active => active;
        private SpriteRenderer source;
        private bool projectile;
        private Vector2 trailEnd;
        private Color tint;
        public Vector2 Position => source != null ? (Vector2)source.bounds.center : (Vector2)transform.position;
        public Vector2 TrailEnd => Position + Vector2.ClampMagnitude(trailEnd - Position, 1.5f);
        public Color Tint => tint;
        public bool IsProjectile => projectile;
        public float Intensity => source != null && source.enabled && source.sprite != null
            ? 0.88f * source.color.a * (DungeonMerchant.Core.GameSettingsService.EffectsLevel == 0 ? .45f : DungeonMerchant.Core.GameSettingsService.EffectsLevel == 1 ? .7f : 1f) : 0f;
        public float Radius => source == null ? 1f : projectile
            ? Mathf.Clamp(1f + source.bounds.extents.magnitude * 0.25f, 1.1f, 1.7f)
            : Mathf.Clamp(0.6f + Mathf.Max(source.bounds.extents.x, source.bounds.extents.y) * 0.7f, 0.85f, 4f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { active.Clear(); }

        public static SkillLightEmitter Attach(SpriteRenderer visual, bool movingProjectile = false)
        {
            if (visual == null) return null;
            var emitter = visual.GetComponent<SkillLightEmitter>();
            if (emitter == null) emitter = visual.gameObject.AddComponent<SkillLightEmitter>();
            emitter.source = visual;
            emitter.projectile = movingProjectile;
            string name = visual.sprite != null ? visual.sprite.name.ToLowerInvariant() : "";
            emitter.tint = name.Contains("fire") || name.Contains("flame") ? new Color(1f, 0.86f, 0.69f)
                : name.Contains("shadow") || name.Contains("violet") || name.Contains("soul") ? new Color(0.88f, 0.84f, 1f)
                : name.Contains("ice") || name.Contains("frost") || name.Contains("cyan") ? new Color(0.79f, 0.94f, 1f)
                : new Color(0.94f, 0.97f, 1f);
            emitter.trailEnd = emitter.Position;
            emitter.enabled = !name.Contains("dust");
            return emitter;
        }

        private void OnEnable() { active.Add(this); trailEnd = Position; }
        private void OnDisable() { active.Remove(this); }
        private void LateUpdate()
        {
            Vector2 head = Position;
            // A short moving capsule reveals the flight path without leaving the map lit behind it.
            trailEnd = Vector2.Lerp(trailEnd, head, 1f - Mathf.Exp(-Time.deltaTime / 0.08f));
            trailEnd = head + Vector2.ClampMagnitude(trailEnd - head, 1.5f);
        }
    }
}
