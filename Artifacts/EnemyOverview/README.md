> Current runtime: the idle overview is disabled while `Level01_Run` is active. This file documents the historical 29-actor visual layout; playable encounters now have a maximum of 27 actors. See `LEVEL01_SPAWN_PLAN.md` and `Artifacts/Level01Validation/README.md`.

# Level 1 — xem toàn bộ quái

Scene `Assets/Game/Scenes/Gameplay/Level01_Crypt.unity` đã có root **Level01_EnemyOverview** với **29 actor / 14 loại**, chia thành `Actors/Z1_7_Enemies`, `Z2_6_Enemies`, `Z3_6_Enemies`, `Z4_7_Enemies`, `Z5_3_Enemies`.

- **Show All Enemies**: bật để hiện đồng thời mọi wave, gồm cả hai quái Boss triệu hồi. Tắt để ẩn preview và khôi phục setup Quạ/Sói thử nghiệm trước đó.
- **Frame Whole Map**: trong Play Mode, nhìn trọn dungeon. Tắt để camera trở lại bám Player và dùng zoom bình thường.
- **Main Camera → Crypt Darkness → Full Bright For Testing**: giữ cách bật/tắt bóng tối đã có. Tùy chọn ánh sáng của người dùng được giữ khi thêm overview.
- Actor chỉ chạy idle, không có AI/collider gây damage/loot. Có thể đi xuyên qua chúng để xem bố trí. Sáu Tín Đồ dùng sprite idle đơn hiện có; 23 actor còn lại chạy idle nhiều frame.
- Vị trí xem trước ưu tiên marker trong kế hoạch; các marker bị dùng lại giữa nhiều wave được chuyển sang điểm trống khác trong **cùng khu**, để 29 actor hiện cùng lúc không chồng lên nhau. Khi làm combat thật vẫn dùng wave/marker trong kế hoạch riêng.

Nguồn hình: tái dùng sprite hiện hữu của Quạ/Sói/Tín Đồ; copy nguyên PNG của bốn miniboss từ Downloads và bảy sheet đã tạo vào `Assets/Game/Art/Environments/Level01_Crypt/Enemies/_Overview/`. Chỉ slice idle hướng xuống để xem trước. Bản gốc, các state khác và chất lượng art/motion vẫn giữ trạng thái cần review trước khi tích hợp combat.

Thiết lập lại bằng menu **Dungeon Merchant → Enemies → Set Up Full Crypt Overview**. Tool thay thế root overview đã có, giữ một bộ 29 actor, rồi lưu scene. Manifest là dữ liệu authoring ngoài Assets, không được load bằng đường dẫn filesystem lúc game chạy.

Nếu chỉnh kế hoạch, chạy `python Artifacts/EnemyOverview/prepare_overview.py` từ thư mục dự án trước khi dùng menu. Script copy nguyên ảnh, kiểm tra hash, tìm vị trí có sàn/không vướng collider hộp và tránh đặt đè footprint khác. Không sửa nguồn trong Downloads.

Đã kiểm tra trong Unity Play Mode: 29 actor hoạt động, đúng số lượng từng khu, 14 loại; không có EnemyBrain combat đang active; mọi actor đứng nguyên vị trí; 23 idle nhiều frame có thay đổi frame; bật/tắt hai checkbox khôi phục đúng trạng thái. Console không có lỗi tại lần kiểm tra. Đây là **kiểm tra preview**, chưa phải nghiệm thu spawn theo wave hay cân bằng chiến đấu.

[Ảnh trong Game View](level01-all-enemies.png) · [Manifest vị trí và sprite](overview-manifest.json) · [Kế hoạch combat/wave](../../LEVEL01_SPAWN_PLAN.md)
