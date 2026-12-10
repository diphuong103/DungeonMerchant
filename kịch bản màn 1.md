# Kịch bản màn 1 — Ngai Vàng Ám Tím

Bản triển khai đầu tiên trong `Assets/Game/Scenes/Gameplay/Level01_Crypt.unity`. Cấu hình chơi nằm ở `Assets/Game/Data/Levels/Level01Definition.asset`; thông số dưới đây là điểm xuất phát để playtest, chưa xác nhận cân bằng nhân vật mới cấp 1 hoặc thời lượng 4–5 phút.

## Câu chuyện và mục tiêu

Lãnh Chúa Vực Thẳm tích trữ linh lực trong hầm mộ. Bốn thuộc hạ giữ bốn Ấn bảo hộ ngai vàng. Người chơi phải dọn từng khu, nhận đủ bốn Ấn, dâng tại bệ nghi thức và tiêu diệt Lãnh Chúa. Tượng, xương, quan tài và bàn thờ kể chuyện bằng bối cảnh và lời dẫn ngắn.

> “Bốn kẻ giữ Ấn còn sống, ngai vàng vẫn bất khả xâm phạm. Hãy đoạt lấy Ấn của chúng.”

Tuyến: **Lối vào → Ấn Cổng → Hành lang cổ → Ấn Bóng/Lõi → Phòng nguyền rủa → Ấn Nguyền → Điện thờ cổ → Ấn Điện → nghi thức → Boss → nhặt đồ → tương tác cổng về Hub.**

HP Boss về 0 là chiến thắng. Không tự chuyển scene; người chơi tiếp tục di chuyển, mở túi và nhặt đồ. Chết hoặc rời màn trước chiến thắng kết thúc lượt. Chơi lại bắt đầu từ Khu 1, đầy HP/mana/stamina, giữ vàng, EXP, vật phẩm đã nhận và hao mòn/tiêu hao đã phát sinh. Không có checkpoint và không lưu encounter để tiếp tục sau khi đóng game.

## Năm khu và wave

| Khu | Wave 1 | Wave 2 | Wave 3 / Boss | Tổng |
|---|---|---|---|---:|
| 1 — Lối vào | 2 Chuột Xương | 1 Chuột + 1 Tín Đồ | Đao Phủ + 1 Chuột + 1 Tín Đồ | 7 |
| 2 — Hành lang cổ | 1 Quạ + 1 Dơi | 1 Quạ + 1 Dơi | Dạ Nữ Vu | 5 |
| 3 — Phòng nguyền rủa | 2 Giòi + 1 Cóc | Nhện tinh anh + 1 Cóc | Xà Nữ Độc | 6 |
| 4 — Điện thờ cổ | 1 Tín Đồ + 1 Nhãn Ma | Sói tinh anh + 1 Nhãn Ma | Ma Vương + 1 Nhãn Ma | 6 |
| 5 — Ngai vàng | Nghi thức | Lãnh Chúa | Tối đa 2 Tín Đồ gọi đúng một lần | 3 |
| **Tổng tối đa** | | | | **27** |

### Khu 1 — Học đánh và đọc đòn

Hai Chuột của đợt 1 có sẵn trên sàn và đi tuần qua lại. Chúng chỉ truy đuổi khi thấy người chơi trong bán kính 7 unit, không bị tường che, hoặc khi bị đánh. Chỉ khóa arena khi người chơi đã xuống hết cầu thang và giao tranh bắt đầu. Sau khi cả hai Chuột chết, wave 2 tự động đến sau 2 giây; wave 3 cũng tự động đến sau 2 giây kể từ khi wave 2 sạch. Thời gian này đã gồm báo spawn của quái đầu tiên. Đao Phủ xuất hiện trước, hai hộ vệ tới sau, lệch nhau 0,4 giây. Chỉ khi cả Mini-Boss và hộ vệ đã chết, không còn spawn chờ, mới xuất hiện Ấn Cổng và một bình HP.

