using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DungeonMerchant.UI
{
    /// <summary>Lightweight universal hover tooltip that displays item/spell names when hovering any UI icon.</summary>
    [DisallowMultipleComponent]
    public sealed class UIHoverTooltip : MonoBehaviour
    {
        private static UIHoverTooltip instance;

        private RectTransform panelRect;
        private Canvas rootCanvas;
        private TMP_Text label;
        private bool visible;

        public static void Show(string title, string subtitle = null)
        {
            if (string.IsNullOrEmpty(title))
            {
                Hide();
                return;
            }

            UIHoverTooltip tip = EnsureInstance();
            if (tip == null) return;
            tip.ShowInternal(title, subtitle);
        }

        public static void Hide()
        {
            if (instance != null)
                instance.HideInternal();
        }

        private static UIHoverTooltip EnsureInstance()
        {
            if (instance != null && instance.panelRect != null)
                return instance;

            // [TÌM] tooltip lúc hiện lúc không | canvas riêng cho tooltip
            // [TIM] tooltip luc hien luc khong | canvas rieng cho tooltip
            // Own overlay canvas: the "top" scene canvas can be the Scene Loader (order 32000, alpha 0 after a load),
            // which made the tooltip invisible whenever it was created there.
            Canvas targetCanvas = TooltipCanvas();
            if (targetCanvas == null) return null;

            Transform existing = targetCanvas.transform.Find("Runtime Hover Tooltip");
            if (existing != null)
            {
                instance = existing.GetComponent<UIHoverTooltip>();
                if (instance != null && instance.panelRect != null)
                    return instance;
                Destroy(existing.gameObject);
            }

            var go = new GameObject("Runtime Hover Tooltip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(UIHoverTooltip));
            go.transform.SetParent(targetCanvas.transform, false);
            instance = go.GetComponent<UIHoverTooltip>();
            instance.Build(targetCanvas);
            return instance;
        }

        private static Canvas tooltipCanvas;

        // Mô tả: Canvas riêng cho tooltip (Screen Space Overlay, nằm trên HUD và popup nhưng dưới màn hình tải),
        //   không chặn chuột, giữ qua các scene.
        private static Canvas TooltipCanvas()
        {
            if (tooltipCanvas != null) return tooltipCanvas;
            var go = new GameObject("Hover Tooltip Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            DontDestroyOnLoad(go);
            tooltipCanvas = go.GetComponent<Canvas>();
            tooltipCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            tooltipCanvas.sortingOrder = 30000;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return tooltipCanvas;
        }

        private void Build(Canvas canvas)
        {
            rootCanvas = canvas;
            panelRect = (RectTransform)transform;
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0f, 1f);
            panelRect.sizeDelta = new Vector2(220f, 44f);

            Image bg = GetComponent<Image>();
            bg.color = new Color(0.06f, 0.08f, 0.13f, 0.95f);
            bg.raycastTarget = false;

            Outline outline = gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.95f, 0.78f, 0.36f, 0.85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(transform, false);
            RectTransform tr = (RectTransform)textGo.transform;
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(10f, 6f);
            tr.offsetMax = new Vector2(-10f, -6f);

            label = textGo.GetComponent<TextMeshProUGUI>();
            label.fontSize = 15f;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;

            gameObject.SetActive(false);
            visible = false;
        }

        private void ShowInternal(string title, string subtitle)
        {
            if (label == null || panelRect == null) return;

            label.text = string.IsNullOrEmpty(subtitle)
                ? $"<b><color=#FFD266>{title}</color></b>"
                : $"<b><color=#FFD266>{title}</color></b>\n<size=12><color=#C8D4E6>{subtitle}</color></size>";

            Vector2 pref = label.GetPreferredValues(label.text, 340f, 120f);
            float w = Mathf.Clamp(pref.x + 24f, 90f, 360f);
            float h = Mathf.Clamp(pref.y + 14f, 32f, 120f);
            panelRect.sizeDelta = new Vector2(w, h);

            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            visible = true;
            UpdatePosition();
        }

        private void HideInternal()
        {
            visible = false;
            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!visible) return;
            UpdatePosition();
        }

        private void UpdatePosition()
        {
            if (rootCanvas == null || panelRect == null) return;
            RectTransform canvasRect = rootCanvas.transform as RectTransform;
            if (canvasRect == null) return;

            Camera cam = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, DungeonMerchant.Core.GameInputService.Pointer, cam, out Vector2 localPoint))
                return;

            Vector2 pos = localPoint + new Vector2(18f, -18f);
            Rect bounds = canvasRect.rect;
            Vector2 size = panelRect.sizeDelta;

            if (pos.x + size.x > bounds.xMax - 8f)
                pos.x = localPoint.x - size.x - 14f;
            if (pos.y - size.y < bounds.yMin + 8f)
                pos.y = localPoint.y + size.y + 14f;

            pos.x = Mathf.Clamp(pos.x, bounds.xMin + 8f, bounds.xMax - size.x - 8f);
            pos.y = Mathf.Clamp(pos.y, bounds.yMin + size.y + 8f, bounds.yMax - 8f);
            panelRect.anchoredPosition = pos;
        }
    }
}
