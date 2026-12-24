using System;
using System.IO;
using Cainos.PixelArtTopDown_Basic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace DungeonMerchant.Core
{
    // [TÌM] input system | phím điều khiển
    // [TIM] input system | phim dieu khien
    // [BC-INPUT] Input System mới: các action đọc từ Resources/GameInput.inputactions (map Gameplay + UI). Hỗ trợ đổi phím và lưu phím vào input-bindings.v1.json.
    /// <summary>Owns a runtime copy of the authored actions; bindings live outside character saves.</summary>
    public static class GameInputService
    {
        private static InputActionAsset actions;
        private static InputActionRebindingExtensions.RebindingOperation rebind;
        private static int suppressThroughFrame = -1;
        private static ButtonControl waitForRelease;
        public static event Action BindingsChanged;
        // Mô tả: Lỗi gần nhất khi đọc/lưu/đổi phím (null nếu không có).
        public static string LastBindingError { get; private set; }
        // Mô tả: Đang trong quá trình người chơi đổi phím (chờ bấm phím mới).
        public static bool IsRebinding => rebind != null;
        // Mô tả: Có đang chặn input không: đang đổi phím, vừa đổi xong (chặn tới khung hình sau)
        //   hoặc phím vừa gán vẫn đang được giữ.
        private static bool InputSuppressed
        {
            get
            {
                if (waitForRelease != null && !waitForRelease.isPressed) waitForRelease = null;
                return IsRebinding || Time.frameCount <= suppressThroughFrame || waitForRelease != null;
            }
        }
        // Mô tả: Chặn input gameplay khi: input bị chặn, game tạm dừng (timeScale 0) hoặc đang mở UI (WorldInputGate).
        public static bool GameplayBlocked => InputSuppressed ||
            Time.timeScale <= 0f || DungeonMerchant.Core.WorldInputGate.Blocked;
#if UNITY_EDITOR
        private static string validationBindingPath;
#endif
        // Mô tả: Đường dẫn file lưu phím tùy chỉnh (persistentDataPath/input-bindings.v1.json);
        //   trong Editor có thể chuyển sang thư mục test.
        private static string BindingPath
        {
            get
            {
#if UNITY_EDITOR
                if (!string.IsNullOrEmpty(validationBindingPath)) return validationBindingPath;
                string testDirectory = UnityEditor.SessionState.GetString("DungeonMerchant.FoundationTestDirectory", "");
                if (!string.IsNullOrEmpty(testDirectory)) return Path.Combine(testDirectory, "input-bindings.v1.json");
#endif
                return Path.Combine(Application.persistentDataPath, "input-bindings.v1.json");
            }
        }

        // Mô tả: Tự khởi tạo Input System trước khi nạp scene đầu tiên.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeSession() => EnsureInitialized();

        // Mô tả: Reset trạng thái tĩnh khi vào Play: hủy thao tác đổi phím, tắt và hủy bản sao InputActionAsset.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            rebind?.Dispose();
            rebind = null;
            if (actions != null) { actions.Disable(); UnityEngine.Object.Destroy(actions); }
            actions = null;
            suppressThroughFrame = -1;
            waitForRelease = null;
            BindingsChanged = null;
            LastBindingError = null;
        }

        // Mô tả: Nạp Resources/GameInput.inputactions (bản sao), đọc file phím tùy chỉnh và kiểm tra hợp lệ.
        //   File lỗi/trùng phím thì xóa tùy chỉnh, dùng phím mặc định và ghi cảnh báo. Cuối cùng bật toàn bộ action.
        private static void EnsureInitialized()
        {
            if (actions != null) return;
            var source = Resources.Load<InputActionAsset>("GameInput");
            if (source == null) throw new InvalidOperationException("Missing Resources/GameInput.inputactions");
            actions = UnityEngine.Object.Instantiate(source);
            try
            {
                if (File.Exists(BindingPath)) actions.LoadBindingOverridesFromJson(File.ReadAllText(BindingPath));
                ValidateAllBindings();
            }
            catch (Exception e)
            {
                actions.RemoveAllBindingOverrides();
                LastBindingError = "Không đọc được phím đã lưu; đã dùng mặc định. " + e.Message;
                Debug.LogWarning(LastBindingError);
            }
            actions.Enable();
        }

        // Mô tả: Tìm InputAction theo tên 'Map/Action' (vd 'Gameplay/Attack'); không có thì ném lỗi.
        public static InputAction Find(string name)
        {
            EnsureInitialized();
            return actions.FindAction(name, true);
        }

        // Mô tả: Action gameplay vừa được bấm trong khung hình này (bị chặn khi tạm dừng/mở UI).
        //   Riêng Dodge (Shift trái) bỏ qua khi đang giữ Ctrl/Alt/Win/PrintScreen để không lướt khi dùng phím tắt hệ thống.
        public static bool Pressed(string name) => !GameplayBlocked && (name != "Dodge" || !SystemShortcutHeld()) && Find("Gameplay/" + name).WasPressedThisFrame();
        // Mô tả: Action gameplay đang được giữ (bị chặn khi tạm dừng/mở UI).
        public static bool Held(string name) => !GameplayBlocked && Find("Gameplay/" + name).IsPressed();
        // Mô tả: Action UI vừa được bấm (vẫn hoạt động khi mở menu, chỉ bị chặn lúc đổi phím).
        public static bool UIPressed(string name) => !InputSuppressed && Find(UIActionPath(name)).WasPressedThisFrame();
        // Mô tả: Vector di chuyển WASD/mũi tên; trả 0 khi gameplay bị chặn.
        public static Vector2 Movement => GameplayBlocked ? Vector2.zero : Find("Gameplay/Move").ReadValue<Vector2>();
        // Mô tả: Vị trí con trỏ chuột trên màn hình.
        public static Vector2 Pointer => Find("UI/Point").ReadValue<Vector2>();
        // Mô tả: Giá trị cuộn chuột (0 khi đang đổi phím).
        public static Vector2 Scroll => IsRebinding ? Vector2.zero : Find("UI/Scroll").ReadValue<Vector2>();
        // Mô tả: Chuỗi hiển thị phím đang gán cho action (vd 'Space', 'Mũi tên lên', 'LMB') để ghi trên UI/hướng dẫn.
        public static string Label(string name, int bindingIndex = 0)
        {
            InputAction action = Find(name.StartsWith("UI/") ? UIActionPath(name.Substring(3)) : name);
            // Named keys come back in the OS keyboard language ("Pil Op", "Højre Pil"); give them fixed names.
            if (bindingIndex >= 0 && bindingIndex < action.bindings.Count)
            {
                string path = action.bindings[bindingIndex].effectivePath;
                const string keyboard = "<Keyboard>/";
                if (!string.IsNullOrEmpty(path) && path.StartsWith(keyboard, StringComparison.OrdinalIgnoreCase))
                {
                    string key = path.Substring(keyboard.Length);
                    // "digit1".."digit0" → "1".."0" (the device's display name can come back as the raw control name).
                    if (key.Length == 6 && key.StartsWith("digit", StringComparison.OrdinalIgnoreCase)) return key.Substring(5);
                    switch (key)
                    {
                        case "upArrow": return "Mũi tên lên";
                        case "downArrow": return "Mũi tên xuống";
                        case "leftArrow": return "Mũi tên trái";
                        case "rightArrow": return "Mũi tên phải";
                        case "escape": return "Esc";
                        case "space": case "enter": case "tab": case "backspace": case "delete": case "insert":
                        case "home": case "end": case "pageUp": case "pageDown": case "capsLock":
                        case "leftShift": case "rightShift": case "leftCtrl": case "rightCtrl": case "leftAlt": case "rightAlt":
                            return InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
                    }
                }
            }
            return action.GetBindingDisplayString(bindingIndex);
        }
        // Mô tả: Đổi tên action UI ảo sang action thật: AssignSkillN → Gameplay/SkillN,
        //   ConfirmTarget → Gameplay/Attack, CancelTarget → Gameplay/WeaponSkill, còn lại → UI/<tên>.
        private static string UIActionPath(string name)
        {
            if (name.StartsWith("AssignSkill")) return "Gameplay/Skill" + name.Substring("AssignSkill".Length);
            if (name == "ConfirmTarget") return "Gameplay/Attack";
            if (name == "CancelTarget") return "Gameplay/WeaponSkill";
            return "UI/" + name;
        }
        // Mô tả: Chặn input tới hết khung hình kế tiếp (tránh phím vừa bấm khi đổi phím/đóng menu kích hoạt luôn hành động).
        public static void SuppressUntilNextFrame() => suppressThroughFrame = Time.frameCount + 1;

        // Mô tả: Dodge đang gán Shift trái và người chơi giữ phím Win/Ctrl/Alt/PrintScreen (đang dùng phím tắt hệ thống).
        private static bool SystemShortcutHeld()
        {
            var keyboard = Keyboard.current;
            return keyboard != null && Find("Gameplay/Dodge").activeControl == keyboard.leftShiftKey &&
                (keyboard.leftMetaKey.isPressed || keyboard.rightMetaKey.isPressed ||
                keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed ||
                keyboard.leftAltKey.isPressed || keyboard.rightAltKey.isPressed ||
                keyboard.printScreenKey.isPressed || keyboard.printScreenKey.wasPressedThisFrame);
        }

        // Mô tả: Hai action có thể bị coi là trùng phím không: chỉ so các action cùng loại (cùng là ngắm/gán kỹ năng hoặc cùng không).
        // Gameplay hotkeys and panel hotkeys can run together; modal assignment keys are exclusive.
        private static bool CanOverlap(InputAction a, InputAction b)
        {
            bool modalA = a.name.StartsWith("AssignSkill") || a.name.EndsWith("Target");
            bool modalB = b.name.StartsWith("AssignSkill") || b.name.EndsWith("Target");
            return modalA == modalB;
        }

        // Mô tả: Tìm action khác đang dùng phím 'path' (so cả đường dẫn và control khớp); trả 'Map/Action' bị trùng hoặc null.
        private static string Conflict(InputAction action, int index, string path)
        {
            var proposedControls = InputSystem.FindControls(path);
            try
            {
                foreach (var other in actions)
                {
                    if (!CanOverlap(action, other)) continue;
                    for (int i = 0; i < other.bindings.Count; i++)
                    {
                        if ((other == action && i == index) || other.bindings[i].isComposite) continue;
                        string existing = other.bindings[i].effectivePath;
                        bool matches = string.Equals(existing, path, StringComparison.OrdinalIgnoreCase);
                        for (int n = 0; !matches && n < proposedControls.Count; n++)
                            matches = !string.IsNullOrEmpty(existing) && InputControlPath.Matches(existing, proposedControls[n]);
                        if (matches)
                            return other.actionMap.name + "/" + other.name;
                    }
                }
                return null;
            }
            finally { proposedControls.Dispose(); }
        }

        // Mô tả: Đường dẫn phím có hợp lệ để gán không: phải là một nút cụ thể của bàn phím hoặc chuột (không wildcard).
        private static bool IsButtonPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || path.Contains("*")) return false;
            // Only concrete keyboard and mouse button controls can become gameplay bindings.
            if (!path.StartsWith("<Keyboard>/", StringComparison.OrdinalIgnoreCase) &&
                !path.StartsWith("<Mouse>/", StringComparison.OrdinalIgnoreCase)) return false;
            var controls = InputSystem.FindControls(path);
            try { return controls.Count > 0 && controls[0] is ButtonControl; }
            finally { controls.Dispose(); }
        }

        // Mô tả: Binding có cho người chơi đổi không: bỏ qua composite (WASD), Cancel, Point, Scroll và các action ảo AssignSkill/Target.
        private static bool IsEditable(InputAction action, int index) => index >= 0 && index < action.bindings.Count &&
            !action.bindings[index].isComposite && action.name != "Cancel" && action.name != "Point" && action.name != "Scroll" &&
            !action.name.StartsWith("AssignSkill") && !action.name.EndsWith("Target");

        // Mô tả: Kiểm tra mọi phím tùy chỉnh: được phép đổi, là nút hợp lệ, không phải Esc, không trùng; sai thì ném lỗi.
        private static void ValidateAllBindings()
        {
            foreach (var action in actions)
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    var binding = action.bindings[i];
                    if (binding.overridePath == null) continue;
                    if (!IsEditable(action, i) || !IsButtonPath(binding.overridePath) ||
                        binding.overridePath.Equals("<Keyboard>/escape", StringComparison.OrdinalIgnoreCase) ||
                        Conflict(action, i, binding.overridePath) != null)
                        throw new InvalidDataException("Invalid binding for " + action.name);
                }
        }

        // Mô tả: Gán phím mới cho action: kiểm tra hợp lệ và trùng phím (trả thông báo tiếng Việt), áp dụng rồi lưu file.
        public static bool TryRebind(string name, int index, string path, out string error)
        {
            var action = Find(name);
            error = null;
            if (!IsEditable(action, index) || !IsButtonPath(path) || path.Equals("<Keyboard>/escape", StringComparison.OrdinalIgnoreCase))
                error = "Phím không hợp lệ hoặc được dành cho hủy.";
            else
            {
                var conflict = Conflict(action, index, path);
                if (conflict != null) error = "Phím đang dùng bởi " + conflict;
            }
            if (error != null) return false;
            string previous = actions.SaveBindingOverridesAsJson();
            action.ApplyBindingOverride(index, path);
            return Commit(previous, out error);
        }

        // Mô tả: Lưu phím tùy chỉnh ra file an toàn (ghi file .tmp rồi thay thế); lỗi thì khôi phục phím cũ.
        //   Thành công thì chặn input 1 khung hình và báo sự kiện BindingsChanged để UI cập nhật.
        private static bool Commit(string previous, out string error)
        {
            error = null;
            try
            {
                string temporary = BindingPath + ".tmp";
                File.WriteAllText(temporary, actions.SaveBindingOverridesAsJson());
                if (File.Exists(BindingPath)) File.Replace(temporary, BindingPath, null);
                else File.Move(temporary, BindingPath);
            }
            catch (Exception e)
            {
                actions.LoadBindingOverridesFromJson(previous);
                error = "Không lưu được phím: " + e.Message;
                LastBindingError = error;
                return false;
            }
            LastBindingError = null;
            SuppressUntilNextFrame();
            BindingsChanged?.Invoke();
            return true;
        }

        // Mô tả: Đặt lại phím mặc định cho một action (hoặc tất cả nếu name rỗng); kiểm tra trùng rồi lưu.
        public static bool ResetBindings(string name, out string error)
        {
            EnsureInitialized();
            string previous = actions.SaveBindingOverridesAsJson();
            if (string.IsNullOrEmpty(name)) actions.RemoveAllBindingOverrides();
            else Find(name).RemoveAllBindingOverrides();
            try { ValidateAllBindings(); }
            catch (Exception e)
            {
                actions.LoadBindingOverridesFromJson(previous);
                error = "Không thể reset vì trùng phím: " + e.Message;
                return false;
            }
            return Commit(previous, out error);
        }

        // [TÌM] đổi phím
        // [TIM] doi phim
        // [BC-INPUT] Đổi phím kiểu tương tác (bấm phím mới để gán) từ bảng Cài đặt.
        // Mô tả: Bắt đầu đổi phím tương tác: tắt action, chờ người chơi bấm một nút bàn phím/chuột (Esc để hủy).
        //   Khi bấm thì gọi TryRebind và đợi nhả phím; kết thúc báo kết quả qua callback 'completed'.
        public static void BeginRebind(string name, int index, Action<bool, string> completed)
        {
            if (IsRebinding) { completed?.Invoke(false, "Đang đổi phím khác."); return; }
            var action = Find(name);
            if (!IsEditable(action, index)) { completed?.Invoke(false, "Binding không thể chỉnh."); return; }
            // The operation captures a button only; TryRebind owns validation and persistence.
            action.Disable();
            rebind = action.PerformInteractiveRebinding(index)
                .WithExpectedControlType("Button")
                .WithControlsHavingToMatchPath("<Keyboard>/*")
                .WithControlsHavingToMatchPath("<Mouse>/*")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnApplyBinding((operation, path) =>
                {
                    bool ok = TryRebind(name, index, path, out string error);
                    waitForRelease = operation.selectedControl as ButtonControl;
                    LastBindingError = ok ? null : error;
                })
                .OnCancel(operation => FinishRebind(action, completed, false, "Đã hủy đổi phím."))
                .OnComplete(operation => FinishRebind(action, completed, LastBindingError == null, LastBindingError));
            rebind.Start();
        }

        // Mô tả: Kết thúc đổi phím: giải phóng thao tác, bật lại action, chặn input 1 khung hình, gọi callback kết quả.
        private static void FinishRebind(InputAction action, Action<bool, string> completed, bool success, string error)
        {
            rebind.Dispose();
            rebind = null;
            action.Enable();
            SuppressUntilNextFrame();
            completed?.Invoke(success, error);
        }

        // Mô tả: Hủy thao tác đổi phím đang chờ.
        public static void CancelRebind() => rebind?.Cancel();
    }
}
