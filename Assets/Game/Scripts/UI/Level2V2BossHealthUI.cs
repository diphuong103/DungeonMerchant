using DungeonMerchant.Enemies;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonMerchant.UI
{
    // [TÌM] thanh máu boss màn 2
    // [TIM] thanh mau boss man 2
    // [BC-UI][BC-BOSS] Thanh máu boss Level 2.
    /// <summary>Ornate, fixed-screen boss health bar for the Level 2 V2 encounter.</summary>
    [DisallowMultipleComponent]
    public sealed class Level2V2BossHealthUI : MonoBehaviour
    {
        [SerializeField] private Sprite bossFrame;
        [SerializeField] private Sprite bossFillSprite;
        [SerializeField] private Sprite bossBarFull;
        [SerializeField] private Sprite phaseDiamondEmpty;
        [SerializeField] private Sprite phaseDiamondLit;

        private const int PhaseCount = 5;
        private EnemyBrain boss;
        [Header("Canvas objects, saved in the scene. Missing ones are rebuilt at startup.")]
        [SerializeField] private GameObject panel;
        [SerializeField] private RectTransform panelRect;
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private Canvas canvas;
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text value;
        [SerializeField] private Image[] phaseDiamonds = new Image[PhaseCount];
        private int litPhaseCount = -1;
        // [TÌM] khung máu boss đồng bộ màn 1 | [TIM] khung mau boss dong bo man 1
        // Khung máu boss cố định giữa-trên màn hình, dùng chung với màn 1 (BossHealthFrame).
        // Hiện khi boss trong tầm nhìn và giữ thêm vài giây sau khi boss ra khỏi màn hình.
        private BossHealthFrame topFrame;
        private float topFrameVisibleUntil;
        private const float TopFrameLinger = 4f;

        // Mô tả: Dựng thanh máu boss nếu chưa có trong prefab và tìm boss màn 2.
        private void Awake()
        {
            if (panel == null) Build();
            FindBoss();
        }

        // Mô tả: Mỗi khung hình: ẩn thanh khi chưa có boss, boss chưa khởi tạo hoặc đã chết.
        //   Đặt thanh trên đầu boss (ẩn nếu boss ngoài màn hình), cập nhật phần trăm máu (màu đỏ sẫm → cam),
        //   tên boss, số máu 'hiện tại / tối đa' và 5 viên kim cương giai đoạn sáng theo tỉ lệ máu.
        private void Update()
        {
            if (boss == null) FindBoss();
            if (panel == null) return;
            if (boss == null || !boss.gameObject.activeInHierarchy || !boss.IsInitialized || boss.IsDead)
            {
                panel.SetActive(false);
                if (topFrame != null) { topFrame.Show(false); topFrameVisibleUntil = 0f; }
                return;
            }

            if (UpdateTopFrame()) { panel.SetActive(false); return; }

            panel.SetActive(true);
            if (!PlaceAboveBoss())
            {
                panel.SetActive(false);
                return;
            }
            float ratio = boss.MaxHealth > 0 ? Mathf.Clamp01((float)boss.CurrentHealth / boss.MaxHealth) : 0f;
            fill.fillAmount = ratio;
            fill.color = Color.Lerp(new Color(0.48f, 0.06f, 0.045f), new Color(1f, 0.24f, 0.11f), ratio);
            title.text = GetBossTitle(boss.gameObject.name);
            value.text = boss.CurrentHealth.ToString("N0") + " / " + boss.MaxHealth.ToString("N0");

            int litCount = Mathf.Clamp(Mathf.CeilToInt(ratio * PhaseCount), 0, PhaseCount);
            if (litPhaseCount != litCount)
            {
                litPhaseCount = litCount;
                for (int i = 0; i < phaseDiamonds.Length; i++)
                    phaseDiamonds[i].sprite = i < litCount ? phaseDiamondLit : phaseDiamondEmpty;
            }
        }

        // Mô tả: Cập nhật khung máu boss giữa-trên (giống màn 1). Trả true nếu khung đang dùng (thanh nổi trên đầu boss bị ẩn);
        //   false nếu không tạo được khung (khi đó giữ thanh nổi cũ làm dự phòng).
        private bool UpdateTopFrame()
        {
            if (topFrame == null && canvasRect != null)
                topFrame = BossHealthFrame.Create(canvasRect, title != null ? title.font : TMP_Settings.defaultFontAsset);
            if (topFrame == null) return false;
            if (BossOnScreen()) topFrameVisibleUntil = Time.time + TopFrameLinger;
            bool show = Time.time <= topFrameVisibleUntil;
            topFrame.Show(show);
            if (show)
            {
                SpriteRenderer sprite = boss.GetComponent<SpriteRenderer>();
                if (sprite == null) sprite = boss.GetComponentInChildren<SpriteRenderer>();
                float ratio = boss.MaxHealth > 0 ? Mathf.Clamp01((float)boss.CurrentHealth / boss.MaxHealth) : 0f;
                int segment = Mathf.Clamp(Mathf.CeilToInt(ratio * PhaseCount), 1, PhaseCount);
                topFrame.Set(GetBossTitle(boss.gameObject.name), sprite != null ? sprite.sprite : null,
                    boss.CurrentHealth, boss.MaxHealth, "SINH LỰC " + segment + "/" + PhaseCount, 0f);
            }
            return true;
        }

        // Mô tả: Boss có nằm trong khung hình camera chính không (dựa trên tâm sprite).
        private bool BossOnScreen()
        {
            Camera camera = Camera.main;
            if (camera == null) return false;
            SpriteRenderer bossRenderer = boss.GetComponent<SpriteRenderer>();
            if (bossRenderer == null) bossRenderer = boss.GetComponentInChildren<SpriteRenderer>();
            Vector3 point = bossRenderer != null ? bossRenderer.bounds.center : boss.transform.position;
            Vector3 view = camera.WorldToViewportPoint(point);
            return view.z > 0f && view.x > -0.05f && view.x < 1.05f && view.y > -0.05f && view.y < 1.05f;
        }

        // Mô tả: Tìm EnemyBrain có IsBoss trong cảnh (kể cả đang ẩn).
        private void FindBoss()
        {
            foreach (EnemyBrain candidate in FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (candidate.IsBoss) { boss = candidate; return; }
        }

        // Mô tả: Chiếu đỉnh sprite boss sang tọa độ màn hình, kẹp để thanh không tràn khỏi mép màn hình,
        //   rồi đổi sang tọa độ cục bộ của Canvas. Trả false nếu boss ngoài màn hình hoặc thiếu tham chiếu.
        private bool PlaceAboveBoss()
        {
            Camera camera = Camera.main;
            SpriteRenderer bossRenderer = boss.GetComponent<SpriteRenderer>();
            if (bossRenderer == null) bossRenderer = boss.GetComponentInChildren<SpriteRenderer>();
            if (camera == null || canvasRect == null || panelRect == null || bossRenderer == null) return false;

            Vector3 head = bossRenderer.bounds.max;
            head.x = bossRenderer.bounds.center.x;
            head.z = boss.transform.position.z;
            Vector3 screen = camera.WorldToScreenPoint(head);
            if (screen.z <= 0f || screen.x < 0f || screen.x > Screen.width || screen.y < 0f || screen.y > Screen.height)
                return false;

            float scale = canvas != null ? canvas.scaleFactor : 1f;
            float width = panelRect.rect.width * panelRect.localScale.x * scale;
            float height = panelRect.rect.height * panelRect.localScale.y * scale;
            const float edgePadding = 8f;
            screen.x = Mathf.Clamp(screen.x, width * .5f + edgePadding, Screen.width - width * .5f - edgePadding);
            screen.y = Mathf.Clamp(screen.y + 8f * scale, edgePadding, Screen.height - height - edgePadding);

            Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect,
                    new Vector2(screen.x, screen.y), uiCamera, out Vector2 localPoint)) return false;
            panelRect.anchoredPosition = localPoint;
            return true;
        }

        // Mô tả: Tạo thanh máu boss bằng code (có thể chạy từ menu chuột phải 'Create Editable Boss Bar'):
        //   khung ảnh, nền + chữ tên boss, nền + thanh máu dạng Filled ngang, chữ số máu, 5 viên kim cương giai đoạn.
        [ContextMenu("Create Editable Boss Bar")]
        private void Build()
        {
            var root = transform as RectTransform;
            if (root == null) return;
            canvas = GetComponent<Canvas>();
            if (canvas == null) canvas = GetComponentInParent<Canvas>();
            canvasRect = canvas != null ? canvas.transform as RectTransform : root;

            panel = new GameObject("Boss Health Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rect = panelRect = (RectTransform)panel.transform;
            rect.SetParent(root, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.pivot = new Vector2(.5f, 0f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(560f, 208f);
            rect.localScale = new Vector3(.5f, .5f, 1f);

            var art = panel.GetComponent<Image>();
            art.sprite = bossBarFull != null ? bossBarFull : bossFrame;
            art.type = Image.Type.Simple;
            art.preserveAspect = true;
            art.color = Color.white;
            art.raycastTarget = false;

            // Mask the baked-in sample title while preserving the ornate plaque around it.
            CreateImage("Boss Name Backing", rect, null, new Vector2(150f, -86f),
                new Vector2(260f, 20f), new Color(.16f, .075f, .035f, 1f));
            title = MakeCenteredText("Boss Name", rect, new Vector2(0f, -85f), new Vector2(300f, 22f),
                16f, new Color(1f, .79f, .34f));

            // The bar art contains a sample fill; cover only its inner channel and draw live health there.
            RectTransform healthBack = CreateImage("Boss HP Background", rect, null,
                new Vector2(44f, -118f), new Vector2(472f, 32f), new Color(.075f, .018f, .024f, 1f)).rectTransform;
            RectTransform fillRect = CreateImage("Boss HP Fill", healthBack, bossFillSprite,
                new Vector2(3f, -3f), new Vector2(466f, 26f), Color.white).rectTransform;
            fillRect.anchorMin = new Vector2(0f, 1f);
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.pivot = new Vector2(0f, 1f);
            fill = fillRect.GetComponent<Image>();
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;

            value = MakeCenteredText("Boss HP Value", healthBack, new Vector2(0f, 0f),
                new Vector2(472f, 32f), 12f, Color.white);

            RectTransform phaseBack = CreateImage("Boss Phase Backing", rect, null,
                new Vector2(186f, -151f), new Vector2(188f, 34f), new Color(.055f, .02f, .03f, .96f)).rectTransform;
            for (int i = 0; i < PhaseCount; i++)
            {
                float x = 7f + i * 37f;
                Image diamond = CreateImage("Boss Phase " + (i + 1), phaseBack, phaseDiamondLit,
                    new Vector2(x, -4f), new Vector2(23f, 26f), Color.white);
                phaseDiamonds[i] = diamond;
            }

            panel.SetActive(false);
        }

        // Mô tả: Đổi tên GameObject boss thành tiêu đề hiển thị; boss orc/cự thần → 'CỰ THẦN ĐẦM LẦY'.
        private static string GetBossTitle(string objectName)
        {
            string normalized = objectName.ToLowerInvariant();
            if (normalized.Contains("orc") || normalized.Contains("cự thần")) return "CỰ THẦN ĐẦM LẦY";
            return objectName.Replace('_', ' ').ToUpperInvariant();
        }

        // Mô tả: Tạo một Image UI con, neo góc trên-trái, với vị trí, kích thước, sprite và màu cho trước (không nhận click).
        private static Image CreateImage(string name, RectTransform parent, Sprite sprite, Vector2 topLeftPosition,
            Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = topLeftPosition;
            rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.color = color;
            image.raycastTarget = false;
            image.preserveAspect = sprite != null;
            return image;
        }

        // Mô tả: Tạo một chữ TextMeshPro căn giữa, neo cạnh trên, cỡ chữ và màu cho trước, không xuống dòng.
        private static TMP_Text MakeCenteredText(string name, RectTransform parent, Vector2 pos, Vector2 size,
            float fontSize, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1f);
            rect.pivot = new Vector2(.5f, 1f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            var text = go.GetComponent<TMP_Text>();
            text.font = TMP_Settings.defaultFontAsset;
            text.text = "CỰ THẦN ĐẦM LẦY";
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }
    }
}
