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
        private string defaultGameOverMessage, defaultRetryLabel;
        private System.Action retryOverride, beforeReturn;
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
            EnsureStayButton();
            SetButtonLabel(gameOverPanel, "Retry", RetryButtonLabel);
            SetButtonLabel(gameOverPanel, "Return", HomeButtonLabel);
            SetButtonLabel(victoryPanel, "Return", HomeButtonLabel);
            var gameOverMessage = FindText(gameOverPanel, "Message");
            if (gameOverMessage != null) defaultGameOverMessage = gameOverMessage.text;
            var retryLabel = RetryLabel();
            if (retryLabel != null) defaultRetryLabel = retryLabel.text;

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
                    HandleCancel();
        }

        /// <summary>
        /// Esc inside a dungeon (never jumps straight to settings):
        /// settings opened from the pause menu -> back to the pause menu;
        /// settings opened from the HUD button (game running) -> just close it;
        /// pause menu -> resume; nothing open -> pause menu.
        /// </summary>
        public void HandleCancel()
        {
            if (resultShown) return;
            if (settingsPanel != null && settingsPanel.activeSelf)
            {
                if (Time.timeScale <= 0f) ReturnToPause();
                else settingsPanel.SetActive(false);
            }
            else if (pausePanel != null && pausePanel.activeSelf) ResumeGame();
            else PauseGame();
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
            Time.timeScale = 0f; // the pause menu always pauses, wherever settings was opened from
        }

        public void GiveUp() => ShowGameOver(defaultGameOverMessage);

        private void HandlePlayerDied()
        {
            // Levels with a checkpoint revive the player themselves; the crypt shows its own summary after the fall.
            if (FindFirstObjectByType<DungeonMerchant.Levels.Level2CheckpointRespawn>() != null) return;
            if (DungeonMerchant.Levels.CryptLevelController.Instance != null) return;
            StartCoroutine(ShowGameOverAfter(1.2f, "Bạn đã gục ngã trong hầm ngục."));
        }

        private System.Collections.IEnumerator ShowGameOverAfter(float delay, string message)
        {
            yield return new WaitForSecondsRealtime(delay);
            ShowGameOver(message);
        }

        public void ShowGameOver(string message) => ShowGameOver(message, null, null, null);

        /// <summary>
        /// Game-over panel. A level that keeps the run going (checkpoints) passes <paramref name="retry"/>:
        /// the first button then runs it instead of reloading, under <paramref name="retryLabel"/>.
        /// <paramref name="leaving"/> runs before "Về trang chủ" (e.g. revive so the save is not left dead).
        /// </summary>
        public void ShowGameOver(string message, string retryLabel, System.Action retry, System.Action leaving)
        {
            if (resultShown) return;
            resultShown = true;
            retryOverride = retry; beforeReturn = leaving;
            var label = RetryLabel();
            if (label != null) label.text = string.IsNullOrEmpty(retryLabel) ? defaultRetryLabel : retryLabel;
            var text = FindText(gameOverPanel, "Message");
            if (text != null && !string.IsNullOrEmpty(message))
            {
                text.text = message;
                // Room for a run summary under the headline.
                text.enableAutoSizing = true; text.fontSizeMin = 18f; text.fontSizeMax = 28f;
                var rect = text.rectTransform;
                if (rect.sizeDelta.y < 160f) { rect.sizeDelta = new Vector2(rect.sizeDelta.x, 170f); rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, 92f); }
            }
            if (playerHealth != null) playerHealth.enabled = false;
            var controller = FindFirstObjectByType<TopDownCharacterController>();
            if (controller != null) controller.enabled = false;
            SetPanels(false, false, true, false);
            Time.timeScale = 0f;
        }

        public void RestartLevel()
        {
            if (retryOverride != null)
            {
                var retry = retryOverride; retryOverride = null; beforeReturn = null;
                CloseResult();
                retry();
                return;
            }
            if (DungeonMerchant.Levels.CryptLevelController.Instance != null)
            { DungeonMerchant.Levels.CryptLevelController.Instance.Retry(); return; }
            if (!PlayerSaveAgent.SaveBeforeTransition()) return;
            Time.timeScale = 1f;
            DungeonMerchant.Core.SceneLoader.Load(SceneManager.GetActiveScene().buildIndex);
        }

        public void ReturnToVillage()
        {
            if (beforeReturn != null)
            {
                var leaving = beforeReturn; beforeReturn = null; retryOverride = null;
                if (playerHealth != null) playerHealth.enabled = true;
                leaving();
            }
            if (DungeonMerchant.Levels.CryptLevelController.Instance != null)
            { DungeonMerchant.Levels.CryptLevelController.Instance.ReturnToHub(); return; }
            float previousTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            if (!Cainos.PixelArtTopDown_Basic.WorldMapProgress.ReturnToVillage())
                Time.timeScale = previousTimeScale;
        }

        public void CompleteAndReturnToVillage()
        {
            // The crypt already saved its clear and sent the quest events when the boss fell.
            if (DungeonMerchant.Levels.CryptLevelController.Instance != null) { ReturnToVillage(); return; }
            // Level 2 leaves through its north exit, which records the clear, quests and save itself.
            var level2Exit = FindFirstObjectByType<DungeonMerchant.Levels.Level2NorthDungeonEntrance>();
            if (level2Exit != null)
            {
                Time.timeScale = 1f;
                if (!level2Exit.CompleteDungeon()) Time.timeScale = 0f;
                return;
            }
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

            Instance.ShowVictory("Boss đã bị đánh bại.", string.IsNullOrWhiteSpace(rewardName)
                ? "Hầm ngục đã được khai thông."
                : "Chiến lợi phẩm: " + rewardName.Replace("PF_", string.Empty).Replace('_', ' '), false);
        }

        /// <summary>Shows the victory panel. With allowStay the player may close it and keep looting.</summary>
        public void ShowVictory(string message, string rewards, bool allowStay)
        {
            if (resultShown) return;
            resultShown = true;
            if (playerHealth != null) playerHealth.enabled = false;
            var controller = FindFirstObjectByType<TopDownCharacterController>();
            if (controller != null) controller.enabled = false;
            var headline = FindText(victoryPanel, "Message");
            if (headline != null && !string.IsNullOrEmpty(message)) headline.text = message;
            if (rewardListText != null)
            {
                rewardListText.text = rewards ?? string.Empty;
                rewardListText.enableAutoSizing = true; rewardListText.fontSizeMin = 18f; rewardListText.fontSizeMax = 28f;
            }
            if (stayButton != null) stayButton.SetActive(allowStay);
            if (returnButton != null)
            {
                var rect = (RectTransform)returnButton.transform;
                rect.anchoredPosition = new Vector2(allowStay ? 180f : 0f, rect.anchoredPosition.y);
            }

            SetPanels(false, false, false, true);
            Time.timeScale = 0f;
        }

        /// <summary>Closes the victory panel and hands control back so the player can collect the loot.</summary>
        public void StayInDungeon()
        {
            if (victoryPanel == null || !victoryPanel.activeSelf) return;
            CloseResult();
        }

        private void CloseResult()
        {
            resultShown = false;
            SetPanels(false, false, false, false);
            if (playerHealth != null) playerHealth.enabled = true;
            var controller = FindFirstObjectByType<TopDownCharacterController>();
            if (controller != null) controller.enabled = true;
            Time.timeScale = 1f;
        }

        private TMP_Text RetryLabel()
        {
            if (gameOverPanel == null) return null;
            foreach (var child in gameOverPanel.GetComponentsInChildren<Transform>(true))
                if (child.name == "Retry") return child.GetComponentInChildren<TMP_Text>(true);
            return null;
        }

        private GameObject stayButton, returnButton;
        private void EnsureStayButton()
        {
            if (victoryPanel == null) return;
            foreach (var child in victoryPanel.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == "Return") returnButton = child.gameObject;
                if (child.name == "Stay") stayButton = child.gameObject;
            }
            if (returnButton == null) return;
            if (stayButton == null)
            {
                // Built from the Return button so it shares the hub button skin.
                stayButton = Instantiate(returnButton, returnButton.transform.parent);
                stayButton.name = "Stay";
                var button = stayButton.GetComponent<Button>();
                if (button != null) button.onClick = new Button.ButtonClickedEvent();
                var rect = (RectTransform)stayButton.transform;
                rect.anchoredPosition = new Vector2(-180f, ((RectTransform)returnButton.transform).anchoredPosition.y);
            }
            SetButtonLabel(victoryPanel, "Stay", StayButtonLabel);
            var stay = stayButton.GetComponent<Button>();
            if (stay != null) stay.onClick.AddListener(StayInDungeon);
            stayButton.SetActive(false);
        }

        // Result panels: "home" goes back to the village hub; victory may also return to the dungeon map.
        private const string HomeButtonLabel = "VỀ TRANG CHỦ";
        private const string RetryButtonLabel = "CHƠI LẠI";
        private const string StayButtonLabel = "QUAY LẠI MAP";

        private static void SetButtonLabel(GameObject panel, string buttonName, string text)
        {
            if (panel == null) return;
            foreach (var child in panel.GetComponentsInChildren<Transform>(true))
            {
                if (child.name != buttonName) continue;
                var label = child.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = text;
                return;
            }
        }

        private static TMP_Text FindText(GameObject panel, string name)
        {
            if (panel == null) return null;
            foreach (var child in panel.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child.GetComponent<TMP_Text>();
            return null;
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
