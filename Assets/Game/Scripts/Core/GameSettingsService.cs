using System;
using System.IO;
using UnityEngine;

namespace DungeonMerchant.Core
{
    [Serializable]
    public sealed class GameSettingsData
    {
        public int version = 1;
        public float master = 0.8f, music = 0.65f, sfx = 0.8f, ui = 0.7f;
        public bool muteUnfocused = true;
        public int width = 1280, height = 720;
        public bool fullscreen;
        public bool vsync = true;
        public int effects = 2;
        public bool screenShake = true;

        public void Validate()
        {
            if (version != 1 || width < 640 || height < 360 || width > 16384 || height > 16384 ||
                !ValidVolume(master) || !ValidVolume(music) || !ValidVolume(sfx) || !ValidVolume(ui) || effects < 0 || effects > 2)
                throw new InvalidDataException("Invalid settings values/version.");
        }
        private static bool ValidVolume(float value) => !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f && value <= 1f;
        public GameSettingsData Copy() => JsonUtility.FromJson<GameSettingsData>(JsonUtility.ToJson(this));
    }

    public static class GameSettingsService
    {
        private static GameSettingsData current;
        private static GameSettingsData displayBefore;
        private static float displayDeadline;
        public static event Action Changed;
        public static string LastError { get; private set; }
        public static GameSettingsData Current { get { Initialize(); return current.Copy(); } }
        public static int EffectsLevel { get { Initialize(); return current.effects; } }
        public static bool ScreenShakeEnabled { get { Initialize(); return current.screenShake; } }
        public static bool DisplayConfirmationPending => displayBefore != null;
        public static int DisplaySecondsLeft => Mathf.Max(0, Mathf.CeilToInt(displayDeadline - Time.realtimeSinceStartup));
        private static string SettingsPath
        {
            get
            {
#if UNITY_EDITOR
                string testDirectory = UnityEditor.SessionState.GetString("DungeonMerchant.FoundationTestDirectory", "");
                if (!string.IsNullOrEmpty(testDirectory)) return Path.Combine(testDirectory, "game-settings.v1.json");
#endif
                return Path.Combine(Application.persistentDataPath, "game-settings.v1.json");
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            current = null; displayBefore = null; Changed = null; LastError = null;
        }

        public static GameSettingsData Load(string path, out string error)
        {
            error = null;
            try
            {
                if (!File.Exists(path)) return new GameSettingsData();
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json) || !json.TrimStart().StartsWith("{")) throw new InvalidDataException("Invalid JSON.");
                var data = JsonUtility.FromJson<GameSettingsData>(json);
                if (data == null) throw new InvalidDataException("Empty settings.");
                data.Validate();
                return data;
            }
            catch (Exception e) { error = "Không đọc được thiết lập; đã dùng mặc định. " + e.Message; return new GameSettingsData(); }
        }

        public static bool Save(string path, GameSettingsData data, out string error)
        {
            error = null;
            try
            {
                data.Validate();
                string temporary = path + ".tmp";
                File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Replace(temporary, path, null); else File.Move(temporary, path);
                return true;
            }
            catch (Exception e) { error = "Không lưu được thiết lập: " + e.Message; return false; }
        }

        public static void Initialize()
        {
            if (current != null) return;
            current = Load(SettingsPath, out string error);
            LastError = error;
            if (error != null) Debug.LogWarning(error);
            // First launch: describe the window the game really opened with.
            if (!File.Exists(SettingsPath) && !Application.isEditor && Screen.width >= 640 && Screen.height >= 360)
            { current.width = Screen.width; current.height = Screen.height; current.fullscreen = Screen.fullScreen; }
            if (!File.Exists(SettingsPath))
                current.screenShake = PlayerPrefs.GetInt("DungeonMerchant.ScreenShake", 1) != 0;
        }

        public static bool Apply(GameSettingsData next, out string error)
        {
            Initialize();
            // A volume change must not persist a display mode that is still awaiting confirmation.
            var saved = next.Copy();
            if (displayBefore != null) { saved.width = displayBefore.width; saved.height = displayBefore.height; saved.fullscreen = displayBefore.fullscreen; }
            if (!Save(SettingsPath, saved, out error)) { LastError = error; return false; }
            current = next.Copy();
            QualitySettings.vSyncCount = current.vsync ? 1 : 0;
            LastError = null;
            Changed?.Invoke();
            return true;
        }

        public static bool PreviewDisplay(int width, int height, bool fullscreen, out string error)
        {
            Initialize();
            error = null;
            if (width < 640 || height < 360 || width > 16384 || height > 16384) { error = "Độ phân giải không hợp lệ."; return false; }
            if (displayBefore != null) RevertDisplay();
            displayBefore = current.Copy();
            current.width = width; current.height = height; current.fullscreen = fullscreen;
            displayDeadline = Time.realtimeSinceStartup + 15f;
            SetDisplay(current);
            Changed?.Invoke();
            return true;
        }

        public static bool ConfirmDisplay(out string error)
        {
            error = null;
            if (displayBefore == null) return true;
            if (!Save(SettingsPath, current, out error)) { LastError = error; RevertDisplay(); return false; }
            displayBefore = null;
            LastError = null;
            Changed?.Invoke();
            return true;
        }

        public static void RevertDisplay()
        {
            if (displayBefore == null) return;
            current.width = displayBefore.width; current.height = displayBefore.height; current.fullscreen = displayBefore.fullscreen;
            displayBefore = null;
            SetDisplay(current);
            Changed?.Invoke();
        }

        public static void Tick()
        {
            if (displayBefore != null && Time.realtimeSinceStartup >= displayDeadline) RevertDisplay();
        }

        public static void ApplyStartupDisplay()
        {
            Initialize();
            // Preserve the first-run window; only apply a resolution explicitly saved by the user.
            if (File.Exists(SettingsPath)) SetDisplay(current);
            QualitySettings.vSyncCount = current.vsync ? 1 : 0;
        }

        private static void SetDisplay(GameSettingsData data) => Screen.SetResolution(data.width, data.height,
            data.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
    }
}
