using System;
using System.IO;
using Cainos.PixelArtTopDown_Basic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace DungeonMerchant.Core
{
    /// <summary>Owns a runtime copy of the authored actions; bindings live outside character saves.</summary>
    public static class GameInputService
    {
        private static InputActionAsset actions;
        private static InputActionRebindingExtensions.RebindingOperation rebind;
        private static int suppressThroughFrame = -1;
        private static ButtonControl waitForRelease;
        public static event Action BindingsChanged;
        public static string LastBindingError { get; private set; }
        public static bool IsRebinding => rebind != null;
        private static bool InputSuppressed
        {
            get
            {
                if (waitForRelease != null && !waitForRelease.isPressed) waitForRelease = null;
                return IsRebinding || Time.frameCount <= suppressThroughFrame || waitForRelease != null;
            }
        }
        public static bool GameplayBlocked => InputSuppressed ||
            Time.timeScale <= 0f || HubMenuHotkeys.WorldInputBlocked;
#if UNITY_EDITOR
        private static string validationBindingPath;
#endif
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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeSession() => EnsureInitialized();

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

        public static InputAction Find(string name)
        {
            EnsureInitialized();
            return actions.FindAction(name, true);
        }

        public static bool Pressed(string name) => !GameplayBlocked && (name != "Dodge" || !SystemShortcutHeld()) && Find("Gameplay/" + name).WasPressedThisFrame();
        public static bool Held(string name) => !GameplayBlocked && Find("Gameplay/" + name).IsPressed();
        public static bool UIPressed(string name) => !InputSuppressed && Find(UIActionPath(name)).WasPressedThisFrame();
        public static Vector2 Movement => GameplayBlocked ? Vector2.zero : Find("Gameplay/Move").ReadValue<Vector2>();
        public static Vector2 Pointer => Find("UI/Point").ReadValue<Vector2>();
        public static Vector2 Scroll => IsRebinding ? Vector2.zero : Find("UI/Scroll").ReadValue<Vector2>();
        public static string Label(string name, int bindingIndex = 0) => Find(name.StartsWith("UI/") ? UIActionPath(name.Substring(3)) : name).GetBindingDisplayString(bindingIndex);
        private static string UIActionPath(string name)
        {
            if (name.StartsWith("AssignSkill")) return "Gameplay/Skill" + name.Substring("AssignSkill".Length);
            if (name == "ConfirmTarget") return "Gameplay/Attack";
            if (name == "CancelTarget") return "Gameplay/WeaponSkill";
            return "UI/" + name;
        }
        public static void SuppressUntilNextFrame() => suppressThroughFrame = Time.frameCount + 1;

        private static bool SystemShortcutHeld()
        {
            var keyboard = Keyboard.current;
            return keyboard != null && Find("Gameplay/Dodge").activeControl == keyboard.leftShiftKey &&
                (keyboard.leftMetaKey.isPressed || keyboard.rightMetaKey.isPressed ||
                keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed ||
                keyboard.leftAltKey.isPressed || keyboard.rightAltKey.isPressed ||
                keyboard.printScreenKey.isPressed || keyboard.printScreenKey.wasPressedThisFrame);
        }

        // Gameplay hotkeys and panel hotkeys can run together; modal assignment keys are exclusive.
        private static bool CanOverlap(InputAction a, InputAction b)
        {
            bool modalA = a.name.StartsWith("AssignSkill") || a.name.EndsWith("Target");
            bool modalB = b.name.StartsWith("AssignSkill") || b.name.EndsWith("Target");
            return modalA == modalB;
        }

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

        private static bool IsEditable(InputAction action, int index) => index >= 0 && index < action.bindings.Count &&
            !action.bindings[index].isComposite && action.name != "Cancel" && action.name != "Point" && action.name != "Scroll" &&
            !action.name.StartsWith("AssignSkill") && !action.name.EndsWith("Target");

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

        private static void FinishRebind(InputAction action, Action<bool, string> completed, bool success, string error)
        {
            rebind.Dispose();
            rebind = null;
            action.Enable();
            SuppressUntilNextFrame();
            completed?.Invoke(success, error);
        }

        public static void CancelRebind() => rebind?.Cancel();
    }
}
