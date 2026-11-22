using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonMerchant.World
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class CryptStairSurface : MonoBehaviour
    {
        private static readonly HashSet<CryptStairSurface> Surfaces = new HashSet<CryptStairSurface>();
        private BoxCollider2D area;

        private void OnEnable()
        {
            area = GetComponent<BoxCollider2D>();
            Surfaces.Add(this);
        }

        private void OnDisable() => Surfaces.Remove(this);

        public static float SpeedMultiplier(Vector2 position, Vector2 direction, Scene scene)
        {
            foreach (var surface in Surfaces)
            {
                if (surface == null || surface.gameObject.scene != scene || !surface.area.OverlapPoint(position)) continue;
                // North is the upper landing. Do not slow lateral movement.
                float vertical = Mathf.Abs(direction.normalized.y);
                return Mathf.Lerp(1f, direction.y > 0 ? 0.70f : 0.88f, vertical);
            }
            return 1f;
        }
    }
}
