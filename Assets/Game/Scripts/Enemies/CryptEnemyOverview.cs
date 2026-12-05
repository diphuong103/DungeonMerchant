using UnityEngine;

namespace DungeonMerchant.Enemies
{
    /// <summary>Shows every planned wave together for layout review, with the old combat test hidden.</summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(1000)]
    public sealed class CryptEnemyOverview : MonoBehaviour
    {
        [SerializeField, Tooltip("Display all 29 planned enemies at once. These actors only play Idle; they do not fight or award loot.")]
        private bool showAllEnemies = true;
        [SerializeField] private GameObject previewActors;
        [SerializeField] private GameObject legacyEnemyTest;
        [SerializeField, HideInInspector] private bool legacyTestWasActive = true;
        [Header("Overview Camera (Play Mode)")]
        [SerializeField, Tooltip("Fit the whole dungeon in the Game view. Uncheck to follow the Player and zoom normally.")]
        private bool frameWholeMap = true;
        [SerializeField] private Camera overviewCamera;
        [SerializeField] private Vector2 mapCenter = new Vector2(54f, -30f);
        [SerializeField] private Vector2 mapSize = new Vector2(110f, 64f);
        private bool cameraFramed;
        private Vector3 previousCameraPosition;
        private float previousCameraSize;

        public bool ShowAllEnemies => showAllEnemies;

        private void OnEnable() => ApplyVisibility();
        private void Update() => ApplyVisibility();

        private void LateUpdate()
        {
            if (!Application.isPlaying) return;
            if (!showAllEnemies || !frameWholeMap || overviewCamera == null)
            {
                RestoreCamera();
                return;
            }
            if (!cameraFramed)
            {
                previousCameraPosition = overviewCamera.transform.position;
                previousCameraSize = overviewCamera.orthographicSize;
                cameraFramed = true;
            }
            overviewCamera.transform.position = new Vector3(mapCenter.x, mapCenter.y, previousCameraPosition.z);
            overviewCamera.orthographicSize = Mathf.Max(mapSize.y * 0.5f,
                mapSize.x * 0.5f / Mathf.Max(0.01f, overviewCamera.aspect));
        }

        private void OnDisable()
        {
            RestoreCamera();
            SetActive(previewActors, false);
            SetActive(legacyEnemyTest, legacyTestWasActive);
        }

        private void RestoreCamera()
        {
            if (!cameraFramed) return;
            if (overviewCamera != null)
            {
                overviewCamera.transform.position = previousCameraPosition;
                overviewCamera.orthographicSize = previousCameraSize;
            }
            cameraFramed = false;
        }

        public void ApplyVisibility()
        {
            if (previewActors == null) return;
            bool show = isActiveAndEnabled && showAllEnemies;
            SetActive(previewActors, show);
            SetActive(legacyEnemyTest, !show && legacyTestWasActive);
        }

        private static void SetActive(GameObject target, bool active)
        {
            if (target != null && target.activeSelf != active) target.SetActive(active);
        }
    }
}
