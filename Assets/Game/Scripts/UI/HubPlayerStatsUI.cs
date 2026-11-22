using DungeonMerchant.Player;
using TMPro;
using UnityEngine;

namespace Cainos.PixelArtTopDown_Basic
{
    /// <summary>Updates the hub's existing HUD and character panel from PlayerStats.</summary>
    [DisallowMultipleComponent]
    public sealed class HubPlayerStatsUI : MonoBehaviour
    {
        private PlayerStats stats;
        private Transform hud;
        private Transform profile;
        private Transform characterPortrait;
        private TMP_Text experienceText;
        private PlayerQuestLog quests;
        private TMP_Text questBody;

        private void Start()
        {
            hud = transform.Find("HUD - Player");
            profile = transform.Find("Panel - Character/Window Frame/Stats Panel/Profile Content");
            characterPortrait = transform.Find("Panel - Character/Window Frame/Character Portrait/Profile Content");
            if (hud != null) CreateExperienceLabel();
            Transform tracker = transform.Find("HUD - Quest Tracker/Quest Body");
            questBody = tracker != null ? tracker.GetComponent<TMP_Text>() : null;
            quests = FindFirstObjectByType<PlayerQuestLog>();
            if (quests != null) quests.Changed += RefreshQuest;
            RefreshQuest();
            stats = FindFirstObjectByType<PlayerStats>();
            if (stats == null) return;
            stats.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (stats != null) stats.Changed -= Refresh;
            if (quests != null) quests.Changed -= RefreshQuest;
        }

        private void RefreshQuest()
        {
            if (questBody != null) questBody.text = quests != null ? quests.TrackerText() : "Chưa có nhiệm vụ.";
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
