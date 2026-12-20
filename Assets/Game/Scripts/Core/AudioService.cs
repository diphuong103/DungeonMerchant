using System.Collections.Generic;
using DungeonMerchant.Enemies;
using DungeonMerchant.Levels;
using FourSeasonsWorld;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DungeonMerchant.Core
{
    /// <summary>Single persistent music/cue owner. All sources route through the authored mixer.</summary>
    public sealed class AudioService : MonoBehaviour
    {
        public static AudioService Instance { get; private set; }
        private AudioCatalog catalog;
        private AudioSource[] music, voices;
        private readonly Dictionary<string, float> lastCue = new Dictionary<string, float>();
        private int destination;
        private float fadeStarted;
        private float[] fadeFrom = new float[2];
        private string currentTrack, candidate;
        private float candidateSince;
        private Transform player;
        private EnemyBrain level2Boss;
        private bool level2BossSearched;
        private bool focused = true;
        public int VoiceCount => voices != null ? voices.Length : 0;
        public string CurrentTrack => currentTrack;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession() { Instance = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            GameSettingsService.Initialize();
            GameSettingsService.ApplyStartupDisplay();
            if (Instance != null) return;
            new GameObject("Game Services - Audio and Settings").AddComponent<AudioService>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            catalog = Resources.Load<AudioCatalog>("GameAudioCatalog");
            if (catalog == null) { Debug.LogError("Missing GameAudioCatalog asset."); enabled = false; return; }
            music = new[] { Source(catalog.music), Source(catalog.music) };
            foreach (var source in music) { source.loop = true; source.volume = 0; }
            voices = new AudioSource[Mathf.Clamp(catalog.maxVoices, 1, 32)];
            for (int i = 0; i < voices.Length; i++) voices[i] = Source(catalog.sfx);
            GameSettingsService.Changed += ApplyVolumes;
            SceneManager.sceneLoaded += SceneLoaded;
        }

        private void Start() { ApplyVolumes(); }

        private AudioSource Source(UnityEngine.Audio.AudioMixerGroup group)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false; source.spatialBlend = 0f; source.outputAudioMixerGroup = group;
            return source;
        }

        private void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            player = null;
            candidate = null;
            level2Boss = null;
            level2BossSearched = false;
            // Keep an existing fade across scene changes; do not restart identical music.
        }

        private void ApplyVolumes()
        {
            if (catalog == null || catalog.mixer == null) return;
            var data = GameSettingsService.Current;
            catalog.mixer.SetFloat("MasterVolume", Decibels(data.master));
            catalog.mixer.SetFloat("MusicVolume", Decibels(data.music));
            catalog.mixer.SetFloat("SfxVolume", Decibels(data.sfx));
            catalog.mixer.SetFloat("UiVolume", Decibels(data.ui));
            bool mute = data.muteUnfocused && !focused;
            if (music != null) foreach (var source in music) source.mute = mute;
            if (voices != null) foreach (var source in voices) source.mute = mute;
        }

        public static float Decibels(float volume) => volume <= 0.0001f ? -80f : Mathf.Log10(volume) * 20f;
        private void OnApplicationFocus(bool hasFocus) { focused = hasFocus; ApplyVolumes(); }

        private void Update()
        {
            GameSettingsService.Tick();
            if (catalog == null || music == null) return;
            PlayButtonClick();
            string desired = DesiredTrack();
            if (desired != candidate) { candidate = desired; candidateSince = Time.unscaledTime; }
            if (currentTrack != desired && Time.unscaledTime - candidateSince >= catalog.regionDebounce) PlayMusic(desired);
            float t = catalog.crossfade <= 0 ? 1f : Mathf.Clamp01((Time.unscaledTime - fadeStarted) / catalog.crossfade);
            for (int i = 0; i < music.Length; i++)
            {
                music[i].volume = Mathf.Lerp(fadeFrom[i], i == destination ? 1f : 0f, t);
                if (t >= 1f && i != destination && music[i].isPlaying) music[i].Stop();
            }
        }

        private string DesiredTrack()
        {
            if (SceneManager.GetActiveScene().name == "Level01_Crypt")
            {
                var run = CryptLevelController.Instance;
                return run != null && run.CurrentZone == 5 && !run.Victory ? "CryptBoss" : "Crypt";
            }
            if (player == null)
            {
                var go = GameObject.FindGameObjectWithTag("Player");
                if (go != null) player = go.transform;
            }
            if (SceneManager.GetActiveScene().name == "level2_v2") return Level2Track();
            if (player == null || SeasonalDiscoveryProgress.InSafeHub(player.position)) return "Hub";
            string region = SeasonalDiscoveryProgress.RegionAt(player.position);
            return catalog.Track(region) != null ? region : "Hub";
        }

        private string Level2Track()
        {
            if (!level2BossSearched)
            {
                level2BossSearched = true;
                foreach (var enemy in FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (enemy.IsBoss) { level2Boss = enemy; break; }
            }
            if (player == null || level2Boss == null || level2Boss.IsDead) return "Level2";
            // Leave the fight at a longer distance than it starts, so the music does not flip at the edge.
            float range = currentTrack == "Level2Boss" ? 20f : 14f;
            return Vector2.Distance(player.position, level2Boss.transform.position) <= range ? "Level2Boss" : "Level2";
        }

        public void PlayMusic(string id)
        {
            if (id == currentTrack || catalog == null) return;
            var entry = catalog.Track(id);
            if (entry == null || entry.clip == null) return;
            destination = 1 - destination;
            for (int i = 0; i < music.Length; i++) fadeFrom[i] = music[i].volume;
            music[destination].clip = entry.clip;
            music[destination].Play();
            currentTrack = id;
            fadeStarted = Time.unscaledTime;
        }

        /// <summary>Plays an authored cue. False only when no clip exists, so callers can use a fallback.</summary>
        public static bool Cue(string id, float strength = 1f)
        {
            if (Instance == null || Instance.catalog == null) return false;
            var cue = Instance.catalog.Cue(id);
            if (cue == null || cue.clip == null) return false;
            Instance.PlayCue(id, strength); // May stay silent while the cue is cooling down.
            return true;
        }

        // Most buttons are built at runtime, so clicks are detected here instead of on every button.
        private readonly List<RaycastResult> clickHits = new List<RaycastResult>();
        private void PlayButtonClick()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame || EventSystem.current == null) return;
            var pointer = new PointerEventData(EventSystem.current) { position = mouse.position.ReadValue() };
            EventSystem.current.RaycastAll(pointer, clickHits);
            if (clickHits.Count == 0) return;
            var button = clickHits[0].gameObject.GetComponentInParent<Button>();
            if (button != null && button.IsInteractable()) Cue("ui");
        }

        public bool PlayCue(string id, float strength = 1f)
        {
            if (catalog == null || voices == null) return false;
            var cue = catalog.Cue(id);
            if (cue == null || cue.clip == null) return false;
            if (lastCue.TryGetValue(id, out float previous) && Time.unscaledTime - previous < cue.cooldown) return false;
            foreach (var source in voices)
            {
                if (source.isPlaying) continue;
                source.outputAudioMixerGroup = cue.ui ? catalog.ui : catalog.sfx;
                source.clip = cue.clip; source.volume = cue.volume * Mathf.Clamp01(strength);
                source.Play(); lastCue[id] = Time.unscaledTime;
                return true;
            }
            return false;
        }

        public bool PlayFallback(AudioClip clip, float volume, string id)
        {
            if (clip == null || voices == null) return false;
            if (lastCue.TryGetValue(id, out float previous) && Time.unscaledTime - previous < .08f) return false;
            foreach (var source in voices)
            {
                if (source.isPlaying) continue;
                source.outputAudioMixerGroup = catalog.sfx; source.clip = clip; source.volume = Mathf.Clamp01(volume);
                source.Play(); lastCue[id] = Time.unscaledTime; return true;
            }
            return false;
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            GameSettingsService.Changed -= ApplyVolumes;
            SceneManager.sceneLoaded -= SceneLoaded;
            Instance = null;
        }
    }
}
