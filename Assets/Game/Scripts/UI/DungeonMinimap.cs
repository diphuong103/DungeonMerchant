using System.Collections.Generic;
using DungeonMerchant.Enemies;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace DungeonMerchant.UI
{
    // [TÌM] minimap
    // [TIM] minimap
    // [BC-UI] Minimap hầm ngục vẽ từ dữ liệu Tilemap (nền, tường) + vị trí người chơi.
    /// <summary>
    /// Round dungeon minimap that follows the player. The floor and wall tilemaps are painted into a
    /// texture once; cells are revealed as the player explores. Enemies show as dots, and an optional
    /// objective point is pinned to the rim when it lies outside the view.
    /// </summary>
    public sealed class DungeonMinimap : MonoBehaviour
    {
        [System.Serializable]
        public struct Art
        {
            public Sprite frame, mask, player, objective, exit;
        }

        private const int PixelsPerCell = 4;
        private static readonly Color32 Hidden = new Color32(10, 9, 16, 235);
        private static readonly Color32 Floor = new Color32(104, 96, 120, 255);
        private static readonly Color32 Wall = new Color32(40, 36, 52, 255);

        private Tilemap ground, walls;
        private Transform player;
        private BoundsInt cells;
        private Texture2D texture;
        private Color32[] pixels;
        private bool[] explored;
        private bool dirty;
        private RawImage mapImage;
        private RectTransform viewport, playerMarker, objectiveMarker;
        private Image objectiveImage;
        private Sprite objectiveSprite, exitSprite, dotSprite;
        private readonly List<RectTransform> enemyDots = new List<RectTransform>();
        private readonly List<EnemyBrain> enemies = new List<EnemyBrain>();
        private float nextEnemyScan, revealRadius = 7f, viewRadius = 15f;
        private Vector3Int lastRevealCell = new Vector3Int(int.MinValue, 0, 0);
        private Vector2? objective;
        private Vector2 lastPlayerPosition, facing = Vector2.down;

        // Mô tả: Tạo bản đồ nhỏ (minimap) hình tròn ở góc trên-phải của Canvas và dựng nội dung (Build).
        /// <summary>Builds a minimap under <paramref name="parent"/>, anchored to its top-right corner.</summary>
        public static DungeonMinimap Create(RectTransform parent, Tilemap ground, Tilemap walls, Transform player, Art art,
            float diameter = 230f, Vector2? offset = null)
        {
            var root = new GameObject("Dungeon Minimap", typeof(RectTransform));
            var rect = (RectTransform)root.transform; rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = offset ?? new Vector2(-24f, -20f);
            rect.sizeDelta = new Vector2(diameter, diameter);
            var map = root.AddComponent<DungeonMinimap>();
            map.Build(rect, ground, walls, player, art);
            return map;
        }

        // Mô tả: Đặt điểm mục tiêu hiển thị trên minimap (null = ẩn); isExit = dùng biểu tượng lối ra.
        public void SetObjective(Vector2? point, bool isExit = false)
        {
            objective = point;
            if (objectiveImage != null)
            {
                var sprite = isExit && exitSprite != null ? exitSprite : objectiveSprite;
                if (objectiveImage.sprite != sprite) objectiveImage.sprite = sprite;
            }
        }

        // Mô tả: Dựng giao diện minimap: nền, vùng cắt tròn (Mask), ảnh bản đồ, khung, dấu người chơi và mục tiêu.
        //   Tính phạm vi ô từ tilemap sàn và tường, tạo texture 4 pixel/ô ban đầu phủ màu 'chưa khám phá'.
        private void Build(RectTransform rect, Tilemap groundMap, Tilemap wallMap, Transform target, Art art)
        {
            ground = groundMap; walls = wallMap; player = target;
            objectiveSprite = art.objective; exitSprite = art.exit != null ? art.exit : art.objective;
            dotSprite = CircleSprite();

            // Dark backing disc, then the masked map, then the ornamental frame on top.
            var backing = Child("Backing", rect, typeof(Image)).GetComponent<Image>();
            backing.sprite = art.mask != null ? art.mask : dotSprite; backing.color = new Color32(6, 5, 10, 230);
            Stretch(backing.rectTransform, 0.08f);
            viewport = Child("Viewport", rect, typeof(Image), typeof(Mask)).GetComponent<RectTransform>();
            var maskImage = viewport.GetComponent<Image>(); maskImage.sprite = art.mask != null ? art.mask : dotSprite;
            viewport.GetComponent<Mask>().showMaskGraphic = false;
            Stretch(viewport, 0.09f);
            mapImage = Child("Map", viewport, typeof(RawImage)).GetComponent<RawImage>();
            Stretch(mapImage.rectTransform, 0f);
            if (art.frame != null)
            {
                var frame = Child("Frame", rect, typeof(Image)).GetComponent<Image>(); frame.sprite = art.frame;
                Stretch(frame.rectTransform, 0f);
            }
            playerMarker = Marker("Player", art.player != null ? art.player : dotSprite, 26f,
                art.player != null ? Color.white : new Color(1f, 0.85f, 0.3f));
            objectiveMarker = Marker("Objective", objectiveSprite != null ? objectiveSprite : dotSprite, 24f,
                objectiveSprite != null ? Color.white : Color.yellow);
            objectiveImage = objectiveMarker.GetComponent<Image>();
            objectiveMarker.SetParent(rect, true); // pinned to the rim, so it must not be clipped by the mask

            if (ground == null) return;
            ground.CompressBounds();
            cells = ground.cellBounds;
            if (walls != null)
            {
                walls.CompressBounds();
                var w = walls.cellBounds;
                var min = Vector3Int.Min(cells.min, w.min); var max = Vector3Int.Max(cells.max, w.max);
                cells = new BoundsInt(min, max - min);
            }
            int width = cells.size.x * PixelsPerCell, height = cells.size.y * PixelsPerCell;
            texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            { name = "Dungeon minimap", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Hidden;
            explored = new bool[cells.size.x * cells.size.y];
            texture.SetPixels32(pixels); texture.Apply(false, false);
            mapImage.texture = texture;
        }

        // Mô tả: Mỗi khung hình: tính hướng di chuyển, mở dần bản đồ quanh người chơi, đẩy texture nếu có thay đổi.
        //   Cuộn uvRect để người chơi luôn ở giữa (bán kính nhìn 15 ô), xoay mũi tên theo hướng đi,
        //   cập nhật chấm quái và mục tiêu.
        private void LateUpdate()
        {
            if (player == null || ground == null || texture == null) return;
            Vector2 position = player.position;
            Vector2 moved = position - lastPlayerPosition;
            if (moved.sqrMagnitude > 0.0004f) facing = moved.normalized;
            lastPlayerPosition = position;
            Reveal(position);
            if (dirty) { texture.SetPixels32(pixels); texture.Apply(false, false); dirty = false; }

            // The texture scrolls so the player stays in the centre of the disc.
            Vector2 local = ground.transform.InverseTransformPoint(position);
            Vector3 cellSize = ground.layoutGrid != null ? ground.layoutGrid.cellSize : Vector3.one;
            float cx = (local.x / cellSize.x - cells.xMin) / cells.size.x;
            float cy = (local.y / cellSize.y - cells.yMin) / cells.size.y;
            float w = viewRadius * 2f / cells.size.x, h = viewRadius * 2f / cells.size.y;
            mapImage.uvRect = new Rect(cx - w * 0.5f, cy - h * 0.5f, w, h);
            playerMarker.anchoredPosition = Vector2.zero;
            playerMarker.localRotation = Quaternion.FromToRotation(Vector3.up, new Vector3(facing.x, facing.y, 0f));

            UpdateEnemies(position);
            UpdateObjective(position);
            playerMarker.SetAsLastSibling();
        }

        // Mô tả: Khám phá các ô trong bán kính 7 quanh người chơi (chỉ khi đổi ô): tô màu tường hoặc sàn, ô đã khám phá bỏ qua.
        private void Reveal(Vector2 position)
        {
            var center = ground.WorldToCell(position);
            if (center == lastRevealCell) return;
            lastRevealCell = center;
            int r = Mathf.CeilToInt(revealRadius);
            for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                {
                    if (x * x + y * y > revealRadius * revealRadius) continue;
                    var cell = new Vector3Int(center.x + x, center.y + y, 0);
                    int ix = cell.x - cells.xMin, iy = cell.y - cells.yMin;
                    if (ix < 0 || iy < 0 || ix >= cells.size.x || iy >= cells.size.y) continue;
                    int index = iy * cells.size.x + ix;
                    if (explored[index]) continue;
                    explored[index] = true;
                    bool wall = walls != null && walls.HasTile(cell);
                    bool floor = !wall && ground.HasTile(cell);
                    if (!wall && !floor) continue;
                    Paint(ix, iy, wall ? Wall : Floor);
                }
        }

        // Mô tả: Tô một ô bản đồ (4x4 pixel) bằng màu cho trước và đánh dấu texture cần cập nhật.
        private void Paint(int ix, int iy, Color32 color)
        {
            int width = cells.size.x * PixelsPerCell;
            for (int py = 0; py < PixelsPerCell; py++)
                for (int px = 0; px < PixelsPerCell; px++)
                    pixels[(iy * PixelsPerCell + py) * width + ix * PixelsPerCell + px] = color;
            dirty = true;
        }

        // Mô tả: Đổi vị trí thế giới sang tọa độ trên đĩa minimap, lấy người chơi làm tâm.
        private Vector2 ToDisc(Vector2 world, Vector2 playerPosition)
        {
            float radius = viewport.rect.width * 0.5f;
            Vector3 cellSize = ground.layoutGrid != null ? ground.layoutGrid.cellSize : Vector3.one;
            Vector2 delta = world - playerPosition;
            return new Vector2(delta.x / cellSize.x, delta.y / cellSize.y) / viewRadius * radius;
        }

        // Mô tả: Cứ 0.5s quét lại danh sách quái; hiển thị chấm đỏ cho quái còn sống trong vòng minimap,
        //   boss có chấm cam to hơn.
        private void UpdateEnemies(Vector2 playerPosition)
        {
            if (Time.unscaledTime >= nextEnemyScan)
            {
                nextEnemyScan = Time.unscaledTime + 0.5f;
                enemies.Clear();
                enemies.AddRange(FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None));
                while (enemyDots.Count < enemies.Count)
                    enemyDots.Add(Marker("Enemy", dotSprite, 9f, new Color(1f, 0.25f, 0.25f)));
            }
            float limit = viewport.rect.width * 0.5f - 4f;
            for (int i = 0; i < enemyDots.Count; i++)
            {
                var enemy = i < enemies.Count ? enemies[i] : null;
                bool show = enemy != null && enemy.isActiveAndEnabled && !enemy.IsDead;
                Vector2 point = show ? ToDisc(enemy.transform.position, playerPosition) : Vector2.zero;
                show &= point.magnitude <= limit;
                if (enemyDots[i].gameObject.activeSelf != show) enemyDots[i].gameObject.SetActive(show);
                if (!show) continue;
                enemyDots[i].anchoredPosition = point;
                float size = enemy.IsBoss ? 16f : 9f;
                if (!Mathf.Approximately(enemyDots[i].sizeDelta.x, size))
                {
                    enemyDots[i].sizeDelta = new Vector2(size, size);
                    enemyDots[i].GetComponent<Image>().color = enemy.IsBoss ? new Color(1f, 0.55f, 0.1f) : new Color(1f, 0.25f, 0.25f);
                }
            }
        }

        // Mô tả: Hiển thị dấu mục tiêu: nếu ngoài tầm thì ghim ở viền minimap theo hướng mục tiêu, có hiệu ứng nhấp nháy to/nhỏ.
        private void UpdateObjective(Vector2 playerPosition)
        {
            bool show = objective.HasValue;
            if (objectiveMarker.gameObject.activeSelf != show) objectiveMarker.gameObject.SetActive(show);
            if (!show) return;
            Vector2 point = ToDisc(objective.Value, playerPosition);
            float rim = viewport.rect.width * 0.5f - 10f;
            if (point.magnitude > rim) point = point.normalized * rim;
            objectiveMarker.anchoredPosition = point;
            float pulse = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 5f);
            objectiveMarker.localScale = new Vector3(pulse, pulse, 1f);
            objectiveMarker.SetAsLastSibling();
        }

        // Mô tả: Tạo một Image đánh dấu (người chơi/quái/mục tiêu) đặt giữa viewport với kích thước và màu cho trước.
        private RectTransform Marker(string name, Sprite sprite, float size, Color color)
        {
            var image = Child(name, viewport, typeof(Image)).GetComponent<Image>();
            image.sprite = sprite; image.color = color; image.preserveAspect = true;
            var rect = image.rectTransform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(size, size);
            return rect;
        }

        // Mô tả: Tạo GameObject UI con với các component cho trước; tắt raycast để không chặn click.
        private static GameObject Child(string name, Transform parent, params System.Type[] components)
        {
            var types = new List<System.Type> { typeof(RectTransform) }; types.AddRange(components);
            var go = new GameObject(name, types.ToArray()); go.transform.SetParent(parent, false);
            var graphic = go.GetComponent<Graphic>(); if (graphic != null) graphic.raycastTarget = false;
            return go;
        }

        // Mô tả: Kéo giãn RectTransform phủ đầy cha, chừa lề theo tỉ lệ inset.
        private static void Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = new Vector2(inset, inset); rect.anchorMax = new Vector2(1f - inset, 1f - inset);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static Sprite circle;
        // Mô tả: Tạo (một lần) sprite hình tròn trắng viền mềm 32x32 dùng làm mặt nạ/chấm mặc định.
        private static Sprite CircleSprite()
        {
            if (circle != null) return circle;
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, filterMode = FilterMode.Bilinear };
            var data = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size * 0.5f, size * 0.5f));
                    byte a = (byte)(Mathf.Clamp01(size * 0.5f - d) * 255f);
                    data[y * size + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(data); tex.Apply(false, true);
            circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            circle.hideFlags = HideFlags.DontSave;
            return circle;
        }

        // Mô tả: Giải phóng texture bản đồ khi minimap bị hủy.
        private void OnDestroy() { if (texture != null) Destroy(texture); }
    }
}
