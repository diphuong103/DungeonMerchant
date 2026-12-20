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
        private float nextZoomStepAt;

        public void RequestSkillShake(bool strong)
        {
            if (!DungeonMerchant.UI.SkillEffectsSettings.ShakeEnabled || Time.timeScale <= 0f || Time.time < nextShakeAt) return;
            shakeDuration = strong ? 0.12f : 0.08f;
            shakePixels = strong ? 3f : 2f;
            shakeUntil = Time.time + shakeDuration;
            nextShakeAt = Time.time + 0.1f;
        }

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

            if (HubMenuHotkeys.WorldInputBlocked || Time.timeScale <= 0f) return;

            float scroll = DungeonMerchant.Core.GameInputService.GameplayBlocked ? 0f : DungeonMerchant.Core.GameInputService.Scroll.y;
            if (Mathf.Abs(scroll) > 0.001f && Time.unscaledTime >= nextZoomStepAt)
            {
                // One notch moves one whole pixel scale; the pause keeps trackpads from skipping levels.
                nextZoomStepAt = Time.unscaledTime + 0.12f;
                int scale = Mathf.RoundToInt(Screen.height / (2f * pixelArtPixelsPerUnit * controlledCamera.orthographicSize));
                SetPixelScale(scale + (scroll > 0f ? 1 : -1));
            }
        }

        private void ApplyPixelAlignedZoom(float requestedSize)
        {
            if (controlledCamera == null || Screen.height <= 0)
                return;
            float pixelsPerUnit = Screen.height / (2f * Mathf.Max(0.1f, requestedSize));
            int pixelScale = Mathf.Max(1, Mathf.RoundToInt(pixelsPerUnit / pixelArtPixelsPerUnit));
            SetPixelScale(pixelScale);
        }

        private void SetPixelScale(int pixelScale)
        {
            float largestScale = Screen.height / (2f * pixelArtPixelsPerUnit);
            int closest = Mathf.Max(1, Mathf.FloorToInt(largestScale / minZoom));
            int farthest = Mathf.Clamp(Mathf.CeilToInt(largestScale / maxZoom), 1, closest);
            controlledCamera.orthographicSize = largestScale / Mathf.Clamp(pixelScale, farthest, closest);
        }

        private void OnDisable() { transform.position -= shakeOffset; shakeOffset = Vector3.zero; shakeUntil = 0f; }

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
