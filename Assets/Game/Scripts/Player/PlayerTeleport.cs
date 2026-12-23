using DungeonMerchant.Player;
using UnityEngine;

namespace Cainos.PixelArtTopDown_Basic
{
    /// <summary>In-scene teleport of the player to a free spot near a target point (waystones, portals).</summary>
    public static class PlayerTeleport
    {
        /// <summary>
        /// Searches rings around <paramref name="target"/> for a spot where the player's collider fits,
        /// then moves the player there. Returns false (player untouched) when every candidate is blocked.
        /// </summary>
        public static bool TryTeleport(PlayerStats player, Vector2 target)
        {
            if (player == null) return false;
            if (!TryFindLanding(player, target, out Vector2 destination)) return false;

            player.GetComponent<TopDownCharacterController>()?.CancelCurrentAction();
            var rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) { rb.linearVelocity = Vector2.zero; rb.position = destination; }
            Vector3 position = player.transform.position;
            player.transform.position = new Vector3(destination.x, destination.y, position.z);
            Physics2D.SyncTransforms();
            return true;
        }

        public static bool TryFindLanding(PlayerStats player, Vector2 target, out Vector2 destination)
        {
            destination = target;
            var collider = player.GetComponent<Collider2D>();
            Vector2 size = collider != null ? (Vector2)collider.bounds.size : new Vector2(.7f, .7f);
            Vector2 offset = collider != null ? (Vector2)(collider.bounds.center - player.transform.position) : Vector2.zero;
            // Landmarks can contain scenery: try the target, then 6 rings of 8 points, 0.75 apart.
            for (int step = 0; step < 49; step++)
            {
                float angle = (step % 8) * Mathf.PI / 4f;
                float radius = step == 0 ? 0f : (1 + (step - 1) / 8) * .75f;
                Vector2 candidate = target + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                bool blocked = false;
                foreach (var hit in Physics2D.OverlapBoxAll(candidate + offset, size + Vector2.one * .15f, 0f))
                    if (!hit.isTrigger && hit != collider && !hit.transform.IsChildOf(player.transform))
                    { blocked = true; break; }
                if (!blocked) { destination = candidate; return true; }
            }
            return false;
        }
    }
}
