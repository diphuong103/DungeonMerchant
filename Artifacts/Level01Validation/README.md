# Level 01 — Hướng dẫn kiểm thử

Scene: `Assets/Game/Scenes/Gameplay/Level01_Crypt.unity`.
Cấu hình: `Assets/Game/Data/Levels/Level01Definition.asset`.

## Kiểm thử tự động

Trong Unity, dừng Play Mode, mở scene trên rồi chọn:

- **Dungeon Merchant → Levels → Validate Level 01 Flow**: đi hết bốn encounter, nghi thức, Boss hai phase, phần thưởng, chơi lại, chết và về Hub. Kiểm tra chín quái đợt đầu có sẵn, tuần tra ngoài camera, tường chặn phát hiện người chơi, phát hiện mới truy đuổi, không sinh trùng và không spawn đợt 2 trước khi giết hết đợt 1. Kiểm tra thêm túi đầy, menu tạm dừng, HUD bình nhanh, tương tác lặp, Ấn, trần ba địch trong encounter và 27 cá thể toàn lượt. Xuất `flow-smoke.json`.
- **Dungeon Merchant → Levels → Validate Boss Summon Cancellation**: đi tới chuyển phase rồi hạ Boss khi hai quái gọi đang chờ. Xác minh spawn/hazard được hủy, không phát thưởng cho quái chưa xuất hiện. Xuất `boss-cancellation.json`.
- **Dungeon Merchant → Levels → Preview Level 01 With Isolated Save**: chơi thử thủ công bằng bản sao profile, không chạy driver tự động.

Các menu trên sao chép save nhân vật vào `Library/CryptValidation/player-save-v1.json`, chuyển đường save chỉ trong Editor và phục hồi các PlayerPrefs tiến độ/hướng dẫn sau khi dừng Play Mode. Không thay file save chính. Driver sử dụng kill mô phỏng và teleport, nên báo cáo xác nhận trạng thái/kinh tế, không chứng minh người chơi thực hiện được mọi đường né.

Kiểm thử đo thời gian quái đợt 2 thực sự xuất hiện ở cả bốn khu: khoảng 2 giây sau khi đợt 1 sạch, đã gồm thời gian báo spawn. Driver không dùng phím tương tác và không đi tới trigger hành lang để chuyển đợt.

## Kiểm tra thủ công còn cần thực hiện

Dùng profile mới cấp 1 với I111 hoặc mua I115 tại Hub, một I127 và một I130. Kiếm và ô bình được gán trên save mới, không cấp lại khi retry.

1. Chạy từ cầu thang qua mọi lối vòng, thử đi qua các cửa khi chưa nhận Ấn. Sau khi dọn khu, nhận Ấn theo hướng chỉ dẫn HUD.
2. Chỉ đánh thường và di chuyển; thử cạn mana, hết bình và không lăn. Đánh giá đường né, đặc biệt chém đôi, độc và tia Boss.
3. Kiểm tra đòn báo đúng vùng damage và âm báo riêng, cả khi đứng cạnh cột/tường. Boss không chồng hai chiêu lớn.
4. Bóng tối mặc định bật. Full Bright For Testing chỉ áp dụng trong Editor, bản build luôn dùng bóng tối thật. Kiểm tra co sáng Khu 2, đài lửa, Lõi và phase 2, HP bar/đạn/dấu báo đọc được trong tối.
5. Mở B/Tab/P giữa một đòn và giữa hai wave; kiểm tra mô phỏng và co sáng dừng, đóng menu tiếp tục đúng nhịp. Dùng bình bằng ô 1–4 hoặc UI hiện có.
6. Chết/thoát ở từng khu; kiểm tra vật phẩm dùng, độ bền và đồ đã nhận được giữ, Ấn/Lõi/wave reset. Đóng ứng dụng sau thắng và mở lại để kiểm tra clear/thưởng đã ghi.
7. Đo 50/45/45/45/70 giây cho năm khu và khoảng 20 giây chuyển khu/nhặt đồ. Mục tiêu 275 giây; không ép wave tiếp theo khi còn địch.

Ảnh `zone1-darkness.png` được chụp với bóng tối bật trong Play Mode. Các hiệu ứng hình học và âm tổng hợp hiện phục vụ bản chơi đầu tiên; chất lượng chuyển động sprite, nhạc và cân bằng cần duyệt thủ công.

## Bộ kiểm tra gameplay bổ sung

- **Validate Level 01 Combat And Persistence**: tạo profile cấp 1 riêng, thực hiện đòn đánh thật với 8 vũ khí và cast 16 skill không bypass. Kiểm tra bốn hướng, duplicate collider, tường mỏng, dash/backstep, độ bền cuối, cooldown đổi ô, thiếu mana/stamina, pause, túi đầy, currency stack và save v1. Xuất combat-persistence.json. Cố ý thử đường save không tồn tại để xác minh thất bại không báo clear; Console sẽ có một lỗi ghi dự kiến.
- **Preview Level 01 With Fresh Level 1 Save**: bắt đầu cấp 1, I111 trang bị sẵn, một HP/mana và 150 vàng. Không chạm save chính.
- **Playtest All Weapons With Combat Pilot**: bot dùng input override chỉ có trong Editor để chạy movement/collision/animation/attack/skill thật, không teleport/kill giả/hồi máu bằng cheat. Thử ba lượt kiếm, ba lượt cung và từng vũ khí bậc cao. Xuất combat-pilot.json, bao gồm cả chết/kẹt. Đây không phải nghiệm thu thủ công.

Phím tương tác hiện tại là **F**, kỹ năng **Q/E/R/T**. Vàng không chiếm ô túi. Cung hiện dùng art một góc với lật ngang, nhưng hướng đạn hoạt động đủ bốn hướng.

