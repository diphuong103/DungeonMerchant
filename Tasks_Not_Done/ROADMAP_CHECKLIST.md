# Dungeon Merchant — hoàn thiện gameplay màn 1

## Cập nhật 13/12/2026 — các hệ thống Hub và bốn mùa

- [x] 28 công thức rèn, khóa theo cấp nhân vật và sáu phụ kiện I136–I141.
- [x] Chỉ bốn phép khởi đầu mở sẵn; giữ kỹ năng đã học khi tải save cũ và hai chiêu chuột phải mặc định theo vũ khí.
- [x] Phản hồi âm thanh khi release chiêu, học/nâng cấp và dùng lò rèn thành công.
- [x] 21 nhiệm vụ gồm clear/hunt Hầm Mộ, khám phá bốn miền, giao dược liệu và 4 bounty mùa lặp lại.
- [x] Tích hợp Seasonal Illustrated Pack, minimap từ scene thật và save tiến trình khám phá.
- [x] Sửa forage ngoài trời: cộng inventory thật, túi đầy không mất node.
- [x] 117 kiểm tra Editor trong `Artifacts/TaskCompletion/validation.json` đạt, gồm giáp hỏng/sửa lại. Đây là kiểm tra dữ liệu/giao dịch/serialize/footprint, không thay thế chơi thật.
- [x] 12 profile quái ngoài trời, 12 camp, respawn/leash/pool, 8 nguyên liệu mùa và các đầu ra đổi chác/rèn; nguồn Excel đồng bộ.
- [x] Kéo thả chiêu đã học vào HUD; marker camp/bounty mùa trên minimap.
- [x] Hồi quy mới nhất: 117 kiểm tra Editor + 67 outdoor Play Mode + 403 combat/persistence Hầm Mộ đạt. Build Windows thành công (0 lỗi, 3 cảnh báo API deprecated); xem `Artifacts/TaskCompletion/IMPLEMENTATION_REPORT.md`.

Các mục nghiệm thu người chơi, nội dung màn tiếp theo và sản xuất mỹ thuật/âm thanh cuối vẫn chưa hoàn tất; giữ checkbox chưa đạt. Quái mùa hiện dùng animation Crypt và tint theo vùng. Không thêm checkpoint vì mục cũ phụ thuộc thiết kế mới và chưa có quy tắc cụ thể.

---

Cập nhật 10/12/2026. Mốc đầu: nhân vật mới cấp 1 đi từ Hub qua 5 khu Hầm Mộ, thu bốn Ấn, hạ boss, nhặt đồ, về Hub và giữ tiến độ. Phạm vi gồm 4 kiếm, 4 cung và 16 kỹ năng/phép.

## Đã triển khai và kiểm tra tự động

- [x] Gameplay và Level01_Crypt là hai scene chính trong Build Settings.
- [x] Bật cooldown, chi phí mana/stamina và bóng tối; build bỏ qua các tùy chọn debug miễn luật.
- [x] Tooltip Hub dùng asset script ổn định, bỏ hai component trùng gây bốn cảnh báo thiếu script khi build.
- [x] HUD nối lại inventory ở Start để không mất ô bình do thứ tự Awake.
- [x] F tương tác ở Hub/dungeon; Q/E/R/T dùng skill.
- [x] Save mới trang bị I111 và gán bình HP/mana vào ô 1/2; một bình mỗi loại và 150 vàng. Retry không cấp lại.
- [x] Độ bền tám vũ khí là 200/240/300/380 theo bậc; đồng bộ asset và Equipment!Z2:Z9 trong Excel nguồn.
- [x] Hao mòn đúng vũ khí ô phụ, hủy đòn tính đúng một lần.
- [x] Bắn thường của cung không tốn mana; skill cung giữ chi phí theo catalog.
- [x] Kiểm tra cấp/loại/bậc vũ khí; cooldown theo ID skill khi đổi ô.
- [x] Damage cận chiến/AoE không xuyên vật chắn và không nhân hit theo số collider.
- [x] Hitbox thân riêng cho 14 loại quái; tên trúng phần thân nhìn thấy, giữ collider chân để di chuyển.
- [x] Điểm triệu hồi trùng vòng phép xanh, HUD hiện vị trí/khoảng cách và phím F khi tới gần.
- [x] Đạn dùng swept collision chống xuyên tường mỏng; hủy đạn của nhân vật khi chết.
- [x] Dash/backstep bị collider cửa chặn; đòn cuối độ bền giải quyết trước khi vũ khí vỡ.
- [x] Quái chết chỉ phát EXP/vàng một lần; quái thu hồi khi thắng không phát thưởng.
- [x] Vàng miễn giới hạn ô túi, chia stack thay vì cắt mất; save chấp nhận tiền ngoài số ô vật phẩm.
- [x] Pickup vàng dự phòng khi cộng tiền thất bại; bình chờ khi túi đầy; Ấn không chiếm ô túi.
- [x] Cờ clear tùy chọn trong save v1: ghi nhân vật trước world map, phục hồi cờ map khi load.
- [x] Kiểm tra lỗi ghi save không báo clear; thử lại lưu có thể hoàn tất.
- [x] HUD phản hồi EXP/lên cấp, làm mờ skill thiếu tài nguyên hoặc sai điều kiện.
- [x] Build Windows 64-bit thành công, 0 lỗi/0 cảnh báo: Builds/Level01/DungeonMerchant.exe.
- [x] Windows QA: 23 kiểm tra lượt đầu và 12 kiểm tra khi mở process mới; giữ inventory, trang bị, skill, ô bình, độ bền, EXP và cờ clear. Clear được gán trong test lưu, chưa chứng minh combat.
- [x] Test dùng save riêng trong Library, phục hồi PlayerPrefs cả độ bền khi dừng.

