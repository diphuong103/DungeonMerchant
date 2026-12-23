using UnityEngine;

namespace Cainos.PixelArtTopDown_Basic
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class DungeonCameraController : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Min(0.1f)] private float followSpeed = 7f;
        [SerializeField, Min(0.1f)] private float defaultZoom = 9f;
        [SerializeField, Min(0.1f)] private float minZoom = 5f;
        [SerializeField, Min(0.1f)] private float maxZoom = 15f;
        [SerializeField] private Renderer boundsRenderer;
        [SerializeField] private bool clampToMapBounds;
        [SerializeField, Min(1f)] private float pixelArtPixelsPerUnit = 32f;

        private Camera controlledCamera;
        private Vector3 shakeOffset;
        private float shakeUntil, shakeDuration, shakePixels, nextShakeAt;
        private int lastPixelHeight;

        // Mô tả: Rung camera nhẹ khi tung kỹ năng (mạnh: 3 pixel / 0.12 giây, thường: 2 pixel / 0.08 giây), cách nhau tối thiểu 0.1 giây.
        //   Bỏ qua nếu người chơi tắt rung trong Cài đặt hoặc game đang tạm dừng.
        public void RequestSkillShake(bool strong)
        {
            if (!DungeonMerchant.UI.SkillEffectsSettings.ShakeEnabled || Time.timeScale <= 0f || Time.time < nextShakeAt) return;
            shakeDuration = strong ? 0.12f : 0.08f;
            shakePixels = strong ? 3f : 2f;
            shakeUntil = Time.time + shakeDuration;
            nextShakeAt = Time.time + 0.1f;
        }

        // Mô tả: Rung camera theo cường độ (pixel) và thời gian; không cho cú rung yếu ghi đè cú rung mạnh đang diễn ra.
        //   Được CombatFeedback.Shake gọi khi trúng đòn.
        /// <summary>Generic shake: intensity is in screen pixels (about 1-4), duration in seconds.</summary>
        public void RequestShake(float intensity, float duration)
        {
            if (!DungeonMerchant.UI.SkillEffectsSettings.ShakeEnabled || Time.timeScale <= 0f || intensity <= 0f || duration <= 0f) return;
            // Keep a stronger shake that is still running instead of replacing it with a weaker one.
            if (Time.time < shakeUntil && shakePixels > intensity) return;
            shakeDuration = Mathf.Clamp(duration, 0.02f, 0.5f);
            shakePixels = Mathf.Clamp(intensity, 0.5f, 6f);
            shakeUntil = Time.time + shakeDuration;
        }

        // Mô tả: Đặt camera trực giao (orthographic), áp mức zoom mặc định khớp pixel, tự tìm người chơi theo tag nếu chưa gán.
        private void Awake()
        {
            controlledCamera = GetComponent<Camera>();
            controlledCamera.orthographic = true;
            lastPixelHeight = Screen.height;
            ApplyPixelAlignedZoom(Mathf.Clamp(defaultZoom, minZoom, maxZoom));

            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                    target = player.transform;
            }
        }

        // [TÌM] camera theo người chơi
        // [TIM] camera theo nguoi choi
        // [BC-CAMERA] Camera bám theo người chơi trong LateUpdate (sau khi nhân vật đã di chuyển), giữ trong biên bản đồ, hỗ trợ phóng to/thu nhỏ.
        // Mô tả: Chạy sau khi nhân vật đã di chuyển trong frame:
        //   - Màn hình đổi độ phân giải: tính lại zoom cho khớp pixel.
        //   - Bỏ độ lệch rung của frame trước, Lerp camera về vị trí người chơi (mượt theo followSpeed), giữ trong biên bản đồ.
        //   - Thêm độ lệch rung (giảm dần) nếu đang rung.
        //   - Đọc phím Phóng to / Thu nhỏ (= / -) để đổi mức zoom.
        private void LateUpdate()
        {
            if (Screen.height > 0 && Screen.height != lastPixelHeight)
            {
                lastPixelHeight = Screen.height;
                ApplyPixelAlignedZoom(controlledCamera.orthographicSize);
            }
            transform.position -= shakeOffset;
            shakeOffset = Vector3.zero;
            if (target != null)
            {
                Vector3 targetPosition = new Vector3(target.position.x, target.position.y, transform.position.z);
                transform.position = Vector3.Lerp(transform.position, targetPosition, followSpeed * Time.deltaTime);
                ClampCameraToMap();
            }

            if (DungeonMerchant.UI.SkillEffectsSettings.ShakeEnabled && Time.time < shakeUntil && Time.timeScale > 0f)
            {
                float decay = Mathf.Clamp01((shakeUntil - Time.time) / shakeDuration);
                float unitsPerPixel = 2f * controlledCamera.orthographicSize / Mathf.Max(1, controlledCamera.pixelHeight);
                Vector2 direction = new Vector2(Mathf.Sin(Time.time * 151f), Mathf.Cos(Time.time * 173f)).normalized;
                shakeOffset = (Vector3)(direction * (shakePixels * unitsPerPixel * decay));
                transform.position += shakeOffset;
            }

            if (DungeonMerchant.Core.WorldInputGate.Blocked || Time.timeScale <= 0f) return;

            // The mouse wheel swaps weapons, so zoom has its own keys. One press moves one whole pixel scale.
            int step = (DungeonMerchant.Core.GameInputService.Pressed("ZoomIn") ? 1 : 0)
                - (DungeonMerchant.Core.GameInputService.Pressed("ZoomOut") ? 1 : 0);
            if (step != 0)
                SetPixelScale(Mathf.RoundToInt(Screen.height / (2f * pixelArtPixelsPerUnit * controlledCamera.orthographicSize)) + step);
        }

        // Mô tả: Làm tròn mức zoom yêu cầu về một tỉ lệ pixel nguyên (mỗi pixel ảnh = số nguyên pixel màn hình) để pixel art không bị méo.
        private void ApplyPixelAlignedZoom(float requestedSize)
        {
            if (controlledCamera == null || Screen.height <= 0)
                return;
            float pixelsPerUnit = Screen.height / (2f * Mathf.Max(0.1f, requestedSize));
            int pixelScale = Mathf.Max(1, Mathf.RoundToInt(pixelsPerUnit / pixelArtPixelsPerUnit));
            SetPixelScale(pixelScale);
        }

        // Mô tả: Đặt orthographicSize theo tỉ lệ pixel nguyên, kẹp trong khoảng minZoom..maxZoom.
        private void SetPixelScale(int pixelScale)
        {
            float largestScale = Screen.height / (2f * pixelArtPixelsPerUnit);
            int closest = Mathf.Max(1, Mathf.FloorToInt(largestScale / minZoom));
            int farthest = Mathf.Clamp(Mathf.CeilToInt(largestScale / maxZoom), 1, closest);
            controlledCamera.orthographicSize = largestScale / Mathf.Clamp(pixelScale, farthest, closest);
        }

        // Mô tả: Khi tắt camera: bỏ độ lệch rung còn lại và dừng rung.
        private void OnDisable() { transform.position -= shakeOffset; shakeOffset = Vector3.zero; shakeUntil = 0f; }

        // Mô tả: Giữ khung nhìn camera nằm trong biên bản đồ (theo bounds của renderer nền); bản đồ nhỏ hơn khung nhìn thì căn giữa.
        private void ClampCameraToMap()
        {
            if (!clampToMapBounds || boundsRenderer == null || controlledCamera == null || !controlledCamera.orthographic) return;

            Bounds bounds = boundsRenderer.bounds;
            float halfHeight = controlledCamera.orthographicSize;
            float halfWidth = halfHeight * controlledCamera.aspect;
            float minX = bounds.min.x + halfWidth;
            float maxX = bounds.max.x - halfWidth;
            float minY = bounds.min.y + halfHeight;
            float maxY = bounds.max.y - halfHeight;
            Vector3 position = transform.position;
            position.x = minX > maxX ? bounds.center.x : Mathf.Clamp(position.x, minX, maxX);
            position.y = minY > maxY ? bounds.center.y : Mathf.Clamp(position.y, minY, maxY);
            transform.position = position;
        }
    }
}
