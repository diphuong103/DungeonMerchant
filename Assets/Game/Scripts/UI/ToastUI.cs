using System.Collections.Generic;
using DungeonMerchant.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DungeonMerchant.UI
{
    /// <summary>
    /// Persistent overlay created at startup. Shows short messages raised through
    /// <see cref="GameNotifications"/> and, if the player save cannot be loaded, a modal
    /// that offers a fresh profile (the unreadable file is kept as .corrupt) or quitting.
    /// Gameplay code never references this class.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ToastUI : MonoBehaviour
    {
        private const float ShowSeconds = 2.4f;
        private const float FadeSeconds = 0.25f;
        private const int MaxQueued = 4;

        private static ToastUI instance;

        private readonly Queue<string> queue = new Queue<string>();
        private CanvasGroup toastGroup;
        private TMP_Text toastText;
        private float shownAt = -1f;
        private GameObject modal;
        private TMP_Text modalBody;
        private Button newProfileButton;
        private float timeScaleBeforeModal = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession() { instance = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null) return;
            new GameObject("Game Services - Notifications").AddComponent<ToastUI>();
        }

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            Build();
            GameNotifications.Raised += Enqueue;
            PlayerSaveAgent.LoadFailed += ShowLoadFailure;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            if (instance != this) return;
            GameNotifications.Raised -= Enqueue;
            PlayerSaveAgent.LoadFailed -= ShowLoadFailure;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // The agent may fail before this overlay subscribed (execution order); catch up.
            if (PlayerSaveAgent.LoadFailureMessage != null) ShowLoadFailure(PlayerSaveAgent.LoadFailureMessage);
        }

        private void Enqueue(string message)
        {
            if (queue.Count >= MaxQueued) queue.Dequeue();
            queue.Enqueue(message);
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            if (shownAt < 0f)
            {
                if (queue.Count == 0) return;
                toastText.text = queue.Dequeue();
                shownAt = now;
            }
            float age = now - shownAt;
            float alpha = age < FadeSeconds ? age / FadeSeconds
                : age > ShowSeconds - FadeSeconds ? Mathf.Clamp01((ShowSeconds - age) / FadeSeconds) : 1f;
            toastGroup.alpha = alpha;
            if (age >= ShowSeconds)
            {
                toastGroup.alpha = 0f;
                shownAt = -1f;
            }
        }

        // ---------------------------------------------------------------- Load failure

        private void ShowLoadFailure(string reason)
        {
            if (modal.activeSelf) return;
            modalBody.text =
                "Không thể đọc dữ liệu lưu và bản sao lưu.\n" +
                "Việc lưu và chuyển màn đã tạm dừng để bảo vệ tệp hiện có.\n\n" +
                "<size=80%><color=#B8B8B8>" + reason + "</color></size>";
            timeScaleBeforeModal = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            modal.SetActive(true);
            EnsureEventSystem();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(newProfileButton.gameObject);
        }

        private void StartNewProfile()
        {
            if (!PlayerSaveAgent.ResetProfile(currentSaveIsCorrupt: true))
            {
                modalBody.text = "Không thể tạo hồ sơ mới. Kiểm tra quyền ghi thư mục lưu rồi thử lại.";
                return;
            }
            modal.SetActive(false);
            Time.timeScale = timeScaleBeforeModal;
            DungeonMerchant.Core.SceneLoader.Load(SceneManager.GetActiveScene().buildIndex);
        }

        private void Quit()
        {
            Time.timeScale = timeScaleBeforeModal;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null) return;
            new GameObject("Notifications EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        // ---------------------------------------------------------------- Layout

        private void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            // Toast: top-centre pill that never blocks clicks.
            var toast = Panel("Toast", transform, new Color(0.06f, 0.05f, 0.04f, 0.86f));
            var toastRect = toast.rectTransform;
            toastRect.anchorMin = toastRect.anchorMax = new Vector2(0.5f, 1f);
            toastRect.pivot = new Vector2(0.5f, 1f);
            toastRect.anchoredPosition = new Vector2(0f, -150f);
            toastRect.sizeDelta = new Vector2(760f, 64f);
            toast.raycastTarget = false;
            toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;
            toastGroup.interactable = false;
            toastText = Label("Text", toast.transform, 26f, new Color(1f, 0.9f, 0.65f));
            Stretch(toastText.rectTransform, 16f);

            // Modal: dims the screen and blocks input until the player chooses.
            var dim = Panel("Save Recovery", transform, new Color(0f, 0f, 0f, 0.78f));
            Stretch(dim.rectTransform, 0f);
            modal = dim.gameObject;
            var box = Panel("Dialog", dim.transform, new Color(0.11f, 0.09f, 0.07f, 0.97f));
            box.rectTransform.sizeDelta = new Vector2(900f, 470f);
            var title = Label("Title", box.transform, 38f, new Color(1f, 0.78f, 0.42f));
            title.text = "DỮ LIỆU LƯU BỊ HỎNG";
            Place(title.rectTransform, new Vector2(0f, 170f), new Vector2(820f, 60f));
            modalBody = Label("Body", box.transform, 26f, new Color(0.93f, 0.9f, 0.84f));
            Place(modalBody.rectTransform, new Vector2(0f, 30f), new Vector2(820f, 200f));
            newProfileButton = MakeButton("Bắt đầu mới", box.transform, new Vector2(-190f, -160f), StartNewProfile);
            var quit = MakeButton("Thoát", box.transform, new Vector2(190f, -160f), Quit);
            var nav = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = quit };
            newProfileButton.navigation = nav;
            quit.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = newProfileButton };
            modal.SetActive(false);
        }

        private static Image Panel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text Label(string name, Transform parent, float size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            return text;
        }

        private static Button MakeButton(string caption, Transform parent, Vector2 position, UnityEngine.Events.UnityAction onClick)
        {
            var image = Panel(caption, parent, new Color(0.36f, 0.24f, 0.12f, 1f));
            Place(image.rectTransform, position, new Vector2(320f, 70f));
            var button = image.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 0.85f, 0.6f);
            colors.selectedColor = new Color(1f, 0.85f, 0.6f);
            button.colors = colors;
            button.onClick.AddListener(onClick);
            var label = Label("Label", image.transform, 28f, Color.white);
            label.text = caption;
            Stretch(label.rectTransform, 6f);
            return button;
        }

        private static void Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