## Báo cáo tự động

| Báo cáo trong Artifacts/Level01Validation | Phạm vi |
|---|---|
| flow-smoke.json | 27 quái, bốn Ấn, nghi thức/boss, 176 EXP/196 vàng gồm rương, retry/chết/về Hub; kill mô phỏng |
| boss-cancellation.json | Hủy viện binh đang chờ khi boss chết, không phát thưởng quái bị hủy |
| standalone-first.json / standalone-reopen.json | Windows QA, 23 + 12 kiểm tra qua hai process; profile riêng |
| combat-persistence.json | 403 kiểm tra trên 8 vũ khí/16 skill và vùng nhận đạn của 14 loại quái: đòn đánh thật trong fixture, luật tài nguyên, collision, túi đầy và save |

Fixture không chứng minh cân bằng cả màn. Cung dùng animation một góc/lật ngang hiện có; hướng đạn được kiểm tra đủ bốn hướng. Test VFX cũ chủ động bật bypass trong fixture để đo presentation, không chứng nhận điều kiện trang bị.

Lượt bot cuối: kiếm/cung cấp 1 đều 0/3 thắng; I112 cấp 6 chết ở khu 4. I116 cấp 6 và bốn vũ khí cấp 12/18 có lượt thắng. Các trường hợp bot đứng lại khi tìm Ấn được giữ trong diagnostic; chưa thể kết luận là đường đi không hợp lệ với người chơi.

## Cần nghiệm thu bằng lượt chơi đầy đủ

- [ ] Ba lượt kiếm và ba lượt cung từ nhân vật mới; đo thời gian, số lần chết, bình, mana và độ bền còn lại.
- [ ] Hoàn thành bằng các vũ khí bậc cao tại cấp 6/12/18.
- [ ] Xác nhận nhịp 4–5 phút cho người quen đường, tách thời gian học hướng dẫn.
- [ ] Đánh giá đọc animation/âm báo trong bóng tối khi ẩn phạm vi đòn quái.
- [ ] Chơi Windows build bằng điều khiển thực: Hub → dungeon → Hub → tắt/mở ứng dụng.

Menu Dungeon Merchant/Levels/Playtest All Weapons With Combat Pilot thăm dò bằng bot dùng movement/attack/skill thật, không teleport hoặc kill giả. combat-pilot.json ghi cả thất bại; không tính là playtest thủ công.

## Sau mốc màn 1

- [x] Vòng gameplay thế giới bốn mùa: săn, nhặt đồ, đổi chác/rèn, nhiệm vụ và khám phá lưu được.
- [ ] Gameplay dungeon màn tiếp theo (chưa có thiết kế màn cụ thể).
- [ ] Kinh tế/crafting/tiến trình dài hạn.
- [ ] Checkpoint hoặc tiếp tục lượt sau khi đóng game nếu có thiết kế mới.
- [ ] Animation nhiều hướng cho cung, VFX và nhạc mỹ thuật cuối.

Giữ các chỉnh sửa Hub/portal đang dở; không tự khôi phục script portal đã xóa để xử lý cảnh báo lịch sử.