## Build Windows và lưu qua lần chạy ứng dụng khác

Bản chơi: `Builds/Level01/DungeonMerchant.exe`. Bản QA development: `Builds/Level01QA/DungeonMerchantQA.exe`.

`Level01StandaloneSmoke` chỉ tự khởi chạy trong development build, khi có `--level01-smoke first|reopen --level01-report <đường dẫn JSON>` và company bắt đầu bằng `DungeonMerchantQA`. Build QA dùng company/product riêng để tách cả save lẫn PlayerPrefs khỏi game chính. Build thường không có bootstrap này.

Bước `first` kiểm tra Hub → Hầm Mộ → Hub, mua cung bằng giao dịch inventory, dùng bình, hao mòn, EXP, đổi ô skill và lưu cờ clear. **Cờ clear được gán để kiểm tra lưu, không phải chiến thắng bằng combat.** Bước `reopen` là một process mới kiểm tra dữ liệu đã ghi. Log của hai process cũng phải không có lỗi gameplay hoặc cảnh báo thiếu script.

Lỗi thiếu script từng chỉ tái hiện khi build đã được truy ra ở tooltip Hub: 12 tham chiếu script nhúng được chuyển sang asset `UIHoverTooltipTrigger.cs`, bỏ hai component trùng. Luồng portal đang sửa được giữ nguyên.

Kết quả 10/12/2026: Windows release và QA đều build với 0 lỗi/0 cảnh báo. Standalone `first` đạt 23 kiểm tra, `reopen` đạt 12. Log headless development có thông báo ComputeBuffer khi shutdown; không ghi lỗi gameplay hay thiếu script. Save chính không đổi SHA-256 (profile-isolation.json). Bot đọc vị trí quái/hazard trực tiếp từ scene, nên không đánh giá được độ rõ của animation/âm báo cho người chơi.

## Lượt bot cuối sau sửa input và độ bền

| Vũ khí / cấp | Kết quả bot cuối |
|---|---|
| I111 / 1 | death — 47.0 giây |
| I111 / 1 | death — 40.5 giây |
| I111 / 1 | stalled — 82.8 giây |
| I115 / 1 | stalled — 85.9 giây |
| I115 / 1 | death — 46.6 giây |
| I115 / 1 | death — 43.3 giây |
| I112 / 6 | death — 106.2 giây |
| I116 / 6 | victory — 165.7 giây |
| I113 / 12 | victory — 105.4 giây |
| I117 / 12 | victory — 118.8 giây |
| I114 / 18 | victory — 95.2 giây |
| I118 / 18 | victory — 80.3 giây |

Cấp 1: 0/3 lượt kiếm và 0/3 lượt cung thắng; có chết ở khu 2 và bot kẹt đường tới Ấn. Cung cấp 6, kiếm/cung cấp 12 và cấp 18 có lượt thắng. Đây là kết quả thăm dò; chưa đạt tiêu chí chơi thủ công/cân bằng cấp 1. Không giảm độ khó chỉ để bot vượt màn.

## Sửa lỗi từ lượt chơi ngày 10/12/2026 — cung và triệu hồi

- Quái mắt bay có collider chân bán kính 0,3, trong khi thân hiển thị cao hơn chân khoảng 0,76 unit. Thêm trigger nhận đạn theo vùng pixel có hình của sprite cho cả 14 prefab quái, giữ collider di chuyển. Công cụ dựng prefab cũng tạo hitbox này để lần dựng sau không mất sửa lỗi.
- Điểm nghi thức cũ ở (89, -23), lệch gần 8 unit so với vòng phép xanh (96,74, -22,82). Chuyển ô nghi thức sang (48, -12), tức (97, -23), tầm tương tác 3,5 unit. HUD chỉ hướng/khoảng cách, nhãn tại vòng phép và phím F khi tới gần.
- Sửa tìm đường spawn khi người chơi đứng sát cột: bước rời ô người chơi dùng kích thước người chơi; các điểm đến và đường tiếp theo vẫn phải đủ rộng cho quái. Trước sửa, boss chờ vô hạn ở mép nam vòng nghi thức.
- `combat-persistence.json`: 403/403; gồm 196 kiểm tra mới trên 14 prefab thật, bắn vào ba độ cao thân từ bốn hướng, không nhân damage qua nhiều collider và bị tường chặn.
- `flow-smoke.json`: 49/49; kiểm tra điểm tương tác khớp art, prompt F, ngoài tầm không kích hoạt, spawn cạnh cột, boss hai phase và phần thưởng. `boss-cancellation.json`: 38/38.
- Các lượt này dùng profile cách ly. Save chính giữ SHA-256 `509836A52846C7438FDDCEEB5DD28549A17ECFA4D07567CF21FC91D5F5B249C9` trong lượt sửa lỗi này.

Đây là kiểm thử hồi quy chức năng; vẫn cần lượt chơi thủ công để nghiệm thu cân bằng cấp 1.

Kiểm tra input F qua Unity InputSystem trong preview cách ly: nghi thức chuyển khu 5, dâng Ấn, boss xuất hiện (1 actor, 0 spawn chờ). Ảnh: `ritual-prompt-fixed.png` và `boss-after-f-fixed.png`; chi tiết trong `reported-bugs.json`.

Bản Windows release đã build lại sau sửa cung/nghi thức: Succeeded, 0 lỗi, 0 cảnh báo. Bản QA standalone và các báo cáo mở lại ứng dụng ở trên thuộc lần kiểm tra trước; chưa chạy lại lượt chiến đấu đầy đủ ngoài Editor cho bản sửa này.
