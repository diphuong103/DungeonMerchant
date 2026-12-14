using System;
using UnityEngine;
using UnityEngine.Audio;

namespace DungeonMerchant.Core
{
    [CreateAssetMenu(menuName = "Dungeon Merchant/Audio/Catalog")]
    public sealed class AudioCatalog : ScriptableObject
    {
        [Serializable] public sealed class MusicEntry { public string id; public AudioClip clip; }
        [Serializable] public sealed class CueEntry
        {
            public string id;
            public AudioClip clip;
            public bool ui;
            [Range(0, 1)] public float volume = 0.7f;
            [Min(0)] public float cooldown = 0.05f;
        }
        public AudioMixer mixer;
        public AudioMixerGroup music, sfx, ui;
        public MusicEntry[] tracks = Array.Empty<MusicEntry>();
        public CueEntry[] cues = Array.Empty<CueEntry>();
        [Range(1, 32)] public int maxVoices = 12;
        [Min(0)] public float crossfade = 1.5f;
        [Min(0)] public float regionDebounce = 0.6f;
        public MusicEntry Track(string id) => Array.Find(tracks, entry => entry.id == id);
        public CueEntry Cue(string id) => Array.Find(cues, entry => entry.id == id);
    }
}