Đao Phủ: bổ đao 14 damage, báo 0,6 giây, quạt 70°/2,2 unit, sơ hở 0,7 giây; quét xiềng 18 damage, báo 1 giây, quạt 180°/3 unit, sơ hở 1,2 giây, hồi 7 giây và không dùng trong 3 giây đầu. Hộ vệ hoãn bắt đầu đòn khi Mini-Boss dùng chiêu lớn. Gợi ý di chuyển, đánh, bình và kỹ năng xuất hiện từng thông báo; không giả định mọi vũ khí hồi mana khi đánh.

### Khu 2 — Né đường đạn và tìm ánh sáng

Quạ và Dơi của đợt 1 có sẵn và đi tuần; khi phát hiện người chơi trong khu mới bắt đầu giao tranh, khóa toàn khu. Hạ hết nhóm đầu thì nhóm thứ hai tự động đến sau 2 giây, không cần đi tới trigger. Hạ nhóm thứ hai, sau 2 giây Dạ Nữ Vu xuất hiện. Có đài lửa cố định để mở rộng tầm nhìn.

Dạ Nữ Vu: đạn thẳng 12 damage, báo 0,55 giây, sơ hở 0,6 giây; vòng nguyền bán kính 1,8 unit, khóa vị trí người chơi ngay khi báo, nổ 18 damage sau 1,1 giây, hồi 6 giây, sơ hở 1,2 giây. Không có vòng đuổi theo người chơi.

Thưởng: Ấn Bóng, Lõi Lửa Xanh tự kích hoạt và một bình mana. Đài nghỉ sau khu hồi trực tiếp 25 HP/15 mana, một lần mỗi lượt; ánh sáng vẫn hoạt động sau khi dùng.

### Khu 3 — Chọn mục tiêu và giữ khoảng trống

Giòi áp sát, Cóc bắn từ phía sau. Nhện tinh anh chỉ đánh thường. Sau hai wave, Xà Nữ xuất hiện một mình. Đồ độc được dọn trước khi nhận Ấn Nguyền; thưởng một bình HP. Rương nhánh đông mở một lần, thêm 20 vàng và một bình mana, không bắt buộc để gọi Boss.

Xà Nữ: chém hai nhát 14 damage/nhát, báo 0,65 giây, hai nhát cách 0,45 giây, sơ hở 0,9 giây sau nhát hai. Độc địa báo 1 giây tại một điểm cố định, bán kính 1,5 unit, tồn tại 3 giây, 6 damage/giây, hồi 5 giây, sơ hở 1 giây. Tối đa hai vũng; kiểm tra đường né và cột chắn, không cộng nhiều tick trong cùng một giây.

### Khu 4 — Các đợt tự động và né tia

Tín Đồ và Nhãn Ma của đợt 1 có sẵn, đi tuần và giao tranh khi thấy người chơi. Dọn hết đợt 1 thì wave 2 tự động đến sau 2 giây; không cần E tại bàn thờ. Cửa vẫn khóa trong khoảng nghỉ giữa hai wave, có thể mở túi hoặc dùng bình. Wave 3 cũng tự động đến sau 2 giây kể từ khi wave 2 sạch. Chỉ khi Ma Vương và Nhãn Ma cùng chết mới xuất hiện Ấn Điện và một bình HP.

Ma Vương: nện tay 16 damage, báo 0,7 giây, quạt 100°/2,5 unit, sơ hở 0,9 giây; tia lõi 22 damage, báo 1,2 giây, khóa hướng trong 0,6 giây cuối, rộng 1 unit/dài tối đa 10 unit, hoạt động 0,5 giây, sơ hở 1,4 giây, hồi 7 giây. Tường/cột chặn tia. Nhãn Ma hoãn phát đạn trong chiêu lớn.

Đài chuẩn bị trước Boss hồi 40 HP/20 mana trực tiếp, một lần mỗi lượt.

### Khu 5 — Nghi thức và hai phase

Cầu chỉ mở khi đã nhận đủ bốn Ấn sau bốn encounter hoàn chỉnh. Tới vòng phép xanh trong phòng phía đông (ô 48, -12), đứng trong bán kính 3,5 unit và nhấn **F** dâng Ấn; HUD chỉ hướng/khoảng cách, nhãn tương tác nằm trên vòng phép; kiểm tra không đóng cửa đè lên người chơi. Khóa điều khiển 1,5 giây, báo spawn Boss 1 giây và cho thời gian an toàn 0,8 giây sau khi hiện. Các Ấn là trạng thái lượt, không phải vật phẩm bán/vứt được.

