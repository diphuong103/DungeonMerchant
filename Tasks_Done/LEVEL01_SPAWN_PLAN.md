# Level 01 — Spawn đang dùng trong bản chơi được

Cấu hình hiện hành: `Assets/Game/Data/Levels/Level01Definition.asset`. Menu dựng scene: **Dungeon Merchant → Levels → Build Playable Level 01**. Script sinh mặc định: `Assets/Game/Editor/CryptLevelSetup.cs`.

Bản này thay bảng wave 29 quái trước đây bằng **tối đa 27 quái**, giữ hình học năm khu và bộ marker/grid đã kiểm tra. Dữ liệu `Artifacts/Level01SpawnPlan/level01-spawn-plan.json` và ảnh sơ đồ là hồ sơ hình học cũ; số lượng wave trong đó không phải runtime hiện tại. Bản tài liệu cũ được giữ tại `Artifacts/Level01IntegrationPlan/spawn-plan-truoc-trien-khai.md`.

## Wave và vị trí ưu tiên

Cell đổi ra world qua `Ground.GetCellCenterWorld`; grid hiện tại khoảng 2 world unit/cell. Marker được phép dời trong cùng khu nếu không an toàn.

**Đợt 1 hiện có sẵn:** chín quái của wave 1 ở Khu 1–4 được đặt ngay khi vào màn, không đợi trigger, camera hay hiệu ứng triệu hồi. Chúng đi tuần qua lại, thấy người chơi trong 7 unit và không bị tường che mới truy đuổi; mất dấu 3 giây thì trở lại tuần tra. Khi bắt đầu encounter, dùng đúng các cá thể có sẵn, không spawn lại đợt 1. Các đợt 2–3 tự động đến sau 2 giây kể từ khi quái và hàng chờ của đợt trước đều sạch; mốc này đã gồm thời gian báo spawn của quái đầu tiên. Không cần nhấn E hoặc tới trigger hành lang để chuyển đợt.

| Khu / wave | Quái | Cell ưu tiên | Nghỉ trước wave |
|---|---|---|---|
| 1 / 1 | 2 `bone_rat` | `(6,-14)`, `(8,-14)` | Có sẵn, đi tuần |
| 1 / 2 | `bone_rat`, `crypt_acolyte` | `(8,-14)`, `(5,-17)` | Tự động sau 2 giây |
| 1 / 3 | `chain_executioner`, `bone_rat`, `crypt_acolyte` | `(9,-19)`, `(5,-17)`, `(7,-18)` | 2 giây |
| 2 / 1 | `crow_archer`, `bat_mage` | `(16,-10)`, `(17,-13)` | Có sẵn, đi tuần |
| 2 / 2 | `crow_archer`, `bat_mage` | `(19,-17)`, `(20,-18)` | Tự động sau 2 giây |
| 2 / 3 | `night_witch` | `(19,-17)` | 2 giây |
| 3 / 1 | 2 `corpse_maggot`, `poison_toad` | `(18,-23)`, `(22,-22)`, `(24,-23)` | Có sẵn, đi tuần |
| 3 / 2 | `blood_spider`, `poison_toad` | `(27,-24)`, `(24,-23)` | Tự động sau 2 giây |
| 3 / 3 | `venom_serpent_priestess` | `(22,-24)` | 2 giây |
| 4 / 1 | `crypt_acolyte`, `evil_eye` | `(31,-10)`, `(28,-9)` | Có sẵn, đi tuần |
| 4 / 2 | `hellhound`, `evil_eye` | `(28,-9)`, `(33,-9)` | Tự động sau 2 giây |
| 4 / 3 | `four_armed_demon`, `evil_eye` | `(32,-6)`, `(34,-7)` | 2 giây |
| 5 / Boss | `abyss_overlord` | `(48,-12)` | Nghi thức |
| 5 / phase 2 | 2 `crypt_acolyte` | `(45,-10)`, `(46,-15)` | Báo 1 giây, lệch 0,4 giây |

Bảng marker chính xác được serialize trong asset; khi sửa `CryptLevelSetup.Zones`, phải dựng lại và cập nhật bảng này. Bốn khu đầu: **7/5/6/6 = 24**. Boss và hai quái gọi: **3**. Tối đa **3 địch trong encounter đang đánh**, **8 đạn**, **2 người đánh cận chiến**, **1 chiêu lớn**. Chín quái đợt đầu đã có sẵn được tính trong định mức 27, không tính quái tuần tra ở khu khác vào số địch của encounter hiện tại.

## Cửa và tuyến

| Cửa | World center | Kích thước | Điều kiện mở ngoài combat |
|---|---|---|---|
| Entry arena | `(13,-22)` | `10,2 × 0,35` | Chỉ đóng khi Khu 1 đang đánh |
| G12 | `(26,-27)` | `0,4 × 6,2` | Nhận Ấn Cổng |
| G13 | `(26,-41)` | `0,4 × 6,2` | Nhận Ấn Bóng, chặn nhánh đi tắt |
| G23 | `(40,-38)` | `8,2 × 0,4` | Nhận Ấn Bóng |
| G23b | `(44,-35)` | `0,4 × 6,2` | Nhận Ấn Bóng, chặn lối vòng |
| G34 | `(64,-30)` | `4,2 × 0,4` | Nhận Ấn Nguyền |
| G45 | `(86,-21)` | `0,4 × 6,2` | Nhận Ấn Điện |

Khi đánh, khóa tất cả biên arena liên quan, kể cả lối quay lại. Chờ người chơi ra khỏi footprint cửa trước khi đóng. Dọn sạch chưa tự mở đường tiến lên: phải nhận Ấn tương ứng. Giữa các trận được quay lại khu sạch, không sinh lại quái. Mini-Boss không kích hoạt thắng màn.

## Kiểm tra spawn và cứu hộ

- Quái đợt 1 kiểm tra sàn, vùng khu, collider và khoảng trống tại marker; được đặt sẵn ngoài camera và sau cửa của khu chưa mở.
- Từ đợt 2 trở đi, kiểm tra thêm khoảng cách người chơi ≥3 unit, camera với lề 8% và đường nối tới thành phần sàn người chơi đang đứng. Dùng marker dự phòng rồi các cell hợp lệ cùng khu.
- Giữ chỗ trong thời gian báo spawn để hai dấu báo không chọn cùng một vị trí. Nếu người chơi chiếm điểm trong lúc báo, tìm lại; giữ quái trong hàng chờ, không bỏ qua để mở cửa.
- Báo quái thường 0,6 giây, tinh anh 0,8, Mini-Boss/Boss 1; có 0,8 giây an toàn sau khi xuất hiện. Hai Tín Đồ phase 2 báo 1 giây.
- Mắc kẹt 5 giây: tìm đường lại; 10 giây: báo cứu hộ và dời về điểm an toàn cùng khu, giữ HP/danh tính, không thưởng.
- Thắng/thua hủy toàn bộ hàng chờ và hazard. Boss chết khi đang gọi quái không được sinh thêm hoặc cấp thưởng cho phần đã hủy.

## Kiểm chứng

`CryptLevelValidation` kiểm tra thực tế trong Play Mode với save riêng. Kết quả ở `Artifacts/Level01Validation/flow-smoke.json` và `boss-cancellation.json`. Đây là kiểm thử tiến độ với kill mô phỏng; chưa chứng minh cân bằng chiến đấu hay mọi đường né bằng điều khiển thủ công. Xem nội dung trận và chỉ số ở [kịch bản màn 1.md](kịch%20bản%20màn%201.md).
