using System.Collections;
using DungeonMerchant.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DungeonMerchant.UI
{
    // [TÌM] màn hình chính | menu chính
    // [TIM] man hinh chinh | menu chinh
    // [BC-UI][BC-SCENE] Màn hình chính: Tiếp tục / Chơi mới / Hướng dẫn / Cài đặt / Thoát game.
    /// <summary>
    /// Title screen shown at launch. Loads the hub in the background, then shows a menu:
    /// Continue (with a save), New Game (confirmation when a save exists), Settings and Quit.
    /// Works with mouse, keyboard and gamepad through the Input System UI module.
    /// The profile is reset before the hub scene activates.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IntroScreen : MonoBehaviour
    {
        [SerializeField] private string nextScene = "Gameplay";
        [SerializeField, Min(0f)] private float minimumSeconds = 1.5f;
        [SerializeField, Min(0.05f)] private float fadeSeconds = 0.8f;
        [SerializeField] private Image fade;
        [SerializeField] private RectTransform fogNear, fogFar, hero;
        [SerializeField] private TMP_Text prompt;

        private Vector2 fogNearHome, fogFarHome, heroHome;
        private bool ready;
        private bool continueRequested;
        // Mô tả: Cảnh tiếp theo đã nạp xong và menu chính đã sẵn sàng.
        public bool Ready => ready;
        // Mô tả: Yêu cầu vào game ngay (dùng cho kiểm thử tự động).
        /// <summary>Same as pressing a key; used by automated checks.</summary>
        public void Continue() => continueRequested = true;

        // Mô tả: Ghi nhớ vị trí gốc của sương mù và nhân vật để làm hiệu ứng trôi; bắt đầu với màn hình đen.
        private void Awake()
        {
            if (fogNear != null) fogNearHome = fogNear.anchoredPosition;
            if (fogFar != null) fogFarHome = fogFar.anchoredPosition;
            if (hero != null) heroHome = hero.anchoredPosition;
            SetFade(1f);
        }

        // Mô tả: Luồng màn hình mở đầu: nạp ngầm scene tiếp theo (LoadSceneAsync, chưa kích hoạt), mờ dần màn đen,
        //   đợi nạp xong và đủ thời gian tối thiểu, hiện menu chính chờ người chơi chọn,
        //   rồi phát âm, tối màn hình và kích hoạt scene.
        private IEnumerator Start()
        {
            Time.timeScale = 1f;
            if (prompt != null) prompt.text = "ĐANG TẢI...";
            if (!Application.CanStreamedLevelBeLoaded(nextScene))
            {
                Debug.LogError("Intro cannot load scene: " + nextScene, this);
                if (prompt != null) prompt.text = "KHÔNG TÌM THẤY MÀN CHƠI";
                yield return Fade(1f, 0f);
                yield break;
            }

            float startedAt = Time.unscaledTime;
            // [BC-SCENE] Intro tải trước (preload) scene Gameplay trong lúc người chơi ở menu; chỉ kích hoạt khi bấm Tiếp tục/Chơi mới.
            AsyncOperation loading = SceneManager.LoadSceneAsync(nextScene);
            loading.allowSceneActivation = false;
            yield return Fade(1f, 0f);
            // Unity holds progress at 0.9 until activation is allowed.
            while (loading.progress < 0.9f || Time.unscaledTime - startedAt < minimumSeconds) yield return null;

            ready = true;
            yield return WaitForChoice();

            AudioService.Cue("service");
            yield return Fade(0f, 1f);
            loading.allowSceneActivation = true;
        }

        // Mô tả: Hiệu ứng nền: sương mù trôi chậm, nhân vật nhấp nhô, chữ nhắc nhấp nháy khi đã sẵn sàng.
        private void Update()
        {
            float t = Time.unscaledTime;
            if (fogNear != null) fogNear.anchoredPosition = fogNearHome + new Vector2(Mathf.Sin(t * 0.11f) * 60f, Mathf.Cos(t * 0.09f) * 20f);
            if (fogFar != null) fogFar.anchoredPosition = fogFarHome + new Vector2(Mathf.Cos(t * 0.08f) * 45f, Mathf.Sin(t * 0.12f) * 16f);
            if (hero != null) hero.anchoredPosition = heroHome + Vector2.up * (Mathf.Sin(t * 1.6f) * 5f);
            if (prompt != null) prompt.alpha = ready ? 0.55f + 0.45f * Mathf.Sin(t * 3.2f) : 0.7f;
        }


        // Mô tả: Dựng và hiện menu chính, chờ tới khi người chơi chọn Tiếp tục hoặc Chơi mới;
        //   phím Esc đóng cài đặt/hộp xác nhận, luôn giữ một nút được chọn để điều khiển bằng bàn phím.
        private IEnumerator WaitForChoice()
        {
            BuildMenu();
            SetPrompt(string.Empty);
            ShowMenu(true);
            while (!continueRequested && !choiceMade)
            {
                if (GameInputService.UIPressed("Cancel")) HandleCancel();
                KeepSelection();
                yield return null;
            }
            ShowMenu(false);
        }

        // ---- Menu -------------------------------------------------------------------------
        [Header("Menu")]
        [SerializeField] private GameSettingsPanel settingsPrefab;
        private RectTransform menuRoot, confirmRoot;
        private Button continueButton, newGameButton, guideButton, settingsButton, quitButton, confirmYes, confirmNo;
        private GameSettingsPanel settingsInstance;
        private TMP_Text menuStatus;
        private bool choiceMade;
        private static readonly Color MenuGold = new Color(1f, 0.8f, 0.36f, 1f);

        // Mô tả: Tạo menu chính bằng code: TIẾP TỤC (chỉ khi có save), CHƠI MỚI, HƯỚNG DẪN, CÀI ĐẶT, THOÁT GAME,
        //   dòng trạng thái và hộp xác nhận 'XÓA TIẾN TRÌNH HIỆN TẠI ĐỂ CHƠI MỚI?' (XÁC NHẬN / HỦY).
        private void BuildMenu()
        {
            if (menuRoot != null) return;
            EnsureEventSystem();
            EnsureMouseInput();
            RectTransform canvas = transform as RectTransform;
            bool hasSave = PlayerSaveAgent.SaveExists;

            menuRoot = NewRect("Title Menu", canvas);
            menuRoot.anchorMin = menuRoot.anchorMax = new Vector2(0.5f, 0.2f);
            menuRoot.pivot = new Vector2(0.5f, 0.5f);
            menuRoot.sizeDelta = new Vector2(380f, 320f);
            var layout = menuRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 10f; layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;

            if (hasSave) continueButton = NewButton(menuRoot, "TIẾP TỤC", ChooseContinue);
            newGameButton = NewButton(menuRoot, "CHƠI MỚI", ChooseNewGame);
            guideButton = NewButton(menuRoot, "HƯỚNG DẪN", OpenGuide);
            settingsButton = NewButton(menuRoot, "CÀI ĐẶT", OpenSettings);
            quitButton = NewButton(menuRoot, "THOÁT GAME", GameSessionFlow.QuitApplication);
            ChainNavigation(continueButton, newGameButton, guideButton, settingsButton, quitButton);

            menuStatus = NewText(menuRoot, string.Empty, 18f, new Color(0.93f, 0.85f, 0.72f, 1f));
            menuStatus.GetComponent<LayoutElement>().preferredHeight = 26f;

            confirmRoot = NewRect("New Game Confirmation", canvas);
            confirmRoot.anchorMin = confirmRoot.anchorMax = new Vector2(0.5f, 0.42f);
            confirmRoot.sizeDelta = new Vector2(620f, 210f);
            var dim = confirmRoot.gameObject.AddComponent<Image>(); dim.color = new Color(0.05f, 0.03f, 0.08f, 0.95f);
            confirmRoot.gameObject.AddComponent<Outline>().effectColor = MenuGold;
            TMP_Text question = NewText(confirmRoot, "XÓA TIẾN TRÌNH HIỆN TẠI ĐỂ CHƠI MỚI?\n<size=70%>Nhân vật, túi đồ và nhiệm vụ đã lưu sẽ bị thay thế.</size>", 26f, MenuGold);
            var qRect = question.rectTransform; qRect.anchorMin = new Vector2(0f, 0.45f); qRect.anchorMax = Vector2.one;
            qRect.offsetMin = new Vector2(20f, 0f); qRect.offsetMax = new Vector2(-20f, -12f);
            RectTransform row = NewRect("Buttons", confirmRoot);
            row.anchorMin = new Vector2(0f, 0f); row.anchorMax = new Vector2(1f, 0.45f);
            row.offsetMin = new Vector2(60f, 22f); row.offsetMax = new Vector2(-60f, -8f);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 24f; h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = true;
            confirmYes = NewButton(row, "XÁC NHẬN", ConfirmNewGame);
            confirmNo = NewButton(row, "HỦY", CloseConfirmation);
            var nav = confirmYes.navigation; nav.mode = Navigation.Mode.Explicit; nav.selectOnRight = confirmNo; confirmYes.navigation = nav;
            nav = confirmNo.navigation; nav.mode = Navigation.Mode.Explicit; nav.selectOnLeft = confirmYes; confirmNo.navigation = nav;
            confirmRoot.gameObject.SetActive(false);
            if (fade != null) fade.transform.SetAsLastSibling();
        }

        // Mô tả: Hiện menu và chọn nút đầu tiên; khi ẩn thì đóng luôn hộp xác nhận và bảng cài đặt.
        private void ShowMenu(bool visible)
        {
            if (menuRoot == null) return;
            menuRoot.gameObject.SetActive(visible);
            if (visible) Select(continueButton != null ? continueButton : newGameButton);
            else
            {
                if (confirmRoot != null) confirmRoot.gameObject.SetActive(false);
                if (settingsInstance != null) settingsInstance.gameObject.SetActive(false);
            }
        }

        // Mô tả: Nút TIẾP TỤC: vào game với file save hiện có.
        private void ChooseContinue() { if (ready) choiceMade = true; }

        // Mô tả: Nút CHƠI MỚI: chưa có save thì bắt đầu ngay, có save thì hiện hộp xác nhận xóa tiến trình.
        private void ChooseNewGame()
        {
            if (!ready) return;
            if (!PlayerSaveAgent.SaveExists) { BeginJourney(); return; }
            SetMenuInteractable(false);
            confirmRoot.gameObject.SetActive(true);
            Select(confirmNo);
        }

        // Mô tả: Xác nhận chơi mới: xóa hồ sơ cũ (PlayerSaveAgent.ResetProfile) rồi bắt đầu; lỗi thì báo trên menu.
        private void ConfirmNewGame()
        {
            if (PlayerSaveAgent.ResetProfile()) { BeginJourney(); return; }
            CloseConfirmation();
            if (menuStatus != null) menuStatus.text = "Không thể tạo hồ sơ mới. Hãy thử lại.";
        }

        // [TÌM] chơi mới
        // [TIM] choi moi
        // [BC-GUIDE] Chơi mới -> mở Sổ tay (cốt truyện, cách chơi) trước khi vào Sảnh.
        // Mô tả: Bắt đầu hành trình mới: mở hướng dẫn lần đầu, đóng hướng dẫn xong thì vào game.
        /// <summary>A new journey starts with the story and how-to-play guide, then enters the hub.</summary>
        private void BeginJourney()
        {
            if (confirmRoot != null) confirmRoot.gameObject.SetActive(false);
            SetMenuInteractable(false);
            GameGuideService.EnsureInstance().OpenGuide(true, () => choiceMade = true);
        }

        // Mô tả: Nút HƯỚNG DẪN: mở sổ hướng dẫn; đóng thì quay lại menu.
        private void OpenGuide()
        {
            SetMenuInteractable(false);
            GameGuideService.EnsureInstance().OpenGuide(false, () => { SetMenuInteractable(true); Select(guideButton); });
        }

        // Mô tả: Đóng hộp xác nhận chơi mới và bật lại menu.
        private void CloseConfirmation()
        {
            confirmRoot.gameObject.SetActive(false);
            SetMenuInteractable(true);
            Select(newGameButton);
        }

        // Mô tả: Nút CÀI ĐẶT: tạo (một lần) và mở bảng cài đặt, ẩn nút thoát game bên trong bảng.
        private void OpenSettings()
        {
            if (settingsPrefab == null) { if (menuStatus != null) menuStatus.text = "Không tìm thấy bảng cài đặt."; return; }
            if (settingsInstance == null)
            {
                settingsInstance = Instantiate(settingsPrefab, transform);
                settingsInstance.Closed += CloseSettings;
                // The title menu has its own THOÁT GAME button; the panel's in-game quit/"về màn hình chính" flow does not apply here.
                if (settingsInstance.quitGame != null) settingsInstance.quitGame.gameObject.SetActive(false);
            }
            settingsInstance.gameObject.SetActive(true);
            settingsInstance.transform.SetAsLastSibling();
            if (fade != null) fade.transform.SetAsLastSibling();
            SetMenuInteractable(false);
        }

        // Mô tả: Đóng bảng cài đặt và bật lại menu.
        private void CloseSettings()
        {
            if (settingsInstance != null) settingsInstance.gameObject.SetActive(false);
            SetMenuInteractable(true);
            Select(settingsButton);
        }

        // Mô tả: Xử lý Esc: đóng bảng cài đặt (trừ khi đang đổi phím) hoặc đóng hộp xác nhận.
        private void HandleCancel()
        {
            if (settingsInstance != null && settingsInstance.gameObject.activeSelf)
            {
                if (!GameInputService.IsRebinding) CloseSettings();
            }
            else if (confirmRoot != null && confirmRoot.gameObject.activeSelf) CloseConfirmation();
        }

        // Mô tả: Bật/tắt khả năng bấm của các nút menu chính.
        private void SetMenuInteractable(bool interactable)
        {
            foreach (Button b in new[] { continueButton, newGameButton, guideButton, settingsButton, quitButton })
                if (b != null) b.interactable = interactable;
        }

        // Mô tả: Nếu không có nút nào được chọn (vd sau khi click ra ngoài) thì chọn lại nút phù hợp để dùng bàn phím/tay cầm.
        /// <summary>Keyboard and gamepad users must always have a focused button.</summary>
        private void KeepSelection()
        {
            EventSystem events = EventSystem.current;
            if (events == null) return;
            GameObject current = events.currentSelectedGameObject;
            if (current != null && current.activeInHierarchy) return;
            if (settingsInstance != null && settingsInstance.gameObject.activeSelf) return;
            if (GameGuideService.Instance != null && GameGuideService.Instance.IsGuideOpen) return;
            if (confirmRoot != null && confirmRoot.gameObject.activeSelf) Select(confirmNo);
            else Select(continueButton != null ? continueButton : newGameButton);
        }

        // Mô tả: Chọn một nút trong EventSystem.
        private static void Select(Button button)
        {
            if (button != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button.gameObject);
        }

        // Mô tả: Tạo EventSystem dùng Input System mới nếu cảnh chưa có.
        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            go.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
        }

        // [TÌM] click chuột menu chính
        // [TIM] click chuot menu chinh
        // Mô tả: Canvas của Intro trong scene không có GraphicRaycaster nên chuột không bấm được nút (chỉ dùng được phím).
        //   Thêm GraphicRaycaster vào canvas gốc để click chuột hoạt động cho menu, hộp xác nhận và bảng cài đặt.
        private void EnsureMouseInput()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            canvas = canvas.rootCanvas;
            if (canvas.GetComponent<GraphicRaycaster>() == null) canvas.gameObject.AddComponent<GraphicRaycaster>();
        }

        // Mô tả: Nối điều hướng lên/xuống vòng tròn giữa các nút menu (bỏ qua nút null).
        private static void ChainNavigation(params Button[] buttons)
        {
            var list = new System.Collections.Generic.List<Button>();
            foreach (Button b in buttons) if (b != null) list.Add(b);
            for (int i = 0; i < list.Count; i++)
            {
                var nav = new Navigation { mode = Navigation.Mode.Explicit, wrapAround = true };
                nav.selectOnUp = list[(i + list.Count - 1) % list.Count];
                nav.selectOnDown = list[(i + 1) % list.Count];
                list[i].navigation = nav;
            }
        }

        // Mô tả: Tạo GameObject UI trống có RectTransform làm con của cha cho trước.
        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform; rect.SetParent(parent, false);
            return rect;
        }

        // Mô tả: Tạo chữ TextMeshPro căn giữa với cỡ và màu cho trước.
        private static TMP_Text NewText(Transform parent, string value, float size, Color color)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset; text.text = value; text.fontSize = size; text.color = color;
            text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
            return text;
        }

        // Mô tả: Tạo nút menu có viền vàng, bảng màu trạng thái và chữ đậm; gắn hàm xử lý onClick.
        private static Button NewButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject("Button " + label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().preferredHeight = 50f;
            var image = go.GetComponent<Image>(); image.color = Color.white;
            var outline = go.AddComponent<Outline>(); outline.effectColor = new Color(0.86f, 0.62f, 0.25f, 0.9f); outline.effectDistance = new Vector2(2f, -2f);
            var button = go.GetComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.12f, 0.08f, 0.15f, 0.92f);
            colors.highlightedColor = new Color(0.36f, 0.22f, 0.12f, 0.96f);
            colors.selectedColor = new Color(0.36f, 0.22f, 0.12f, 0.96f);
            colors.pressedColor = new Color(0.55f, 0.36f, 0.14f, 1f);
            colors.disabledColor = new Color(0.12f, 0.1f, 0.14f, 0.5f);
            button.colors = colors;
            button.onClick.AddListener(onClick);
            TMP_Text text = NewText(go.transform, label, 24f, MenuGold);
            text.fontStyle = FontStyles.Bold;
            var rect = text.rectTransform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            return button;
        }

        // Mô tả: Đặt nội dung dòng chữ nhắc.
        private void SetPrompt(string text)
        {
            if (prompt != null) prompt.text = text;
        }

        // Mô tả: Coroutine chuyển độ mờ màn đen từ 'from' tới 'to' trong fadeSeconds (dùng thời gian thực).
        private IEnumerator Fade(float from, float to)
        {
            for (float t = 0f; t < fadeSeconds; t += Time.unscaledDeltaTime)
            {
                SetFade(Mathf.Lerp(from, to, t / fadeSeconds));
                yield return null;
            }
            SetFade(to);
        }

        // Mô tả: Đặt độ trong suốt của lớp phủ đen.
        private void SetFade(float alpha)
        {
            if (fade != null) fade.color = new Color(0f, 0f, 0f, alpha);
        }
    }
}
