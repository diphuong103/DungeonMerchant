# Swamp Map Kit – bộ asset map chuẩn tile 48px

Mục tiêu: sửa 3 lỗi bị góp ý (nền dính với đồ vật, đồ vật không có chỗ đứng đúng, nhân vật đi xuyên hàng cây).
Cách sửa: **tách thành các lớp**, mỗi lớp một quy tắc va chạm và thứ tự vẽ riêng.

## 1. Các lớp (thứ tự vẽ từ dưới lên)

| Sorting Layer | Thư mục | Loại | Va chạm |
|---|---|---|---|
| Ground | `Ground/`, `_sheets/Ground.png` | Tile sàn đá | Không |
| Water | `Water/`, `_sheets/Water.png`, `Animated/river_flow` | Tile nước | Có (riêng `water_stepping_stones` đi được) |
| GroundDetail | `GroundDetail/` | Nấm, dương xỉ, lá súng, đầu lâu | Không |
| Walls | `Walls/`, `_sheets/Walls.png` | Tường rễ cây | Có (riêng `wall_arch_tunnel` đi xuyên được) |
| Objects | `Objects/`, anim `campfire`, `chest_glow`, `pot_break`, `portcullis_open` | Gốc cây, cột, đá, rương, cổng… | **Chỉ ở phần gốc** |
| Overlay | `Overlay/`, anim `lantern_sway` | Rêu rủ, đèn treo | Không, luôn vẽ đè lên người chơi |

## 2. Quy tắc bắt buộc
- **PPU 48, Filter Point, Compression None.** Một ô = 48×48 px = 1 đơn vị Unity.
- **Vật thể là prefab riêng, pivot giữa đáy**, không nằm trong Tilemap.
- **Collider chỉ ở gốc** (kích thước trong `manifest.json`, trường `colW` × `colH`, pixel). Thân và tán không có collider.
- **Transparency Sort Mode = Custom Axis (0, 1, 0)**: vật nào có Y thấp hơn thì vẽ sau. Người chơi cùng Sorting Layer `Objects` với cây/đá nên tự đứng trước hoặc sau đúng chỗ.
- **Người chơi**: sprite pivot giữa đáy, collider là hộp nhỏ ở chân (0,35 × 0,16 đơn vị), Rigidbody2D không trọng lực.
- Tilemap `Walls` và `Overlay` đặt Render Mode = **Individual** để từng ô tự sắp xếp theo Y.

## 3. Cài vào Unity (2021.3 trở lên)
1. Copy cả thư mục này vào `Assets/SwampMapKit` (giữ nguyên cấu trúc, `Unity/Editor/` phải nằm trong `Assets`).
2. Menu **Swamp Kit**, chạy lần lượt:
   1. Setup project (thêm Sorting Layers, bật Y-sort)
   2. Import textures (PPU 48, Point, cắt lưới)
   3. Create Tiles + Palette + Prefabs + Animations (sinh vào `Generated/`)
   4. Create map scene skeleton (Grid + các Tilemap đúng lớp, đúng collider)
   5. Create player template
3. Window > 2D > Tile Palette, chọn **TP Swamp 48px**, vẽ theo thứ tự: Ground → Water → Walls. Sau đó kéo prefab từ `Generated/Prefabs/Objects` vào scene (snap theo ô, đặt chân vật thể vào giữa đáy ô).
4. Script chưa được chạy thử trên Unity thật. Nếu báo lỗi API, làm tay theo mục 4.

## 4. Làm tay (nếu không dùng script)
- Chọn PNG trong `_sheets/` → Sprite Mode = Multiple → Sprite Editor → Slice → Grid By Cell Size 48×48. Kéo ảnh đã cắt vào Tile Palette (vị trí các ô được giữ nguyên).
- Ô nào cần va chạm: Tile > Collider Type = Grid (xem `collider` từng mảnh trong `manifest.json`).
- Prefab vật thể: SpriteRenderer + BoxCollider2D theo `colW`/`colH` (chia 48), offset Y = `colH/2/48`.
- Animation: kéo các khung đã cắt vào Hierarchy để tự sinh clip; fps và loop trong `Animated/animations.json`.

## 5. Nội dung
- 6 tile nền, 9 tile nước (+1 đoạn sông chảy 1×3 ô), 11 mảnh tường, 20 vật thể, 10 chi tiết nền, 1 lớp phủ.
- 7 animation: lửa trại, rương lấp lánh, sông chảy, đèn treo (5 khung), bình vỡ, nấm phát sáng, cổng sắt.
- `manifest.json`: toàn bộ kích thước, pivot, collider, fps. `Unity/manifest_unity.json`: bản dạng mảng cho script.
- `Preview/demo_layers.html`: demo chạy được trong trình duyệt (WASD, bật hiện collider, so sánh với kiểu ảnh phẳng).

## 6. Hạn chế đã biết
- Bộ tile gốc là **hầm ngục đầm lầy sàn đá**, không có cỏ/đường đất/tán cây như map cũ của bạn. Muốn làm lại map rừng đầm lầy ngoài trời cần thêm: cỏ và đất liền mạch (seamless), đường mòn (Rule Tile), nước liền mạch, thân cây + tán cây (Overlay), viền vách đá.
- Các ô nền gốc có viền rêu nên khi xếp cạnh nhau sẽ lộ đường ghép (không seamless).
- Một số mảnh (`ground_stone_corner`, `ground_stone_glow`, `ground_stone_cross`, hai mảnh nước góc) là mảnh khuyết góc, chỉ dùng làm mép/góc.
- Khung animation của bình vỡ/nấm bị mất phần khói mờ khi tách nền. Animation của boss nằm ở gói riêng (`bog_behemoth`).
- Đèn treo chỉ có 5 khung: ảnh gốc ghi nhãn 1/6 đến 6/6 nhưng chỉ vẽ 5 chiếc đèn.
