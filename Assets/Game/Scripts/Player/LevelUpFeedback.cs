using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonMerchant.Player
{
    /// <summary>
    /// Plays the same level-up celebration in every scene (Hub, Crypt, Level 2):
    /// a golden burst on the player, a sound cue and a short banner.
    /// Added to the player at runtime by PlayerHealth, like the other player systems.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LevelUpFeedback : MonoBehaviour
    {
        private const float BannerSeconds = 2.4f;
        private static readonly Color Gold = new Color(1f, 0.82f, 0.3f, 1f);

        private PlayerStats stats;
        private Sprite[] burstFrames;
        private Canvas bannerCanvas;
        private CanvasGroup bannerGroup;
        private TMP_Text bannerTitle, bannerHint;
        private Coroutine bannerRoutine;

        /// <summary>Number of level-ups celebrated this session (used by validation).</summary>
        public int CelebrationCount { get; private set; }

        // Mô tả: Lấy PlayerStats trên nhân vật.
        private void Awake()
        {
            stats = GetComponent<PlayerStats>();
        }

        // Mô tả: Đăng ký sự kiện LevelChanged của PlayerStats.
        private void OnEnable()
        {
            if (stats == null) stats = GetComponent<PlayerStats>();
            if (stats != null) stats.LevelChanged += OnLevelChanged;
        }

        // Mô tả: Hủy đăng ký sự kiện LevelChanged.
        private void OnDisable()
        {
            if (stats != null) stats.LevelChanged -= OnLevelChanged;
        }

        // Mô tả: Xóa canvas banner "LÊN CẤP" khi nhân vật bị hủy.
        private void OnDestroy()
        {
            if (bannerCanvas != null) Destroy(bannerCanvas.gameObject);
        }

        // [TÌM] hiệu ứng lên cấp
        // [TIM] hieu ung len cap
        // [BC-EVENT] Hàm nhận sự kiện LevelChanged: pháo sáng, banner Lên cấp, âm thanh, gợi ý lần đầu.
        // Mô tả: Được gọi khi người chơi lên cấp: đếm số lần, phát âm thanh lên cấp (không có thì dùng âm thanh chiến thắng),
        //   chạy hiệu ứng vòng sáng quanh nhân vật, hiện banner "LÊN CẤP n!" và gợi ý lần đầu về cộng điểm.
        private void OnLevelChanged(int level)
        {
            if (!isActiveAndEnabled) return;
            CelebrationCount++;
            if (!DungeonMerchant.Core.AudioService.Cue("level-up"))
                DungeonMerchant.Core.AudioService.Cue("victory", 0.8f);
            StartCoroutine(PlayBurst());
            ShowBanner(level);
            DungeonMerchant.UI.FirstTimeHints.Show("level-up");
        }

        // Mô tả: Coroutine hiệu ứng vòng xoáy vàng quanh nhân vật trong 0.9 giây: đổi frame, phóng to dần và mờ dần rồi tự xóa.
        private IEnumerator PlayBurst()
        {
            if (burstFrames == null) burstFrames = LoadFrames("PixelFX/soul_vortex");
            SpriteRenderer owner = GetComponent<SpriteRenderer>();
            var go = new GameObject("LevelUp Burst");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            if (owner != null) { sr.sortingLayerID = owner.sortingLayerID; sr.sortingOrder = owner.sortingOrder + 5; }
            sr.color = Gold;

            const float duration = 0.9f;
            float t = 0f;
            while (t < duration && go != null)
            {
                t += Time.deltaTime;
                float k = t / duration;
                if (burstFrames != null && burstFrames.Length > 0)
                    sr.sprite = burstFrames[Mathf.Min(burstFrames.Length - 1, Mathf.FloorToInt(k * burstFrames.Length))];
                go.transform.localScale = Vector3.one * Mathf.Lerp(0.35f, 0.6f, k);
                Color c = Gold; c.a = 1f - Mathf.Clamp01((k - 0.6f) / 0.4f); sr.color = c;
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        // Mô tả: Hiện banner giữa màn hình: tiêu đề "LÊN CẤP n!" và lời nhắc mở bảng nhân vật để cộng điểm tiềm năng.
        private void ShowBanner(int level)
        {
            EnsureBanner();
            bannerTitle.text = "LÊN CẤP " + level + "!";
            bannerHint.text = "Nhận điểm tiềm năng — mở bảng nhân vật để cộng điểm.";
            if (bannerRoutine != null) StopCoroutine(bannerRoutine);
            bannerRoutine = StartCoroutine(FadeBanner());
        }

        // Mô tả: Coroutine hiện banner trong 2.4 giây: hiện dần 0.2 giây, tiêu đề thu nhỏ từ 1.25 về 1, mờ dần 0.5 giây cuối.
        private IEnumerator FadeBanner()
        {
            bannerCanvas.gameObject.SetActive(true);
            float t = 0f;
            while (t < BannerSeconds)
            {
                t += Time.unscaledDeltaTime;
                float fadeIn = Mathf.Clamp01(t / 0.2f);
                float fadeOut = 1f - Mathf.Clamp01((t - (BannerSeconds - 0.5f)) / 0.5f);
                bannerGroup.alpha = Mathf.Min(fadeIn, fadeOut);
                bannerTitle.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.25f, 1f, Mathf.Clamp01(t / 0.25f));
                yield return null;
            }
            bannerCanvas.gameObject.SetActive(false);
            bannerRoutine = null;
        }

        // Mô tả: Dựng (một lần) canvas banner lên cấp bằng code: tấm nền tối, chữ tiêu đề vàng và dòng gợi ý.
        private void EnsureBanner()
        {
            if (bannerCanvas != null) return;
            var root = new GameObject("LevelUp Banner", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            bannerCanvas = root.GetComponent<Canvas>();
            bannerCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            bannerCanvas.sortingOrder = 450;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            bannerGroup = root.GetComponent<CanvasGroup>();
            bannerGroup.blocksRaycasts = false; bannerGroup.interactable = false;

            var plate = new GameObject("Plate", typeof(RectTransform), typeof(Image));
            var plateRect = (RectTransform)plate.transform; plateRect.SetParent(root.transform, false);
            plateRect.anchorMin = plateRect.anchorMax = new Vector2(0.5f, 0.72f);
            plateRect.sizeDelta = new Vector2(620f, 112f);
            var plateImage = plate.GetComponent<Image>(); plateImage.color = new Color(0.06f, 0.04f, 0.09f, 0.82f); plateImage.raycastTarget = false;

            bannerTitle = CreateText(plateRect, "Title", 46f, Gold, new Vector2(0f, 18f), new Vector2(600f, 60f));
            bannerTitle.fontStyle = FontStyles.Bold;
            bannerHint = CreateText(plateRect, "Hint", 20f, new Color(0.93f, 0.88f, 0.76f, 1f), new Vector2(0f, -30f), new Vector2(600f, 30f));
            root.SetActive(false);
        }

        // Mô tả: Tạo một dòng chữ TextMeshPro UI với cỡ, màu, vị trí và kích thước khung cho trước.
        private static TMP_Text CreateText(RectTransform parent, string name, float size, Color color, Vector2 offset, Vector2 box)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = (RectTransform)go.transform; rect.SetParent(parent, false);
            rect.anchoredPosition = offset; rect.sizeDelta = box;
            var text = go.GetComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = size; text.color = color; text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false; text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        // Mô tả: Nạp toàn bộ sprite trong một thư mục Resources và sắp xếp theo tên để làm chuỗi hình động.
        private static Sprite[] LoadFrames(string resourcePath)
        {
            Sprite[] frames = Resources.LoadAll<Sprite>(resourcePath);
            System.Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
            return frames;
        }
    }
}
