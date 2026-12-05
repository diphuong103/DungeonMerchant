# Kịch bản màn 1 — Khung điền nội dung

> Trạng thái: Đang soạn — đợt phát triển 1.
>
> Thay `[Điền]` bằng nội dung của bạn. Nếu chưa quyết định, ghi `Chưa chốt`; nếu không cần, ghi `Không dùng`.
> Khung 5 khu, tên tạm và tuyến 4 Ấn bên dưới được lấy từ bản v2 để tiện chỉnh sửa, chưa phải quyết định cuối cùng.
> Các phần ưu tiên điền trước: diễn biến 5 khu, trận Boss, hồi sinh và phạm vi đợt 1.

## 1. Tổng quan và câu chuyện

| Nội dung | Bạn điền |
|---|---|
| Tên màn | Ngai Vàng Ám Tím — tên tạm, có thể đổi |
| Scene phát triển | `Assets/Game/Scenes/Gameplay/Level01_Crypt.unity` |
| Mục đích người chơi vào hầm mộ | [Tiêu diệt hết quái nhặt vật phẩm và đánh bại boss cuối cùng] |
| Chuyện gì đã xảy ra tại đây? | [Bạn vào hầm ngục sau đó đánh bại lần lượt các quái nhặt ấn đến mở cửa triệu hồi boss cuối tiêu diệt và qua màn] |
| Boss cuối là ai, muốn gì? | Lãnh Chúa Vực Thẳm (`abyss_overlord`), dùng asset `Lãnh chúa vực thẳm pixel.png`. Động cơ/cốt truyện: Chưa chốt. |
| Vì sao phải gom Ấn và đánh thức Boss? | [Để ràng buộc logic game người chơi phải đánh hết quái ở các khu vực khác nhận đủ ấn mới gặp (mở cửa hoặc triệu hồi được boss cuối của map để đánh nó (Để loại trường hợp người chơi vào chơi chạy 1 mạch tới chỗ boss đánh boss luôn))] |
| Chi tiết kể chuyện qua tượng, quan tài, điện thờ, ngai vàng | [Làm cảnh] |
| Kết quả của màn này ảnh hưởng gì tới Hub/cốt truyện? | [Chỉ làm màn đầu tiên (Nhưng yêu cầu làm đầy đủ ý )] |
| Cảm giác muốn tạo cho người chơi | [Lôi cuốn, hấp dẫn, thích thú...] |
| Cấp độ, trang bị và kỹ năng dự kiến khi vào màn | [Tùy chọn (Lúc demo tôi sẽ yêu cầu sau) Đúng logic game sẽ là tầm lv 2, 3] |
| Thời lượng mục tiêu lần đầu, chưa tính chết và chơi lại | [Màn chơi khoảng 4 - 5 phút (trung bình mỗi khu vực trong màn chơi 1 phút (boss có thể lâu hơn))] |
| Điều kiện thắng / điều kiện thất bại | [Đánh bại boss = thắng, hp = 0 = thua, thoát giữa chừng = thua] |

**Tuyến chính dự kiến:** Khu 1 → Khu 2 → Khu 3 → Khu 4 → đủ 4 Ấn → Khu 5 → Boss → nhặt đồ → tương tác cửa về Hub.

**Kế hoạch spawn đề xuất:** [LEVEL01_SPAWN_PLAN.md](LEVEL01_SPAWN_PLAN.md) — vị trí trên map, số lượng từng wave, trigger và rào tiến độ; tối đa 29 quái/lượt. [Xem sơ đồ bố trí](Artifacts/Level01SpawnPlan/level01-spawn-layout.png). Combat/wave chưa triển khai; đã có [overview 29 quái idle trong scene](Artifacts/EnemyOverview/README.md) để xem tổng thể.

**Điều muốn thay đổi trong tuyến trên:** [Điền]

## 2. Diễn biến từng khu

