using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonMerchant.UI
{
    public sealed class SkillEffectsSettings : MonoBehaviour
    {
        public const string PreferenceKey = "DungeonMerchant.ScreenShake";
        public static bool ShakeEnabled
        {
            get => DungeonMerchant.Core.GameSettingsService.ScreenShakeEnabled;
            set { var data = DungeonMerchant.Core.GameSettingsService.Current; data.screenShake = value; DungeonMerchant.Core.GameSettingsService.Apply(data, out _); }
        }
        public static void Install(GameObject panel)
        {
            if (panel != null && panel.GetComponentInChildren<GameSettingsPanel>(true) != null) return;
            if (panel != null && panel.GetComponent<SkillEffectsSettings>() == null) panel.AddComponent<SkillEffectsSettings>();
        }
        private void Awake()
        {
            if (transform.Find("Screen Shake Setting") != null) return;
            var row = new GameObject("Screen Shake Setting", typeof(RectTransform), typeof(Image), typeof(Button));
            row.transform.SetParent(transform, false);
            var rect = row.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(240f, 40f); rect.anchoredPosition = new Vector2(0f, -25f);
            row.GetComponent<Image>().color = new Color(0.12f, 0.17f, 0.19f, 0.95f);
            var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(row.transform, false);
            var textRect = label.GetComponent<RectTransform>(); textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            var text = label.GetComponent<TextMeshProUGUI>(); text.fontSize = 17f; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
            void Refresh() { text.text = "Rung màn hình: " + (ShakeEnabled ? "BẬT" : "TẮT"); }
            row.GetComponent<Button>().onClick.AddListener(() => { ShakeEnabled = !ShakeEnabled; Refresh(); });
            Refresh();
        }
    }
}
