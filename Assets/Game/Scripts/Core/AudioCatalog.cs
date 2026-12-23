using System;
using UnityEngine;
using UnityEngine.Audio;

namespace DungeonMerchant.Core
{
    // [TÌM] danh sách âm thanh
    // [TIM] danh sach am thanh
    // [BC-AUDIO][BC-DATA] Danh mục âm thanh (Resources/GameAudioCatalog.asset): nhạc nền theo khu vực + cue hiệu ứng (nhiều biến thể, cao độ ngẫu nhiên).
    [CreateAssetMenu(menuName = "Dungeon Merchant/Audio/Catalog")]
    public sealed class AudioCatalog : ScriptableObject
    {
        [Serializable] public sealed class MusicEntry { public string id; public AudioClip clip; }
        [Serializable] public sealed class CueEntry
        {
            public string id;
            public AudioClip clip;
            [Tooltip("Optional alternates picked at random with the main clip, so repeated hits do not sound identical.")]
            public AudioClip[] variations = Array.Empty<AudioClip>();
            public bool ui;
            [Range(0, 1)] public float volume = 0.7f;
            [Min(0)] public float cooldown = 0.05f;
            [Range(0.5f, 2f)] public float pitch = 1f;
            [Tooltip("Random +/- pitch offset applied per play.")]
            [Range(0f, 0.3f)] public float pitchJitter;

            // Mô tả: Chọn file âm thanh để phát cho một cue: nếu có nhiều biến thể (clip chính + variations) thì chọn ngẫu nhiên một file,
            //   để các đòn đánh liên tiếp không nghe giống hệt nhau. Không có biến thể thì trả về clip chính.
            public AudioClip PickClip()
            {
                int count = (clip != null ? 1 : 0) + (variations != null ? variations.Length : 0);
                if (count <= 1) return clip != null ? clip : (variations != null && variations.Length > 0 ? variations[0] : null);
                int index = UnityEngine.Random.Range(0, count);
                if (clip != null) { if (index == 0) return clip; index--; }
                return variations[index] != null ? variations[index] : clip;
            }
        }
        public AudioMixer mixer;
        public AudioMixerGroup music, sfx, ui;
        public MusicEntry[] tracks = Array.Empty<MusicEntry>();
        public CueEntry[] cues = Array.Empty<CueEntry>();
        [Range(1, 32)] public int maxVoices = 12;
        [Min(0)] public float crossfade = 1.5f;
        [Min(0)] public float regionDebounce = 0.6f;
        // Mô tả: Tìm bản nhạc nền theo id (vd "Hub", "Crypt"). Không có thì trả về null.
        public MusicEntry Track(string id) => Array.Find(tracks, entry => entry.id == id);
        // Mô tả: Tìm cấu hình hiệu ứng âm thanh theo id (vd "attack", "hurt"). Không có thì trả về null.
        public CueEntry Cue(string id) => Array.Find(cues, entry => entry.id == id);
    }
}