### Khu 1 — Lối vào
- **Khi người chơi vừa vào:** [Map xung quanh tối đen Chỉ có vài đốm sáng của các đèn, đốm lửa và xòng tròn sáng đi theo player]
- **Diễn biến theo thứ tự, gồm nhóm quái và số lượng:** [quái tầm 5, 6 con nhỏ, spawn 2 turn sau đó turn cuối kèm miniboss]
- **Mini-Boss #1:** tên, cách kích hoạt, các đòn đánh, báo đòn và sơ hở: [Chưa đặt tên, chiêu đánh gần, + 1 chiêu thức đặc biệt (Chưa thiết kế)]
- **Nếu bỏ qua hoặc kéo Mini-Boss ra khỏi khu:** [Cần thêm logic để xử lý điều này (tôi chưa nghĩ ra)]
- **Phần thưởng / Ấn / cửa hoặc lối tắt được mở:** [Đánh chết miniboss rơi 1 ấn, sau khi nhận ấn thì map sáng lên]
- **Hướng dẫn, hồi phục, điểm nghỉ:** [hướng dẫn di chuyển, đánh thường, mana lên thì hướng dẫn dùng chiêu, tiêu hao mana, mất máu hướng dẫn dùng bình để hồi phục (Lần đầu chơi), chiêu thức khi đủ mana (Các hướng dẫn lần đầu)]
- **Thời lượng mục tiêu:** [khu vực 1 tầm 1 phút quay đầu tùy người chơi]

### Khu 2 — Hành lang cổ

- **Vai trò / điều muốn dạy:** [Điền]
- **Lối vào, lối ra, đường bị chặn:** [Điền]
- **Thời điểm bắt đầu bóng tối và cách giới thiệu luật:** [Điền]
- **Diễn biến theo thứ tự, gồm nhóm quái và số lượng:** [Điền]
- **Đài lửa / Hạt Sáng / phục kích được đặt ở đâu:** [Điền]
- **Mini-Boss #2:** tên, cách kích hoạt, các đòn đánh, báo đòn và sơ hở: [Điền]
- **Phần thưởng / Ấn / Lõi Lửa Xanh / điều kiện mở cửa:** [Điền]
- **Khi quay lại khu này hoặc lùi về Khu 1:** [Điền]
- **Hồi phục, điểm nghỉ và thời lượng mục tiêu:** [Điền]

### Khu 3 — Phòng nguyền rủa

- **Vai trò / điều muốn dạy:** [Điền]
- **Lối vào, lối ra, đường bị chặn:** [Điền]
- **Điểm kích hoạt giao tranh, cảnh báo và các cửa bị khóa:** [Điền]
- **Các đợt quái, điều kiện chuyển đợt và khoảng nghỉ:** [Điền]
- **Mini-Boss #3:** tên, các đòn đánh, báo đòn và sơ hở: [Điền]
- **Cột đá chặn được gì? Có thể vỡ không? Nếu hết cột thì sao?** [Điền]
- **Phần thưởng / Ấn / lối tắt / điều kiện kết thúc giao tranh:** [Điền]
- **Nhánh rương tùy chọn: cách vào, thử thách, thưởng, có rút lui được không:** [Điền]
- **Hồi phục, điểm nghỉ và thời lượng mục tiêu:** [Điền]

### Khu 4 — Điện thờ cổ

- **Vai trò / điểm khác với Khu 3:** [Điền]
- **Lối vào, lối ra, đường bị chặn:** [Điền]
- **Cách bắt đầu thử thách:** [Điền]
- **Các đợt quái, điều kiện chuyển đợt và khoảng nghỉ:** [Điền]
- **Người chơi tự bắt đầu đợt nào? Đài lửa thể hiện tiến độ ra sao?** [Điền]
- **Mini-Boss #4:** tên, các đòn đánh, báo đòn và sơ hở: [Điền]
- **Phần thưởng / Ấn / điều kiện mở đường tới Boss:** [Điền]
- **Lối tắt về Khu 2: có dùng không, cần sửa địa hình không:** [Điền]
- **Hồi phục, điểm nghỉ và thời lượng mục tiêu:** [Điền]

### Khu 5 — Phòng Boss

