using System;
using System.Collections.Generic;
using DungeonMerchant.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DungeonMerchant.UI
{
    // [TÌM] sổ tay hướng dẫn
    // [TIM] so tay huong dan
    // [BC-GUIDE] Sổ tay hướng dẫn (F1) + thẻ gợi ý; UI dựng bằng code, nội dung trong Resources/GameGuide.asset.
    /// <summary>
    /// Persistent owner of the guide window (story and how-to-play pages) and of the first-time hint
    /// card. The guide opens after "Chơi mới", from the title menu and with F1 during play.
    /// Hint cards never pause the game; they fade out on their own or with "ĐÃ HIỂU".
    /// </summary>
    [DefaultExecutionOrder(-900)] // Reads Cancel before menus so Esc closes only the guide.
    public sealed class GameGuideService : MonoBehaviour, IWorldInputBlocker
    {
        public static GameGuideService Instance { get; private set; }

        private const string TitleScene = "Intro";
        private const float SceneHintDelay = 1.6f;
        private static readonly Color Gold = new Color(1f, 0.8f, 0.36f, 1f);
        private static readonly Color Cream = new Color(0.95f, 0.9f, 0.8f, 1f);
        private static readonly Color Muted = new Color(0.72f, 0.66f, 0.58f, 1f);
        private static readonly Color Panel = new Color(0.07f, 0.045f, 0.1f, 0.97f);

        private RectTransform canvasRoot;

        // Hint card
        private RectTransform card;
        private CanvasGroup cardGroup;
        private TMP_Text cardTitle, cardBody;
        private Image timerFill;
        private readonly Queue<GameGuideContent.Hint> queue = new Queue<GameGuideContent.Hint>();
        private GameGuideContent.Hint current;
        private float shownFor, duration, fadeOut = -1f, nextHintAt;
        private string pendingSceneHint;
        private float pendingSceneHintAt;

        // Guide window
        private RectTransform guideRoot;
        private TMP_Text pageTitle, pageBody, pageCounter, closeLabel;
        private ScrollRect scroll;
        private Button prevButton, nextButton, closeButton;
        private readonly List<Button> tabButtons = new List<Button>();
        private int pageIndex;
        private bool firstRun;
        private Action onClosed;
        private bool pausedByGuide;
        private float previousTimeScale = 1f;
        private GameObject previousSelection;

        // Mô tả: Sổ hướng dẫn đang mở.
        public bool IsGuideOpen => guideRoot != null && guideRoot.gameObject.activeSelf;
        // Mô tả: Chặn input gameplay (WorldInputGate) khi sổ hướng dẫn đang mở.
        public bool BlocksWorldInput => IsGuideOpen;
        // Mô tả: Đang hiện thẻ gợi ý lần đầu.
        public bool IsHintVisible => current != null;
        // Mô tả: Id của thẻ gợi ý đang hiện (null nếu không có).
        public string CurrentHintId => current != null ? current.id : null;

        // Mô tả: Reset singleton khi vào Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession() { Instance = null; }

        // Mô tả: Tự tạo dịch vụ hướng dẫn trước khi nạp scene đầu tiên.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap() => EnsureInstance();

        // Mô tả: Trả singleton dịch vụ hướng dẫn, tạo GameObject mới nếu chưa có.
        public static GameGuideService EnsureInstance()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("Game Services - Guide");
            return go.AddComponent<GameGuideService>();
        }

        // Mô tả: Singleton tồn tại qua các scene; đăng ký sự kiện nạp scene và chặn input khi mở sổ.
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += SceneLoaded;
            WorldInputGate.Register(this);
        }

        // Mô tả: Hủy đăng ký sự kiện và xóa singleton.
        private void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= SceneLoaded;
            WorldInputGate.Unregister(this);
            Instance = null;
        }

        // Mô tả: Khi vào scene mới: đóng sổ nếu đang mở, hẹn 1.6 giây sau hiện gợi ý giới thiệu scene (trừ màn hình mở đầu).
        private void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            if (IsGuideOpen) CloseGuide();
            pendingSceneHint = scene.name == TitleScene ? null : "scene-" + scene.name;
            pendingSceneHintAt = Time.unscaledTime + SceneHintDelay;
        }

        // Mô tả: Đang mở sổ: xử lý phím (Esc/F1/mũi tên). Không mở: bấm F1 để mở sổ (trừ màn hình mở đầu),
        //   hiện gợi ý scene khi đến hạn và cập nhật thẻ gợi ý.
        private void Update()
        {
            if (IsGuideOpen)
            {
                UpdateGuideInput();
                if (cardGroup != null) cardGroup.alpha = 0f;
                return;
            }
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f1Key.wasPressedThisFrame && SceneManager.GetActiveScene().name != TitleScene
                && !GameInputService.IsRebinding)
            {
                OpenGuide(false, null);
                return;
            }
            if (pendingSceneHint != null && Time.unscaledTime >= pendingSceneHintAt && Time.timeScale > 0f)
            {
                string id = pendingSceneHint;
                pendingSceneHint = null;
                FirstTimeHints.Show(id);
            }
            UpdateHintCard();
        }

        // ------------------------------------------------------------------ Hint card

        // Mô tả: Xếp một thẻ gợi ý vào hàng đợi để hiện lần lượt.
        public void QueueHint(GameGuideContent.Hint hint)
        {
            if (hint == null) return;
            queue.Enqueue(hint);
        }

        // Mô tả: Nút 'ĐÃ HIỂU': bắt đầu ẩn thẻ gợi ý đang hiện.
        /// <summary>Closes the visible hint early ("ĐÃ HIỂU").</summary>
        public void DismissHint()
        {
            if (current != null && fadeOut < 0f) fadeOut = 0f;
        }

        // Mô tả: Hiện thẻ gợi ý tiếp theo trong hàng đợi (thời gian hiện 8–22 giây theo độ dài chữ),
        //   trượt vào + hiện dần, thanh đếm ngược, hết giờ thì mờ dần 0.3 giây và nghỉ 0.5 giây trước thẻ sau.
        private void UpdateHintCard()
        {
            float dt = Time.unscaledDeltaTime;
            if (current == null)
            {
                if (queue.Count == 0 || Time.unscaledTime < nextHintAt) return;
                current = queue.Dequeue();
                BuildCanvas();
                cardTitle.text = current.title;
                cardBody.text = GameGuideContent.ResolveKeys(current.body);
                duration = Mathf.Clamp(5f + (current.body != null ? current.body.Length : 0) / 22f, 8f, 22f);
                shownFor = 0f; fadeOut = -1f;
                card.gameObject.SetActive(true);
                LayoutRebuilder.ForceRebuildLayoutImmediate(card);
                AudioService.Cue("ui");
            }
            shownFor += dt;
            if (fadeOut < 0f && shownFor >= duration) fadeOut = 0f;
            float alpha = Mathf.Clamp01(shownFor / 0.25f);
            if (fadeOut >= 0f)
            {
                fadeOut += dt;
                alpha *= Mathf.Clamp01(1f - fadeOut / 0.3f);
                if (fadeOut >= 0.3f)
                {
                    current = null;
                    card.gameObject.SetActive(false);
                    nextHintAt = Time.unscaledTime + 0.5f;
                    return;
                }
            }
            cardGroup.alpha = alpha;
            card.anchoredPosition = new Vector2(Mathf.Lerp(-30f, 28f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(shownFor / 0.3f))), 40f);
            timerFill.fillAmount = Mathf.Clamp01(1f - shownFor / duration);
        }

        // ------------------------------------------------------------------ Guide window

        // Mô tả: Mở 'SỔ TAY HÀNH TRÌNH' (nội dung từ Resources/GameGuide): dựng giao diện, tạm dừng game khi đang chơi,
        //   lần đầu thì nút đóng ghi 'BẮT ĐẦU HÀNH TRÌNH'. 'closed' được gọi khi đóng sổ.
        /// <summary>
        /// Opens the guide. <paramref name="startOfJourney"/> is the first run after "Chơi mới": the
        /// close button reads "BẮT ĐẦU HÀNH TRÌNH". Gameplay is paused while the guide is open.
        /// </summary>
        public void OpenGuide(bool startOfJourney, Action closed)
        {
            GameGuideContent content = GameGuideContent.Load();
            if (content == null || content.pages == null || content.pages.Length == 0)
            {
                Debug.LogError("Missing guide content (Resources/GameGuide).");
                closed?.Invoke();
                return;
            }
            BuildCanvas();
            BuildGuide(content);
            firstRun = startOfJourney;
            onClosed = closed;
            closeLabel.text = startOfJourney ? "BẮT ĐẦU HÀNH TRÌNH" : "ĐÓNG";
            previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            pausedByGuide = false;
            if (SceneManager.GetActiveScene().name != TitleScene && Time.timeScale > 0f)
            {
                previousTimeScale = Time.timeScale;
                Time.timeScale = 0f;
                pausedByGuide = true;
            }
            guideRoot.gameObject.SetActive(true);
            guideRoot.SetAsLastSibling();
            ShowPage(0);
            Select(startOfJourney ? nextButton : closeButton);
            AudioService.Cue("npc");
        }

        // Mô tả: Đóng sổ hướng dẫn: tiếp tục game nếu sổ đã tạm dừng, chặn phím 1 khung hình,
        //   chọn lại nút UI trước đó và gọi callback đóng.
        public void CloseGuide()
        {
            if (!IsGuideOpen) return;
            guideRoot.gameObject.SetActive(false);
            if (pausedByGuide && Time.timeScale <= 0f) Time.timeScale = previousTimeScale;
            pausedByGuide = false;
            GameInputService.SuppressUntilNextFrame(); // The closing key must not also reach the game.
            if (previousSelection != null && previousSelection.activeInHierarchy && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(previousSelection);
            Action callback = onClosed;
            onClosed = null;
            callback?.Invoke();
        }

        // Mô tả: Số trang trong sổ hướng dẫn.
        public int PageCount => GameGuideContent.Load() != null ? GameGuideContent.Load().pages.Length : 0;
        // Mô tả: Chỉ số trang đang xem.
        public int PageIndex => pageIndex;

        // Mô tả: Hiện trang theo chỉ số: tiêu đề, nội dung (thay tên phím theo binding hiện tại), số trang,
        //   bật/tắt nút TRƯỚC/TIẾP THEO, tô sáng tab đang chọn, cuộn về đầu.
        public void ShowPage(int index)
        {
            GameGuideContent content = GameGuideContent.Load();
            if (content == null || content.pages.Length == 0) return;
            pageIndex = Mathf.Clamp(index, 0, content.pages.Length - 1);
            GameGuideContent.Page page = content.pages[pageIndex];
            pageTitle.text = page.title;
            pageBody.text = GameGuideContent.ResolveKeys(page.body);
            pageCounter.text = (pageIndex + 1) + " / " + content.pages.Length;
            prevButton.interactable = pageIndex > 0;
            nextButton.interactable = pageIndex < content.pages.Length - 1;
            for (int i = 0; i < tabButtons.Count; i++)
            {
                bool active = i == pageIndex;
                tabButtons[i].GetComponent<Image>().color = active ? new Color(0.42f, 0.27f, 0.12f, 1f) : new Color(0.13f, 0.09f, 0.16f, 0.95f);
                tabButtons[i].GetComponentInChildren<TMP_Text>().color = active ? Gold : Cream;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(pageBody.rectTransform);
            scroll.verticalNormalizedPosition = 1f;
            if (EventSystem.current != null && (EventSystem.current.currentSelectedGameObject == null
                || !EventSystem.current.currentSelectedGameObject.activeInHierarchy
                || (EventSystem.current.currentSelectedGameObject.TryGetComponent(out Button b) && !b.interactable)))
                Select(nextButton.interactable ? nextButton : closeButton);
        }

        // Mô tả: Phím khi mở sổ: Esc (hoặc F1, trừ lần đầu) để đóng; mũi tên trái/phải, PageUp/PageDown để lật trang.
        private void UpdateGuideInput()
        {
            // Read directly, then hide the key from every other menu while the guide is open.
            bool cancel = GameInputService.Find("UI/Cancel").WasPressedThisFrame();
            Keyboard keyboard = Keyboard.current;
            bool f1 = keyboard != null && keyboard.f1Key.wasPressedThisFrame;
            if (!GameInputService.IsRebinding) GameInputService.SuppressUntilNextFrame();
            if (cancel || (f1 && !firstRun)) { CloseGuide(); return; }
            if (keyboard == null) return;
            if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.pageDownKey.wasPressedThisFrame) ShowPage(pageIndex + 1);
            else if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.pageUpKey.wasPressedThisFrame) ShowPage(pageIndex - 1);
            if (EventSystem.current != null && (EventSystem.current.currentSelectedGameObject == null
                || !EventSystem.current.currentSelectedGameObject.activeInHierarchy))
                Select(closeButton);
        }

        // ------------------------------------------------------------------ UI construction

        // Mô tả: Tạo Canvas riêng cho hướng dẫn (Screen Space Overlay, sortingOrder 6000, co giãn theo 1920x1080) và thẻ gợi ý.
        private void BuildCanvas()
        {
            if (canvasRoot != null) return;
            var go = new GameObject("Guide Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 6000; // Above stele popups/world map (5000-5001), below the scene fade (32000).
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasRoot = (RectTransform)go.transform;
            BuildCard();
        }

        // Mô tả: Dựng thẻ gợi ý lần đầu bên trái màn hình: tiêu đề, nội dung, dòng 'F1: xem toàn bộ hướng dẫn',
        //   nút 'ĐÃ HIỂU' và thanh thời gian.
        private void BuildCard()
        {
            card = NewRect("First Time Hint", canvasRoot);
            card.anchorMin = card.anchorMax = new Vector2(0f, 0.5f);
            card.pivot = new Vector2(0f, 0.5f);
            card.sizeDelta = new Vector2(470f, 0f);
            var bg = card.gameObject.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.04f, 0.09f, 0.95f); bg.raycastTarget = false;
            var outline = card.gameObject.AddComponent<Outline>(); outline.effectColor = new Color(0.86f, 0.62f, 0.25f, 0.85f); outline.effectDistance = new Vector2(2f, -2f);
            cardGroup = card.gameObject.AddComponent<CanvasGroup>();
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(20, 20, 14, 14); layout.spacing = 6f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            NewText(card, "HƯỚNG DẪN", 15f, new Color(0.55f, 0.85f, 0.9f, 1f), TextAlignmentOptions.Left).fontStyle = FontStyles.Bold;
            cardTitle = NewText(card, string.Empty, 24f, Gold, TextAlignmentOptions.Left);
            cardTitle.fontStyle = FontStyles.Bold;
            cardBody = NewText(card, string.Empty, 19f, Cream, TextAlignmentOptions.Left);
            cardBody.lineSpacing = 4f;

            RectTransform footer = NewRect("Footer", card);
            footer.gameObject.AddComponent<LayoutElement>().preferredHeight = 34f;
            var row = footer.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 12f; row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = row.childControlHeight = true; row.childForceExpandWidth = false; row.childForceExpandHeight = false;

            RectTransform hintKey = NewText(footer, "F1: xem toàn bộ hướng dẫn", 15f, Muted, TextAlignmentOptions.Left).rectTransform;
            hintKey.GetComponent<LayoutElement>().flexibleWidth = 1f;

            Button ok = NewButton(footer, "ĐÃ HIỂU", 17f, DismissHint);
            var okLayout = ok.GetComponent<LayoutElement>(); okLayout.preferredWidth = 120f; okLayout.preferredHeight = 32f;

            RectTransform bar = NewRect("Timer", card);
            bar.gameObject.AddComponent<LayoutElement>().preferredHeight = 4f;
            var barBg = bar.gameObject.AddComponent<Image>(); barBg.color = new Color(1f, 1f, 1f, 0.08f); barBg.raycastTarget = false;
            RectTransform fill = NewRect("Fill", bar);
            Stretch(fill);
            timerFill = fill.gameObject.AddComponent<Image>();
            timerFill.color = new Color(0.86f, 0.62f, 0.25f, 0.9f); timerFill.raycastTarget = false;
            timerFill.sprite = WhiteSprite(); timerFill.type = Image.Type.Filled;
            timerFill.fillMethod = Image.FillMethod.Horizontal; timerFill.fillOrigin = 0;
            card.gameObject.SetActive(false);
        }

        // Mô tả: Dựng cửa sổ sổ tay: tiêu đề, cột tab bên trái, vùng nội dung cuộn được,
        //   nút TRƯỚC / số trang / TIẾP THEO / ĐÓNG.
        private void BuildGuide(GameGuideContent guide)
        {
            if (guideRoot != null) { RebuildTabs(guide); return; }
            guideRoot = NewRect("Guide Window", canvasRoot);
            Stretch(guideRoot);
            var dim = guideRoot.gameObject.AddComponent<Image>(); dim.color = new Color(0f, 0f, 0f, 0.86f);

            RectTransform window = NewRect("Window", guideRoot);
            window.anchorMin = window.anchorMax = new Vector2(0.5f, 0.5f);
            window.sizeDelta = new Vector2(1320f, 900f);
            window.gameObject.AddComponent<Image>().color = Panel;
            var border = window.gameObject.AddComponent<Outline>(); border.effectColor = Gold; border.effectDistance = new Vector2(3f, -3f);

            TMP_Text header = NewText(window, "SỔ TAY HÀNH TRÌNH", 40f, Gold, TextAlignmentOptions.Center);
            header.fontStyle = FontStyles.Bold;
            Place(header.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -78f), new Vector2(0f, -18f));
            TMP_Text sub = NewText(window, "Cốt truyện và cách chơi · Nhấn F1 trong game để mở lại · Mũi tên trái/phải để lật trang",
                17f, Muted, TextAlignmentOptions.Center);
            Place(sub.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -108f), new Vector2(0f, -78f));

            RectTransform tabs = NewRect("Tabs", window);
            tabsParent = tabs;
            Place(tabs, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(32f, 96f), new Vector2(302f, -128f));
            var tabLayout = tabs.gameObject.AddComponent<VerticalLayoutGroup>();
            tabLayout.spacing = 10f; tabLayout.childControlWidth = tabLayout.childControlHeight = true;
            tabLayout.childForceExpandWidth = true; tabLayout.childForceExpandHeight = false;

            RectTransform pageArea = NewRect("Page", window);
            Place(pageArea, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(330f, 96f), new Vector2(-32f, -128f));
            pageArea.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.28f);
            pageTitle = NewText(pageArea, string.Empty, 30f, Gold, TextAlignmentOptions.Left);
            pageTitle.fontStyle = FontStyles.Bold;
            Place(pageTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(26f, -62f), new Vector2(-26f, -14f));

            var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
            scrollGo.transform.SetParent(pageArea, false);
            var scrollRect = (RectTransform)scrollGo.transform;
            Place(scrollRect, Vector2.zero, Vector2.one, new Vector2(26f, 16f), new Vector2(-40f, -70f));
            scrollGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 40f;
            pageBody = NewText(scrollRect, string.Empty, 22f, Cream, TextAlignmentOptions.TopLeft);
            pageBody.lineSpacing = 4f; pageBody.paragraphSpacing = 10f;
            RectTransform bodyRect = pageBody.rectTransform;
            bodyRect.anchorMin = new Vector2(0f, 1f); bodyRect.anchorMax = new Vector2(1f, 1f); bodyRect.pivot = new Vector2(0.5f, 1f);
            bodyRect.offsetMin = bodyRect.offsetMax = Vector2.zero;
            pageBody.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = bodyRect; scroll.viewport = scrollRect;
            scroll.verticalScrollbar = BuildScrollbar(pageArea);
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            RectTransform footer = NewRect("Footer", window);
            Place(footer, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(330f, 24f), new Vector2(-32f, 80f));
            prevButton = NewButton(footer, "TRƯỚC", 22f, () => ShowPage(pageIndex - 1));
            Place((RectTransform)prevButton.transform, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(170f, 0f));
            pageCounter = NewText(footer, string.Empty, 22f, Muted, TextAlignmentOptions.Center);
            Place(pageCounter.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(180f, 0f), new Vector2(290f, 0f));
            nextButton = NewButton(footer, "TIẾP THEO", 22f, () => ShowPage(pageIndex + 1));
            Place((RectTransform)nextButton.transform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(300f, 0f), new Vector2(490f, 0f));
            closeButton = NewButton(footer, "ĐÓNG", 22f, CloseGuide);
            Place((RectTransform)closeButton.transform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-300f, 0f), Vector2.zero);
            closeLabel = closeButton.GetComponentInChildren<TMP_Text>();

            guideRoot.gameObject.SetActive(false);
            RebuildTabs(guide);
        }

        private RectTransform tabsParent;

        // Mô tả: Tạo lại các nút tab theo số trang và đặt tên tab.
        private void RebuildTabs(GameGuideContent guide)
        {
            if (tabsParent == null || guide == null) return;
            if (tabButtons.Count != guide.pages.Length)
            {
                foreach (Button b in tabButtons) if (b != null) Destroy(b.gameObject);
                tabButtons.Clear();
                for (int i = 0; i < guide.pages.Length; i++)
                {
                    int index = i;
                    Button tab = NewButton(tabsParent, string.Empty, 21f, () => ShowPage(index));
                    tab.GetComponent<LayoutElement>().preferredHeight = 58f;
                    tabButtons.Add(tab);
                }
            }
            for (int i = 0; i < tabButtons.Count; i++) tabButtons[i].GetComponentInChildren<TMP_Text>().text = guide.pages[i].tab;
        }

        // Mô tả: Tạo thanh cuộn dọc cho vùng nội dung.
        private static Scrollbar BuildScrollbar(RectTransform parent)
        {
            RectTransform track = NewRect("Scrollbar", parent);
            Place(track, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-26f, 16f), new Vector2(-14f, -70f));
            track.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.06f);
            RectTransform area = NewRect("Sliding Area", track); Stretch(area);
            RectTransform handle = NewRect("Handle", area); Stretch(handle);
            var handleImage = handle.gameObject.AddComponent<Image>(); handleImage.color = new Color(0.86f, 0.62f, 0.25f, 0.8f);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle; bar.targetGraphic = handleImage; bar.direction = Scrollbar.Direction.BottomToTop;
            return bar;
        }

        // Mô tả: Chọn một nút trong EventSystem (điều hướng bằng bàn phím).
        private static void Select(Button button)
        {
            if (button != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button.gameObject);
        }

        // Mô tả: Tạo GameObject UI trống có RectTransform.
        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform; rect.SetParent(parent, false);
            return rect;
        }

        // Mô tả: Kéo giãn RectTransform phủ đầy cha.
        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        // Mô tả: Đặt neo và lề cho RectTransform.
        private static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
        }

        // Mô tả: Tạo chữ TextMeshPro với cỡ, màu và căn lề cho trước (có xuống dòng).
        private static TMP_Text NewText(Transform parent, string value, float size, Color color, TextAlignmentOptions alignment)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset; text.text = value; text.fontSize = size; text.color = color;
            text.alignment = alignment; text.raycastTarget = false; text.textWrappingMode = TextWrappingModes.Normal;
            return text;
        }

        // Mô tả: Tạo nút có viền vàng, bảng màu trạng thái, chữ đậm và hàm xử lý onClick.
        private static Button NewButton(Transform parent, string label, float size, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject("Button " + label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().preferredHeight = 50f;
            go.GetComponent<Image>().color = Color.white;
            var outline = go.AddComponent<Outline>(); outline.effectColor = new Color(0.86f, 0.62f, 0.25f, 0.9f); outline.effectDistance = new Vector2(2f, -2f);
            var button = go.GetComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.12f, 0.08f, 0.15f, 0.92f);
            colors.highlightedColor = new Color(0.36f, 0.22f, 0.12f, 0.96f);
            colors.selectedColor = new Color(0.36f, 0.22f, 0.12f, 0.96f);
            colors.pressedColor = new Color(0.55f, 0.36f, 0.14f, 1f);
            colors.disabledColor = new Color(0.12f, 0.1f, 0.14f, 0.45f);
            button.colors = colors;
            button.onClick.AddListener(onClick);
            TMP_Text text = NewText(go.transform, label, size, Gold, TextAlignmentOptions.Center);
            text.fontStyle = FontStyles.Bold;
            Stretch(text.rectTransform);
            return button;
        }

        private static Sprite whiteSprite;
        // Mô tả: Tạo (một lần) sprite trắng dùng cho thanh thời gian kiểu Filled.
        private static Sprite WhiteSprite()
        {
            if (whiteSprite == null)
                whiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
            return whiteSprite;
        }
    }
}
