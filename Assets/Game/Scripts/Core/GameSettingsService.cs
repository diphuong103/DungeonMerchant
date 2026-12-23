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

        // Mô tả: Kiểm tra dữ liệu cài đặt hợp lệ (phiên bản, độ phân giải, âm lượng 0..1, mức hiệu ứng 0..2); sai thì ném lỗi.
        public void Validate()
        {
            if (version != 1 || width < 640 || height < 360 || width > 16384 || height > 16384 ||
                !ValidVolume(master) || !ValidVolume(music) || !ValidVolume(sfx) || !ValidVolume(ui) || effects < 0 || effects > 2)
                throw new InvalidDataException("Invalid settings values/version.");
        }
        // Mô tả: Âm lượng hợp lệ: là số thực bình thường trong khoảng 0..1.
        private static bool ValidVolume(float value) => !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f && value <= 1f;
        // Mô tả: Tạo bản sao độc lập của cài đặt (qua JSON) để sửa thử mà không ảnh hưởng bản đang dùng.
        public GameSettingsData Copy() => JsonUtility.FromJson<GameSettingsData>(JsonUtility.ToJson(this));
    }

    // [TÌM] lưu cài đặt
    // [TIM] luu cai dat
    // [BC-SAVE] Cài đặt (âm lượng, màn hình...) lưu riêng file game-settings.v1.json, dùng chung cho mọi save.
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
        // Mô tả: Đường dẫn file game-settings.v1.json trong persistentDataPath (khi chạy kiểm thử thì dùng thư mục tạm).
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

        // Mô tả: Unity tự gọi khi bắt đầu chạy game: xóa cài đặt đã nạp, người nghe sự kiện và lỗi của lần chạy trước.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            current = null; displayBefore = null; Changed = null; LastError = null;
        }

        // Mô tả: Đọc file cài đặt JSON và kiểm tra hợp lệ. Chưa có file thì trả mặc định; file lỗi thì trả mặc định kèm thông báo lỗi.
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

        // Mô tả: Ghi cài đặt an toàn: ghi ra file .tmp rồi File.Replace (hoặc Move) thay file chính để không bao giờ để lại file ghi dở.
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

        // Mô tả: Nạp cài đặt một lần. Lần đầu chạy bản build: lấy độ phân giải màn hình hiện tại; chuyển tùy chọn rung camera cũ từ PlayerPrefs.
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

        // Mô tả: Áp dụng và lưu cài đặt mới (âm lượng, vsync, hiệu ứng...). Độ phân giải đang chờ xác nhận thì vẫn lưu giá trị cũ.
        //   Phát sự kiện Changed để AudioService, camera... cập nhật.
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

        // Mô tả: Thử độ phân giải / chế độ toàn màn hình mới trong 15 giây; người chơi không xác nhận thì tự quay lại cài đặt cũ.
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

        // Mô tả: Người chơi xác nhận độ phân giải mới: lưu vào file; lưu lỗi thì quay lại độ phân giải cũ.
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

        // Mô tả: Hủy thử độ phân giải: trả về độ phân giải trước đó.
        public static void RevertDisplay()
        {
            if (displayBefore == null) return;
            current.width = displayBefore.width; current.height = displayBefore.height; current.fullscreen = displayBefore.fullscreen;
            displayBefore = null;
            SetDisplay(current);
            Changed?.Invoke();
        }

        // Mô tả: Gọi mỗi frame từ bảng cài đặt: hết 15 giây chờ xác nhận thì tự hoàn tác độ phân giải.
        public static void Tick()
        {
            if (displayBefore != null && Time.realtimeSinceStartup >= displayDeadline) RevertDisplay();
        }

        // Mô tả: Khi mở game: áp độ phân giải đã lưu (nếu có file cài đặt) và vsync.
        public static void ApplyStartupDisplay()
        {
            Initialize();
            // Preserve the first-run window; only apply a resolution explicitly saved by the user.
            if (File.Exists(SettingsPath)) SetDisplay(current);
            QualitySettings.vSyncCount = current.vsync ? 1 : 0;
        }

        // Mô tả: Đổi độ phân giải màn hình; toàn màn hình dùng chế độ FullScreenWindow, ngược lại là cửa sổ.
        private static void SetDisplay(GameSettingsData data) => Screen.SetResolution(data.width, data.height,
            data.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
    }
}
