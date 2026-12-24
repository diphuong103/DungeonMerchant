using DungeonMerchant.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cainos.PixelArtTopDown_Basic
{
    /// <summary>Updates the hub's existing HUD and character panel from PlayerStats and displays Gold on the Avatar.</summary>
    [DisallowMultipleComponent]
    public sealed class HubPlayerStatsUI : MonoBehaviour
    {
        private PlayerStats stats;
        private PlayerInventory inventory;
        private Transform hud;
        private Transform profile;
        private Transform characterPortrait;
        private TMP_Text experienceText;
        private RectTransform staminaFill;
        private RectTransform staminaBack;
        private TMP_Text staminaText;
        private TMP_Text goldText;
        private Image goldIconImage;
        private PlayerQuestLog quests;
        private TMP_Text questBody;

        // Mô tả: Tìm HUD và bảng nhân vật, tạo thêm dòng Thể lực, nhãn EXP, thanh thể lực và huy hiệu vàng.
        //   Đăng ký sự kiện của nhiệm vụ, túi đồ và chỉ số để cập nhật UI (không cần kiểm tra mỗi khung hình).
        private void Start()
        {
            hud = transform.Find("HUD - Player");
            profile = transform.Find("Panel - Character/Window Frame/Stats Panel/Profile Content");
            characterPortrait = transform.Find("Panel - Character/Window Frame/Character Portrait/Profile Content");
            CreateProfileStaminaEntry();
            if (hud != null)
            {
                CreateExperienceLabel();
                CreateStaminaBar();
                CreateAvatarGoldBadge();
                ArrangePlayerPanel();
            }

            Transform tracker = transform.Find("HUD - Quest Tracker/Quest Body");
            questBody = tracker != null ? tracker.GetComponent<TMP_Text>() : null;
            quests = FindFirstObjectByType<PlayerQuestLog>();
            if (quests != null) quests.Changed += RefreshQuest;
            RefreshQuest();

            inventory = FindFirstObjectByType<PlayerInventory>();
            if (inventory != null)
            {
                inventory.Changed += RefreshGold;
                RefreshGold();
            }

            stats = FindFirstObjectByType<PlayerStats>();
            if (stats == null) return;
            // [TÌM] thanh máu HUD | cập nhật giao diện
            // [TIM] thanh mau hud | cap nhat giao dien
            // [BC-UI][BC-EVENT] HUD đăng ký event của PlayerStats/Inventory/Quest: chỉ vẽ lại khi dữ liệu đổi (không kiểm tra mỗi frame).
            stats.Changed += Refresh;
            stats.StaminaChanged += RefreshStamina;
            Refresh();
            RefreshStamina(stats.CurrentStamina, stats.EffectiveMaxStamina);
        }

        // [TÌM] bố cục khung nhân vật HUD | [TIM] bo cuc khung nhan vat hud
        // Mô tả: Xếp các dòng của khung nhân vật (540x210) cách đều, không dòng nào chạm viền:
        //   tên → MÁU → NĂNG LƯỢNG → thanh EXP (chữ nằm trong thanh) → thanh THỂ LỰC (chữ nằm trong thanh).
        //   Dùng chung cho Hub và 2 màn chơi (cùng cấu trúc "HUD - Player").
        private void ArrangePlayerPanel()
        {
            void Row(string name, float y, float height)
            {
                if (!(hud.Find(name) is RectTransform rect)) return;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(148f, y);
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
            }
            Row("Player Name", -20f, 30f);
            foreach (string n in new[] { "HP Back", "HP Fill", "HP Text" }) Row(n, -58f, 26f);
            foreach (string n in new[] { "MP Back", "MP Fill", "MP Text" }) Row(n, -94f, 22f);
            foreach (string n in new[] { "EXP Back", "EXP Fill", "Runtime EXP Text" }) Row(n, -126f, 18f);
            Row("Runtime Stamina Bar", -154f, 18f);
            if (staminaBack != null) staminaBack.sizeDelta = new Vector2(staminaBack.sizeDelta.x, 18f);
            if (staminaFill != null) staminaFill.sizeDelta = new Vector2(staminaFill.sizeDelta.x, 18f);
            if (staminaText != null)
            {
                staminaText.fontSize = 14f;
                staminaText.alignment = TextAlignmentOptions.Center;
            }
            if (experienceText != null)
            {
                experienceText.fontSize = 14f;
                experienceText.alignment = TextAlignmentOptions.Center;
                experienceText.transform.SetAsLastSibling();
            }
            foreach (string n in new[] { "HP Text", "MP Text" })
            {
                TMP_Text label = hud.Find(n) != null ? hud.Find(n).GetComponent<TMP_Text>() : null;
                if (label == null) continue;
                label.enableAutoSizing = true; label.fontSizeMax = 20f; label.fontSizeMin = 14f;
                label.alignment = TextAlignmentOptions.Center;
            }
            // Gold badge sits under the portrait, level with the stamina row.
            Transform badge = hud.Find("Runtime Gold Badge");
            if (badge is RectTransform badgeRect && badgeRect.anchorMin == new Vector2(0f, 1f))
                badgeRect.anchoredPosition = new Vector2(badgeRect.anchoredPosition.x, -150f);
        }

        // Mô tả: Hủy đăng ký các sự kiện chỉ số, túi đồ và nhiệm vụ.
        private void OnDestroy()
        {
            if (stats != null)
            {
                stats.Changed -= Refresh;
                stats.StaminaChanged -= RefreshStamina;
            }
            if (inventory != null) inventory.Changed -= RefreshGold;
            if (quests != null) quests.Changed -= RefreshQuest;
        }

        // Mô tả: Cập nhật khung theo dõi nhiệm vụ trên HUD.
        private void RefreshQuest()
        {
            if (questBody != null) questBody.text = quests != null ? quests.TrackerText() : "Chưa có nhiệm vụ.";
        }

        // Mô tả: Cập nhật số vàng trên huy hiệu ở ảnh đại diện; gán icon vàng từ ItemDatabase nếu chưa có.
        private void RefreshGold()
        {
            if (goldText == null) return;
            int gold = inventory != null ? inventory.Gold : 0;
            goldText.text = gold.ToString("N0");

            if (goldIconImage != null && goldIconImage.sprite == null && inventory != null && inventory.Database != null)
            {
                ItemData goldItem = inventory.Database.Get(PlayerInventory.GoldItemId);
                if (goldItem != null && goldItem.Icon != null)
                    goldIconImage.sprite = goldItem.Icon;
            }
        }

        // Mô tả: Cập nhật HUD: tên + cấp, máu, năng lượng (mana), thanh EXP;
        //   và bảng nhân vật: cấp, máu, năng lượng, tấn công, phòng thủ, tốc độ, thể lực, vàng.
        private void Refresh()
        {
            if (stats == null) return;
            SetText(hud, "Player Name", "NHÂN VẬT  ·  CẤP " + stats.Level);
            SetText(hud, "HP Text", $"MÁU  {stats.CurrentHealth}/{stats.MaxHealth}");
            SetText(hud, "MP Text", $"NĂNG LƯỢNG  {stats.CurrentMana}/{stats.MaxMana}");
            SetFill(hud, "HP Fill", "HP Back", stats.CurrentHealth, stats.MaxHealth);
            SetFill(hud, "MP Fill", "MP Back", stats.CurrentMana, stats.MaxMana);
            SetFill(hud, "EXP Fill", "EXP Back", stats.ExperienceToNextLevel == 0 ? 1 : stats.ExperienceInLevel,
                stats.ExperienceToNextLevel == 0 ? 1 : stats.ExperienceToNextLevel);
            if (experienceText != null)
                experienceText.text = stats.ExperienceToNextLevel == 0 ? "EXP  MAX" :
                    $"EXP  {stats.ExperienceInLevel}/{stats.ExperienceToNextLevel}";
            SetText(profile, "Value Cấp độ", stats.Level.ToString());
            SetText(profile, "Value Máu", $"{stats.CurrentHealth}/{stats.MaxHealth}");
            SetText(profile, "Value Năng lượng", $"{stats.CurrentMana}/{stats.MaxMana}");
            SetText(profile, "Value Tấn công", stats.Attack.ToString());
            SetText(profile, "Value Phòng thủ", stats.Defense.ToString());
            SetText(profile, "Value Tốc độ", stats.MoveSpeed.ToString("0.##"));
            SetText(characterPortrait, "Player Level", "CẤP " + stats.Level);
            RefreshStamina(stats.CurrentStamina, stats.EffectiveMaxStamina);
            RefreshGold();
        }

        // Mô tả: Cập nhật thanh thể lực (độ dài theo tỉ lệ) và chữ 'THỂ LỰC hiện tại/tối đa'.
        private void RefreshStamina(float current, float maximum)
        {
            if (staminaFill != null && staminaBack != null)
            {
                Vector2 size = staminaFill.sizeDelta;
                size.x = staminaBack.sizeDelta.x * (maximum > 0f ? Mathf.Clamp01(current / maximum) : 0f);
                staminaFill.sizeDelta = size;
            }

            if (staminaText != null)
            {
                staminaText.text = $"THỂ LỰC  {Mathf.CeilToInt(current)}/{Mathf.CeilToInt(maximum)}";
            }

            SetText(profile, "Value Thể lực", $"{Mathf.CeilToInt(current)}/{Mathf.CeilToInt(maximum)}");
        }

        // Profile stat rows, top to bottom. "Vàng" is the legacy object name of the "Điểm kỹ năng" row.
        private static readonly string[] ProfileRowOrder =
            { "Cấp độ", "Máu", "Năng lượng", "Thể lực", "Tấn công", "Phòng thủ", "Tốc độ", "Vàng" };
        private const float ProfileFirstRowY = -60f;
        private const float ProfileRowPitch = 28f; // 8 rows must end above "TRANG BỊ ĐANG SỬ DỤNG" (y = -292)

        // Mô tả: Thêm dòng 'Thể lực' vào bảng nhân vật (sao chép dòng Tốc độ) và sắp lại 8 dòng chỉ số cách đều nhau.
        private void CreateProfileStaminaEntry()
        {
            if (profile == null) return;
            if (profile.Find("Value Thể lực") == null)
            {
                Transform labelTemplate = profile.Find("Stat Tốc độ");
                Transform valueTemplate = profile.Find("Value Tốc độ");
                if (labelTemplate == null || valueTemplate == null) return;

                Transform label = Instantiate(labelTemplate.gameObject, profile, false).transform;
                label.name = "Stat Thể lực";
                label.GetComponent<TMP_Text>().text = "Thể lực";

                Transform value = Instantiate(valueTemplate.gameObject, profile, false).transform;
                value.name = "Value Thể lực";
                value.GetComponent<TMP_Text>().text = "—";
            }

            for (int i = 0; i < ProfileRowOrder.Length; i++)
            {
                float y = ProfileFirstRowY - i * ProfileRowPitch;
                PlaceProfileRow(profile.Find("Stat " + ProfileRowOrder[i]) as RectTransform, y);
                PlaceProfileRow(profile.Find("Value " + ProfileRowOrder[i]) as RectTransform, y);
            }
        }

        // Mô tả: Đặt một dòng chỉ số trong bảng nhân vật ở tọa độ y cho trước.
        private static void PlaceProfileRow(RectTransform rect, float y)
        {
            if (rect == null) return;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, ProfileRowPitch);
        }

        // Mô tả: Tạo thanh thể lực xanh lá dưới thanh năng lượng trên HUD (dùng lại nếu đã có).
        private void CreateStaminaBar()
        {
            Transform existing = hud.Find("Runtime Stamina Bar");
            if (existing != null)
            {
                staminaBack = existing.Find("Stamina Back") as RectTransform;
                staminaFill = existing.Find("Stamina Fill") as RectTransform;
                staminaText = existing.Find("Stamina Text")?.GetComponent<TMP_Text>();
                return;
            }

            TMP_Text template = hud.Find("HP Text") != null ? hud.Find("HP Text").GetComponent<TMP_Text>() : null;
            RectTransform mpBack = hud.Find("MP Back") as RectTransform;
            float width = mpBack != null ? mpBack.sizeDelta.x : 354f;

            GameObject root = new GameObject("Runtime Stamina Bar", typeof(RectTransform));
            RectTransform rootRect = (RectTransform)root.transform;
            rootRect.SetParent(hud, false);
            rootRect.anchorMin = rootRect.anchorMax = new Vector2(0f, 1f);
            rootRect.pivot = new Vector2(0f, 1f);
            rootRect.anchoredPosition = new Vector2(148f, -184f);
            rootRect.sizeDelta = new Vector2(width, 18f);

            GameObject backObj = new GameObject("Stamina Back", typeof(RectTransform), typeof(Image));
            staminaBack = (RectTransform)backObj.transform;
            staminaBack.SetParent(rootRect, false);
            staminaBack.anchorMin = staminaBack.anchorMax = new Vector2(0f, 0.5f);
            staminaBack.pivot = new Vector2(0f, 0.5f);
            staminaBack.anchoredPosition = Vector2.zero;
            staminaBack.sizeDelta = new Vector2(width, 16f);
            Image backImg = backObj.GetComponent<Image>();
            backImg.color = new Color(0.08f, 0.11f, 0.14f, 0.88f);
            backImg.raycastTarget = false;

            GameObject fillObj = new GameObject("Stamina Fill", typeof(RectTransform), typeof(Image));
            staminaFill = (RectTransform)fillObj.transform;
            staminaFill.SetParent(rootRect, false);
            staminaFill.anchorMin = staminaFill.anchorMax = new Vector2(0f, 0.5f);
            staminaFill.pivot = new Vector2(0f, 0.5f);
            staminaFill.anchoredPosition = Vector2.zero;
            staminaFill.sizeDelta = new Vector2(width, 16f);
            Image fillImg = fillObj.GetComponent<Image>();
            fillImg.color = new Color(0.24f, 0.80f, 0.44f, 0.95f);
            fillImg.raycastTarget = false;

            GameObject textObj = new GameObject("Stamina Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            RectTransform textRect = (RectTransform)textObj.transform;
            textRect.SetParent(rootRect, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            staminaText = textObj.GetComponent<TMP_Text>();
            if (template != null) staminaText.font = template.font;
            staminaText.fontSize = 18;
            staminaText.fontStyle = FontStyles.Bold;
            staminaText.alignment = TextAlignmentOptions.Center;
            staminaText.color = Color.white;
            staminaText.raycastTarget = false;
        }

        // Mô tả: Tạo nhãn 'EXP hiện tại/cần' trên HUD (dùng lại nếu đã có).
        private void CreateExperienceLabel()
        {
            Transform existing = hud.Find("Runtime EXP Text");
            if (existing != null) { experienceText = existing.GetComponent<TMP_Text>(); return; }
            TMP_Text template = hud.Find("HP Text") != null ? hud.Find("HP Text").GetComponent<TMP_Text>() : null;
            if (template == null) return;
            GameObject go = new GameObject("Runtime EXP Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(hud, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(148, -158);
            rect.sizeDelta = new Vector2(354, 24);
            experienceText = go.GetComponent<TMP_Text>();
            experienceText.font = template.font;
            experienceText.fontSize = 18;
            experienceText.alignment = TextAlignmentOptions.Center;
            experienceText.color = Color.white;
            experienceText.raycastTarget = false;
        }

        // Mô tả: Tạo huy hiệu vàng (icon + số) ở dưới ảnh đại diện trên HUD (dùng lại nếu đã có).
        private void CreateAvatarGoldBadge()
        {
            Transform portrait = hud.Find("Player Portrait");
            Transform parent = portrait != null ? portrait : hud;
            Transform existing = parent.Find("Runtime Gold Badge");
            if (existing != null)
            {
                goldText = existing.Find("Gold Value")?.GetComponent<TMP_Text>();
                goldIconImage = existing.Find("Gold Icon")?.GetComponent<Image>();
                return;
            }

            TMP_Text template = hud.Find("HP Text") != null ? hud.Find("HP Text").GetComponent<TMP_Text>() : null;

            GameObject badge = new GameObject("Runtime Gold Badge", typeof(RectTransform), typeof(Image));
            RectTransform rect = (RectTransform)badge.transform;
            rect.SetParent(parent, false);
            if (portrait != null)
            {
                rect.anchorMin = new Vector2(0f, 0f);
                rect.anchorMax = new Vector2(1f, 0f);
                rect.pivot = new Vector2(0.5f, 0f);
                rect.anchoredPosition = new Vector2(0f, 2f);
                rect.sizeDelta = new Vector2(-4f, 26f);
            }
            else
            {
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(20f, -154f);
                rect.sizeDelta = new Vector2(118f, 26f);
            }

            Image bg = badge.GetComponent<Image>();
            bg.color = new Color(0.06f, 0.08f, 0.13f, 0.92f);
            bg.raycastTarget = false;

            // Golden top border accent line
            GameObject border = new GameObject("Gold Accent", typeof(RectTransform), typeof(Image));
            RectTransform bRect = (RectTransform)border.transform;
            bRect.SetParent(rect, false);
            bRect.anchorMin = new Vector2(0f, 1f);
            bRect.anchorMax = new Vector2(1f, 1f);
            bRect.pivot = new Vector2(0.5f, 1f);
            bRect.anchoredPosition = Vector2.zero;
            bRect.sizeDelta = new Vector2(0f, 2f);
            Image bImg = border.GetComponent<Image>();
            bImg.color = new Color(1f, 0.80f, 0.30f, 0.95f);
            bImg.raycastTarget = false;

            // Coin icon
            GameObject iconObj = new GameObject("Gold Icon", typeof(RectTransform), typeof(Image));
            RectTransform iRect = (RectTransform)iconObj.transform;
            iRect.SetParent(rect, false);
            iRect.anchorMin = new Vector2(0f, 0.5f);
            iRect.anchorMax = new Vector2(0f, 0.5f);
            iRect.pivot = new Vector2(0f, 0.5f);
            iRect.anchoredPosition = new Vector2(5f, -1f);
            iRect.sizeDelta = new Vector2(20f, 20f);
            goldIconImage = iconObj.GetComponent<Image>();
            goldIconImage.preserveAspect = true;
            goldIconImage.raycastTarget = false;

            // Gold amount text
            GameObject textObj = new GameObject("Gold Value", typeof(RectTransform), typeof(TextMeshProUGUI));
            RectTransform tRect = (RectTransform)textObj.transform;
            tRect.SetParent(rect, false);
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = new Vector2(28f, 0f);
            tRect.offsetMax = new Vector2(-6f, -1f);
            goldText = textObj.GetComponent<TMP_Text>();
            if (template != null) goldText.font = template.font;
            goldText.fontSize = 15;
            goldText.fontStyle = FontStyles.Bold;
            goldText.alignment = TextAlignmentOptions.MidlineRight;
            goldText.color = new Color(1f, 0.84f, 0.34f, 1f);
            goldText.text = "0";
            goldText.raycastTarget = false;
        }

        // Mô tả: Đặt chữ cho TMP_Text con theo tên (bỏ qua nếu không tìm thấy).
        private static void SetText(Transform parent, string childName, string value)
        {
            Transform child = parent != null ? parent.Find(childName) : null;
            TMP_Text text = child != null ? child.GetComponent<TMP_Text>() : null;
            if (text != null) text.text = value;
        }

        // Mô tả: Đặt độ dài thanh (máu/mana/EXP) theo tỉ lệ value/maximum so với nền.
        private static void SetFill(Transform parent, string fillName, string backgroundName, int value, int maximum)
        {
            RectTransform fill = parent != null ? parent.Find(fillName) as RectTransform : null;
            RectTransform background = parent != null ? parent.Find(backgroundName) as RectTransform : null;
            if (fill == null || background == null) return;
            Vector2 size = fill.sizeDelta;
            size.x = background.sizeDelta.x * (maximum > 0 ? Mathf.Clamp01((float)value / maximum) : 0);
            fill.sizeDelta = size;
        }
    }
}
