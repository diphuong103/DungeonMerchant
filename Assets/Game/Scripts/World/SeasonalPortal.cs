using UnityEngine;

namespace DungeonMerchant.World
{
    /// <summary>A scene-placed, bidirectional portal endpoint. Link two endpoints in the Inspector.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class SeasonalPortal : MonoBehaviour
    {
        [Header("Destination")]
        [SerializeField, Tooltip("Portal at the other end of this route.")]
        private SeasonalPortal destination;

        [SerializeField, Tooltip("Where the player appears when arriving at this portal.")]
        private Transform arrivalPoint;

        [Header("Travel")]
        [SerializeField, Min(0.1f), Tooltip("Prevents an immediate return when two portals are linked.")]
        private float cooldownSeconds = 0.9f;

        private static float nextTeleportTime;

        public SeasonalPortal Destination => destination;
        public Transform ArrivalPoint => arrivalPoint;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCooldown() => nextTeleportTime = 0f;

        private void Reset()
        {
            CircleCollider2D trigger = GetComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.65f;
        }

        private void OnValidate()
        {
            CircleCollider2D trigger = GetComponent<CircleCollider2D>();
            if (trigger != null) trigger.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other) => TryTeleport(other);

        public bool TryTeleport(Collider2D other)
        {
            if (destination == null || destination == this || other == null ||
                Time.unscaledTime < nextTeleportTime)
                return false;

            Rigidbody2D playerBody = other.attachedRigidbody;
            if (playerBody == null || !playerBody.CompareTag("Player"))
                return false;

            Vector3 target = destination.arrivalPoint != null
                ? destination.arrivalPoint.position
                : destination.transform.position;

            nextTeleportTime = Time.unscaledTime + cooldownSeconds;
            playerBody.linearVelocity = Vector2.zero;
            playerBody.position = new Vector2(target.x, target.y);
            playerBody.transform.position = new Vector3(target.x, target.y, playerBody.transform.position.z);
            Physics2D.SyncTransforms();
            return true;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 0.9f, 1f, 0.7f);
            Gizmos.DrawWireSphere(transform.position, 0.65f);
            if (destination == null) return;
            Gizmos.DrawLine(transform.position, destination.transform.position);
            Gizmos.DrawWireSphere(destination.transform.position, 0.65f);
        }
#endif
    }
}
