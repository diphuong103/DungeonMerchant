using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DungeonMerchant.Core
{
    // [TÌM] chuyển scene | màn hình tải
    // [TIM] chuyen scene | man hinh tai
    // [BC-SCENE] Chuyển scene có màn hình tải: Load() -> coroutine Run(): làm tối (fade) -> LoadSceneAsync(allowSceneActivation=false) -> thanh tiến độ -> kích hoạt scene -> sáng lại.
    /// <summary>
    /// Scene transitions with a fade and a loading bar. Loads asynchronously so the large hub
    /// scene does not freeze the last frame of the previous scene. Uses unscaled time, so it
    /// also works from pause and result screens.
    /// </summary>
    public sealed class SceneLoader : MonoBehaviour
    {
        private const float FadeSeconds = 0.25f;
        private static SceneLoader instance;

        private CanvasGroup group;
        private Image barFill;
        private TMP_Text label;

        public static bool IsLoading { get; private set; }

        // Mô tả: Chuyển sang scene theo tên, có màn hình tải. Bỏ qua nếu đang tải hoặc scene không có trong Build Settings.
        /// <summary>Loads by scene name or path. Returns false if the scene is not in the build or a load is running.</summary>
        public static bool Load(string scene)
        {
            if (string.IsNullOrWhiteSpace(scene) || IsLoading) return false;
            if (!Application.CanStreamedLevelBeLoaded(scene)) { Debug.LogError("SceneLoader: scene not in build: " + scene); return false; }
            Ensure().StartCoroutine(instance.Run(scene, -1));
            return true;
        }

        // Mô tả: Chuyển sang scene theo số thứ tự trong Build Settings, có màn hình tải.
        public static bool Load(int buildIndex)
        {
            if (buildIndex < 0 || buildIndex >= SceneManager.sceneCountInBuildSettings || IsLoading) return false;
            Ensure().StartCoroutine(instance.Run(null, buildIndex));
            return true;
        }

        // Mô tả: Unity tự gọi khi bắt đầu chạy game: xóa instance và cờ đang tải của lần chạy trước.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { instance = null; IsLoading = false; }

        // Mô tả: Tạo (một lần) Canvas màn hình tải nằm trên cùng (sortingOrder 32000), không bị xóa khi đổi scene (DontDestroyOnLoad).
        private static SceneLoader Ensure()
        {
            if (instance != null) return instance;
            var root = new GameObject("Scene Loader", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            DontDestroyOnLoad(root);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            instance = root.AddComponent<SceneLoader>();
            instance.Build((RectTransform)root.transform);
            root.SetActive(true);
            instance.group.alpha = 0f;
            instance.group.blocksRaycasts = false;
            return instance;
        }

        // Mô tả: Dựng giao diện màn hình tải bằng code: nền tối, thanh tiến độ có viền và dòng chữ "ĐANG TẢI...".
        private void Build(RectTransform root)
        {
            group = GetComponent<CanvasGroup>();
            var black = NewImage("Backdrop", root, new Color(0.02f, 0.015f, 0.03f, 1f));
            Stretch(black.rectTransform);

            var barBack = NewImage("Bar Back", root, new Color(0.16f, 0.12f, 0.2f, 1f));
            var backRect = barBack.rectTransform;
            backRect.anchorMin = backRect.anchorMax = new Vector2(0.5f, 0.16f);
            backRect.sizeDelta = new Vector2(560f, 14f);
            barBack.gameObject.AddComponent<Outline>().effectColor = new Color(0.86f, 0.62f, 0.25f, 0.8f);

            barFill = NewImage("Bar Fill", backRect, new Color(1f, 0.78f, 0.3f, 1f));
            var fillRect = barFill.rectTransform;
            fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.offsetMin = new Vector2(2f, 2f); fillRect.offsetMax = new Vector2(0f, -2f);

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var textRect = (RectTransform)textGo.transform; textRect.SetParent(root, false);
            textRect.anchorMin = textRect.anchorMax = new Vector2(0.5f, 0.16f);
            textRect.anchoredPosition = new Vector2(0f, 34f); textRect.sizeDelta = new Vector2(600f, 40f);
            label = textGo.GetComponent<TextMeshProUGUI>();
            label.font = TMP_Settings.defaultFontAsset;
            label.fontSize = 26f; label.color = new Color(1f, 0.82f, 0.4f, 1f);
            label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false;
            label.text = "ĐANG TẢI...";
        }

        // [BC-SCENE] Coroutine tải scene bất đồng bộ: game không bị đứng hình trong lúc tải.
        // Mô tả: Coroutine chuyển scene: chặn click -> làm tối dần -> LoadSceneAsync với allowSceneActivation = false
        //   (tải ngầm tới 90%, cập nhật thanh tiến độ) -> cho phép kích hoạt scene -> chờ xong -> sáng dần, mở lại click.
        private IEnumerator Run(string scene, int buildIndex)
        {
            IsLoading = true;
            group.blocksRaycasts = true;
            SetProgress(0f);
            yield return FadeTo(1f);

            AsyncOperation op = scene != null ? SceneManager.LoadSceneAsync(scene) : SceneManager.LoadSceneAsync(buildIndex);
            if (op == null) { IsLoading = false; yield return FadeTo(0f); group.blocksRaycasts = false; yield break; }
            op.allowSceneActivation = false;
            // Unity stops at 0.9 until activation is allowed.
            while (op.progress < 0.9f)
            {
                SetProgress(op.progress / 0.9f);
                yield return null;
            }
            SetProgress(1f);
            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;
            // Give the new scene one frame to run Awake/Start before revealing it.
            yield return null;
            IsLoading = false;
            yield return FadeTo(0f);
            group.blocksRaycasts = false;
        }

        // Mô tả: Đổi độ mờ của màn hình tải tới giá trị đích trong 0.25 giây (dùng thời gian thực để chạy được cả khi game tạm dừng).
        private IEnumerator FadeTo(float target)
        {
            float start = group.alpha;
            for (float t = 0f; t < FadeSeconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(start, target, t / FadeSeconds);
                yield return null;
            }
            group.alpha = target;
        }

        // Mô tả: Cập nhật độ dài thanh tiến độ và phần trăm hiển thị.
        private void SetProgress(float value)
        {
            if (barFill != null) barFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
            if (label != null) label.text = "ĐANG TẢI...  " + Mathf.RoundToInt(Mathf.Clamp01(value) * 100f) + "%";
        }

        // Mô tả: Tạo một Image UI có màu cho trước, gắn vào RectTransform cha.
        private static Image NewImage(string name, RectTransform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform; rect.SetParent(parent, false);
            var image = go.GetComponent<Image>(); image.color = color;
            return image;
        }

        // Mô tả: Kéo giãn RectTransform phủ kín đối tượng cha.
        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
