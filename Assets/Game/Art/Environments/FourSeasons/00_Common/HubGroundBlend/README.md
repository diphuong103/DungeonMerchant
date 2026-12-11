# Hub Ground Blend — chuyển nền tĩnh

Áp dụng trên `Gameplay.unity`, ngày 2026-12-10. Chỉ chỉnh hai biên cỏ–tuyết và cỏ–thu. Không thay đổi bộ sinh map, script runtime, đường, nước, cầu, quảng trường, công trình hay collider.

## Chỉnh trong Unity

- Chọn `MAP_CANVAS/01_HUB/Grid_Hub/TM_Hub_Ground_Blend` trong Hierarchy.
- Mở Tile Palette và chọn **TP_Hub_Ground_Blend**. Palette chứa 188 tile: 47 hình nối × 2 biome × 2 biến thể texture.
- `HB_Snow_*` là tuyết có mép cỏ đóng băng; `HB_Autumn_*` là cỏ thu có mép vàng nhạt pha xanh.
- Đây là Tile tĩnh đã bake, không phải RuleTile tự cập nhật khi vẽ. Khi chỉnh hình một mảng, chọn lại các tile mép lân cận theo bảng bit bên dưới. Không chạy lại FourSeasonsMapBuilder để giữ các chỉnh sửa tay.
- Nền xanh kín nằm trên `Ground`; lớp phủ trên `TM_Hub_Ground_Blend` có alpha rỗng ngoài mép. Đừng xóa nền bên dưới hoặc dùng ô biome nguyên khối thay tile mép.

## Thứ tự vẽ

Sorting Layer **Layer 1**: Ground **-2**, Layer 1 - Grass **-1**, TM_Hub_Ground_Blend **0**, Paths/TM_Hub_Paths **1**, Stone Ground/Cliffs **2**, Bridges **3**. Tile blend không có collider, dùng chung material MapLitStencil của Hub.

## Quy tắc nối 8 hướng

Tên tile chứa mask thập phân ba chữ số. Bit: N=1, NE=2, E=4, SE=8, S=16, SW=32, W=64, NW=128. Chỉ giữ bit chéo nếu cả hai cạnh kề có cùng biome. Có 47 mask hợp lệ, bao gồm đảo đơn (000), đầu nhánh, góc lồi/lõm và ô kín (255).

Mask dựa trên địa hình, không dựa trên sprite biến thể. Hai biến thể v0/v1 dùng cùng hình mép. Sprite 32 PPU, Point, không nén và không mipmap; texture 16 px của biome được lấy mẫu nearest-neighbor cho khớp ô 1 unit. Các pixel sát mép trộn màu với cỏ nguồn để tạo sương giá/cỏ ngả vàng; phần ngoài silhouette hoàn toàn trong suốt.

Atlas được dựng xác định từ texture hiện có (winter_tileset 0000/0001, autumn_tileset 0016/0017, RiverBank_Spring_f0 0047 chỉ lấy texture cỏ). Không dùng layout bờ nước làm luật nền đất, không sửa các texture nguồn.

## Phân bố đã bake

Seed **20261210**, các dải **3/4/3 tiles**, bám đường biên đã làm mềm và dao động thấp tần. Nước, đường, cầu, đá lát và ô collision được loại khỏi mặt nạ. 545 ô thuộc vùng đệm; 105 ô tiếp giáp phía biome được hoàn thiện mép để tránh nối với ô vuông nguyên khối. Tổng 650 ô nền và 433 ô blend.

Tỷ lệ diện tích phủ biome, đo theo alpha silhouette (không phải số sprite):

| Biome | Dải 1 | Dải 2 | Dải 3 |
|---|---:|---:|---:|
| Tuyết | 20.22% | 49.71% | 79.99% |
| Thu | 19.23% | 51.01% | 80.56% |

Không bổ sung một vành bùn hoặc thảm lá riêng; sắc trung gian nằm ngay trong tile mép. Cây, đường đứt đoạn và đầu suối nằm ngoài lần chỉnh này.

## Kiểm chứng và khôi phục

- Backup: `Assets/Game/Scenes/Gameplay/Gameplay_PreGroundBlend_20261210.unity` (bao gồm trạng thái scene đang mở trước khi sửa).
- Snapshot, ảnh trước/sau, công thức bake và kiểm tra: `Artifacts/HubGroundBlend_20261210/`.
- Các Tilemap đường/đá/vách/cầu/collision không thay đổi; không có thay đổi nền ngoài danh sách ô cho phép; không có lỗ nền hoặc sprite thiếu.
- Đối chiếu 14.030 Transform/collider không đổi. Scene validate: 0 issues.
- Kiểm tra trực quan trong Scene View; không chạy Play Mode cho lần chỉnh nền tĩnh này.
- Console có sẵn 5 lỗi TextMeshPro fallback material; trong khi import có 3 cảnh báo mất/kết nối lại WebSocket MCP. Không ghi nhận lỗi mới từ tile blend.
