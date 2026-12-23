using System.Collections.Generic;
using UnityEngine;

namespace DungeonMerchant.Levels
{
    // Compact original synthesized cues, independent of external audio files or network services.
    public sealed class CryptSound : MonoBehaviour
    {
        private readonly Dictionary<int, AudioClip> clips = new Dictionary<int, AudioClip>();
        private void Awake()
        {
            // Music and source ownership live in AudioService; retain original cues until replacement clips are authored.
        }
        // Crypt events are named per enemy; the catalog only holds shared clips.
        private static string AuthoredCue(string id)
        {
            if (id == "victory") return id;
            if (id == "seal") return "pickup";
            if (id == "beam") return "enemy-cast";
            return id.Contains("warning") || id == "battle" || id == "ritual" ? "warning" : "enemy-swing";
        }
        public void Cue(string id, bool strong)
        {
            if (DungeonMerchant.Core.AudioService.Cue(AuthoredCue(id), strong ? 1f : .65f)) return;
            int key = 0; foreach (char c in id) key = (key * 31 + c) & 0x7fff;
            int pitch = 140 + key % 350;
            if (id == "victory") pitch = 660;
            var audio = DungeonMerchant.Core.AudioService.Instance;
            if (audio == null) return;
            audio.PlayFallback(Tone(pitch, strong ? 0.65f : 0.3f), strong ? .2f : .13f, id);
        }
        private AudioClip Tone(int pitch, float length)
        {
            int key = pitch * 100 + Mathf.RoundToInt(length * 10f);
            if (clips.TryGetValue(key, out var existing)) return existing;
            int count = Mathf.RoundToInt(22050 * length); var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / 22050f, envelope = Mathf.Sin(Mathf.PI * i / count);
                data[i] = Mathf.Sin(2f * Mathf.PI * pitch * t) * envelope * 0.4f;
            }
            var clip = AudioClip.Create("Crypt cue " + pitch, count, 1, 22050, false); clip.SetData(data, 0); clips[key] = clip; return clip;
        }
        private void OnDestroy() { foreach (var clip in clips.Values) if (clip != null) Destroy(clip); }
    }
}
