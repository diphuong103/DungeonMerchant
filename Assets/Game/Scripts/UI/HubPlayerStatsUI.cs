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

        private void Start()
        {
            hud = transform.Find("HUD - Player");
            profile = transform.Find("Panel - Character/Window Frame/Stats Panel/Profile Content");
            characterPortrait = transform.Find("Panel - Character/Window Frame/Character Portrait/Profile Content");
            if (hud != null)
            {
                CreateExperienceLabel();
                CreateStaminaBar();
                CreateAvatarGoldBadge();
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
            stats.Changed += Refresh;
            stats.StaminaChanged += RefreshStamina;
            Refresh();
            RefreshStamina(stats.CurrentStamina, stats.EffectiveMaxStamina);
        }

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

        private void RefreshQuest()
        {
            if (questBody != null) questBody.text = quests != null ? quests.TrackerText() : "Chưa có nhiệm vụ.";
        }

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
        }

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
            staminaText.fontSize = 12;
            staminaText.fontStyle = FontStyles.Bold;
            staminaText.alignment = TextAlignmentOptions.Center;
            staminaText.color = Color.white;
            staminaText.raycastTarget = false;
        }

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
            experienceText.fontSize = 13;
            experienceText.alignment = TextAlignmentOptions.Center;
            experienceText.color = Color.white;
            experienceText.raycastTarget = false;
        }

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

        private static void SetText(Transform parent, string childName, string value)
        {
            Transform child = parent != null ? parent.Find(childName) : null;
            TMP_Text text = child != null ? child.GetComponent<TMP_Text>() : null;
            if (text != null) text.text = value;
        }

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