> “Ngươi mang bốn Ấn đến đây… để tự chọn nơi chôn mình?”

**Phase 1:** trảm ngai 18 damage, báo 0,7 giây, quạt 100°/2,8 unit, sơ hở 0,9 giây; đạn thẳng 14 damage, báo 0,6 giây, sơ hở 0,7 giây; vết nứt sàn 24 damage, báo 1,2 giây, dải 8 × 1,2 unit, nổ một lần, sơ hở 1,3 giây, hồi 7 giây. Cột chặn đạn nhưng không chặn vết nứt trên sàn.

**Chuyển phase:** khi HP ≤ 50%, chờ đòn hiện tại kết thúc, xóa hazard, bất động/miễn damage 1,5 giây với màu bảo hộ rõ ràng. Người chơi vẫn được di chuyển. Phòng tối lại; Lõi giữ vùng nhìn tối thiểu. Hai cổng gọi đúng hai Tín Đồ, báo trước 1 giây, lệch 0,4 giây. Không gọi lại.

**Phase 2:** giữ bộ đòn cũ, thêm tia điện thờ luân phiên từ hai đài. Mỗi lần một tia, báo 1,3 giây, khóa hướng trước khi bắn 0,6 giây, rộng 1 unit, hoạt động 0,6 giây, 20 damage, hồi 8 giây. Cách chiêu lớn khác tối thiểu 2 giây; Boss và Tín Đồ hoãn bắt đầu đòn tới khi tia tắt thêm 0,5 giây. Hai cột cố định chặn tia. Mỗi Tín Đồ bị hạ hồi trực tiếp 5 mana và rơi một Hạt Sáng.

**Boss chết:** lập tức thắng, hủy đạn/hazard/spawn chờ và thu hồi quái phụ không thưởng. Chạy chết, phòng sáng lên trong 1,5 giây, lưu EXP/vàng và cờ clear đúng một lần, bật cổng về Hub. Người chơi phải tương tác để rời màn.

## Cấu hình quái ban đầu

Damage là giá trị trước phòng thủ. Tốc độ tính theo world unit/giây.

| ID | HP | Damage thường | Tốc độ | Nhịp đánh (giây) |
|---|---:|---:|---:|---:|
| `bone_rat` | 32 | 8 | 2,8 | 1,4 |
| `crypt_acolyte` | 45 | 10 | 2,2 | 1,6 |
| `crow_archer` | 38 | 9 | 2,0 | 1,8 |
| `bat_mage` | 34 | 10 | 2,4 | 2,0 |
| `corpse_maggot` | 42 | 10 | 2,3 | 1,6 |
| `poison_toad` | 50 | 11 | 1,6 | 2,0 |
| `blood_spider` | 110 | 14 | 2,6 | 1,7 |
| `hellhound` | 110 | 15 | 3,1 | 1,6 |
| `evil_eye` | 45 | 12 | 1,8 | 2,0 |
| `chain_executioner` | 180 | 14 | 2,0 | 1,8 |
| `night_witch` | 200 | 12 | 1,8 | 1,9 |
| `venom_serpent_priestess` | 220 | 14 | 2,1 | 1,8 |
| `four_armed_demon` | 240 | 16 | 1,8 | 2,0 |
| `abyss_overlord` | 650 | 18 | 2,2 | 1,8 |

Chuột/Tín Đồ/Giòi/Nhện/Sói chỉ áp sát đánh thường. Quạ/Dơi/Cóc/Nhãn Ma chỉ bắn một đạn thẳng, tốc độ 4,5, không tự đuổi; Cóc không có độc kéo dài. Tầm xa giữ khoảng cách 4–6 unit, cần đường nhìn, đạn bị tường/cột chặn. Quái bay vẫn đi theo sàn và rào khu. Các mẫu dự phòng không tham gia lượt này.

