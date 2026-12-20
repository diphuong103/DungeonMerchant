# Done Note — Dungeon Merchant

**Đối chiếu lần gần nhất:** 20/12/2026  
**Unity:** 6.3 LTS (`6000.3.25f1`)  
**Project:** `C:/Users/ADMIN/UnityProjects/Final_1/DungeonMerchant`

> Đây là báo cáo tiến độ, không phải xác nhận toàn bộ game đã hoàn thiện. Các mục “đã hoàn thành” bên dưới chỉ ghi nhận việc đã làm hoặc đã kiểm tra; mục chưa chạy Play Mode/build được ghi rõ.

## Hiện trạng được kiểm tra ngày 20/12/2026

- Unity MCP kết nối tới project `DungeonMerchant`; editor không ở Play Mode, không biên dịch và đang mở scene `Assets/Game/Scenes/Gameplay/level2_v2.unity`.
- Build Settings hiện có **3 scene đang bật**:
  1. `Assets/Game/Scenes/Gameplay/Gameplay.unity`
  2. `Assets/Game/Scenes/Gameplay/Level01_Crypt.unity`
  3. `Assets/Game/Scenes/Gameplay/level2_v2.unity`
- `ProjectSettings/ProjectSettings.asset` hiện là `activeInputHandler: 2` (**Both**), không phải `1` (New Input System). Play Mode chưa được kiểm tra để xác nhận toàn bộ điều khiển.
- Unity báo scene `level2_v2` không có missing script hoặc broken prefab. Đây chỉ là kiểm tra cấu trúc scene, không thay thế kiểm thử gameplay.
- Tìm trong YAML của `Gameplay.unity` không thấy 7 tên object thử nghiệm animation được liệt kê ở phần lịch sử bên dưới.
- `OutdoorWorld.asset` có 12 mục loot table. Số lượng này khớp cấu hình 12 quái hiện có; chưa có 8 loại quái bổ sung để đạt mục tiêu 20.
- `GameAudioCatalog.asset` còn **11 cue** có `clip: {fileID: 0}`, tức chưa gán clip SFX.
- Còn các scene backup `Gameplay_Pre*` trong thư mục Gameplay. Chưa dọn backup.
- Khi đọc Console qua MCP, kết quả trả về một cảnh báo kết nối WebSocket của MCP: “WebSocket is not initialised”. Chưa thực hiện build Windows hoặc QA file EXE trong lần đối chiếu này.

## Công việc đã ghi nhận từ lượt trước (16/12/2026)

### P0-1 — Kiểm tra hướng animation chém

- Đã đối chiếu sprite sheet `player_attack_kiem_linh_moc.png` và các sprite trong `PlayerWeaponVisualDatabase.asset`.
- Thứ tự hàng được ghi nhận là **Down, Left, Right, Up**, khớp với `GetDirectionIndex`; không đổi mapping.
- Đã xóa 7 object thử nghiệm khỏi `Gameplay.unity`: `player_attack_slash_8dir_256x512_0`, `_8`, `_9`, `_24`, `hooded_walk_dilen`, `hooded_walk_sangtrai`, `hooded_walk_sangphai`.
- Chưa hoàn tất Play Mode test đánh thường và sword skill đủ bốn hướng.

### P1-3 — Loot ngoài trời

- Đã thêm loot table cho 12 quái hiện có trong `Assets/Game/Settings/OutdoorWorld.asset`; ghi nhận cấu hình nguyên liệu mùa chính chắc chắn rơi và nguyên liệu phụ có xác suất 20%.
- Đã cập nhật `OutdoorValidationRunner.cs` để chấp nhận nhiều pickup khi loot table rơi nhiều món.
- Chưa bổ sung 8 loại quái mới, prefab/art, camp và đòn đặc biệt.

### P0-3 — Hiện trạng Hub

- Đã ghi nhận `Central Hub V2` nằm dưới `MAP_CANVAS/01_HUB`.
- Thử tắt `99_LEGACY_DECOR` làm mất ảnh nền bản đồ; đã bật lại và giữ nhóm này.
- Báo cáo lượt trước ghi kiểm tra đường đi đạt 34.154 ô và cả 12 camp có đường tiếp cận.
- Chưa xác nhận đầy đủ collider, 7 bia/cổng và vùng hồi phục.

### Kết quả validator của lượt trước

Báo cáo ngày 16/12 ghi **Dungeon Merchant > Validate All Databases** đạt 0 errors với 77 items, 31 recipes, 16 trades, 25 quests, 16 spells, 30 progression levels và 12 outdoor enemies; đồng thời còn 11 cảnh báo SFX chưa có AudioClip. Kết quả này là lịch sử từ lượt trước, không được chạy lại trong lần đối chiếu ngày 20/12.

## Các mục còn lại

- **P0-1:** Playtest đánh thường và sword skill đủ bốn hướng ở Hub và Crypt.
- **P0-2:** Hoàn thiện minimap dùng chung Hub/Crypt, marker và kiểm tra nhiều độ phân giải.
- **P0-3:** Tiếp tục hoàn thiện Hub, collider, tương tác bia/cổng và vùng hồi phục; chỉ dọn `99_LEGACY_DECOR` khi đã thay thế phần phụ thuộc.
- **P1-1:** Nếu mục tiêu là New Input System thuần, đổi cấu hình từ Both (`2`) sang New (`1`) rồi Play Mode test input, skill, bình, popup, World Map và rebind.
- **P1-2:** Gán AudioClip cho 11 SFX cue đang null và kiểm tra âm lượng/Settings.
- **P1-3:** Mở rộng 12 lên 20 loại quái và kiểm chứng loot/camp/hitbox.
- **P2-1:** Chuyển dần UI dựng bằng `new GameObject` sang Prefab/Canvas chỉnh được trong Editor.
- **P2-2:** Playtest trọn vòng Crypt và save/load; hoàn thiện icon I142–I149 khi có art; rà soát kinh tế và chi phí lò rèn.
- **P3-1:** Rà soát scene backup trước khi dọn; build Windows và test độc lập chưa thực hiện.
- Cập nhật `note.md`: phần Build Settings của tài liệu đó vẫn ghi 2 scene, trong khi hiện có 3 scene.

## Checklist bàn giao

- [ ] Playtest Hub → 4 miền mùa → Crypt → boss → save/load → quay lại Hub.
- [ ] Kiểm tra hướng animation, đánh, skill và collider trong Play Mode.
- [ ] Minimap khớp địa hình ở Hub và Crypt, thử nhiều độ phân giải.
- [ ] Chốt cấu hình Input System và kiểm thử input/rebind.
- [ ] Hoàn thiện 11 SFX cue; đạt mục tiêu 20 quái và kiểm tra loot.
- [ ] Rà soát backup, build Windows, chạy QA file EXE độc lập.

