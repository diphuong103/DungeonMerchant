using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonMerchant.Levels
{
    public sealed class CryptRunUI : MonoBehaviour
    {
        private CryptLevelController run;
        [Header("Canvas objects, saved in the scene. Missing ones are rebuilt at startup.")]
        [SerializeField] private Canvas canvas;
        [SerializeField] private TMP_Text objective, seals, wave, message, prompt, boss;
        [SerializeField] private Image bossFill;
        [SerializeField] private GameObject bossRoot;
        [SerializeField] private TMP_Text rewardFeedback;
        [SerializeField] private TMP_Text ritualMarker;
        private float rewardFeedbackUntil;
        public void Initialize(CryptLevelController owner)
        {
            run = owner;
            run.Stats.ExperienceGained += ExperienceGained;
            run.Stats.LevelChanged += LevelChanged;
            if (canvas == null) Build();
        }

        [ContextMenu("Create Editable HUD")]
        private void Build()
        {
            var root = new GameObject("Crypt objectives", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            root.GetComponent<Canvas>().sortingOrder = 40;
            canvas=root.GetComponent<Canvas>();
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 0.5f;
            objective = Text(root.transform, "Objective", new Vector2(1f, 1f), new Vector2(-32f, -36f), new Vector2(530f, 90f), 23f);
            seals = Text(root.transform, "Seals", new Vector2(1f, 1f), new Vector2(-32f, -132f), new Vector2(530f, 40f), 22f);
            wave = Text(root.transform, "Wave", new Vector2(1f, 1f), new Vector2(-32f, -176f), new Vector2(530f, 35f), 20f);
            Text(root.transform, "Menu keys", new Vector2(0f, 1f), new Vector2(32f, -260f), new Vector2(570f, 35f), 20f).text = "B: Túi đồ   •   Tab: Nhân vật   •   P: Tạm dừng";
            message = Text(root.transform, "Message", new Vector2(0.5f, 0f), new Vector2(0f, 250f), new Vector2(980f, 95f), 25f);
            message.alignment = TextAlignmentOptions.Center;
            prompt = Text(root.transform, "Interaction", new Vector2(0.5f, 0f), new Vector2(0f, 350f), new Vector2(900f, 45f), 26f);
            prompt.alignment = TextAlignmentOptions.Center;
            ritualMarker = Text(root.transform, "Ritual marker", Vector2.zero, Vector2.zero, new Vector2(460f, 75f), 24f);
            ritualMarker.alignment = TextAlignmentOptions.Center;
            ritualMarker.rectTransform.pivot = new Vector2(.5f, 0f);
            ritualMarker.color = new Color(.5f, 1f, 1f);
            rewardFeedback = Text(root.transform, "Reward feedback", new Vector2(0f, 0f), new Vector2(32f, 190f), new Vector2(600f, 42f), 22f);
            bossRoot = new GameObject("Abyss Overlord health", typeof(RectTransform)); bossRoot.transform.SetParent(root.transform, false);
            var rect = bossRoot.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f); rect.anchoredPosition = new Vector2(0f, -35f); rect.sizeDelta = new Vector2(700f, 75f);
            boss = Text(bossRoot.transform, "Boss title", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(700f, 40f), 23f); boss.alignment = TextAlignmentOptions.Center;
            var bar = new GameObject("Remaining HP", typeof(RectTransform), typeof(Image)); bar.transform.SetParent(bossRoot.transform, false);
            var barRect = bar.GetComponent<RectTransform>(); barRect.anchorMin = barRect.anchorMax = new Vector2(0.5f, 1f);
            barRect.pivot = new Vector2(0f, 1f); barRect.anchoredPosition = new Vector2(-330f, -44f); barRect.sizeDelta = new Vector2(660f, 15f);
            bossFill = bar.GetComponent<Image>(); bossFill.color = new Color(0.8f, 0.15f, 0.35f); bossFill.raycastTarget = false;
            bossRoot.SetActive(false);
        }
        private static TMP_Text Text(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size, float fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(anchor.x, 1f); rect.anchoredPosition = offset; rect.sizeDelta = size;
            var text = go.GetComponent<TMP_Text>(); text.font = TMP_Settings.defaultFontAsset; text.fontSize = fontSize;
            text.color = new Color(1f, 0.9f, 0.65f); text.raycastTarget = false; text.textWrappingMode = TextWrappingModes.Normal;
            text.outlineWidth = 0.15f; text.outlineColor = Color.black;
            return text;
        }
        private void Update()
        {
            if (run == null || objective == null) return;
            if (Time.time >= rewardFeedbackUntil) rewardFeedback.text = "";
            canvas.enabled = Time.timeScale>0f && !Cainos.PixelArtTopDown_Basic.HubMenuHotkeys.WorldInputBlocked;
            objective.text = run.Objective;
            string[] names = { "Cổng", "Bóng", "Nguyền", "Điện" };
            seals.text = string.Join("  ", names.Select((n, i) => (run.Seals[i] ? "<color=#72EFAB>" : "<color=#888888>") + n + "</color>"));
            if(run.SealsOffered) seals.text="Bốn Ấn đã dâng lên ngai vàng";
            wave.text = run.InEncounter && run.CurrentZone <= 4 ? "Đợt " + (run.CurrentWave + 1) + "/3  •  Còn " + run.AliveCount : "";
            if (run.InEncounter && run.PendingSpawns > 0) wave.text += "  •  " + run.PendingSpawns + " đang tới";
            if (run.PendingSealPosition.HasValue)
            {
                Vector2 offset = run.PendingSealPosition.Value-(Vector2)run.Player.position;
                string vertical = offset.y > 1f ? "bắc" : offset.y < -1f ? "nam" : "";
                string horizontal = offset.x > 1f ? "đông" : offset.x < -1f ? "tây" : "";
                wave.text = "Ấn ở phía " + horizontal + " " + vertical + " — " + Mathf.CeilToInt(offset.magnitude) + " m";
            }
            message.text = Time.time < run.MessageUntil ? run.Message : "";
            prompt.text = run.Prompt ?? "";
            ritualMarker.gameObject.SetActive(false);
            if (run.RitualReady)
            {
                Vector2 offset = run.RitualPosition - (Vector2)run.Player.position;
                string direction = (offset.x > 1f ? "đông" : offset.x < -1f ? "tây" : "")
                    + (offset.y > 1f ? " bắc" : offset.y < -1f ? " nam" : "");
                wave.text = "Vòng triệu hồi: " + direction.Trim() + " • " + Mathf.CeilToInt(offset.magnitude) + " m";
                var camera = Camera.main;
                if (camera != null)
                {
                    var point = camera.WorldToViewportPoint(run.RitualPosition);
                    bool visible = point.z > 0f && point.x > .05f && point.x < .95f && point.y > .08f && point.y < .85f;
                    ritualMarker.gameObject.SetActive(visible);
                    if (visible)
                    {
                        ritualMarker.rectTransform.anchorMin = ritualMarker.rectTransform.anchorMax = new Vector2(point.x, point.y);
                        ritualMarker.rectTransform.anchoredPosition = new Vector2(0f, 55f);
                        ritualMarker.text = "▼ VÒNG TRIỆU HỒI\n" + (offset.magnitude <= CryptLevelController.RitualInteractionRadius
                            ? DungeonMerchant.Core.GameplayInput.InteractionLabel + " Dâng bốn Ấn" : "Đến gần để dâng bốn Ấn");
                    }
                }
            }
            var actor = run.Actors.FirstOrDefault(a => a.Definition.tier == CryptEnemyTier.FinalBoss);
            bossRoot.SetActive(actor != null && !run.Victory);
            if (actor == null) return;
            boss.text = "Lãnh Chúa Vực Thẳm  " + actor.Health.CurrentHealth + " / " + actor.Health.MaxHealth;
            var size = bossFill.rectTransform.sizeDelta; size.x = 660f * actor.Health.CurrentHealth / actor.Health.MaxHealth; bossFill.rectTransform.sizeDelta = size;
        }
        private void ExperienceGained(int amount)
        {
            rewardFeedback.text = "+" + amount + " EXP";
            rewardFeedbackUntil = Time.time + 2f;
        }
        private void LevelChanged(int level)
        {
            rewardFeedback.text = "Lên cấp " + level + "! Mở bảng nhân vật để cộng điểm.";
            rewardFeedbackUntil = Time.time + 4f;
        }
        private void OnDestroy()
        {
            if (run == null || run.Stats == null) return;
            run.Stats.ExperienceGained -= ExperienceGained;
            run.Stats.LevelChanged -= LevelChanged;
        }
    }
}
