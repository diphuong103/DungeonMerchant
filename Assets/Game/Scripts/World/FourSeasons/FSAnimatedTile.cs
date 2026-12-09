// ============================================================================
//  FSAnimatedTile.cs  –  Tile động (nước chảy) dùng cho map 4 mùa.
//  ĐẶT FILE NÀY NGOÀI thư mục Editor, ví dụ: Assets/Scripts/FourSeasons/FSAnimatedTile.cs
//  (cần có trong build vì Tile asset tham chiếu tới script này lúc chạy game).
// ============================================================================
using UnityEngine;
using UnityEngine.Tilemaps;

namespace FourSeasonsWorld
{
    public class FSAnimatedTile : TileBase
    {
        public Sprite[] sprites;          // các khung hình f0..f3
        public float speed = 3f;          // khung hình / giây (nhân với Tilemap.animationFrameRate = 1)
        public bool waveOffset = true;    // lệch pha theo vị trí để mặt nước lăn tăn thay vì nhấp nháy đồng loạt

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            tileData.color = Color.white;
            tileData.transform = Matrix4x4.identity;
            if (sprites != null && sprites.Length > 0) tileData.sprite = sprites[0];
            tileData.colliderType = Tile.ColliderType.None;
            tileData.flags = TileFlags.LockTransform | TileFlags.LockColor;
        }

        public override bool GetTileAnimationData(Vector3Int position, ITilemap tilemap, ref TileAnimationData data)
        {
            if (sprites == null || sprites.Length < 2) return false;
            data.animatedSprites = sprites;
            data.animationSpeed = speed;
            data.animationStartTime = waveOffset ? ((position.x * 3 + position.y * 5) & 3) * 0.5f : 0f;
            return true;
        }
    }
}
