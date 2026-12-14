using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Cainos.PixelArtTopDown_Basic
{
    [DisallowMultipleComponent]
    public sealed class SteleInteractionController : MonoBehaviour
    {
        public static SteleInteractionController Instance { get; private set; }

        [SerializeField] private GameObject promptRoot;
        [SerializeField] private TMP_Text promptTitle;
        [SerializeField] private TMP_Text promptText;
        [SerializeField] private GameObject interactionPanel;
        [SerializeField] private TMP_Text interactionTitle;

        private readonly HashSet<SteleInteractable> nearbySteles = new HashSet<SteleInteractable>();
        private SteleInteractable[] allSteles = System.Array.Empty<SteleInteractable>();
        private Transform player;
        private SteleInteractable focusedStele;
        private Collider2D playerCollider;

        private void Awake()
        {
            Instance = this;
            LayoutInteractionPrompt();
            var playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.transform;
                playerCollider = playerObject.GetComponent<Collider2D>();
            }
            allSteles = FindObjectsByType<SteleInteractable>(FindObjectsSortMode.None);
            if (promptText != null)
                promptText.text = DungeonMerchant.Core.GameplayInput.InteractionLabel + " / CLICK ĐỂ TƯƠNG TÁC";
            if (promptRoot != null)
                promptRoot.SetActive(false);

            if (interactionPanel != null)
            {
                var closeButton = interactionPanel.transform.Find("Window Frame/Close Button");
                if (closeButton != null)
                {
                    var button = closeButton.GetComponent<Button>();
                    if (button == null)
                        button = closeButton.gameObject.AddComponent<Button>();
                    button.targetGraphic = closeButton.GetComponent<Graphic>();
                    button.onClick.AddListener(ClosePanel);
                }
            }
        }

        private void LayoutInteractionPrompt()
        {
            if (promptRoot == null) return;
            var rect = promptRoot.GetComponent<RectTransform>();
            if (rect == null) return;

            // Keep the prompt below the player HUD and clear of the central action bar.
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(32, -330);
            rect.sizeDelta = new Vector2(460, 112);
            LayoutPromptLabel(promptTitle, new Vector2(16, -12), new Vector2(-16, -38), 20);
            LayoutPromptLabel(promptText, new Vector2(16, -42), new Vector2(-16, -100), 18);
        }

        private static void LayoutPromptLabel(TMP_Text label, Vector2 topLeft, Vector2 bottomRight, float size)
        {
            if (label == null) return;
            var rect = label.rectTransform;
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(topLeft.x, bottomRight.y);
            rect.offsetMax = new Vector2(bottomRight.x, topLeft.y);
            label.fontSize = size;
            label.enableAutoSizing = true;
            label.fontSizeMin = 14;
            label.fontSizeMax = size;
            label.alignment = TextAlignmentOptions.TopLeft;
            label.textWrappingMode = TextWrappingModes.Normal;
        }

        private void Update()
        {
            if (SteleServicePopupUI.Instance != null && SteleServicePopupUI.Instance.IsOpen)
            {
                if (promptRoot != null && promptRoot.activeSelf)
                    promptRoot.SetActive(false);
                return;
            }

            if (BlacksmithPopupUI.Instance != null && BlacksmithPopupUI.Instance.IsOpen)
            {
                if (promptRoot != null && promptRoot.activeSelf)
                    promptRoot.SetActive(false);
                return;
            }

            if (WorldMapScreen.Instance != null && WorldMapScreen.Instance.IsOpen)
            {
                if (promptRoot != null && promptRoot.activeSelf)
                    promptRoot.SetActive(false);
                return;
            }

            if (HubMenuHotkeys.IsActive && HubMenuHotkeys.Instance.BlocksSteleInteraction())
            {
                if (promptRoot != null && promptRoot.activeSelf)
                    promptRoot.SetActive(false);
                return;
            }

            RefreshNearbySteles();
            focusedStele = FindClosestStele();
            bool canPrompt = focusedStele != null && (interactionPanel == null || !interactionPanel.activeSelf);
            if (promptRoot != null && promptRoot.activeSelf != canPrompt)
                promptRoot.SetActive(canPrompt);
            if (canPrompt)
            {
                if (promptTitle != null)
                    promptTitle.text = focusedStele.InteractionTitle;
                if (promptText != null)
                    promptText.text = DungeonMerchant.Core.GameplayInput.InteractionLabel + " / CLICK ĐỂ TƯƠNG TÁC\n" + focusedStele.InteractionHint;
            }

            if (DungeonMerchant.Core.GameplayInput.InteractionPressed)
            {
                if (interactionPanel != null && interactionPanel.activeSelf)
                    ClosePanel();
                else if (focusedStele != null)
                    OpenPanel(focusedStele);
            }

            if (DungeonMerchant.Core.GameInputService.Pressed("Attack") && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
                TryInteractAtPointer();
        }

        private void RefreshNearbySteles()
        {
            if (player == null)
            {
                var playerObject = GameObject.FindGameObjectWithTag("Player");
                if (playerObject != null)
                {
                    player = playerObject.transform;
                    playerCollider = playerObject.GetComponent<Collider2D>();
                }
            }

            nearbySteles.Clear();
            if (player == null)
                return;

            if (allSteles == null || allSteles.Length == 0)
                allSteles = FindObjectsByType<SteleInteractable>(FindObjectsSortMode.None);

            float playerPadding = playerCollider != null
                ? Mathf.Max(playerCollider.bounds.extents.x, playerCollider.bounds.extents.y)
                : 0f;

            foreach (var stele in allSteles)
            {
                if (stele == null || !stele.isActiveAndEnabled)
                    continue;

                var outline = stele.GetComponent<SteleProximityOutline>();
                var trigger = stele.GetComponent<CircleCollider2D>();
                float radius = trigger != null
                    ? Mathf.Max(trigger.bounds.extents.x, trigger.bounds.extents.y)
                    : outline != null ? outline.ProximityRadius : 2.1f;
                radius += playerPadding;
                Vector2 center = trigger != null ? trigger.bounds.center : (Vector2)stele.transform.position;
                Vector2 playerPosition = player.position;
                if ((playerPosition - center).sqrMagnitude <= radius * radius)
                    nearbySteles.Add(stele);
            }
        }

        public void TryInteract(SteleInteractable stele)
        {
            if (stele != null && nearbySteles.Contains(stele))
                OpenPanel(stele);
        }

        public void ClosePanel()
        {
            if (interactionPanel != null)
                interactionPanel.SetActive(false);
            if (SteleServicePopupUI.Instance != null)
                SteleServicePopupUI.Instance.Close();
        }

        private SteleInteractable FindClosestStele()
        {
            if (player == null)
                return null;

            SteleInteractable closest = null;
            float closestDistance = float.PositiveInfinity;
            foreach (var stele in nearbySteles)
            {
                if (stele == null || !stele.isActiveAndEnabled)
                    continue;

                float distance = (stele.transform.position - player.position).sqrMagnitude;
                if (distance < closestDistance)
                {
                    closest = stele;
                    closestDistance = distance;
                }
            }

            return closest;
        }

        private void TryInteractAtPointer()
        {
            var gameCamera = Camera.main;
            Vector2 pointerPosition = Input.mousePosition;
            if (gameCamera == null || !gameCamera.pixelRect.Contains(pointerPosition))
                return;

            Ray pointerRay = gameCamera.ScreenPointToRay(pointerPosition);
            var interactionPlane = new Plane(Vector3.forward, Vector3.zero);
            if (!interactionPlane.Raycast(pointerRay, out float distance))
                return;

            Vector2 point = pointerRay.GetPoint(distance);
            var hits = Physics2D.OverlapPointAll(point);
            foreach (var hit in hits)
            {
                if (hit == null || hit.isTrigger)
                    continue;

                var stele = hit.GetComponent<SteleInteractable>();
                if (stele == null || !nearbySteles.Contains(stele))
                    continue;

                OpenPanel(stele);
                return;
            }
        }

        private void OpenPanel(SteleInteractable stele)
        {
            if (stele != null && stele.OpensWorldMap && SteleServicePopupUI.Instance != null)
            {
                ClosePanel();
                SteleServicePopupUI.Instance.OpenFor("CỔNG DỊCH CHUYỂN");
                return;
            }

            if (stele != null && stele.OpensBlacksmith && SteleServicePopupUI.Instance != null)
            {
                ClosePanel();
                SteleServicePopupUI.Instance.OpenFor(stele.InteractionTitle);
                return;
            }

            if (stele != null && SteleServicePopupUI.Instance != null)
            {
                ClosePanel();
                SteleServicePopupUI.Instance.OpenFor(stele.InteractionTitle);
                return;
            }

            if (stele == null || interactionPanel == null)
                return;

            var canvasRoot = transform;
            for (int i = 0; i < canvasRoot.childCount; i++)
            {
                var sibling = canvasRoot.GetChild(i);
                if (sibling != interactionPanel.transform && sibling.name.StartsWith("Panel - "))
                    sibling.gameObject.SetActive(false);
            }

            if (interactionTitle != null)
                interactionTitle.text = stele.InteractionTitle;
            if (promptRoot != null)
                promptRoot.SetActive(false);

            interactionPanel.SetActive(true);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
