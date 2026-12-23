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
    // [TÌM] âm thanh | audiomixer
    // [TIM] am thanh | audiomixer
    // [BC-AUDIO] Dịch vụ âm thanh: 1 AudioSource nhạc nền + nhóm AudioSource hiệu ứng, đi qua AudioMixer (Master/Music/SFX/UI).
    /// <summary>Single persistent music/cue owner. All sources route through the authored mixer.</summary>
    public sealed class AudioService : MonoBehaviour
    {
        // [TÌM] singleton
        // [TIM] singleton
        // [BC-PATTERN] Singleton: một AudioService duy nhất tồn tại xuyên scene (DontDestroyOnLoad), gọi qua AudioService.Cue().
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
        // Mô tả: Số kênh AudioSource dùng cho hiệu ứng âm thanh (SFX).
        public int VoiceCount => voices != null ? voices.Length : 0;
        // Mô tả: Id bản nhạc nền đang phát.
        public string CurrentTrack => currentTrack;

        // Mô tả: Reset singleton khi vào Play (hỗ trợ tắt Domain Reload).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession() { Instance = null; }

        // Mô tả: Tự chạy trước khi nạp scene đầu: khởi tạo cài đặt, áp dụng độ phân giải/màn hình,
        //   rồi tạo GameObject dịch vụ âm thanh nếu chưa có.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            GameSettingsService.Initialize();
            GameSettingsService.ApplyStartupDisplay();
            if (Instance != null) return;
            new GameObject("Game Services - Audio and Settings").AddComponent<AudioService>();
        }

        // Mô tả: Singleton tồn tại qua các scene: nạp AudioCatalog từ Resources, tạo 2 nguồn nhạc (để crossfade)
        //   và nhiều nguồn SFX; đăng ký sự kiện đổi cài đặt và nạp scene.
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

        // Mô tả: Áp dụng âm lượng theo cài đặt lúc khởi động.
        private void Start() { ApplyVolumes(); }

        // Mô tả: Tạo một AudioSource 2D (không 3D, không tự phát) gắn vào nhóm mixer cho trước.
        private AudioSource Source(UnityEngine.Audio.AudioMixerGroup group)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false; source.spatialBlend = 0f; source.outputAudioMixerGroup = group;
            return source;
        }

        // Mô tả: Khi đổi scene: xóa cache người chơi, bản nhạc ứng viên và boss màn 2 để tìm lại.
        private void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            player = null;
            candidate = null;
            level2Boss = null;
            level2BossSearched = false;
            // Keep an existing fade across scene changes; do not restart identical music.
        }

        // Mô tả: Đặt âm lượng Master/Music/Sfx/UI vào AudioMixer theo decibel;
        //   tắt tiếng khi cửa sổ mất focus nếu người chơi bật tùy chọn đó.
        private void ApplyVolumes()
        {
            if (catalog == null || catalog.mixer == null) return;
            var data = GameSettingsService.Current;
            // [TÌM] chỉnh âm lượng
            // [TIM] chinh am luong
            // [BC-AUDIO][BC-SAVE] Âm lượng từ Cài đặt -> AudioMixer (đổi 0..1 sang decibel).
            catalog.mixer.SetFloat("MasterVolume", Decibels(data.master));
            catalog.mixer.SetFloat("MusicVolume", Decibels(data.music));
            catalog.mixer.SetFloat("SfxVolume", Decibels(data.sfx));
            catalog.mixer.SetFloat("UiVolume", Decibels(data.ui));
            bool mute = data.muteUnfocused && !focused;
            if (music != null) foreach (var source in music) source.mute = mute;
            if (voices != null) foreach (var source in voices) source.mute = mute;
        }

        // Mô tả: Đổi âm lượng 0..1 sang decibel (20·log10); gần 0 thì trả -80 dB (tắt).
        public static float Decibels(float volume) => volume <= 0.0001f ? -80f : Mathf.Log10(volume) * 20f;
        // Mô tả: Ghi nhận cửa sổ game có/không focus và áp dụng lại âm lượng.
        private void OnApplicationFocus(bool hasFocus) { focused = hasFocus; ApplyVolumes(); }

        // Mô tả: Mỗi khung hình: cập nhật cài đặt, phát tiếng click khi bấm nút UI,
        //   chọn bản nhạc theo vị trí (đợi regionDebounce giây để tránh đổi liên tục) và crossfade giữa 2 nguồn nhạc.
        private void Update()
        {
            GameSettingsService.Tick();
            if (catalog == null || music == null) return;
            PlayButtonClick();
            // [TÌM] đổi nhạc theo khu vực
            // [TIM] doi nhac theo khu vuc
            // [BC-AUDIO] Nhạc theo khu vực: người chơi sang miền khác -> đổi nhạc sau một khoảng chờ (debounce) để tránh đổi liên tục.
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

        // Mô tả: Chọn bản nhạc phù hợp: màn 1 Hầm Mộ → 'Crypt' hoặc 'CryptBoss' khi ở khu boss (zone 5);
        //   màn 2 → Level2Track; ngoài trời → 'Hub' ở vùng an toàn, nếu không thì nhạc theo vùng mùa.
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

        // Mô tả: Nhạc màn 2: tìm boss một lần, người chơi trong 14 đơn vị quanh boss còn sống → 'Level2Boss'
        //   (đã phát thì giữ tới 20 đơn vị để tránh nhấp nháy), ngược lại 'Level2'.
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

        // [TÌM] phát nhạc nền
        // [TIM] phat nhac nen
        // [BC-AUDIO] Đổi nhạc nền (Sảnh, Xuân/Hạ/Thu/Đông, Hầm mộ, Boss).
        // Mô tả: Chuyển sang bản nhạc mới bằng crossfade: phát clip trên nguồn còn lại và ghi thời điểm bắt đầu fade.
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

        // [TÌM] phát âm thanh hiệu ứng | sfx
        // [TIM] phat am thanh hieu ung | sfx
        // [BC-AUDIO] Phát hiệu ứng âm thanh theo id (vd "attack", "hurt", "enemy-death"); chọn ngẫu nhiên biến thể + lệch cao độ cho đỡ lặp.
        // Mô tả: Hàm tĩnh phát hiệu ứng âm thanh theo id (vd 'pickup', 'hit').
        //   Trả true nếu id có clip, kể cả khi đang hồi chiêu nên không kêu.
        /// <summary>Plays an authored cue. False only when no clip exists, so callers can use a fallback.</summary>
        public static bool Cue(string id, float strength = 1f)
        {
            if (Instance == null || Instance.catalog == null) return false;
            var cue = Instance.catalog.Cue(id);
            if (cue == null || cue.PickClip() == null) return false;
            Instance.PlayCue(id, strength); // May stay silent while the cue is cooling down.
            return true;
        }

        // Most buttons are built at runtime, so clicks are detected here instead of on every button.
        private readonly List<RaycastResult> clickHits = new List<RaycastResult>();
        // Mô tả: Khi click chuột trái trúng một Button UI đang bấm được thì phát âm 'ui'.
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

        // Mô tả: Phát một cue: kiểm tra thời gian hồi của cue, tìm nguồn SFX đang rảnh,
        //   chọn nhóm mixer UI/SFX, chỉnh cao độ ngẫu nhiên (pitchJitter) và âm lượng theo strength.
        public bool PlayCue(string id, float strength = 1f)
        {
            if (catalog == null || voices == null) return false;
            var cue = catalog.Cue(id);
            AudioClip clip = cue != null ? cue.PickClip() : null;
            if (clip == null) return false;
            if (lastCue.TryGetValue(id, out float previous) && Time.unscaledTime - previous < cue.cooldown) return false;
            foreach (var source in voices)
            {
                if (source.isPlaying) continue;
                source.outputAudioMixerGroup = cue.ui ? catalog.ui : catalog.sfx;
                source.pitch = cue.pitch + (cue.pitchJitter > 0f ? UnityEngine.Random.Range(-cue.pitchJitter, cue.pitchJitter) : 0f);
                source.clip = clip; source.volume = cue.volume * Mathf.Clamp01(strength);
                source.Play(); lastCue[id] = Time.unscaledTime;
                return true;
            }
            return false;
        }

        // Mô tả: Phát clip dự phòng (không có trong catalog) trên nguồn SFX rảnh, chống lặp trong 0.08 giây theo id.
        public bool PlayFallback(AudioClip clip, float volume, string id)
        {
            if (clip == null || voices == null) return false;
            if (lastCue.TryGetValue(id, out float previous) && Time.unscaledTime - previous < .08f) return false;
            foreach (var source in voices)
            {
                if (source.isPlaying) continue;
                source.outputAudioMixerGroup = catalog.sfx; source.pitch = 1f; source.clip = clip; source.volume = Mathf.Clamp01(volume);
                source.Play(); lastCue[id] = Time.unscaledTime; return true;
            }
            return false;
        }

        // Mô tả: Hủy đăng ký sự kiện và xóa singleton.
        private void OnDestroy()
        {
            if (Instance != this) return;
            GameSettingsService.Changed -= ApplyVolumes;
            SceneManager.sceneLoaded -= SceneLoaded;
            Instance = null;
        }
    }
}
