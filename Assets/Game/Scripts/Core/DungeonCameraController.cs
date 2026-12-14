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
        [SerializeField, Min(0.1f)] private float zoomSpeed = 4f;

        private Camera controlledCamera;
        private Vector3 shakeOffset;
        private float shakeUntil, shakeDuration, shakePixels, nextShakeAt;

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
            controlledCamera.orthographicSize = Mathf.Clamp(defaultZoom, minZoom, maxZoom);

            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                    target = player.transform;
            }
        }

        private void LateUpdate()
        {
            transform.position -= shakeOffset;
            shakeOffset = Vector3.zero;
            if (target != null)
            {
                Vector3 targetPosition = new Vector3(target.position.x, target.position.y, transform.position.z);
                transform.position = Vector3.Lerp(transform.position, targetPosition, followSpeed * Time.deltaTime);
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

            float scroll = DungeonMerchant.Core.GameInputService.GameplayBlocked ? 0f : DungeonMerchant.Core.GameInputService.Scroll.y / 1200f;
            if (Mathf.Abs(scroll) > 0.001f)
            {
                float zoom = controlledCamera.orthographicSize - scroll * zoomSpeed;
                controlledCamera.orthographicSize = Mathf.Clamp(zoom, minZoom, maxZoom);
            }
        }

        private void OnDisable() { transform.position -= shakeOffset; shakeOffset = Vector3.zero; shakeUntil = 0f; }
    }
}
