using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonMerchant.World
{
    public enum MapTimePreset { Day, Dusk }

    [CreateAssetMenu(menuName = "Dungeon Merchant/Map Ambience Profile")]
    public sealed class MapAmbienceProfile : ScriptableObject
    {
        public MapTimePreset preset;
        public Color ambientColor = Color.white;
        [Range(0f, 2f)] public float ambientIntensity = 1f;
        [Range(0f, 3f)] public float lampIntensity;
        [Range(0f, 3f)] public float forgeIntensity = 0.8f;
        [Range(0f, 1f)] public float contactShadowOpacity = 0.4f;
        public bool fireflies;
        public VolumeProfile postProcessing;
    }
}
