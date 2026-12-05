using UnityEngine;

namespace DungeonMerchant.Enemies
{
    /// <summary>Passive visual stand-in for reviewing planned population before encounter implementation.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemySpriteAnimator))]
    public sealed class EnemyOverviewActor : MonoBehaviour
    {
        [SerializeField] private string enemyId;
        [SerializeField] private string displayName;
        [SerializeField] private string role;
        [SerializeField] private string zone;
        [SerializeField] private string plannedWave;
        [SerializeField] private string plannedMarker;

        public string EnemyId => enemyId;
        public string Zone => zone;
        public string PlannedWave => plannedWave;

        private void OnEnable()
        {
            if (Application.isPlaying)
                GetComponent<EnemySpriteAnimator>().Play(EnemyMotionState.Idle, Vector2.down, true);
        }
    }
}
