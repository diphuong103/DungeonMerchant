# Level 01 — Hướng dẫn kiểm thử

Scene: `Assets/Game/Scenes/Gameplay/Level01_Crypt.unity`.
Cấu hình: `Assets/Game/Data/Levels/Level01Definition.asset`.

## Kiểm thử tự động

Trong Unity, dừng Play Mode, mở scene trên rồi chọn:

- **Dungeon Merchant → Levels → Validate Level 01 Flow**: đi hết bốn encounter, nghi thức, Boss hai phase, phần thưởng, chơi lại, chết và về Hub. Kiểm tra chín quái đợt đầu có sẵn, tuần tra ngoài camera, tường chặn phát hiện người chơi, phát hiện mới truy đuổi, không sinh trùng và không spawn đợt 2 trước khi giết hết đợt 1. Kiểm tra thêm túi đầy, menu tạm dừng, HUD bình nhanh, tương tác lặp, Ấn, trần ba địch trong encounter và 27 cá thể toàn lượt. Xuất `flow-smoke.json`.
- **Dungeon Merchant → Levels → Validate Boss Summon Cancellation**: đi tới chuyển phase rồi hạ Boss khi hai quái gọi đang chờ. Xác minh spawn/hazard được hủy, không phát thưởng cho quái chưa xuất hiện. Xuất `boss-cancellation.json`.
- **Dungeon Merchant → Levels → Preview Level 01 With Isolated Save**: chơi thử thủ công bằng bản sao profile, không chạy driver tự động.

Các menu trên sao chép save nhân vật vào `Library/CryptValidation/player-save-v1.json`, chuyển đường save chỉ trong Editor và phục hồi các PlayerPrefs tiến độ/hướng dẫn sau khi dừng Play Mode. Không thay file save chính. Driver sử dụng kill mô phỏng và teleport, nên báo cáo xác nhận trạng thái/kinh tế, không chứng minh người chơi thực hiện được mọi đường né.

Kiểm thử đo thời gian quái đợt 2 thực sự xuất hiện ở cả bốn khu: khoảng 2 giây sau khi đợt 1 sạch, đã gồm thời gian báo spawn. Driver không nhấn E và không đi tới trigger hành lang để chuyển đợt.

## Kiểm tra thủ công còn cần thực hiện

Dùng profile tham chiếu cấp 2, kiếm `I111`, 2 bình `I127`, 1 bình `I130`; chưa chốt loadout demo và không tự cấp lại trong bản chính.

1. Chạy từ cầu thang qua mọi lối vòng, thử đi qua các cửa khi chưa nhận Ấn. Sau khi dọn khu, nhận Ấn theo hướng chỉ dẫn HUD.
2. Chỉ đánh thường và di chuyển; thử cạn mana, hết bình và không lăn. Đánh giá đường né, đặc biệt chém đôi, độc và tia Boss.
3. Kiểm tra đòn báo đúng vùng damage và âm báo riêng, cả khi đứng cạnh cột/tường. Boss không chồng hai chiêu lớn.
4. Tắt **Main Camera → CryptDarkness → Full Bright For Testing** để kiểm tra darkness thực. Tùy chọn debug cũ được giữ trong scene. Kiểm tra co sáng Khu 2, đài lửa, Lõi và phase 2, HP bar/đạn/dấu báo đọc được trong tối.
5. Mở B/Tab/P giữa một đòn và giữa hai wave; kiểm tra mô phỏng và co sáng dừng, đóng menu tiếp tục đúng nhịp. Dùng bình bằng ô 1–4 hoặc UI hiện có.
6. Chết/thoát ở từng khu; kiểm tra vật phẩm dùng, độ bền và đồ đã nhận được giữ, Ấn/Lõi/wave reset. Đóng ứng dụng sau thắng và mở lại để kiểm tra clear/thưởng đã ghi.
7. Đo 50/45/45/45/70 giây cho năm khu và khoảng 20 giây chuyển khu/nhặt đồ. Mục tiêu 275 giây; không ép wave tiếp theo khi còn địch.

Ảnh `zone1-darkness.png` được chụp với bóng tối bật trong Play Mode. Các hiệu ứng hình học và âm tổng hợp hiện phục vụ bản chơi đầu tiên; chất lượng chuyển động sprite, nhạc và cân bằng cần duyệt thủ công.
