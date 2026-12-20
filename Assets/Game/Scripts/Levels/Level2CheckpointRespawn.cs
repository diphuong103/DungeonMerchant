using System.Collections;
using DungeonMerchant.Player;
using UnityEngine;

namespace DungeonMerchant.Levels
{
    /// <summary>Uses PlayerSpawn as the Level 2 checkpoint. Enemies keep their current state after death.</summary>
    [DisallowMultipleComponent]
    public sealed class Level2CheckpointRespawn : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float respawnDelay = 1.6f;
        [SerializeField] private Transform initialCheckpoint;

        private PlayerHealth playerHealth;
        private Rigidbody2D playerBody;
        private Coroutine respawnRoutine;
        private Vector3 activeCheckpoint;

        public Vector3 ActiveCheckpoint => activeCheckpoint;

        public void SetCheckpoint(Transform checkpoint)
        {
            if (checkpoint != null) SetCheckpoint(checkpoint.position);
        }

        public void SetCheckpoint(Vector3 position)
        {
            activeCheckpoint = new Vector3(position.x, position.y, 0f);
        }

        private void Start()
        {
            activeCheckpoint = initialCheckpoint != null ? initialCheckpoint.position : transform.position;
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                Debug.LogError("Level 2 checkpoint could not find the Player.", this);
                return;
            }

            playerHealth = player.GetComponent<PlayerHealth>();
            playerBody = player.GetComponent<Rigidbody2D>();
            if (playerHealth == null)
            {
                Debug.LogError("Level 2 checkpoint requires PlayerHealth on the Player.", this);
                return;
            }

            playerHealth.Died += QueueRespawn;
            if (playerHealth.IsDead)
                QueueRespawn();
            else
            {
                player.transform.SetPositionAndRotation(activeCheckpoint, player.transform.rotation);
                if (playerBody != null) playerBody.position = activeCheckpoint;
            }
        }

        private void OnDestroy()
        {
            if (playerHealth != null) playerHealth.Died -= QueueRespawn;
        }

        private void QueueRespawn()
        {
            if (respawnRoutine == null) respawnRoutine = StartCoroutine(RespawnAfterDelay());
        }

        private IEnumerator RespawnAfterDelay()
        {
            yield return new WaitForSecondsRealtime(respawnDelay);
            respawnRoutine = null;
            if (playerHealth == null || !playerHealth.IsDead) yield break;

            Transform player = playerHealth.transform;
            if (playerBody != null) playerBody.linearVelocity = Vector2.zero;
            player.SetPositionAndRotation(activeCheckpoint, player.rotation);
            if (playerBody != null) playerBody.position = activeCheckpoint;
            playerHealth.ReviveAtCheckpoint();
        }
    }
}
