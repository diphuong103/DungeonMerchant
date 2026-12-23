// ============================================================================
//  SeasonalPortalGate.cs  –  Cổng dịch chuyển ở mỗi vùng bốn mùa.
//  * Tạo tường va chạm (PolygonCollider2D) theo vòng cọc pha lê wall_ring_*,
//    chừa lối vào phía nam để người chơi đi ra/vào được.
//  * Đứng trong vòng cổng + phím tương tác -> dịch chuyển về cổng ở Làng (Hub).
//  Gắn lên MAP_CANVAS/04_SEASONAL_PORTALS/Region Centers/Portal_*_Center
//  cùng với SteleInteractable + CircleCollider2D (trigger) cho vùng tương tác.
// ============================================================================
using System.Collections.Generic;
using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.Player;
using UnityEngine;

namespace FourSeasonsWorld
{
    [DisallowMultipleComponent]
    public sealed class SeasonalPortalGate : MonoBehaviour
    {
        const string WallName = "Wall Collider";

        [Header("Wall ring (local units; wall_ring_*_640 = 4 units, 160 PPU)")]
        [Tooltip("Spike bases start at the edge of the portal floor.")]
        [SerializeField, Min(0.1f)] private float innerRadius = 1.2f;
        [Tooltip("Outer edge of the spike bases.")]
        [SerializeField, Min(0.2f)] private float outerRadius = 1.45f;
        [Tooltip("Direction of the entrance, degrees (270 = south).")]
        [SerializeField] private float gateAngle = 270f;
        [Tooltip("Half-angle of the entrance as drawn in the art.")]
        [SerializeField, Range(5f, 80f)] private float gateHalfAngle = 20f;
        [Tooltip("Entrance is widened in world units so the player's collider always fits.")]
        [SerializeField, Min(0.2f)] private float minGateWorldWidth = 1.05f;
        [SerializeField, Range(8, 96)] private int arcSegments = 40;

        [Header("Return to village")]
        [Tooltip("Landing offset from the village portal (its solid collider is 3.2 x 3.2).")]
        [SerializeField] private Vector2 hubLandingOffset = new Vector2(0f, -2.6f);
        [Tooltip("Used when the village portal cannot be found.")]
        [SerializeField] private Vector2 hubFallbackPosition = new Vector2(0.28f, -7.5f);

        // Mô tả: Dựng collider vòng tường quanh cổng khi bắt đầu.
        private void Awake() => BuildWallCollider();

        // Mô tả: Tạo (hoặc cập nhật) con "Wall Collider" có PolygonCollider2D hình vành khuyên quanh cổng, chừa lối vào ở phía nam.
        //   Có thể gọi lại trong Editor qua menu chuột phải "Rebuild Wall Collider".
        [ContextMenu("Rebuild Wall Collider")]
        public void BuildWallCollider()
        {
            Transform wall = transform.Find(WallName);
            if (wall == null)
            {
                wall = new GameObject(WallName).transform;
                wall.SetParent(transform, false);
            }
            wall.gameObject.layer = gameObject.layer;
            var poly = wall.GetComponent<PolygonCollider2D>();
            if (poly == null) poly = wall.gameObject.AddComponent<PolygonCollider2D>();
            poly.isTrigger = false;
            poly.pathCount = 1;
            poly.SetPath(0, BuildRingPath());
        }

        // Mô tả: Tính các đỉnh của vành khuyên: cung ngoài rồi cung trong, bỏ trống một góc ở hướng lối vào.
        //   Lối vào được nới rộng đủ để collider của người chơi luôn lọt qua (minGateWorldWidth).
        /// <summary>Closed C-shaped outline: outer arc one way, inner arc back, gap centred on gateAngle.</summary>
        private List<Vector2> BuildRingPath()
        {
            float scale = Mathf.Max(0.01f, Mathf.Abs(transform.lossyScale.x));
            float halfWidthLocal = minGateWorldWidth * 0.5f / scale;
            float neededHalfAngle = Mathf.Asin(Mathf.Clamp01(halfWidthLocal / innerRadius)) * Mathf.Rad2Deg;
            float half = Mathf.Max(gateHalfAngle, neededHalfAngle);
            float start = gateAngle + half;               // wall runs counter-clockwise from the gate's
            float sweep = 360f - 2f * half;               // east edge around to its west edge

            var path = new List<Vector2>(2 * (arcSegments + 1));
            for (int i = 0; i <= arcSegments; i++)
                path.Add(Polar(outerRadius, start + sweep * i / arcSegments));
            for (int i = arcSegments; i >= 0; i--)
                path.Add(Polar(innerRadius, start + sweep * i / arcSegments));
            return path;
        }

        // Mô tả: Đổi tọa độ cực (bán kính, góc độ) sang vector 2D.
        private static Vector2 Polar(float radius, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * radius;
        }

        // [TÌM] cổng dịch chuyển về sảnh
        // [TIM] cong dich chuyen ve sanh
        // [BC-SCENE] Cổng của miền mùa -> dịch chuyển người chơi về Sảnh.
        // Mô tả: Dịch chuyển người chơi từ cổng miền mùa về Sảnh (cạnh Cổng Dịch Chuyển ở làng). Người chơi đã chết thì không đi được.
        /// <summary>Teleports the player next to the village (Hub) portal. Returns false if no landing spot is free.</summary>
        public bool TravelToHub()
        {
            PlayerStats player = FindFirstObjectByType<PlayerStats>();
            if (player == null || player.CurrentHealth <= 0) return false;
            if (!PlayerTeleport.TryTeleport(player, FindHubLanding())) return false;
            DungeonMerchant.Core.AudioService.Cue("npc");
            return true;
        }

        // Mô tả: Tìm điểm đáp ở Sảnh: lệch một đoạn so với bia mở bản đồ thế giới; không tìm thấy thì dùng vị trí dự phòng.
        private Vector2 FindHubLanding()
        {
            foreach (var stele in FindObjectsByType<SteleInteractable>(FindObjectsSortMode.None))
                if (stele.OpensWorldMap)
                    return (Vector2)stele.transform.position + hubLandingOffset;
            return hubFallbackPosition;
        }

#if UNITY_EDITOR
        // Mô tả: Chỉ trong Editor: vẽ đường viền vòng tường khi chọn cổng để dễ căn chỉnh.
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.9f);
            var path = BuildRingPath();
            for (int i = 0; i < path.Count; i++)
                Gizmos.DrawLine(transform.TransformPoint(path[i]), transform.TransformPoint(path[(i + 1) % path.Count]));
        }
#endif
    }
}
