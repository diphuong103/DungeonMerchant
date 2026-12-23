using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonMerchant.Core
{
    // [BC-SCENE][BC-SAVE] Rời phiên chơi (về trang chủ / thoát game): luôn lưu trước khi đổi scene.
    /// <summary>Leaving a play session: save first, then go to the title screen or close the game.</summary>
    public static class GameSessionFlow
    {
        public const string TitleScene = "Intro";

        /// <summary>
        /// Writes the character before leaving. Inside a dungeon run this goes through the run's
        /// departure (records a pending boss clear, restores HP/MP, saves), like returning to the village.
        /// Returns true when there is nothing to save.
        /// </summary>
        public static bool SaveBeforeLeaving()
        {
            var run = DungeonMerchant.Levels.CryptLevelController.Instance;
            if (run != null) return run.PrepareDeparture();
            var agent = Object.FindFirstObjectByType<PlayerSaveAgent>();
            return agent == null || agent.Save();
        }

        public static bool CanLoadTitle => Application.CanStreamedLevelBeLoaded(TitleScene);

        /// <summary>Loads the title (splash) screen. Call after <see cref="SaveBeforeLeaving"/>.</summary>
        public static void LoadTitle()
        {
            Time.timeScale = 1f;
            if (!SceneLoader.Load(TitleScene)) SceneManager.LoadScene(TitleScene);
        }

        public static void QuitApplication()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
