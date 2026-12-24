using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Cainos.PixelArtTopDown_Basic
{
    [DefaultExecutionOrder(-100)]
    public sealed class HubMenuHotkeys : MonoBehaviour, DungeonMerchant.Core.IWorldInputBlocker
    {
        public static HubMenuHotkeys Instance { get; private set; }
        public static bool IsActive => Instance != null && Instance.isActiveAndEnabled;
        /// <summary>Prefer <see cref="DungeonMerchant.Core.WorldInputGate.Blocked"/> in gameplay code.</summary>
        public static bool WorldInputBlocked => IsActive &&
            (HasServiceOverlayOpen() || Instance.HasOpenHubPanel(true));

        bool DungeonMerchant.Core.IWorldInputBlocker.BlocksWorldInput =>
            Instance == this && isActiveAndEnabled && (HasServiceOverlayOpen() || HasOpenHubPanel(true));

        private void OnEnable() => DungeonMerchant.Core.WorldInputGate.Register(this);
        private void OnDisable() => DungeonMerchant.Core.WorldInputGate.Unregister(this);

        [SerializeField] private GameObject inventoryPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject characterPanel;
        [SerializeField] private GameObject steleInteractionPanel;

        private void Awake()
        {
            Instance = this;
            DungeonMerchant.UI.SkillEffectsSettings.Install(settingsPanel);
            // [TÌM] đồng bộ HUD hầm ngục với Hub | [TIM] dong bo hud ham nguc voi hub
            // Dungeon overlay: same player panel + clickable navigation row as the Hub.
            if (GetComponent<DungeonMerchant.UI.DungeonOverlayUI>() != null && GetComponent<DungeonMerchant.UI.DungeonHudSync>() == null)
                gameObject.AddComponent<DungeonMerchant.UI.DungeonHudSync>();
            KeepNavigationIconInside("HUD - Top Navigation/Button - Inventory/Backpack Icon Body");
            SizeNavigationIcon("HUD - Top Navigation/Button - Settings/Settings Cog Center");
            BindCloseButton(inventoryPanel, CloseInventory);
            BindCloseButton(characterPanel, CloseCharacter);
            BindCloseButton(settingsPanel, CloseSettings);
            BindHudButton("Player Portrait", ToggleCharacter);
            // [TÌM] click avatar mở bảng nhân vật | [TIM] click avatar mo bang nhan vat
            BindHudButton(transform.Find("HUD - Player/Avatar Placeholder"), ToggleCharacter);
            BindHudButton("Button - Inventory", ToggleInventory);
            BindHudButton("Button - Settings", ToggleSettings);
            if (GetComponent<HubPlayerStatsUI>() == null)
                gameObject.AddComponent<HubPlayerStatsUI>();
            if (GetComponent<DungeonMerchant.UI.PlayerSkillBarUI>() == null)
                gameObject.AddComponent<DungeonMerchant.UI.PlayerSkillBarUI>();
            if (characterPanel != null && characterPanel.GetComponent<CharacterEquipmentPanelUI>() == null)
                characterPanel.AddComponent<CharacterEquipmentPanelUI>();
        }

        private static void BindCloseButton(GameObject panel, UnityAction close)
        {
            if (panel == null) return;
            Transform target = panel.transform.Find("Window Frame/Close Button");
            if (target == null) return;

            Button button = target.GetComponent<Button>();
            if (button == null) button = target.gameObject.AddComponent<Button>();
            Graphic graphic = target.GetComponent<Graphic>();
            if (graphic != null)
            {
                graphic.raycastTarget = true;
                button.targetGraphic = graphic;
            }
            button.onClick.RemoveListener(close);
            button.onClick.AddListener(close);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (KeyPressed(KeyCode.Escape))
            {
                HandleEscape();
                return;
            }

            if (HasServiceOverlayOpen()) return;

            if (KeyPressed(KeyCode.B))
                ToggleInventory();

            if (KeyPressed(KeyCode.Tab))
                ToggleCharacter();
        }

        private void HandleEscape()
        {
            if (DungeonMerchant.Player.PlayerGroundTargeting.EscapeConsumedThisFrame) return;
            // Dungeon big map (DungeonMinimap) closes before the pause menu opens.
            if (DungeonMerchant.UI.DungeonMinimap.CloseBigMap()) return;
            if (WorldMapScreen.Instance != null && WorldMapScreen.Instance.IsOpen)
            {
                WorldMapScreen.Instance.Close();
                return;
            }
            if (SteleServicePopupUI.Instance != null && SteleServicePopupUI.Instance.IsOpen)
            {
                SteleServicePopupUI.Instance.Close();
                return;
            }
            if (BlacksmithPopupUI.Instance != null && BlacksmithPopupUI.Instance.IsOpen)
            {
                BlacksmithPopupUI.Instance.Close();
                return;
            }

            // Hub panels are direct children of the canvas. Close the topmost
            // open panel first and consume this key press.
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child.gameObject != settingsPanel && child.name.StartsWith("Panel - ") &&
                    child.gameObject.activeInHierarchy)
                {
                    child.gameObject.SetActive(false);
                    return;
                }
            }

            // Inside a dungeon level Esc belongs to the pause menu (TẠM DỪNG), not the HUD settings.
            var dungeonOverlay = DungeonMerchant.UI.DungeonOverlayUI.Instance;
            // (In dungeons the HUD and the pause menu share the same "Panel - Settings".)
            if (dungeonOverlay != null && dungeonOverlay.isActiveAndEnabled)
            {
                dungeonOverlay.HandleCancel();
                return;
            }

            if (settingsPanel != null)
                settingsPanel.SetActive(!settingsPanel.activeSelf);
        }

        public bool BlocksSteleInteraction()
        {
            return HasServiceOverlayOpen() || HasOpenHubPanel(false);
        }

        private bool HasOpenHubPanel(bool includeSteleInteraction)
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);
                if ((includeSteleInteraction || child.gameObject != steleInteractionPanel) &&
                    child.name.StartsWith("Panel - ") &&
                    child.gameObject.activeInHierarchy)
                    return true;
            }
            return false;
        }

        private static bool HasServiceOverlayOpen()
        {
            return (WorldMapScreen.Instance != null && WorldMapScreen.Instance.IsOpen) ||
                (SteleServicePopupUI.Instance != null && SteleServicePopupUI.Instance.IsOpen) ||
                (BlacksmithPopupUI.Instance != null && BlacksmithPopupUI.Instance.IsOpen);
        }

        public void ToggleInventory()
        {
            TogglePanel(inventoryPanel, settingsPanel, characterPanel, steleInteractionPanel);
        }

        public void ToggleSettings()
        {
            TogglePanel(settingsPanel, inventoryPanel, characterPanel, steleInteractionPanel);
        }

        public void ToggleCharacter()
        {
            TogglePanel(characterPanel, inventoryPanel, settingsPanel, steleInteractionPanel);
        }

        public void CloseInventory()
        {
            if (inventoryPanel != null)
                inventoryPanel.SetActive(false);
        }

        public void CloseCharacter()
        {
            if (characterPanel != null)
                characterPanel.SetActive(false);
        }

        public void CloseSettings()
        {
            if (settingsPanel != null)
                settingsPanel.SetActive(false);
        }

        // Mô tả: Đưa icon túi đồ của nút "TÚI ĐỒ" (Hub) về trong khung nút, ngang hàng icon bánh răng của "CÀI ĐẶT".
        private void KeepNavigationIconInside(string path)
        {
            RectTransform icon = transform.Find(path) as RectTransform;
            if (icon == null || icon.anchoredPosition.x >= 0f) return;
            icon.anchoredPosition = new Vector2(16f, icon.anchoredPosition.y);
        }

        // Mô tả: Icon bánh răng của nút "CÀI ĐẶT" chỉ 10x10 (gần như không thấy): cho bằng icon túi đồ 24x24.
        private void SizeNavigationIcon(string path)
        {
            if (!(transform.Find(path) is RectTransform icon) || icon.sizeDelta.x >= 20f) return;
            icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0f, 1f);
            icon.anchoredPosition = new Vector2(16f, -17f);
            icon.sizeDelta = new Vector2(24f, 24f);
            if (icon.GetComponent<Image>() is Image image) image.preserveAspect = true;
        }

        private void BindHudButton(string objectName, UnityAction onClick) =>
            BindHudButton(FindDescendantByName(transform, objectName), onClick);

        // Mô tả: Biến target thành nút bấm được (thêm Button nếu thiếu, bật raycast) và gắn hành động click.
        private static void BindHudButton(Transform target, UnityAction onClick)
        {
            if (target == null) return;

            Button button = target.GetComponent<Button>();
            if (button == null) button = target.gameObject.AddComponent<Button>();
            Graphic graphic = target.GetComponent<Graphic>();
            if (graphic == null) graphic = target.GetComponentInChildren<Graphic>(true);
            if (graphic != null)
            {
                graphic.raycastTarget = true;
                button.targetGraphic = graphic;
            }
            button.onClick.RemoveListener(onClick);
            button.onClick.AddListener(onClick);
        }

        private static Transform FindDescendantByName(Transform root, string targetName)
        {
            if (root == null) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name == targetName) return child;
                Transform nested = FindDescendantByName(child, targetName);
                if (nested != null) return nested;
            }
            return null;
        }

        private static bool KeyPressed(KeyCode key)
        {
            return DungeonMerchant.Core.GameInputService.UIPressed(key == KeyCode.B ? "Inventory" : key == KeyCode.Tab ? "Character" : "Cancel");
        }

        private static void TogglePanel(GameObject panelToToggle, GameObject otherPanel, GameObject thirdPanel, GameObject fourthPanel)
        {
            if (panelToToggle == null)
                return;

            bool shouldOpen = !panelToToggle.activeSelf;
            if (otherPanel != null)
                otherPanel.SetActive(false);
            if (thirdPanel != null)
                thirdPanel.SetActive(false);
            if (fourthPanel != null)
                fourthPanel.SetActive(false);

            panelToToggle.SetActive(shouldOpen);
        }
    }
}
