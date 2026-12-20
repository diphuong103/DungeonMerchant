using System.Collections;
using DungeonMerchant.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DungeonMerchant.UI
{
    /// <summary>Title screen shown at launch. Loads the hub in the background, then waits for any key.</summary>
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
            if (prompt != null) prompt.text = "NHẤN PHÍM BẤT KỲ ĐỂ BẮT ĐẦU";
            while (!StartPressed() && !continueRequested) yield return null;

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

        private static bool StartPressed()
        {
            return (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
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