- **Vai trò / cảm giác khi bước vào:** [Điền]
- **Lối vào, khu chuẩn bị và cửa thoát:** [Điền]
- **Cách bắt đầu nghi thức; người chơi có cần bấm tương tác không:** [Điền]
- **Thời điểm tiêu thụ Ấn, khóa cửa và bắt đầu chiến đấu:** [Điền]
- **Phần thưởng khi Boss chết:** [Điền]
- **Sau chiến thắng: ánh sáng, điều khiển, nhặt đồ, cửa thoát:** [Điền]
- **Tương tác nào hoàn thành màn và đưa về Hub:** [Điền]
- **Thời lượng mục tiêu:** [Điền]

## 3. Thiết kế trận Boss cuối

| Nội dung | Bạn điền |
|---|---|
| Tên / hình tượng / liên hệ với bốn Mini-Boss | Lãnh Chúa Vực Thẳm: giáp đỏ tím, áo choàng đỏ, kiếm và ma thuật tím. Liên hệ với bốn Mini-Boss: Chưa chốt. |
| Các đòn phase 1 | [Điền] |
| Ngưỡng HP và diễn biến chuyển phase | [Điền] |
| Các đòn phase 2; thay đổi so với phase 1 | [Điền] |
| Luật bắn tia: số đài cùng bắn, hướng bắn, thứ tự | [Điền] |
| Cột chặn được đòn gì? Có vùng an toàn cố định không? | [Điền] |
| Những đòn được phép / không được phép diễn ra đồng thời | [Điền] |
| Bóng tối ở phase 2; quan hệ với Lõi Lửa Xanh | [Điền] |
| Quái phụ: loại, số lượng, lúc xuất hiện, thưởng khi hạ | [Điền] |
| Nguồn hồi phục và nguồn ánh sáng chắc chắn trong trận | [Điền] |
| Chết hoặc thoát game giữa trận rồi quay lại | [Điền] |

**Mẫu mô tả đòn đánh** — sao chép cho các đòn quan trọng của Boss và Mini-Boss:

| Đòn | Dấu hiệu báo trước / thời gian | Vùng gây sát thương | Cách né hoặc chặn | Sơ hở sau đòn / thời gian |
|---|---|---|---|---|
| [Điền] | [Điền] | [Điền] | [Điền] | [Điền] |

## 4. Quy tắc dùng chung

### 4.0. Đánh thường và chiêu thức — đã chốt

- Quái thường nhỏ chỉ có đánh thường, không có skill riêng. Đánh thường có thể là cận chiến hoặc bắn một loại đạn theo thiết kế từng quái.
- Chỉ miniboss và Boss cuối có chiêu thức đặc biệt. Quái tinh anh cũng chỉ đánh thường; khác biệt nằm ở chỉ số và áp lực giao tranh.
- Các dải animation special có sẵn của Quạ/Sói được giữ trong asset nguồn nhưng không sử dụng cho gameplay. Không yêu cầu bổ sung animation skill cho quái thường/tinh anh.
- Không thêm dash/lunge thành chiêu riêng, AoE, bẫy hoặc vùng độc tồn tại lâu cho quái thường. Cóc/Dơi/Nhãn Ma có thể dùng đạn đơn làm đánh thường; màu/hiệu ứng đạn không đồng nghĩa có skill.

### 4.1. Ấn Ký, cửa và tiến độ

