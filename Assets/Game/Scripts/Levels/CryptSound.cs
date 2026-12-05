using System.Collections.Generic;
using UnityEngine;

namespace DungeonMerchant.Levels
{
    // Compact original synthesized cues, independent of external audio files or network services.
    public sealed class CryptSound : MonoBehaviour
    {
        private AudioSource source, ambience;
        private readonly Dictionary<int, AudioClip> clips = new Dictionary<int, AudioClip>();
        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>(); source.spatialBlend = 0f; source.volume = 0.2f;
            ambience = gameObject.AddComponent<AudioSource>(); ambience.loop = true; ambience.volume = 0.035f;
            ambience.clip = Tone(65, 4f); ambience.Play();
        }
        public void Cue(string id, bool strong)
        {
            int key = 0; foreach (char c in id) key = (key * 31 + c) & 0x7fff;
            int pitch = 140 + key % 350;
            if (id == "victory") pitch = 660;
            source.PlayOneShot(Tone(pitch, strong ? 0.65f : 0.3f), strong ? 1f : 0.65f);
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
        private void Update()
        {
            bool paused = Time.timeScale <= 0f;
            var run=CryptLevelController.Instance;
            if(run!=null) ambience.pitch=run.CurrentZone==5 && !run.Victory ? 1.45f : run.CombatActive ? 1.2f : .9f;
            if (paused && ambience.isPlaying) ambience.Pause();
            else if (!paused && !ambience.isPlaying) ambience.UnPause();
        }
        private void OnDestroy() { foreach (var clip in clips.Values) if (clip != null) Destroy(clip); }
    }
}
