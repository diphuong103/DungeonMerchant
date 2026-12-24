using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonMerchant.UI
{
    /// <summary>
    /// Framed boss health bar at the top centre of a canvas: boss portrait, name, phase label, HP bar with a
    /// delayed "damage trail" and a marker at the phase threshold. Uses the Hub Refresh skin when available.
    /// </summary>
    // [TÌM] khung máu boss | thanh máu boss
    // [TIM] khung mau boss | thanh mau boss
    [DisallowMultipleComponent]
    public sealed class BossHealthFrame : MonoBehaviour
    {
        private static readonly Color Gold = new Color(1f, 0.82f, 0.45f, 1f);
        private Image portrait, fill, trail;
        private TMP_Text title, phase, value;
        private RectTransform marker;
        private float shownRatio = 1f, targetRatio = 1f;
        private int lastCurrent = -1, lastMax = -1;

        // Mô tả: Tạo khung máu boss dưới 'parent' (neo giữa-trên), ẩn sẵn; 'font' để hiển thị đủ dấu tiếng Việt.
        public static BossHealthFrame Create(RectTransform parent, TMP_FontAsset font)
        {
            DungeonHudSkin skin = DungeonHudSkin.Load();
            var root = NewRect("Boss Health Frame", parent);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 1f);
            root.anchoredPosition = new Vector2(0f, -24f);
            root.sizeDelta = new Vector2(780f, 96f);
            var frame = root.gameObject.AddComponent<BossHealthFrame>();
            frame.Build(root, skin, font);
            root.gameObject.SetActive(false);
            return frame;
        }

        // Mô tả: Dựng các phần: nền khung, ô chân dung, tên, nhãn giai đoạn, nền thanh, vệt trễ, phần máu, mốc 50%, số máu.
        private void Build(RectTransform root, DungeonHudSkin skin, TMP_FontAsset font)
        {
            var background = root.gameObject.AddComponent<Image>();
            if (skin != null && skin.Panel != null) { background.sprite = skin.Panel; background.type = Image.Type.Sliced; }
            else background.color = new Color(0.06f, 0.05f, 0.08f, 0.94f);
            background.raycastTarget = false;
            var outline = root.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.55f, 0.08f, 0.12f, 0.9f); outline.effectDistance = new Vector2(2f, -2f);

            // Portrait (boss sprite) inside a framed square on the left.
            var portraitBack = Child(root, "Portrait Back", new Vector2(12f, -12f), new Vector2(72f, 72f));
            var portraitBackImage = portraitBack.gameObject.AddComponent<Image>();
            portraitBackImage.color = new Color(0.12f, 0.04f, 0.06f, 1f); portraitBackImage.raycastTarget = false;
            var portraitRect = NewRect("Portrait", portraitBack);
            portraitRect.anchorMin = Vector2.zero; portraitRect.anchorMax = Vector2.one;
            portraitRect.offsetMin = new Vector2(5f, 5f); portraitRect.offsetMax = new Vector2(-5f, -5f);
            portrait = portraitRect.gameObject.AddComponent<Image>(); portrait.preserveAspect = true; portrait.raycastTarget = false;
            if (skin != null && skin.PortraitFrame != null)
            {
                var rim = NewRect("Portrait Frame", portraitBack);
                rim.anchorMin = Vector2.zero; rim.anchorMax = Vector2.one;
                rim.offsetMin = new Vector2(-4f, -4f); rim.offsetMax = new Vector2(4f, 4f);
                var rimImage = rim.gameObject.AddComponent<Image>(); rimImage.sprite = skin.PortraitFrame; rimImage.raycastTarget = false;
            }

            title = Label(root, "Boss Name", font, 24f, Gold, TextAlignmentOptions.MidlineLeft);
            Place(title.rectTransform, new Vector2(98f, -10f), new Vector2(460f, 32f));
            phase = Label(root, "Boss Phase", font, 18f, new Color(1f, 0.55f, 0.5f, 1f), TextAlignmentOptions.MidlineRight);
            Place(phase.rectTransform, new Vector2(560f, -10f), new Vector2(204f, 32f));

            var back = Child(root, "HP Back", new Vector2(98f, -48f), new Vector2(666f, 30f));
            var backImage = back.gameObject.AddComponent<Image>(); backImage.raycastTarget = false;
            if (skin != null && skin.BarBack != null) { backImage.sprite = skin.BarBack; backImage.type = Image.Type.Sliced; }
            else backImage.color = new Color(0.16f, 0.06f, 0.08f, 1f);
            trail = Bar(back, "HP Trail", null, new Color(1f, 0.86f, 0.55f, 0.9f));
            fill = Bar(back, "HP Fill", skin != null ? skin.HpFill : null, skin != null && skin.HpFill != null ? Color.white : new Color(0.82f, 0.13f, 0.2f, 1f));
            marker = NewRect("Phase Marker", back);
            marker.anchorMin = new Vector2(0.5f, 0f); marker.anchorMax = new Vector2(0.5f, 1f);
            marker.sizeDelta = new Vector2(3f, 6f); marker.anchoredPosition = Vector2.zero;
            var markerImage = marker.gameObject.AddComponent<Image>(); markerImage.color = Gold; markerImage.raycastTarget = false;
            value = Label(back, "HP Value", font, 18f, Color.white, TextAlignmentOptions.Center);
            var valueRect = value.rectTransform; valueRect.anchorMin = Vector2.zero; valueRect.anchorMax = Vector2.one;
            valueRect.offsetMin = valueRect.offsetMax = Vector2.zero;
            value.outlineWidth = 0.2f; value.outlineColor = new Color32(0, 0, 0, 255);
        }

        // Mô tả: Hiện/ẩn khung.
        public void Show(bool visible)
        {
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
            if (visible && lastCurrent < 0) shownRatio = targetRatio;
        }

        // Mô tả: Cập nhật tên, chân dung, nhãn giai đoạn, số máu và độ dài thanh máu.
        public void Set(string bossName, Sprite bossSprite, int current, int max, string phaseLabel, float phaseThreshold = 0.5f)
        {
            if (title.text != bossName) title.text = bossName;
            if (bossSprite != null && portrait.sprite != bossSprite) portrait.sprite = bossSprite;
            portrait.enabled = portrait.sprite != null;
            if (phase.text != phaseLabel) phase.text = phaseLabel;
            marker.gameObject.SetActive(phaseThreshold > 0f && phaseThreshold < 1f);
            marker.anchorMin = new Vector2(phaseThreshold, 0f); marker.anchorMax = new Vector2(phaseThreshold, 1f);
            if (current == lastCurrent && max == lastMax) return;
            if (lastCurrent < 0 || current > lastCurrent) shownRatio = max > 0 ? (float)current / max : 0f;
            lastCurrent = current; lastMax = max;
            targetRatio = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
            fill.fillAmount = targetRatio;
            value.text = $"{current:N0} / {max:N0}  ({Mathf.CeilToInt(targetRatio * 100f)}%)";
        }

        // Mô tả: Vệt trễ (màu vàng nhạt) rút dần về phần máu còn lại để thấy lượng sát thương vừa gây.
        private void Update()
        {
            if (shownRatio > targetRatio) shownRatio = Mathf.Max(targetRatio, shownRatio - Time.unscaledDeltaTime * 0.35f);
            else shownRatio = targetRatio;
            trail.fillAmount = shownRatio;
        }

        private static Image Bar(RectTransform parent, string name, Sprite sprite, Color color)
        {
            var rect = NewRect(name, parent);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(3f, 3f); rect.offsetMax = new Vector2(-3f, -3f);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite != null ? sprite : WhiteSprite();
            image.color = color; image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal; image.fillOrigin = (int)Image.OriginHorizontal.Left;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text Label(Transform parent, string name, TMP_FontAsset font, float size, Color color, TextAlignmentOptions alignment)
        {
            var rect = NewRect(name, parent);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.fontSize = size; text.color = color; text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap; text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            return text;
        }

        private static RectTransform Child(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var rect = NewRect(name, parent);
            Place(rect, position, size);
            return rect;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position; rect.sizeDelta = size;
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static Sprite white;
        private static Sprite WhiteSprite()
        {
            if (white == null) white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
            return white;
        }
    }
}
