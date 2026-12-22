using System.Collections;
using DungeonMerchant.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DungeonMerchant.UI
{
    /// <summary>
    /// Title screen shown at launch. Loads the hub in the background, then waits for the
    /// player: any key starts (or continues) the game; with an existing save, N starts a new
    /// profile after a confirmation. The profile is reset before the hub scene activates.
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
        public bool Ready => ready;
        /// <summary>Same as pressing a key; used by automated checks.</summary>
        public void Continue() => continueRequested = true;

        private void Awake()
        {
            if (fogNear != null) fogNearHome = fogNear.anchoredPosition;
            if (fogFar != null) fogFarHome = fogFar.anchoredPosition;
            if (hero != null) heroHome = hero.anchoredPosition;
            SetFade(1f);
        }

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

        private void Update()
        {
            float t = Time.unscaledTime;
            if (fogNear != null) fogNear.anchoredPosition = fogNearHome + new Vector2(Mathf.Sin(t * 0.11f) * 60f, Mathf.Cos(t * 0.09f) * 20f);
            if (fogFar != null) fogFar.anchoredPosition = fogFarHome + new Vector2(Mathf.Cos(t * 0.08f) * 45f, Mathf.Sin(t * 0.12f) * 16f);
            if (hero != null) hero.anchoredPosition = heroHome + Vector2.up * (Mathf.Sin(t * 1.6f) * 5f);
            if (prompt != null) prompt.alpha = ready ? 0.55f + 0.45f * Mathf.Sin(t * 3.2f) : 0.7f;
        }

        private const string StartPrompt = "NHẤN PHÍM BẤT KỲ ĐỂ BẮT ĐẦU";
        private const string ContinuePrompt = "NHẤN PHÍM BẤT KỲ ĐỂ TIẾP TỤC   •   [N] CHƠI MỚI";
        private const string ConfirmPrompt = "XÓA TIẾN TRÌNH HIỆN TẠI ĐỂ CHƠI MỚI?   [N] XÁC NHẬN   •   [ESC] HỦY";

        private IEnumerator WaitForChoice()
        {
            bool hasSave = PlayerSaveAgent.SaveExists;
            bool confirming = false;
            SetPrompt(hasSave ? ContinuePrompt : StartPrompt);
            while (!continueRequested)
            {
                if (!hasSave)
                {
                    if (StartPressed()) yield break;
                }
                else if (confirming)
                {
                    if (NewGamePressed())
                    {
                        if (PlayerSaveAgent.ResetProfile()) yield break;
                        SetPrompt("KHÔNG THỂ TẠO HỒ SƠ MỚI — NHẤN PHÍM BẤT KỲ ĐỂ TIẾP TỤC");
                        confirming = false;
                    }
                    else if (CancelPressed())
                    {
                        confirming = false;
                        SetPrompt(ContinuePrompt);
                    }
                }
                else if (NewGamePressed())
                {
                    confirming = true;
                    SetPrompt(ConfirmPrompt);
                }
                else if (StartPressed() && !CancelPressed())
                {
                    yield break;
                }
                yield return null;
            }
        }

        private void SetPrompt(string text)
        {
            if (prompt != null) prompt.text = text;
        }

        private static bool StartPressed()
        {
            return (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
        }

        private static bool NewGamePressed()
        {
            return (Keyboard.current != null && Keyboard.current.nKey.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame);
        }

        private static bool CancelPressed()
        {
            return (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
        }

        private IEnumerator Fade(float from, float to)
        {
            for (float t = 0f; t < fadeSeconds; t += Time.unscaledDeltaTime)
            {
                SetFade(Mathf.Lerp(from, to, t / fadeSeconds));
                yield return null;
            }
            SetFade(to);
        }

        private void SetFade(float alpha)
        {
            if (fade != null) fade.color = new Color(0f, 0f, 0f, alpha);
        }
    }
}
