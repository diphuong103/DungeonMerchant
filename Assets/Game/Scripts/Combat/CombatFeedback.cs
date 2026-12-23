using System.Collections;
using UnityEngine;

namespace DungeonMerchant.Combat
{
    /// <summary>
    /// Shared hit feedback: damage numbers, hit-stop and camera shake.
    /// Everything here is cosmetic and safe to call when no camera or settings exist.
    /// </summary>
    public static class CombatFeedback
    {
        /// <summary>Set by the attacker right before TakeDamage so the target can show a crit number.</summary>
        public static bool PendingCrit;

        private static Runner runner;
        private static float hitStopUntilRealtime;
        private const float HitStopScale = 0.05f;

        // [TÌM] hiện số sát thương
        // [TIM] hien so sat thuong
        // Mô tả: Hiện số sát thương bay lên tại vị trí trúng đòn.
        //   Màu: đỏ khi người chơi bị đánh, vàng và có dấu "!" khi chí mạng, trắng khi đánh thường.
        //   Vị trí lệch ngẫu nhiên một chút để các số không chồng lên nhau; cỡ chữ tỉ lệ theo mức zoom camera.
        public static void DamageNumber(Vector3 worldPosition, int amount, bool crit, bool onPlayer, int sortingLayerId = 0)
        {
            if (amount <= 0) return;
            Color color = onPlayer ? new Color(1f, 0.32f, 0.28f) : crit ? new Color(1f, 0.82f, 0.18f) : Color.white;
            string text = crit ? amount + "!" : amount.ToString();
            Vector3 jitter = new Vector3(Random.Range(-0.18f, 0.18f), Random.Range(0.05f, 0.2f), 0f);
            // Keep numbers the same size on screen whatever the camera zoom of the scene.
            Camera cam = Camera.main;
            float zoom = cam != null && cam.orthographic ? Mathf.Clamp(cam.orthographicSize / 6f, 0.7f, 2.5f) : 1f;
            FourSeasonsWorld.FSFloatingText.Spawn(worldPosition + jitter * zoom, text, color, sortingLayerId, (crit ? 1.45f : 1f) * zoom);
        }

        // [TÌM] dừng hình khi đánh trúng | hit stop
        // [TIM] dung hinh khi danh trung | hit stop
        // [BC-FEEL] Hit-stop: dừng hình rất ngắn khi đánh trúng để đòn đánh có cảm giác "nặng".
        // Mô tả: Dừng hình (hit-stop): giảm Time.timeScale còn 0.05 trong 'seconds' giây (tính theo thời gian thực) để đòn đánh có cảm giác nặng.
        //   Không làm gì nếu game đang tạm dừng hoặc chạy ở tốc độ khác; nhiều hit-stop liên tiếp thì chỉ kéo dài thời gian dừng.
        /// <summary>Briefly slows time. Never overrides a pause or another system's time scale.</summary>
        public static void HitStop(float seconds)
        {
            if (seconds <= 0f || !Application.isPlaying) return;
            if (!Mathf.Approximately(Time.timeScale, 1f) && !Mathf.Approximately(Time.timeScale, HitStopScale)) return;
            hitStopUntilRealtime = Mathf.Max(hitStopUntilRealtime, Time.unscaledTime + seconds);
            if (Mathf.Approximately(Time.timeScale, HitStopScale)) return;
            Time.timeScale = HitStopScale;
            EnsureRunner().StartCoroutine(ReleaseHitStop());
        }

        // [TÌM] rung camera
        // [TIM] rung camera
        // Mô tả: Rung camera: gửi yêu cầu rung (cường độ, thời gian) tới DungeonCameraController của camera chính.
        public static void Shake(float intensity, float duration)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            var controller = cam.GetComponent<Cainos.PixelArtTopDown_Basic.DungeonCameraController>();
            if (controller != null) controller.RequestShake(intensity, duration);
        }

        // Mô tả: Coroutine chờ hết thời gian hit-stop (thời gian thực) rồi trả Time.timeScale về 1.
        private static IEnumerator ReleaseHitStop()
        {
            while (Time.unscaledTime < hitStopUntilRealtime)
                yield return null;
            // Only restore if nobody (pause menu, results panel) changed the scale meanwhile.
            if (Mathf.Approximately(Time.timeScale, HitStopScale))
                Time.timeScale = 1f;
        }

        // Mô tả: Tạo (một lần) GameObject ẩn, không bị xóa khi đổi scene, để chạy coroutine cho lớp static này.
        private static Runner EnsureRunner()
        {
            if (runner != null) return runner;
            var go = new GameObject("CombatFeedbackRunner") { hideFlags = HideFlags.HideInHierarchy };
            Object.DontDestroyOnLoad(go);
            runner = go.AddComponent<Runner>();
            return runner;
        }

        private sealed class Runner : MonoBehaviour
        {
            // Mô tả: Nếu runner bị hủy giữa lúc hit-stop thì trả tốc độ game về bình thường để game không bị chậm mãi.
            private void OnDestroy()
            {
                if (Mathf.Approximately(Time.timeScale, HitStopScale)) Time.timeScale = 1f;
            }
        }
    }
}
