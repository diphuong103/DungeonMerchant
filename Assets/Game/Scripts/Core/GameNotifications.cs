using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonMerchant.Core
{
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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            Raised = null;
            lastShownAt.Clear();
        }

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