| Nội dung | Bạn điền |
|---|---|
| Bốn Ấn và nguồn nhận | Tạm: Ấn Cổng (#1), Ấn Bóng (#2), Ấn Nguyền (#3), Ấn Điện (#4). Thay đổi: [Điền] |
| Cách nhận Ấn, xử lý túi đầy, hiển thị HUD | [Điền] |
| Có thể bán, bỏ hoặc mang Ấn về Hub không? | [Điền] |
| Rào #1: vị trí và điều kiện mở | [Điền] |
| Rào #2: vị trí và điều kiện mở | [Điền] |
| Rào #3: kiểm tra gì, có tiêu thụ Ấn không? | [Điền] |
| Cửa Khu 2 → Khu 3: điều kiện mở | [Điền] |
| Khi thiếu Ấn: chỉ dẫn bằng HUD, chữ, mũi tên hay minimap? | [Điền] |
| Đã dâng Ấn nhưng Boss chưa chết: cách lưu và thử lại | [Điền] |

### 4.2. Ánh sáng và công bằng chiến đấu

| Nội dung | Bạn điền |
|---|---|
| Khu nào chịu bóng tối? Khi nào bật/tắt? | [Điền] |
| Vòng sáng: kích thước ban đầu, tối thiểu, tốc độ co | [Điền] |
| Cách nạp sáng; mỗi nguồn dùng được bao nhiêu lần? | [Điền] |
| Điều kiện tạm dừng co sáng; quái chưa xuất hiện có được tính không? | [Điền] |
| Lõi Lửa Xanh: cách nhận, kích hoạt, tác dụng và ngoại lệ | [Điền] |
| Quái, đạn và báo đòn nào luôn nhìn thấy trong tối? | [Điền] |
| Né là di chuyển tránh đòn hay có thời gian miễn sát thương? | [Điền] |
| Giới hạn quái xuất hiện / quái tấn công đồng thời | [Điền] |
| Khi quái mắc kẹt hoặc rời khỏi khu khiến trận chưa kết thúc | [Điền] |

### 4.3. Vật phẩm và hồi phục

| Nội dung | Bạn điền |
|---|---|
| Vật phẩm người chơi được bảo đảm có khi bắt đầu | [Điền] |
| Đồ rơi từ quái thường: loại, xác suất, cơ chế bảo hiểm | [Điền] |
| Các lần rơi bình hồi phục chắc chắn, tách khỏi đồ hỗ trợ | [Điền] |
| Bình hồi bao nhiêu? Giới hạn mang theo / thời gian dùng? | [Điền] |
| Đài nghỉ hồi HP/mana/bình như thế nào? Có giới hạn không? | [Điền] |
| Khi giao tranh có được dùng đài nghỉ hoặc rút lui không? | [Điền] |
| Nhận thưởng lại khi chơi lại trận / quay lại khu đã clear | [Điền] |

## 5. Checkpoint, chết và lưu lượt chơi

| Điểm nghỉ | Vị trí | Điều kiện kích hoạt | Khi chết sẽ quay về đây trong trường hợp nào? |
|---|---|---|---|
| A | Khu 1 — [Điền] | [Điền] | [Điền] |
| B | Khu 2 — [Điền] | [Điền] | [Điền] |
| C | Khu 3 — [Điền] | [Điền] | [Điền] |
| D | Trước Boss — [Điền] | [Điền] | [Điền] |

| Trạng thái | Khi chết và thử lại | Khi thoát game rồi tiếp tục |
|---|---|---|
| HP, mana, stamina | [Điền] | [Điền] |
| Bình đã dùng, vàng, XP, đồ nhặt và độ bền trang bị | [Điền] | [Điền] |
| Ấn đã nhận / nghi thức đã hoàn thành | [Điền] | [Điền] |
| Mini-Boss đã hạ / cửa và lối tắt đã mở | [Điền] | [Điền] |
| Đợt quái đang đánh / trận đã hoàn thành | [Điền] | [Điền] |
| Đài lửa đã dùng / Lõi Lửa Xanh | [Điền] | [Điền] |
| Boss cuối và phần thưởng chưa nhặt | [Điền] | [Điền] |

- **Khi nào lưu tự động:** [Điền]
- **Về Hub giữa chừng: giữ lượt, hủy lượt hay cho người chơi chọn:** [Điền]
- **Phân biệt tiếp tục lượt cũ và bắt đầu lượt mới:** [Điền]
- **Khi nào xóa bản lưu lượt chơi; dữ liệu nhân vật nào vẫn giữ:** [Điền]
- **Cách tránh nhận trùng thưởng hoặc bị kẹt vì hết hồi phục:** [Điền]

## 6. HUD, hướng dẫn và lời thoại

| Thời điểm | Nội dung hiển thị / lời thoại | Cách hiển thị, có dừng điều khiển không? |
|---|---|---|
| Vừa vào màn | [Điền] | [Điền] |
| Giới thiệu bốn Ấn | [Điền] | [Điền] |
| Lần đầu dùng bình / né đòn | [Điền] | [Điền] |
| Vào vùng tối / nhận Lõi Lửa Xanh | [Điền] | [Điền] |
| Mở lối tắt / thiếu Ấn | [Điền] | [Điền] |
| Nghi thức / Boss chuyển phase | [Điền] | [Điền] |
| Thắng / chết / tiếp tục lượt chơi | [Điền] | [Điền] |

## 7. Phạm vi phát triển đợt 1

> Ghi rõ tính năng phải có để chơi từ đầu đến cuối; tính năng làm đơn giản trước; tính năng hoãn lại.

| Hạng mục | Mức độ: Bắt buộc / Bản đơn giản / Để sau / Bỏ | Nội dung cụ thể |
|---|---|---|
| Bố cục map, cửa và lối tắt | [Điền] | [Điền] |
| Quái thường và các đợt giao tranh | [Điền] | [Điền] |
| Bốn Mini-Boss và bốn Ấn | [Điền] | [Điền] |
| Bóng tối, đài lửa và Lõi Lửa Xanh | [Điền] | [Điền] |
| Boss cuối, tia và chuyển phase | [Điền] | [Điền] |
| Checkpoint và lưu lượt chơi | [Điền] | [Điền] |
| Nhánh rương, cột vỡ, dịch chuyển | [Điền] | [Điền] |
| HUD Ấn, chỉ đường và minimap | [Điền] | [Điền] |
| Camera, hoạt cảnh, âm thanh, lời thoại | [Điền] | [Điền] |
| Loot, kết màn và trở về Hub | [Điền] | [Điền] |

**Thứ tự ưu tiên triển khai:** [Điền]

## 8. Điều kiện nghiệm thu và playtest

> Đây là danh sách kiểm tra dự kiến, chưa phải kết quả đã kiểm thử. Có thể thêm hoặc bỏ mục theo phạm vi đã chốt.

- [ ] Chơi được từ lúc vào màn đến khi về Hub.
- [ ] Mỗi khu có mục tiêu và điều kiện hoàn thành rõ ràng.
- [ ] Có thể bỏ qua Mini-Boss #1 rồi quay lại lấy Ấn mà không bị kẹt.
- [ ] Cửa mở đúng điều kiện; thiếu Ấn có chỉ dẫn phù hợp.
- [ ] Mọi đòn nguy hiểm có dấu hiệu báo trước và đường né khả thi.
- [ ] Quái mắc kẹt không làm khóa tiến độ vĩnh viễn.
- [ ] Chết ở từng khu và ở Boss đều thử lại được theo quy tắc đã chốt.
- [ ] Thoát và tiếp tục trước/sau khi dâng Ấn không làm mất tiến độ hoặc nhân thưởng.
- [ ] Boss chết vẫn cho nhặt đồ; chỉ rời màn khi người chơi tương tác.
- [ ] Về Hub giữ đúng thưởng và kết thúc đúng bản lưu lượt chơi.

| Chỉ số cần theo dõi | Mục tiêu của bạn | Kết quả sau playtest |
|---|---|---|
| Thời gian hoàn thành từng khu / cả màn | [Điền] | Chưa kiểm thử |
| Thời gian đánh mỗi Mini-Boss / Boss cuối | [Điền] | Chưa kiểm thử |
| Số lần chết, nơi chết và nguyên nhân | [Điền] | Chưa kiểm thử |
| Bình nhận được / đã dùng / còn trước Boss | [Điền] | Chưa kiểm thử |
| Đoạn người chơi lạc đường hoặc không hiểu mục tiêu | [Điền] | Chưa kiểm thử |

## 9. Ghi chú và quyết định còn mở

- **Chi tiết muốn giữ chắc chắn từ bản v2:** [Điền]
- **Chi tiết muốn thay đổi hoặc bỏ:** [Điền]
- **Ảnh/map tham chiếu, vị trí cần sửa bằng Tile Palette:** [Điền]
- **Nội dung cần mình tư vấn sau khi bạn điền:** [Điền]
