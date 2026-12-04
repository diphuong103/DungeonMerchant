using System;
using UnityEngine;

namespace DungeonMerchant.Player
{
    [Serializable]
    public sealed class SkillVfxClip
    {
        public Sprite[] frames = Array.Empty<Sprite>();
        public float fps = 24f;
        public float width = 1f;
        public int orderOffset = 2;
        public Vector2 offset;
        public bool IsValid => frames != null && frames.Length > 0 && Array.TrueForAll(frames, f => f != null);
    }

    [Serializable]
    public sealed class SkillPresentationProfile
    {
        public string spellId;
        public Sprite[] characterFrames = Array.Empty<Sprite>();
        public float characterFps = 13f;
        public int releaseFrame = 4;
        [Tooltip("Use original effect playback, including native scale, tint and projectile orientation. Character timing still uses this profile.")]
        public bool useOriginalVfx;
        public Material characterMaterial;
        public Vector2 projectileOriginOffset;
        public bool impactOnExpire;
        public SkillVfxClip cast, projectile, alternateProjectile, impact, auraStart, auraLoop, auraEnd, ground;
        public SkillVfxClip soulReturn;
        public SkillVfxClip centerBurst;
        public bool strongImpact;
        public bool IsValid => characterFrames != null && characterFrames.Length > releaseFrame && releaseFrame >= 0
            && characterFps > 0f && Array.TrueForAll(characterFrames, f => f != null);
        public void Impact(Vector3 position, SpriteRenderer reference, Transform owner)
        {
            SkillVfxLibrary.SpawnClip(impact, position, reference, owner);
            if (owner != null && soulReturn != null && soulReturn.IsValid)
            {
                var wisp = SkillVfxLibrary.SpawnClip(soulReturn, position, reference, owner);
                wisp.InitializeTravel(soulReturn.frames, soulReturn.fps, owner, 0.45f, new Vector3(0f,-0.1f));
            }
            if (Camera.main != null && Camera.main.TryGetComponent(out Cainos.PixelArtTopDown_Basic.DungeonCameraController camera))
                camera.RequestSkillShake(strongImpact);
        }
    }

    [CreateAssetMenu(menuName = "Dungeon Merchant/Skills/Presentation Catalog")]
    public sealed class SkillPresentationCatalog : ScriptableObject
    {
        public SkillPresentationProfile[] profiles = Array.Empty<SkillPresentationProfile>();
        private static SkillPresentationCatalog current;
        public static SkillPresentationCatalog Current => current != null ? current : current = Resources.Load<SkillPresentationCatalog>("SkillPresentationCatalog");
        public SkillPresentationProfile Find(string id)
        {
            foreach (var p in profiles) if (p != null && p.spellId == id && p.IsValid) return p;
            return null;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { current = null; }
    }
}
