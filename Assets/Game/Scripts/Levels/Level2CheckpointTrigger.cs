using UnityEngine;

namespace DungeonMerchant.Levels
{
    /// <summary>Activates a dungeon checkpoint when the player walks through it.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class Level2CheckpointTrigger : MonoBehaviour
    {
        [SerializeField] private Level2CheckpointRespawn checkpointManager;
        private bool activated;

        public void Configure(Level2CheckpointRespawn manager) => checkpointManager = manager;

        private void Awake()
        {
            Collider2D trigger = GetComponent<Collider2D>();
            trigger.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (activated || !other.CompareTag("Player") || checkpointManager == null) return;
            checkpointManager.SetCheckpoint(transform);
            activated = true;
            Debug.Log("Checkpoint activated: " + gameObject.name, this);
        }
    }
}
