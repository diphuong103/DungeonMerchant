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
        [Header("Minimap (HubRefresh/MapHUD art)")]
        [SerializeField] private DungeonMerchant.UI.DungeonMinimap.Art minimapArt;
        [SerializeField, Min(120f)] private float minimapDiameter = 230f;
        private DungeonMerchant.UI.DungeonMinimap minimap;
        private float rewardFeedbackUntil;
        public void Initialize(CryptLevelController owner)
        {
            run = owner;
            run.Stats.ExperienceGained += ExperienceGained;
            run.Stats.LevelChanged += LevelChanged;
            if (canvas == null) Build();
            KeepClearOfHotbar();
            HideStaticKeyHint();
            BuildMinimap();
        }

        // [TÌM] đồng bộ HUD hầm ngục với Hub | ẩn dòng chữ phím tắt cũ
        // Mô tả: Hàng nút TÚI ĐỒ / TẠM DỪNG (DungeonHudSync) thay dòng chữ "B: Túi đồ • Tab…" đã lưu sẵn trong scene.
        private void HideStaticKeyHint()
        {
            if (canvas == null || DungeonMerchant.UI.DungeonHudSync.Instance == null) return;
            Transform hint = canvas.transform.Find("Menu keys");
            if (hint != null) hint.gameObject.SetActive(false);
        }

        // The level hotbar (skills + quick items, with its header labels) fills about the bottom 200 px
        // of the 1080p reference; bottom-anchored texts must start above it.
        private const float MessageTop = 330f, PromptTop = 420f;
        private void KeepClearOfHotbar()
        {
            Raise(message, MessageTop);
            Raise(prompt, PromptTop);
        }
        private static void Raise(TMP_Text text, float top)
        {
            if (text == null) return;
            var rect = text.rectTransform;
            if (rect.anchorMin.y < 0.01f && rect.anchoredPosition.y < top) rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, top);
        }

        private void BuildMinimap()
        {
            if (minimap != null || canvas == null || run.Ground == null) return;
            var wallsTransform = run.Ground.transform.parent != null ? run.Ground.transform.parent.Find("Walls") : null;
            var walls = wallsTransform != null ? wallsTransform.GetComponent<UnityEngine.Tilemaps.Tilemap>() : null;
            minimap = DungeonMerchant.UI.DungeonMinimap.Create((RectTransform)canvas.transform, run.Ground, walls, run.Player,
                minimapArt, minimapDiameter, new Vector2(-24f, -20f));
            // The objective column sits under the map instead of behind it.
            float drop = minimapDiameter + 16f;
            foreach (var text in new[] { objective, seals, wave })
            {
                if (text == null) continue;
                var rect = text.rectTransform;
                if (rect.anchorMin.y > 0.99f && rect.anchoredPosition.y > -drop) rect.anchoredPosition -= new Vector2(0f, drop);
                text.alignment = TextAlignmentOptions.TopRight;
            }
        }

        private void UpdateMinimapObjective()
        {
            if (minimap == null) return;
            if (run.Victory) { minimap.SetObjective(run.RitualPosition, true); return; }
            if (run.RitualReady) { minimap.SetObjective(run.RitualPosition); return; }
            var seal = run.PendingSealPosition;
            if (seal.HasValue) { minimap.SetObjective(seal.Value); return; }
            if (!run.InEncounter)
                for (int i = 0; i < run.Seals.Count; i++)
                    if (!run.Seals[i]) { minimap.SetObjective(run.World(run.Definition.zones[i].triggerCell)); return; }
            minimap.SetObjective(null);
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
            // [TÌM] đồng bộ HUD hầm ngục với Hub: hàng nút TÚI ĐỒ / TẠM DỪNG (DungeonHudSync) thay dòng chữ phím tắt.
            if (DungeonMerchant.UI.DungeonHudSync.Instance == null)
                Text(root.transform, "Menu keys", new Vector2(0f, 1f), new Vector2(32f, -260f), new Vector2(570f, 35f), 20f).text = "B: Túi đồ   •   Tab: Nhân vật   •   P: Tạm dừng";
            message = Text(root.transform, "Message", new Vector2(0.5f, 0f), new Vector2(0f, MessageTop), new Vector2(980f, 95f), 25f);
            message.alignment = TextAlignmentOptions.Center;
            prompt = Text(root.transform, "Interaction", new Vector2(0.5f, 0f), new Vector2(0f, PromptTop), new Vector2(900f, 45f), 26f);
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
        private static readonly string[] SealNames = { "Cổng", "Bóng", "Nguyền", "Điện" };
        private int sealsKey = -1;
        private long waveKey = long.MinValue;
        private int markerKey = -1;
        private int bossHealthKey = -1;
        private DungeonMerchant.UI.BossHealthFrame bossFrame;
        private readonly System.Text.StringBuilder builder = new System.Text.StringBuilder(96);

        // Strings are only rebuilt when the values they show change, so the HUD allocates nothing on quiet frames.
        private void Update()
        {
            if (run == null || objective == null) return;
            if (rewardFeedback.text.Length > 0 && Time.time >= rewardFeedbackUntil) rewardFeedback.text = "";
            canvas.enabled = Time.timeScale>0f && !DungeonMerchant.Core.WorldInputGate.Blocked;
            SetText(objective, run.Objective);
            UpdateSeals();
            UpdateWave();
            SetText(message, Time.time < run.MessageUntil ? run.Message : "");
            SetText(prompt, run.Prompt ?? "");
            UpdateRitualMarker();
            UpdateBoss();
            UpdateMinimapObjective();
        }

        private static void SetText(TMP_Text target, string value)
        {
            if (!string.Equals(target.text, value)) target.text = value;
        }

        private void UpdateSeals()
        {
            int key = run.SealsOffered ? 1 << 8 : 0;
            for (int i = 0; i < run.Seals.Count; i++) if (run.Seals[i]) key |= 1 << i;
            if (key == sealsKey) return;
            sealsKey = key;
            if (run.SealsOffered) { seals.text = "Bốn Ấn đã dâng lên ngai vàng"; return; }
            builder.Clear();
            for (int i = 0; i < SealNames.Length; i++)
            {
                if (i > 0) builder.Append("  ");
                builder.Append(i < run.Seals.Count && run.Seals[i] ? "<color=#72EFAB>" : "<color=#888888>").Append(SealNames[i]).Append("</color>");
            }
            seals.text = builder.ToString();
        }

        private static string Direction(Vector2 offset, bool keepEmptyParts)
        {
            string vertical = offset.y > 1f ? "bắc" : offset.y < -1f ? "nam" : "";
            string horizontal = offset.x > 1f ? "đông" : offset.x < -1f ? "tây" : "";
            if (keepEmptyParts) return horizontal + " " + vertical;
            return (horizontal + (vertical.Length > 0 ? " " + vertical : "")).Trim();
        }

        private static int DirectionCode(Vector2 offset)
        {
            int v = offset.y > 1f ? 1 : offset.y < -1f ? 2 : 0;
            int h = offset.x > 1f ? 1 : offset.x < -1f ? 2 : 0;
            return v * 3 + h;
        }

        private void UpdateWave()
        {
            // Mode: 3 ritual, 2 pending seal, 1 encounter, 0 none. Each packs the values its text shows.
            long key;
            Vector2 offset = Vector2.zero;
            if (run.RitualReady)
            {
                offset = run.RitualPosition - (Vector2)run.Player.position;
                key = 3L << 60 | (long)DirectionCode(offset) << 32 | (uint)Mathf.CeilToInt(offset.magnitude);
            }
            else if (run.PendingSealPosition.HasValue)
            {
                offset = run.PendingSealPosition.Value - (Vector2)run.Player.position;
                key = 2L << 60 | (long)DirectionCode(offset) << 32 | (uint)Mathf.CeilToInt(offset.magnitude);
            }
            else if (run.InEncounter)
            {
                bool showWave = run.CurrentZone <= 4;
                key = 1L << 60 | (showWave ? 1L << 59 : 0) | (long)(run.CurrentWave & 0xFF) << 40 | (long)(run.AliveCount & 0xFFFF) << 20 | (uint)(run.PendingSpawns & 0xFFFFF);
            }
            else key = 0;
            if (key == waveKey) return;
            waveKey = key;
            long mode = key >> 60;
            if (mode == 3)
                wave.text = "Vòng triệu hồi: " + Direction(offset, false) + " • " + Mathf.CeilToInt(offset.magnitude) + " m";
            else if (mode == 2)
                wave.text = "Ấn ở phía " + Direction(offset, true) + " — " + Mathf.CeilToInt(offset.magnitude) + " m";
            else if (mode == 1)
            {
                builder.Clear();
                if (run.CurrentZone <= 4) builder.Append("Đợt ").Append(run.CurrentWave + 1).Append("/3  •  Còn ").Append(run.AliveCount);
                if (run.PendingSpawns > 0) builder.Append("  •  ").Append(run.PendingSpawns).Append(" đang tới");
                wave.text = builder.ToString();
            }
            else wave.text = "";
        }

        private void UpdateRitualMarker()
        {
            bool visible = false;
            if (run.RitualReady)
            {
                var camera = Camera.main;
                if (camera != null)
                {
                    var point = camera.WorldToViewportPoint(run.RitualPosition);
                    visible = point.z > 0f && point.x > .05f && point.x < .95f && point.y > .08f && point.y < .85f;
                    if (visible)
                    {
                        ritualMarker.rectTransform.anchorMin = ritualMarker.rectTransform.anchorMax = new Vector2(point.x, point.y);
                        ritualMarker.rectTransform.anchoredPosition = new Vector2(0f, 55f);
                        Vector2 offset = run.RitualPosition - (Vector2)run.Player.position;
                        int key = offset.magnitude <= CryptLevelController.RitualInteractionRadius ? 1 : 0;
                        if (key != markerKey)
                        {
                            markerKey = key;
                            ritualMarker.text = "▼ VÒNG TRIỆU HỒI\n" + (key == 1
                                ? DungeonMerchant.Core.GameplayInput.InteractionLabel + " Dâng bốn Ấn" : "Đến gần để dâng bốn Ấn");
                        }
                    }
                }
            }
            if (!visible) markerKey = -1; // rebuild on next show, picking up any rebinding of Interact
            if (ritualMarker.gameObject.activeSelf != visible) ritualMarker.gameObject.SetActive(visible);
        }

        private void UpdateBoss()
        {
            CryptEnemyCombat bossActor = null;
            var actors = run.Actors;
            for (int i = 0; i < actors.Count; i++)
                if (actors[i] != null && actors[i].Definition.tier == CryptEnemyTier.FinalBoss) { bossActor = actors[i]; break; }
            bool show = bossActor != null && !run.Victory;
            // [TÌM] khung máu boss màn 1 | [TIM] khung mau boss man 1
            // Framed boss bar (portrait, phase, damage trail) replaces the plain title + thin line.
            if (bossFrame == null && canvas != null)
                bossFrame = DungeonMerchant.UI.BossHealthFrame.Create((RectTransform)canvas.transform, objective != null ? objective.font : null);
            if (bossFrame != null)
            {
                if (bossRoot.activeSelf) bossRoot.SetActive(false);
                bossFrame.Show(show);
                if (bossActor == null) return;
                var sprite = bossActor.GetComponent<SpriteRenderer>();
                bossFrame.Set(bossActor.Definition.displayName, sprite != null ? sprite.sprite : null,
                    bossActor.Health.CurrentHealth, bossActor.Health.MaxHealth,
                    run.BossPhaseTwo ? "GIAI ĐOẠN 2 · CUỒNG NỘ" : "GIAI ĐOẠN 1");
                return;
            }
            if (bossRoot.activeSelf != show) bossRoot.SetActive(show);
            if (bossActor == null) return;
            int current = bossActor.Health.CurrentHealth, max = bossActor.Health.MaxHealth;
            int key = current * 100003 + max;
            if (key == bossHealthKey) return;
            bossHealthKey = key;
            boss.text = "Lãnh Chúa Vực Thẳm  " + current + " / " + max;
            var size = bossFill.rectTransform.sizeDelta; size.x = 660f * current / max; bossFill.rectTransform.sizeDelta = size;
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
