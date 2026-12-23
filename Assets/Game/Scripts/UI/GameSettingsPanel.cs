using System;
using System.Collections.Generic;
using DungeonMerchant.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonMerchant.UI
{
    /// <summary>Presentation for the authored Settings prefab. Never constructs UI at runtime.</summary>
    public sealed class GameSettingsPanel : MonoBehaviour
    {
        [Serializable] public sealed class BindingRow
        {
            public string action;
            public int bindingIndex;
            public TMP_Text value;
            public Button change, reset;
        }
        public Button[] tabs;
        public GameObject[] pages;
        public Slider master, music, sfx, ui;
        public Toggle muteUnfocused, fullscreen, vsync, screenShake;
        public TMP_Dropdown resolutions, effects;
        public Button applyDisplay, keepDisplay, revertDisplay, close, resetAll, cancelRebind;
        public TMP_Text status, confirmationText, rebindText;
        public GameObject confirmation, rebindOverlay;
        public Button quitGame, confirmQuit, cancelQuit;
        [Tooltip("Optional: 'Về màn hình chính' inside Quit Confirmation (saves, then loads the title screen).")]
        public Button confirmTitle;
        public GameObject quitConfirmation;
        public BindingRow[] bindingRows = Array.Empty<BindingRow>();
        [Tooltip("Frame shown on the selected tab; the tab's own Image sprite is used for the others.")]
        [SerializeField] private Sprite tabActiveSprite;
        [SerializeField] private Color tabActiveLabel = new Color32(0xF2, 0xC4, 0x66, 0xFF);
        [SerializeField] private Color tabIdleLabel = new Color32(0xF0, 0xE6, 0xD2, 0xFF);
        private Sprite[] tabIdleSprites;
        private readonly List<Vector2Int> modes = new List<Vector2Int>();
        private bool ownsRebind;

        private void Awake()
        {
            for (int i = 0; i < tabs.Length; i++) { int page = i; tabs[i].onClick.AddListener(() => ShowPage(page)); }
            master.onValueChanged.AddListener(_ => SaveCommon()); music.onValueChanged.AddListener(_ => SaveCommon());
            sfx.onValueChanged.AddListener(_ => SaveCommon()); ui.onValueChanged.AddListener(_ => SaveCommon());
            muteUnfocused.onValueChanged.AddListener(_ => SaveCommon()); vsync.onValueChanged.AddListener(_ => SaveCommon());
            screenShake.onValueChanged.AddListener(_ => SaveCommon()); effects.onValueChanged.AddListener(_ => SaveCommon());
            applyDisplay.onClick.AddListener(PreviewDisplay);
            keepDisplay.onClick.AddListener(() => { GameSettingsService.ConfirmDisplay(out string error); SetStatus(error ?? "Đã lưu chế độ hiển thị."); });
            revertDisplay.onClick.AddListener(GameSettingsService.RevertDisplay);
            close.onClick.AddListener(Close);
            cancelRebind.onClick.AddListener(GameInputService.CancelRebind);
            resetAll.onClick.AddListener(() => { GameInputService.ResetBindings(null, out string error); SetStatus(error ?? "Đã khôi phục phím mặc định."); });
            foreach (var row in bindingRows)
            {
                var captured = row;
                row.change.onClick.AddListener(() => Rebind(captured));
                row.reset.onClick.AddListener(() => { GameInputService.ResetBindings(captured.action, out string error); SetStatus(error ?? "Đã reset action."); });
            }
            if (quitGame != null)
            {
                quitGame.onClick.AddListener(() => quitConfirmation.SetActive(true));
                cancelQuit.onClick.AddListener(() => quitConfirmation.SetActive(false));
                confirmQuit.onClick.AddListener(() => Leave(false));
                if (confirmTitle != null) confirmTitle.onClick.AddListener(() => Leave(true));
            }
            ShowPage(0);
        }

        private bool saveFailed;
        private void Leave(bool toTitle)
        {
            if (toTitle && !GameSessionFlow.CanLoadTitle)
            {
                quitConfirmation.SetActive(false);
                SetStatus("Không tìm thấy màn hình chính trong Build Settings.");
                return;
            }
            // A second press still leaves when the save cannot be written, so the player is never trapped.
            if (!saveFailed && !GameSessionFlow.SaveBeforeLeaving())
            {
                saveFailed = true;
                quitConfirmation.SetActive(false);
                SetStatus("Chưa lưu được nhân vật. Bấm lại lần nữa để rời đi mà không lưu.");
                return;
            }
            if (toTitle) GameSessionFlow.LoadTitle();
            else GameSessionFlow.QuitApplication();
        }

        private void OnEnable()
        {
            GameSettingsService.Changed += Refresh;
            GameInputService.BindingsChanged += RefreshBindings;
            FillResolutions();
            Refresh(); RefreshBindings();
            rebindOverlay.SetActive(false);
            if (quitConfirmation != null) quitConfirmation.SetActive(false);
            SetStatus(GameSettingsService.LastError ?? GameInputService.LastBindingError ?? "Thiết lập dùng chung cho mọi nhân vật.");
        }

        private void OnDisable()
        {
            GameSettingsService.Changed -= Refresh;
            GameInputService.BindingsChanged -= RefreshBindings;
            if (ownsRebind) GameInputService.CancelRebind();
            GameSettingsService.RevertDisplay();
            GameInputService.SuppressUntilNextFrame();
        }

        private void Update()
        {
            if (GameSettingsService.DisplayConfirmationPending)
                confirmationText.text = "Giữ chế độ này? Tự hoàn tác sau " + GameSettingsService.DisplaySecondsLeft + " giây.";
        }

        public void ShowPage(int index)
        {
            for (int i = 0; i < pages.Length; i++) pages[i].SetActive(i == index);
            if (tabIdleSprites == null)
            {
                tabIdleSprites = new Sprite[tabs.Length];
                for (int i = 0; i < tabs.Length; i++) tabIdleSprites[i] = tabs[i].image != null ? tabs[i].image.sprite : null;
            }
            for (int i = 0; i < tabs.Length; i++)
            {
                bool active = i == index;
                if (tabActiveSprite != null && tabs[i].image != null) tabs[i].image.sprite = active ? tabActiveSprite : tabIdleSprites[i];
                var label = tabs[i].GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.color = active ? tabActiveLabel : tabIdleLabel;
            }
        }

        private void FillResolutions()
        {
            modes.Clear();
            AddMode(new Vector2Int(1280, 720)); AddMode(new Vector2Int(1920, 1080)); AddMode(new Vector2Int(2560, 1440));
            foreach (var mode in Screen.resolutions) AddMode(new Vector2Int(mode.width, mode.height));
            var data = GameSettingsService.Current;
            AddMode(new Vector2Int(data.width, data.height));
            modes.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            resolutions.ClearOptions();
            resolutions.AddOptions(modes.ConvertAll(mode => mode.x + " × " + mode.y));
        }

        private void AddMode(Vector2Int mode) { if (mode.x >= 640 && mode.y >= 360 && !modes.Contains(mode)) modes.Add(mode); }

        private void Refresh()
        {
            var data = GameSettingsService.Current;
            master.SetValueWithoutNotify(data.master); music.SetValueWithoutNotify(data.music);
            sfx.SetValueWithoutNotify(data.sfx); ui.SetValueWithoutNotify(data.ui);
            muteUnfocused.SetIsOnWithoutNotify(data.muteUnfocused); fullscreen.SetIsOnWithoutNotify(data.fullscreen);
            vsync.SetIsOnWithoutNotify(data.vsync); screenShake.SetIsOnWithoutNotify(data.screenShake);
            effects.SetValueWithoutNotify(data.effects);
            resolutions.SetValueWithoutNotify(Mathf.Max(0, modes.IndexOf(new Vector2Int(data.width, data.height))));
            resolutions.RefreshShownValue(); effects.RefreshShownValue();
            confirmation.SetActive(GameSettingsService.DisplayConfirmationPending);
        }

        private void SaveCommon()
        {
            var data = GameSettingsService.Current;
            data.master = master.value; data.music = music.value; data.sfx = sfx.value; data.ui = ui.value;
            data.muteUnfocused = muteUnfocused.isOn; data.vsync = vsync.isOn;
            data.effects = effects.value; data.screenShake = screenShake.isOn;
            if (!GameSettingsService.Apply(data, out string error)) { SetStatus(error); Refresh(); }
            else SetStatus("Đã lưu thiết lập.");
        }

        private void PreviewDisplay()
        {
            if (resolutions.value < 0 || resolutions.value >= modes.Count) return;
            var mode = modes[resolutions.value];
            GameSettingsService.PreviewDisplay(mode.x, mode.y, fullscreen.isOn, out string error);
            SetStatus(error ?? "Hãy xác nhận chế độ hiển thị.");
        }

        private void Rebind(BindingRow row)
        {
            ownsRebind = true;
            rebindOverlay.SetActive(true);
            rebindText.text = DisplayAction(row.action) + "\nNhấn phím mới · Escape để hủy";
            GameInputService.BeginRebind(row.action, row.bindingIndex, (success, error) =>
            {
                ownsRebind = false;
                rebindOverlay.SetActive(false);
                SetStatus(error ?? "Đã lưu phím mới.");
                RefreshBindings();
            });
        }

        private void RefreshBindings()
        {
            foreach (var row in bindingRows) row.value.text = GameInputService.Label(row.action, row.bindingIndex);
        }

        private void Close()
        {
            var dungeon = GetComponentInParent<DungeonOverlayUI>();
            if (dungeon != null) { dungeon.ReturnToPause(); return; }
            var hub = GetComponentInParent<Cainos.PixelArtTopDown_Basic.HubMenuHotkeys>();
            if (hub != null) { hub.CloseSettings(); return; }
            // Title screen and any other host that just listens for the close request.
            if (Closed != null) Closed.Invoke();
            else gameObject.SetActive(false);
        }

        /// <summary>Raised when the panel asks to close and no pause/hub menu owns it (title screen).</summary>
        public event System.Action Closed;
        public static string DisplayAction(string id)
        {
            string name=id.Substring(id.LastIndexOf('/')+1);
            var labels=new Dictionary<string,string>{{"Move","Di chuyển"},{"Attack","Đánh thường"},{"WeaponSkill","Chiêu vũ khí"},{"Interact","Tương tác"},{"Sprint","Chạy"},{"Dodge","Né"},{"Jump","Nhảy"},{"SwapWeapon","Đổi vũ khí"},{"ZoomIn","Phóng to"},{"ZoomOut","Thu nhỏ"},{"Inventory","Túi đồ"},{"Character","Nhân vật"},{"Map","Bản đồ"},{"Pause","Tạm dừng"},{"Cancel","Hủy"},{"up","Lên"},{"down","Xuống"},{"left","Trái"},{"right","Phải"}};
            if(labels.TryGetValue(name,out string value))return value;
            return name.StartsWith("Skill")?"Kỹ năng "+name.Substring(5):name.StartsWith("QuickItem")?"Vật phẩm nhanh "+name.Substring(9):name;
        }
        private void SetStatus(string message)
        {
            if(status==null)return;
            const string prefix="Phím đang dùng bởi ";
            status.text=message!=null&&message.StartsWith(prefix)?prefix+DisplayAction(message.Substring(prefix.Length)):message;
        }
    }
}