Tổng cộng chín quái đợt 1 của bốn khu có sẵn từ đầu màn, đi tuần qua lại tại vị trí canh gác, kể cả ngoài camera. Chúng phát hiện mục tiêu trong 7 unit và có đường nhìn; mất dấu 3 giây thì trở lại tuần tra. Các đợt sau chỉ spawn khi đợt trước đã sạch. Tối đa ba địch trong encounter đang đánh, hai đòn cận chiến đồng thời, tám đạn và một chiêu lớn; quái tuần tra ở khu khác chưa tham gia encounter. Spawn tiếp viện vẫn báo 0,6 giây với quái thường, 0,8 giây tinh anh, 1 giây Mini-Boss/Boss và thêm 0,8 giây an toàn. Giữ thời gian chuẩn bị đòn thường 0,35/0,45 giây, nhưng ẩn các hình định hướng/phạm vi chiêu của mọi quái theo cập nhật giao diện. Né bằng di chuyển được, không yêu cầu miễn sát thương khi lăn.

## Ánh sáng, phần thưởng và lưu

Đầu màn vòng sáng bán kính 4,5. Khu 2 khi có địch sống co 0,08/giây tới sàn 3,4; gần đài lửa 0,5 giây phục hồi 4,5. Hạt Sáng tăng một unit, không quá 4,5. Nhận Lõi nâng sàn lên 3,8; Khu 3–4 giữ 4,5. Boss phase 2 co về 3,8. Đứng chờ, menu hoặc không còn địch sống không co sáng. Tường/cột che nguồn sáng theo đường nhìn. Bóng tối không tự gây mất HP.

Bình `I127` hồi 25 HP, `I130` hồi 15 mana, dùng hệ consumable hiện có, cooldown 5 giây/stack 10. Ba bình HP bảo đảm từ Khu 1/3/4; một mana từ Khu 2, một từ rương phụ. Túi đầy thì đồ thường chờ trên sàn, Ấn vẫn nhận được. Đồ chưa nhặt mất khi lượt kết thúc. Không thêm bình/trang bị ngẫu nhiên.

| Loại | EXP | Vàng |
|---|---:|---:|
| Thường | 3 | 2 |
| Tinh anh | 8 | 8 |
| Mini-Boss | 15 | 15 |
| Boss | 40 | 60 |

Lượt đủ 27 quái: 176 EXP/176 vàng; mở rương thêm 20 vàng. Quái được thu hồi không thưởng. Chết không xóa tài sản đã nhận. Lưu nhân vật bằng hệ save hiện có; cờ clear và thưởng được ghi trước khi rời màn. Không lưu lại wave/Ấn/Lõi/đài nghỉ giữa các lần mở game. Không tự cấp loadout mỗi lần thử lại.

## Chạy và kiểm tra

1. Mở `Assets/Game/Scenes/Gameplay/Level01_Crypt.unity` và Play. Scene đã bật `Level01_Run`, tắt nhóm overview/nhóm combat thử cũ.
2. **B** mở túi, **Tab** mở nhân vật, **P** tạm dừng, **F** tương tác, **1–4** dùng ô bình đã gán. Skill dùng phím hiển thị trên thanh kỹ năng.
3. Chỉnh quái/wave/marker/cửa trong `Level01Definition.asset`. Menu **Dungeon Merchant → Levels → Build Playable Level 01** dựng lại từ cấu hình mặc định trong `CryptLevelSetup.cs`; thao tác này ghi đè các chỉnh tay trên asset/prefab sinh ra.
4. **Preview Level 01 With Isolated Save** chơi thử bằng bản sao save trong `Library/CryptValidation`, không dùng profile chính. Hai menu **Validate Level 01 Flow** và **Validate Boss Summon Cancellation** tự kiểm tra tiến độ và ghi báo cáo ở `Artifacts/Level01Validation`.
5. Bóng tối được bật mặc định. `Full Bright For Testing` và các tùy chọn miễn chi phí/cooldown chỉ có tác dụng trong Editor; bản build luôn áp dụng luật chơi thật.

