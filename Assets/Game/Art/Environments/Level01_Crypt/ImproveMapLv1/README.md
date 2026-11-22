# Dungeon Asset Pack — Dark Fantasy Pixel Art (Top-Down RPG)

* Ô lưới chuẩn: **32×32 px** (PPU = 32). Tất cả sprite là bội số của 32 (32×64, 64×32, 64×64, 96×96, 128×64...).
* PNG RGBA, nền trong suốt (trừ tile sàn là ô vuông đặc để ghép Tilemap). Không anti-aliasing; chỉ dùng alpha cho vầng sáng/bóng đổ.
* Mỗi sheet có file `.json` cùng tên: tọa độ chính xác (x, y từ góc trên-trái) của từng sprite kèm tên.
* Góc nhìn: top-down 3/4 giống ảnh tham chiếu — mặt trên tường (Cap) + mặt tường hướng nam (Face) nhìn thấy được.

## Cấu trúc
Floor/ (Floor_Tiles, Floor_Details) · Walls/ (Wall_Tiles, Wall_Corners, Doors_Gates) · Architecture/ (Pillars, Stairs, Ruins)
Props/ (Furniture, Decorations, Tombs_Skeletons) · Lighting/ (Torches, Crystals, Magic_Objects) · Special/ (Chests, Altars, Portals)
Unity/Editor/DungeonPackSlicer.cs · _Preview/ (ảnh xem trước, KHÔNG thuộc bộ asset)

## Cách ghép tường (modular)
Mỗi Cap dùng bit "cạnh lộ ra" (N/E/S/W = cạnh giáp sàn/khoảng trống). Chọn tile theo các cạnh lộ ra:

| Cạnh lộ | Tile | Cạnh lộ | Tile |
|---|---|---|---|
| (không) | Wall_Fill_A/B | NW / NE / SW / ES | Corner_Outer_TL / TR / BL / BR |
| S | Wall_N_Cap (tường phía bắc phòng) | NS | Wall_Thin_H (tường mỏng ngang) |
| N | Wall_S_Cap | EW | Wall_Thin_V (tường mỏng dọc) |
| E | Wall_W_Cap | NEW / NES / ESW / NSW | Wall_End_Top / Right / Bottom / Left |
| W | Wall_E_Cap | NESW | Wall_Isolated |

* Không có cạnh lộ nhưng có ô chéo trống → `Inner_TL`, `Inner_TLTR`, ... `Inner_TLTRBLBR` (đủ 15 tổ hợp, dùng cho Rule Tile).
* **Tường bắc**: hàng Cap (`Wall_Thin_H` hoặc `Wall_N_Cap`) + hàng `Wall_N_Face` ngay bên dưới. **Tường nam**: Cap + `Wall_S_Face` (mặt ngoài, tối hơn) phía dưới.
* Mép của hàng Face: `Face_Edge_L/R/LR` (bắc), `Face_S_Edge_L/R/LR` (nam).
* Cửa: `Door_N_*` / `Archway_Wide` / `Portcullis_*` / `Stone_Gate_*` cao 2 ô (Cap + Face) — đặt thay thế đúng vị trí tường. `Door_S/W/E_*` cao 1 ô.
* Vật thể cao (cột, tượng, giá sách, quan tài...) có điểm tựa ở **đáy ô dưới cùng**; đặt pivot Bottom hoặc canh đáy sprite vào hàng ô chứa chân vật thể.

## Hoạt ảnh
Lửa/đuốc/nến/cổng/màng năng lượng có 4 frame (`..._0` đến `..._3`) — kéo vào Animation, ~6–8 FPS.

## Import vào Unity
1. Kéo thư mục vào Assets. 2. Dán `DungeonPackSlicer.cs` vào Assets/Editor.
3. Chọn các PNG → Tools > Dungeon Pack > Slice Selected Sheets (tự đặt Multiple, Point, PPU 32, cắt đúng tên).
   Hoặc cắt tay: Sprite Editor > Slice > Grid By Cell Size 32×32 (chỉ đúng với các sprite 1 ô; sprite lớn dùng .json).
4. Floor_Tiles / Wall_Tiles / Wall_Corners: Window > 2D > Tile Palette > kéo sprite vào để tạo tile.
   Tilemap Grid: Cell Size 1×1. Đặt Floor ở Order 0, Wall ở Order 1, Props/Lighting ở Order cao hơn (hoặc Sort theo trục Y).
5. Vầng sáng (`Light_Glow_*_64`): dùng Sprite với Material Additive nếu muốn sáng mạnh hơn.
