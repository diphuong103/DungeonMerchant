using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DungeonMerchant.Player;
using Cainos.PixelArtTopDown_Basic;

namespace DungeonMerchant.UI
{
    /// <summary>Basic reusable pause, game-over, settings, and boss-victory overlay.</summary>
    [DisallowMultipleComponent]
    public sealed class DungeonOverlayUI : MonoBehaviour
    {
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private TMP_Text rewardListText;

        private bool resultShown;
        private PlayerHealth playerHealth;
        public static DungeonOverlayUI Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
            SkillEffectsSettings.Install(settingsPanel);
            Bind(pausePanel, "Continue", ResumeGame);
            Bind(pausePanel, "Settings", OpenSettings);
            Bind(pausePanel, "Exit", ReturnToVillage);
            Bind(settingsPanel, "Back", ReturnToPause);
            Bind(gameOverPanel, "Retry", RestartLevel);
            Bind(gameOverPanel, "Return", ReturnToVillage);
            Bind(victoryPanel, "Return", CompleteAndReturnToVillage);

            SetPanels(false, false, false, false);
            Time.timeScale = 1f;
            playerHealth = FindFirstObjectByType<PlayerHealth>();
            if (playerHealth != null) playerHealth.Died += HandlePlayerDied;
        }

        private void OnDestroy()
        {
            if (playerHealth != null) playerHealth.Died -= HandlePlayerDied;
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (resultShown) return;

            if (DungeonMerchant.Core.GameInputService.UIPressed("Pause"))
            {
                if (settingsPanel != null && settingsPanel.activeSelf)
                    ReturnToPause();
                else if (pausePanel != null && pausePanel.activeSelf)
                    ResumeGame();
                else
                    PauseGame();
            }

            if (!HubMenuHotkeys.IsActive && !DungeonMerchant.Player.PlayerGroundTargeting.EscapeConsumedThisFrame && DungeonMerchant.Core.GameInputService.UIPressed("Cancel"))
                if (Cainos.PixelArtTopDown_Basic.WorldMapScreen.Instance == null || !Cainos.PixelArtTopDown_Basic.WorldMapScreen.Instance.IsOpen)
                    PauseGame();
        }

        public void PauseGame()
        {
            if (resultShown) return;
            SetPanels(true, false, false, false);
            Time.timeScale = 0f;
        }

        public void ResumeGame()
        {
            if (resultShown) return;
            SetPanels(false, false, false, false);
            Time.timeScale = 1f;
        }

        public void OpenSettings()
        {
            if (resultShown) return;
            SetPanels(false, true, false, false);
            Time.timeScale = 0f;
        }

        public void ReturnToPause()
        {
            if (resultShown) return;
            SetPanels(true, false, false, false);
        }

        public void GiveUp() => ShowGameOver();

        private void HandlePlayerDied()
        {
            // Levels with a checkpoint revive the player themselves.
            if (FindFirstObjectByType<DungeonMerchant.Levels.Level2CheckpointRespawn>() == null) ShowGameOver();
        }

        private void ShowGameOver()
        {
            if (resultShown) return;
            resultShown = true;
            if (playerHealth != null) playerHealth.enabled = false;
            var controller = FindFirstObjectByType<TopDownCharacterController>();
            if (controller != null) controller.enabled = false;
            SetPanels(false, false, true, false);
            Time.timeScale = 0f;
        }

        public void RestartLevel()
        {
            if (DungeonMerchant.Levels.CryptLevelController.Instance != null)
            { DungeonMerchant.Levels.CryptLevelController.Instance.Retry(); return; }
            if (!PlayerSaveAgent.SaveBeforeTransition()) return;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ReturnToVillage()
        {
            if (DungeonMerchant.Levels.CryptLevelController.Instance != null)
            { DungeonMerchant.Levels.CryptLevelController.Instance.ReturnToHub(); return; }
            float previousTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            if (!Cainos.PixelArtTopDown_Basic.WorldMapProgress.ReturnToVillage())
                Time.timeScale = previousTimeScale;
        }

        public void CompleteAndReturnToVillage()
        {
            string dungeonId = Cainos.PixelArtTopDown_Basic.WorldMapProgress.GetCurrentDungeonId();
            string resolvedId = string.IsNullOrWhiteSpace(dungeonId) ? "crypt" : dungeonId;
            Cainos.PixelArtTopDown_Basic.WorldMapProgress.MarkDungeonCleared(resolvedId);
            PlayerQuestLog quests = FindFirstObjectByType<PlayerQuestLog>();
            if (quests != null)
            {
                quests.NotifyEvent("dungeon:clear:any");
                quests.NotifyEvent("dungeon:clear:" + resolvedId);
            }
            ReturnToVillage();
        }

        public static void NotifyBossDefeated(string rewardName = null)
        {
            // Level 2 ends at its exit portal, so the player can still collect loot first.
            if (FindFirstObjectByType<DungeonMerchant.Levels.Level2NorthDungeonEntrance>() != null) return;
            if (Instance == null)
            {
                Debug.LogWarning("Boss was defeated, but no DungeonOverlayUI is present in the scene.");
                return;
            }

            Instance.ShowVictory(rewardName);
        }

        private void ShowVictory(string rewardName)
        {
            if (resultShown) return;
            resultShown = true;
            if (playerHealth != null) playerHealth.enabled = false;
            var controller = FindFirstObjectByType<TopDownCharacterController>();
            if (controller != null) controller.enabled = false;
            if (rewardListText != null)
            {
                rewardListText.text = string.IsNullOrWhiteSpace(rewardName)
                    ? "Boss da bi danh bai. Ham mo da duoc khai thong."
                    : "Boss da bi danh bai!\n\nChien loi pham: " + rewardName.Replace("PF_", string.Empty).Replace('_', ' ');
            }

            SetPanels(false, false, false, true);
            Time.timeScale = 0f;
        }

        private void SetPanels(bool pause, bool settings, bool gameOver, bool victory)
        {
            if (pausePanel != null) pausePanel.SetActive(pause);
            if (settingsPanel != null) settingsPanel.SetActive(settings);
            if (gameOverPanel != null) gameOverPanel.SetActive(gameOver);
            if (victoryPanel != null) victoryPanel.SetActive(victory);
        }

        private static void Bind(GameObject panel, string buttonName, UnityEngine.Events.UnityAction action)
        {
            if (panel == null) return;
            var transforms = panel.GetComponentsInChildren<Transform>(true);
            foreach (var child in transforms)
            {
                if (child.name != buttonName) continue;
                var button = child.GetComponent<Button>();
                if (button != null) button.onClick.AddListener(action);
                return;
            }
        }
    }
}
