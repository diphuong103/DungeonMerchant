using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonMerchant.Core
{
    // [TÌM] thông báo trên màn hình
    // [TIM] thong bao tren man hinh
    // [BC-UI][BC-EVENT] Thông báo nổi (toast): gameplay gọi hàm báo tin, ToastUI lắng nghe event Raised để hiển thị.
    /// <summary>
    /// Decoupled channel for short player-facing messages ("Túi đầy", save warnings).
    /// Gameplay raises messages; UI (ToastUI) listens. Repeats of the same text are
    /// suppressed for a short window so per-frame callers cannot spam the screen.
    /// </summary>
    public static class GameNotifications
    {
        public const float RepeatWindowSeconds = 2f;

        public static event Action<string> Raised;

        private static readonly Dictionary<string, float> lastShownAt = new Dictionary<string, float>();

        // Mô tả: Unity tự gọi khi bắt đầu chạy game (kể cả khi tắt Domain Reload): xóa người nghe cũ và lịch sử thông báo của lần chạy trước.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            Raised = null;
            lastShownAt.Clear();
        }

        // Mô tả: Phát một thông báo ngắn lên màn hình (vd "Túi đầy").
        //   Bỏ qua chuỗi rỗng và chuỗi trùng đã hiện trong vòng 2 giây để code gọi mỗi frame không làm spam màn hình.
        //   Trả về true nếu thông báo thực sự được phát (event Raised -> ToastUI hiển thị).
        /// <summary>Shows a message unless the same text was shown within the repeat window.</summary>
        public static bool Raise(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return false;
            float now = Time.unscaledTime;
            if (lastShownAt.TryGetValue(message, out float shownAt) && now - shownAt < RepeatWindowSeconds)
                return false;
            lastShownAt[message] = now;
            Raised?.Invoke(message);
            return true;
        }
    }
}