Báo cáo: [luồng hoàn chỉnh](Artifacts/Level01Validation/flow-smoke.json), [hủy triệu hồi khi Boss chết](Artifacts/Level01Validation/boss-cancellation.json). Kiểm thử dùng di chuyển tự động/kill mô phỏng để xác minh state, không đại diện chiến đấu của người chơi. Tham chiếu cân bằng: nhân vật mới cấp 1, Kiếm Linh Mộc `I111` hoặc mua Cung Linh Mộc `I115` ở Hub, một bình HP và một bình mana. Kiếm được trang bị và bình được gán ô nhanh trên save mới. Bắn thường của cung không tốn mana; kỹ năng vẫn dùng tài nguyên/cooldown thật.

Ngân sách mục tiêu: 50/45/45/45/70 giây cho năm khu, thêm 20 giây nhặt đồ/chuyển khu = 275 giây. Cần playtest thủ công để chốt damage, HP, đường né, motion sprite và nhịp 4–5 phút. VFX hình học và âm báo tổng hợp là bản đầu; chưa có bản nhạc/VFX mỹ thuật cuối. Cột không vỡ; minimap đầy đủ, NPC hội thoại, dịch chuyển nội màn và trang bị rơi ngẫu nhiên để sau.

Bản khung trước triển khai được giữ tại `Artifacts/Level01IntegrationPlan/kich-ban-truoc-trien-khai.md`. Dữ liệu marker/grid cũ vẫn ở `Artifacts/Level01SpawnPlan`; bảng wave đang dùng xem [LEVEL01_SPAWN_PLAN.md](LEVEL01_SPAWN_PLAN.md).

## Cập nhật gameplay 09/12/2026

- F dùng chung cho tương tác ở Hub và Hầm Mộ; E chỉ dùng ô kỹ năng thứ hai.
- Save mới trang bị I111, gán I127/I130 vào ô 1/2, giữ 150 vàng. Save cũ và retry giữ trang bị/ô nhanh đã lưu.
- Cooldown theo ID kỹ năng để không reset khi đổi ô. Bypass trang bị/chi phí/cooldown và full bright chỉ có hiệu lực trong Editor, mặc định tắt.
- Đạn nhanh kiểm tra toàn đoạn di chuyển, dừng ở tường/cột; nhân vật chết hủy cả đạn gây damage lẫn đạn trang trí. Damage cận chiến/AoE bị vật chắn chặn.
- Vàng giữ luật miễn ô túi, chia thêm stack khi đầy; không cắt mất phần vượt stack. Save tính giới hạn theo ô vật phẩm. Pickup vàng dự phòng khi cộng trực tiếp thất bại.
- Save v1 có trường cryptCleared tùy chọn; chỉ báo clear map sau khi ghi nhân vật thành công. Khi load, cờ clear trong save khôi phục world map; tiến độ map cũ được chuyển tiếp.
- Menu Validate Level 01 Combat And Persistence kiểm tra profile cấp 1, 8 vũ khí, 16 skill và trường hợp ghi save thất bại. Lỗi ghi được tạo có chủ đích trong profile test.
- Preview Level 01 With Fresh Level 1 Save tạo lượt thử cấp 1 tách khỏi save chính. Các test bảo toàn PlayerPrefs độ bền và tiến độ khi dừng.
- Combat pilot là thăm dò bằng bot điều khiển movement/attack/skill thật, không thay cho playtest thủ công và không chứng minh mục tiêu thời lượng đã đạt.

- Cân độ bền bản triển khai 09/12/2026: kiếm/cung theo bậc dùng 200/240/300/380; dữ liệu đồng bộ trong workbook nguồn. Mức cũ 80 ở bậc đầu thấp hơn ngân sách đánh thường của toàn màn. Đây là điều chỉnh ngân sách, chưa chứng nhận mục tiêu thời gian 4–5 phút.
- Kiểm thử combat/save cuối: 403 kiểm tra đạt, 8 vũ khí và 16 kỹ năng. Lượt bot chưa thay thế ba lượt chơi thủ công mỗi hướng.

- Nghiệm thu kỹ thuật 10/12/2026: Windows 64-bit release/QA build 0 lỗi, 0 cảnh báo; kiểm tra lưu qua hai process đạt 23 + 12. Đã sửa tham chiếu tooltip gây cảnh báo thiếu script và thứ tự khởi tạo thanh bình. Cờ clear trong smoke standalone được gán để kiểm tra lưu, không thay thế lượt thắng thực tế.
