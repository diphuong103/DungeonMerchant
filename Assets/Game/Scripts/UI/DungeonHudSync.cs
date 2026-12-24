using Cainos.PixelArtTopDown_Basic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonMerchant.UI
{
    /// <summary>
    /// Makes the dungeon HUD match the Hub: the shared "HUD - Player" panel (Hub Refresh skin) at the top left,
    /// and a clickable navigation row under it (TÚI ĐỒ / TẠM DỪNG) in place of the static key-hint text.
    /// Added at runtime by HubMenuHotkeys on the dungeon overlay canvas (Level01_Crypt, level2_v2).
    /// </summary>
    // [TÌM] đồng bộ HUD hầm ngục với Hub | thanh nút điều hướng hầm ngục
    // [TIM] dong bo hud ham nguc voi hub | thanh nut dieu huong ham nguc
    [DisallowMultipleComponent]
    public sealed class DungeonHudSync : MonoBehaviour
    {
        // Same layout as the Hub ("HUD - Player" at 32,-32 540x210; "HUD - Top Navigation" at 32,-250 306x62).
        private static readonly Vector2 NavPosition = new Vector2(32f, -250f);
        private static readonly Vector2 NavSize = new Vector2(306f, 62f);
        private static readonly Vector2 ButtonSize = new Vector2(146f, 58f);
        private static readonly Color LabelColor = new Color(0.91f, 0.92f, 0.89f, 1f);
        private static readonly Color InfoColor = new Color(1f, 0.82f, 0.42f, 1f);
        private static readonly Color FallbackPanel = new Color(0.07f, 0.06f, 0.09f, 0.92f);
        private static readonly Color FallbackButton = new Color(0.16f, 0.13f, 0.11f, 1f);

        public static DungeonHudSync Instance { get; private set; }

        /// <summary>True when the overlay owns the shared "HUD - Player" panel (level HUDs then hide their own).</summary>
        public bool HasPlayerHud => playerHud != null;

        private DungeonHudSkin skin;
        private RectTransform playerHud;
        private RectTransform navigation;
        private TMP_Text info;
        private TMP_FontAsset font;

        // Mô tả: Bật khung "HUD - Player" dùng chung (bỏ DungeonHUDController cũ), áp skin Hub và tạo hàng nút điều hướng.
        private void Awake()
        {
            Instance = this;
            skin = DungeonHudSkin.Load();
            playerHud = transform.Find("HUD - Player") as RectTransform;
            TMP_Text template = playerHud != null ? playerHud.GetComponentInChildren<TMP_Text>(true) : GetComponentInChildren<TMP_Text>(true);
            font = template != null ? template.font : null;
            if (playerHud != null) PreparePlayerHud();
            if (GetComponent<Canvas>() != null && GetComponent<GraphicRaycaster>() == null)
                gameObject.AddComponent<GraphicRaycaster>();
            BuildNavigation();
        }

        // Mô tả: Xóa tham chiếu tĩnh khi bị hủy.
        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Shows a short level line under the navigation row (e.g. dungeon keys); empty hides it.</summary>
        // Mô tả: Hiện/ẩn dòng thông tin riêng của màn chơi (ví dụ số chìa khóa) dưới hàng nút.
        public void SetInfo(string text)
        {
            if (info == null) return;
            info.text = text ?? string.Empty;
            info.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        // Mô tả: Gỡ DungeonHUDController cũ (tránh ghi đè chữ "MAU" và tạo thanh boss trùng), bật khung và áp skin Hub.
        private void PreparePlayerHud()
        {
            // HubPlayerStatsUI drives this panel exactly as in the Hub; the old controller would fight it.
            foreach (DungeonHUDController legacy in playerHud.GetComponents<DungeonHUDController>())
                DestroyImmediate(legacy);
            playerHud.gameObject.SetActive(true);
            playerHud.SetAsFirstSibling();
            if (skin == null) return;

            SetImage(playerHud, skin.Panel, Image.Type.Sliced);
            Transform avatar = playerHud.Find("Avatar Placeholder");
            if (avatar != null && skin.Portrait != null)
            {
                SetImage(avatar, skin.Portrait, Image.Type.Simple, true);
                Transform label = avatar.Find("Avatar");
                if (label != null) label.gameObject.SetActive(false);
                if (skin.PortraitFrame != null && avatar.Find("Hub Refresh Portrait Frame") == null)
                {
                    RectTransform rim = NewRect("Hub Refresh Portrait Frame", avatar);
                    rim.anchorMin = Vector2.zero;
                    rim.anchorMax = Vector2.one;
                    rim.offsetMin = new Vector2(-4f, -4f);
                    rim.offsetMax = new Vector2(4f, 4f);
                    Image image = rim.gameObject.AddComponent<Image>();
                    image.sprite = skin.PortraitFrame;
                    image.raycastTarget = false;
                }
            }
            SetImage(playerHud.Find("HP Back"), skin.BarBack, Image.Type.Sliced);
            SetImage(playerHud.Find("MP Back"), skin.BarBack, Image.Type.Sliced);
            SetImage(playerHud.Find("EXP Back"), skin.BarBack, Image.Type.Simple);
            SetImage(playerHud.Find("HP Fill"), skin.HpFill, Image.Type.Simple);
            SetImage(playerHud.Find("MP Fill"), skin.MpFill, Image.Type.Simple);
            SetImage(playerHud.Find("EXP Fill"), skin.ExpFill, Image.Type.Simple);
            foreach (string name in new[] { "HP Text", "MP Text" })
            {
                TMP_Text text = playerHud.Find(name) != null ? playerHud.Find(name).GetComponent<TMP_Text>() : null;
                if (text == null) continue;
                text.fontSize = 20f;
                text.color = LabelColor;
            }
        }

        // Mô tả: Tạo hàng nút "TÚI ĐỒ" và "TẠM DỪNG" giống "HUD - Top Navigation" của Hub, cộng dòng thông tin bên dưới.
        private void BuildNavigation()
        {
            if (transform.Find("HUD - Top Navigation") != null) return;
            navigation = NewRect("HUD - Top Navigation", transform);
            navigation.anchorMin = navigation.anchorMax = navigation.pivot = new Vector2(0f, 1f);
            navigation.anchoredPosition = NavPosition;
            navigation.sizeDelta = NavSize;
            // Directly after the player panel, so every "Panel - ..." window still draws on top of it.
            navigation.SetSiblingIndex(playerHud != null ? playerHud.GetSiblingIndex() + 1 : 0);
            Image background = navigation.gameObject.AddComponent<Image>();
            if (skin != null && skin.Panel != null)
            {
                background.sprite = skin.Panel;
                background.type = Image.Type.Sliced;
            }
            else background.color = FallbackPanel;

            RectTransform bag = CreateButton("Button - Dungeon Inventory", "TÚI ĐỒ", -ButtonSize.x - 8f, OpenInventory);
            if (skin != null && skin.BagIcon != null)
            {
                RectTransform icon = Child(bag, "Backpack Icon Body", new Vector2(16f, -17f), new Vector2(24f, 24f));
                Image image = icon.gameObject.AddComponent<Image>();
                image.sprite = skin.BagIcon;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }
            RectTransform pause = CreateButton("Button - Pause", "TẠM DỪNG", 0f, PauseGame);
            for (int i = 0; i < 2; i++)
            {
                Image bar = Child(pause, "Pause Bar " + i, new Vector2(19f + i * 11f, -19f), new Vector2(6f, 20f)).gameObject.AddComponent<Image>();
                bar.color = LabelColor;
                bar.raycastTarget = false;
            }

            info = CreateLabel("Dungeon Info", navigation, 18f, InfoColor, TextAlignmentOptions.MidlineLeft);
            RectTransform infoRect = info.rectTransform;
            infoRect.anchorMin = infoRect.anchorMax = infoRect.pivot = new Vector2(0f, 1f);
            infoRect.anchoredPosition = new Vector2(8f, -NavSize.y - 6f);
            infoRect.sizeDelta = new Vector2(420f, 28f);
            info.gameObject.SetActive(false);
        }

        // Mô tả: Mở/đóng túi đồ qua HubMenuHotkeys (giống phím B).
        private static void OpenInventory()
        {
            if (HubMenuHotkeys.Instance != null) HubMenuHotkeys.Instance.ToggleInventory();
        }

        // Mô tả: Mở menu tạm dừng của hầm ngục (giống phím P / Esc).
        private static void PauseGame()
        {
            if (DungeonOverlayUI.Instance != null) DungeonOverlayUI.Instance.PauseGame();
        }

        // Mô tả: Tạo 1 nút kiểu Hub (nền 9-slice, đổi sprite khi rê/nhấn) với nhãn chữ, neo theo cạnh phải của hàng.
        private RectTransform CreateButton(string name, string caption, float x, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform rect = NewRect(name, navigation);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(x, 0f);
            rect.sizeDelta = ButtonSize;
            Image image = rect.gameObject.AddComponent<Image>();
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            if (skin != null && skin.ButtonNormal != null)
            {
                image.sprite = skin.ButtonNormal;
                image.type = Image.Type.Sliced;
                SpriteState state = button.spriteState;
                state.highlightedSprite = skin.ButtonHighlight != null ? skin.ButtonHighlight : skin.ButtonNormal;
                state.selectedSprite = skin.ButtonNormal;
                state.pressedSprite = skin.ButtonPressed != null ? skin.ButtonPressed : skin.ButtonNormal;
                button.spriteState = state;
                button.transition = Selectable.Transition.SpriteSwap;
            }
            else image.color = FallbackButton;
            // Mouse only: keyboard focus stays with gameplay (Space/Enter must not re-press the button).
            Navigation nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            button.onClick.AddListener(onClick);

            TMP_Text label = CreateLabel(name.Replace("Button - ", string.Empty) + " Label", rect, 20f, LabelColor, TextAlignmentOptions.MidlineLeft);
            label.text = caption;
            label.enableAutoSizing = true;
            label.fontSizeMin = 14f;
            label.fontSizeMax = 20f;
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = new Vector2(0f, 1f);
            labelRect.anchorMax = new Vector2(1f, 1f);
            labelRect.pivot = new Vector2(0f, 1f);
            labelRect.anchoredPosition = new Vector2(46f, -5f);
            labelRect.sizeDelta = new Vector2(-56f, 48f);
            return rect;
        }

        // Mô tả: Tạo chữ TextMeshPro (dùng font của HUD để hiển thị đủ dấu tiếng Việt), không chặn chuột.
        private TMP_Text CreateLabel(string name, Transform parent, float size, Color color, TextAlignmentOptions alignment)
        {
            RectTransform rect = NewRect(name, parent);
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        // Mô tả: Tạo RectTransform con neo góc trên-trái với vị trí/kích thước cho trước.
        private static RectTransform Child(Transform parent, string name, Vector2 position, Vector2 size)
        {
            RectTransform rect = NewRect(name, parent);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        // Mô tả: Tạo GameObject UI rỗng (RectTransform) gắn vào parent.
        private static RectTransform NewRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        // Mô tả: Gán sprite Hub Refresh cho Image của target (bỏ qua nếu thiếu target/sprite).
        private static void SetImage(Transform target, Sprite sprite, Image.Type type, bool preserveAspect = false)
        {
            Image image = target != null ? target.GetComponent<Image>() : null;
            if (image == null || sprite == null) return;
            image.sprite = sprite;
            image.type = type;
            image.color = Color.white;
            image.preserveAspect = preserveAspect;
        }
    }
}
