# Trạng thái dự án: Dungeon Merchant

**Cập nhật:** 20/12/2026 · **Unity:** 6.3 LTS (`6000.3.25f1`) · **Phiên bản:** 1.0

## Nội dung chơi được

| Khu vực | Scene | Nội dung |
|---|---|---|
| Màn mở đầu | `Intro` | Tên game, tải ngầm, nhấn phím để vào |
| Làng và 4 miền mùa | `Gameplay` | 6 bia dịch vụ và Cổng Dịch Chuyển, 12 loại quái, 12 bãi quái, thu thập nguyên liệu |
| Level 1: Hầm Mộ Vong Hồn | `Level01_Crypt` | 4 khu, 4 Ấn, nghi thức, boss 2 giai đoạn |
| Level 2: Tàn Tích Đầm Lầy | `level2_v2` | 12 quái, rương khóa, tế đàn hồi phục, boss, cổng thoát |

Level 2 mở khóa sau khi hoàn thành Level 1. Bốn scene trên nằm trong Build Settings theo đúng thứ tự này.

**Dữ liệu:** 85 vật phẩm, 38 công thức, 16 gói trao đổi, 27 nhiệm vụ (7 nhiệm vụ chính nối từ làng tới hết Level 2), 16 kỹ năng, 30 cấp.

## Điều khiển mặc định

| Phím | Chức năng | Phím | Chức năng |
|---|---|---|---|
| WASD / mũi tên | Di chuyển | Q E R T | Kỹ năng |
| Chuột trái / phải | Đánh / chiêu vũ khí | 1 2 3 4 | Vật phẩm nhanh |
| Ctrl / Shift / Space | Chạy / né / nhảy | F | Tương tác |
| X hoặc lăn chuột | Đổi vũ khí | + / - | Phóng to / thu nhỏ |
| B / Tab / N | Túi đồ / nhân vật / bản đồ | P, Esc | Tạm dừng / cài đặt |

Đổi phím, âm lượng, màn hình và thoát game nằm trong bảng Thiết lập.

## Chỉnh sửa ở đâu

- **Bản đồ Level 2:** `MAP_CANVAS/Dungeon Grid`, vẽ bằng `Tools > Improve Map > Tile Palette`. Không đổi tên `Dungeon Grid`, `Ground`, `Walls` vì minimap tìm theo tên.
- **Giao diện:** các bảng và HUD đều là Canvas trong scene. Nếu xóa nhầm, dùng menu chuột phải trên component (`Create Editable ...`) để dựng lại.
- **Còn sinh bằng code:** mốc trên minimap, chữ bay, tooltip, huy hiệu ô đồ, vì số lượng thay đổi khi chơi.
- **Âm thanh:** `Assets/Game/Resources/GameAudioCatalog.asset`. Nhạc Level 2 đang dùng tạm nhạc Level 1; thay ở mục `Level2` và `Level2Boss`.
- **Vật phẩm:** `Assets/Game/Data/Items/Dungeon_Merchant_Items_Complete.xlsx` khớp với dữ liệu trong game. Không chạy `Import Complete Workbook` khi file chưa được mở và lưu bằng Microsoft Excel, vì các ô công thức chưa có giá trị.

## Giới hạn đã biết

- Chạy theo chiều dọc dùng hình đi bộ phát nhanh; bắn cung chỉ có hình ngang.
- Goblin, skeleton, slime và orc ở Level 2 chỉ có một hình; chuyển động do `SingleFrameMotion` tạo.
- Chết ở Level 2 quay về đầu màn, quái giữ nguyên trạng thái.
- Ngoài trời có 12 loại quái, chưa đạt mục tiêu 20 ban đầu. Hầm ngục 3, 4, 5 chưa làm.
- 25 vật phẩm cốt truyện cũ (`I038`, `I043`, `I047`-`I053`, `I055`-`I070`) có dữ liệu nhưng chưa dùng trong game. Các nhiệm vụ `Q001`-`Q019` trong Excel là thiết kế ban đầu.
- Trong thư mục scene còn các bản sao lưu `Gameplay_Pre*`; chúng không được đưa vào bản build.

## Bản phát hành Windows

- Nằm ở `Builds/Release/DungeonMerchant.exe`. Khi nộp hoặc gửi đi phải kèm cả thư mục `Release`, trừ thư mục con có tên kết thúc bằng `DoNotShip`.
- Tiến trình chơi lưu ở `%USERPROFILE%\AppData\LocalLow\DefaultCompany\DungeonMerchant`, dùng chung với khi chạy trong Unity Editor. Đổi `Company Name` hoặc `Product Name` sẽ làm game không thấy save cũ.

## Kiểm tra nhanh trước khi phát hành

1. `Dungeon Merchant > Validate All Databases`
2. `Dungeon Merchant > Levels > Validate Level 01 Flow` và `Validate Level 01 Combat And Persistence` (mở scene Level 1 trước)
3. `Dungeon Merchant > Validation > Validate Outdoor Gameplay`
4. `Dungeon Merchant > Foundation > Validate Input Settings Audio`
