# Kế hoạch vị trí spawn và số lượng quái — Màn 1

Trạng thái: **Kế hoạch combat/wave chưa triển khai**. Scene `Assets/Game/Scenes/Gameplay/Level01_Crypt.unity` hiện đã có [chế độ xem trước toàn bộ 29 quái](Artifacts/EnemyOverview/README.md), hiện đồng thời để kiểm tra bố trí; các actor preview chỉ chạy idle. Số lượng và vị trí chiến đấu dưới đây vẫn là phương án cân bằng ban đầu, chưa phải kết quả playtest combat.

Giữ các quyết định đã chốt: Boss cuối là **Lãnh Chúa Vực Thẳm** (`abyss_overlord`); quái thường và tinh anh chỉ đánh thường; chỉ miniboss và Boss cuối có chiêu thức. Mỗi miniboss giữ một Ấn riêng; cần đủ bốn Ấn và dọn bốn khu trước khi gọi Boss.

## 1. Phân bố tổng thể

![Vị trí spawn trên map hiện tại](Artifacts/Level01SpawnPlan/level01-spawn-layout.png)

**Đề xuất tối đa 29 quái/lượt**, gồm 27 quái tuyến chính và 2 Tín Đồ được Boss gọi có điều kiện. Mỗi lần chỉ có một encounter hoạt động và tối đa **3 địch sống đồng thời** trên toàn màn.

| Khu | Vị trí trong map | Quái thường | Tinh anh | Miniboss | Boss cuối | Tổng tối đa |
|---|---|---:|---:|---:|---:|---:|
| Z1 — Lối vào | Cụm phòng phía tây, dưới cầu thang vào | 6 | 0 | 1 | 0 | **7** |
| Z2 — Hành lang cổ | Hành lang giữa phía tây; kết thúc tại ngã rẽ phía nam | 5 | 0 | 1 | 0 | **6** |
| Z3 — Phòng nguyền rủa | Sảnh rộng phía nam và nhánh phía đông | 4 | 1 | 1 | 0 | **6** |
| Z4 — Điện thờ cổ | Phòng lớn phía bắc, trên Sanctum Stairway | 5 | 1 | 1 | 0 | **7** |
| Z5 — Phòng Boss | Phòng phía đông, qua cầu nối ngang | 2 được gọi | 0 | 0 | 1 | **3** |
| **Tổng** | | **22** | **2** | **4** | **1** | **29** |

Không thêm quái ngẫu nhiên, quái tái sinh hay quái canh rương ngoài bảng trong bản đầu. Oán Hồn và các biến thể dự phòng chưa tham gia, giúp giữ nhịp màn ngắn. Tinh anh Nhện/Sói tăng sức bền và áp lực đánh thường, không có skill.

## 2. Quy ước tọa độ và kết quả khảo sát

- Tọa độ **cell** là ô `(x,y)` của Tilemap `Ground`; Y âm đi xuống trên sơ đồ.
- `Dungeon Grid` hiện có scale `(2,2,1)`. Tâm ô trong world hiện tại: **`(2*x+1, 2*y+1)`**, Z = 0. Khi code dùng `Ground.GetCellCenterWorld`, tránh phụ thuộc công thức nếu scene đổi scale.
- Đặt root `Level01_Encounters` ngoài Grid, scale 1; không làm quái lớn gấp đôi do kế thừa Grid.
- Scene lưu **658 ô sàn, 416 ô tường và 83 BoxCollider2D không phải trigger đang active** có thể đọc trực tiếp. Các collider bên trong prefab và collider tạo lúc chạy không nằm trong phép kiểm này.
- **30/30 marker** bên dưới qua phép kiểm sàn, tường và khoảng cách tới AABB của các collider hộp trên. Dùng footprint tròn giả định bán kính **0,85 world unit**, riêng điểm Boss 5B dùng **1,10**. Đây là khoảng trống để lập kế hoạch, chưa phải kích thước collider thật của từng prefab.
- Đã dời **3B cũ `(23,-22)`** khỏi `Brazier_Blue_1` sang `(24,-23)`, và **4A cũ `(28,-7)`** khỏi `Brazier_Blue_0` sang `(28,-9)`.
- Dời 1A xuống `(6,-14)` và T1 xuống `(6,-12)` để nhóm đầu cách trigger sau cầu thang ít nhất 4 world unit tại tâm trigger.
- Khi đóng sáu rào đề xuất ở phần 5, đồ thị sàn nối bốn hướng chia đúng thành **5 vùng độc lập**, toàn bộ marker thuộc đúng khu. Kết quả này kiểm tra lối vòng trên lưới; chưa mô phỏng collider, kích thước người chơi hoặc cầu thang trong Unity.

## 3. Bảng điểm spawn cụ thể

Marker là vị trí ưu tiên, không phải chỗ bắt buộc phải spawn bất kể người chơi đang đứng đâu. A–F có thể được dùng lại ở **wave khác**. Trong cùng wave phải giữ chỗ riêng cho từng cá thể. Danh sách fallback đầy đủ nằm trong [dữ liệu spawn](Artifacts/Level01SpawnPlan/level01-spawn-plan.json).

| Marker | Cell | World center | Mục đích |
|---|---|---|---|
| **1A** | `(6,-14)` | `(13,-27)` | Chuột đầu tiên, chừa khoảng sau cầu thang |
| **1B** | `(8,-14)` | `(17,-27)` | Chuột thứ hai; tái dùng wave 2 |
| **1C** | `(5,-17)` | `(11,-33)` | Tín Đồ wave 2; Chuột hộ vệ wave 3 |
| **1D** | `(9,-19)` | `(19,-37)` | **Đao Phủ Xiềng Xích** |
| **1E** | `(7,-18)` | `(15,-35)` | Tín Đồ hộ vệ, gần miniboss hơn điểm cũ |
| **1F** | `(6,-20)` | `(13,-39)` | Dự phòng cho cụm giao tranh phía dưới |
| **2A** | `(16,-10)` | `(33,-19)` | Quạ phía bắc hành lang |
| **2B** | `(17,-13)` | `(35,-25)` | Dơi chặn đầu nhóm đầu |
| **2C** | `(19,-17)` | `(39,-33)` | Quạ wave 2; **Dạ Nữ Vu** wave 3 |
| **2D** | `(20,-18)` | `(41,-35)` | Dơi wave 2 |
| **2E** | `(18,-10)` | `(37,-19)` | Quạ thứ hai wave 1, cùng cụm với 2A/B |
| **2F** | `(19,-18)` | `(39,-35)` | Dự phòng ở khu phía nam hành lang |
| **3A** | `(18,-23)` | `(37,-45)` | Giòi phía tây sảnh |
| **3B** | `(24,-23)` | `(49,-45)` | Cóc; đã tránh đài lửa |
| **3C** | `(27,-24)` | `(55,-47)` | Nhện tinh anh phía đông sảnh |
| **3D** | `(21,-20)` | `(43,-39)` | Dự phòng gần lối vào sảnh |
| **3E** | `(22,-24)` | `(45,-47)` | **Xà Nữ Độc**, dời sâu vào sảnh rộng |
| **3F** | `(22,-22)` | `(45,-43)` | Giòi thứ hai; dự phòng trung tâm |
| **4A** | `(28,-9)` | `(57,-17)` | Nhãn Ma / Sói, phía tây điện thờ |
| **4B** | `(32,-6)` | `(65,-11)` | **Ma Vương Bốn Tay**, phía bắc bàn thờ |
| **4C** | `(36,-8)` | `(73,-15)` | Dự phòng ranged phía đông |
| **4D** | `(31,-10)` | `(63,-19)` | Tín Đồ; điểm tương tác khởi động thử thách |
| **4E** | `(33,-9)` | `(67,-17)` | Tín Đồ wave 1, Nhãn Ma wave 2 |
| **4F** | `(34,-7)` | `(69,-13)` | Nhãn Ma hộ vệ miniboss; dự phòng |
| **5A** | `(45,-10)` | `(91,-19)` | Tín Đồ triệu hồi bên trái |
| **5B** | `(48,-12)` | `(97,-23)` | **Lãnh Chúa Vực Thẳm**, sàn trung tâm, không đè ngai |
| **5C** | `(46,-15)` | `(93,-29)` | Tín Đồ triệu hồi phía dưới |
| **5D** | `(49,-7)` | `(99,-13)` | Dự phòng phía trên; phải xét lại với collider thật |
| **5E** | `(46,-12)` | `(93,-23)` | Dự phòng giữa phòng |
| **5F** | `(47,-14)` | `(95,-27)` | Dự phòng phía dưới trung tâm |

**Cách chọn điểm lúc chạy:** lấy marker ưu tiên, rồi lần lượt thử fallback cùng khu; kiểm tra có sàn/surface đi được, không vướng collider thật, không nằm trên hazard, cách Player ít nhất **3 world unit** và cách mép actor khác ít nhất **0,6**. Marker phải đang nằm trong camera; quái được nhận mục tiêu của encounter nhưng chỉ tấn công khi có đường nhìn và hết thời gian báo/grace.

Nếu tất cả điểm đều bị chiếm hoặc ngoài camera, giữ cá thể trong hàng chờ, thử lại mỗi 0,25 giây; sau 2 giây hiện chỉ dẫn ngắn để người chơi tiến vào/nhường khoảng trống. Không spawn đè lên Player, bỏ mất quái hoặc mở wave khi còn pending. Điểm dự phòng không làm tăng tổng số lượng.

## 4. Kịch bản từng wave

### Z1 — Làm quen cận chiến: 7 quái

| Wave | Thành phần và điểm ưu tiên | Điều kiện bắt đầu |
|---|---|---|
| **Z1-W1** | Chuột ×2: **1A, 1B** | Player qua T1, lần đầu trong lượt |
| **Z1-W2** | Chuột ×1 tại **1B**; Tín Đồ ×1 tại **1C** | W1 sạch, nghỉ 1,5 giây |
| **Z1-W3** | Đao Phủ ×1 tại **1D**; Chuột ×1 tại **1C**; Tín Đồ ×1 tại **1E** | W2 sạch, nghỉ 2 giây, báo miniboss 1 giây |

Đúng nhịp 6 quái nhỏ: hai đợt đầu mỗi đợt 2 con, đợt cuối 2 hộ vệ kèm miniboss. Spawn miniboss trước, hộ vệ lệch nhau 0,4 giây; không đánh ngay khi vừa hiện. Hoàn tất khi cả miniboss lẫn hộ vệ chết và nhận Ấn Cổng. Sau đó giảm bóng tối theo kịch bản.

### Z2 — Đọc đường đạn: 6 quái

| Wave | Thành phần và điểm ưu tiên | Điều kiện bắt đầu |
|---|---|---|
| **Z2-W1** | Quạ ×2: **2A, 2E**; Dơi ×1: **2B** | Player qua T2a sau khi Z1 hoàn tất |
| **Z2-W2** | Quạ ×1: **2C**; Dơi ×1: **2D** | W1 sạch **và** Player tới T2b; nghỉ 1,5 giây |
| **Z2-W3** | Dạ Nữ Vu ×1: **2C** | W2 sạch, nghỉ 2 giây, báo 1 giây |

Tách nhóm bắc/nam bằng T2b vì hành lang dài. Nếu đã đi qua T2b trong W1, ghi nhận sự kiện nhưng vẫn chờ W1 sạch. Không spawn ngay cả hai cụm xa nhau rồi trông chờ detection radius hiện tại 7 unit tự gom quái. Quạ/Dơi chỉ bắn đạn đơn; miniboss mới dùng vùng nguyền. Nhận Ấn Bóng sau khi hoàn tất.

### Z3 — Sảnh rộng và tinh anh đầu tiên: 6 quái

| Wave | Thành phần và điểm ưu tiên | Điều kiện bắt đầu |
|---|---|---|
| **Z3-W1** | Giòi ×2: **3A, 3F**; Cóc ×1: **3B** | Player qua T3 sau khi Z2 hoàn tất; báo 0,8 giây |
| **Z3-W2** | Cóc ×1: **3B**; Nhện tinh anh ×1: **3C** | W1 sạch, nghỉ 1,5 giây; báo elite 0,8 giây |
| **Z3-W3** | Xà Nữ Độc ×1: **3E** | W2 sạch, nghỉ 2 giây, báo 1 giây |

Cóc chỉ dùng đạn đơn; Nhện chỉ áp sát/đánh thường. Không có pool độc từ quái thường. Xà Nữ đánh một mình trong sảnh, tối đa 2 pool độc cùng lúc, không đặt pool kín cửa ra hoặc lối né duy nhất. Nhận Ấn Nguyền sau khi hoàn tất.

### Z4 — Chủ động mở thử thách: 7 quái

| Wave | Thành phần và điểm ưu tiên | Điều kiện bắt đầu |
|---|---|---|
| **Z4-W1** | Nhãn Ma ×1: **4A**; Tín Đồ ×2: **4D, 4E** | Player **tương tác** T4, sau khi Z3 hoàn tất |
| **Z4-W2** | Sói tinh anh ×1: **4A**; Nhãn Ma ×1: **4E** | W1 sạch; Player tương tác T4 **lần mới**, rồi nghỉ 1,5 giây |
| **Z4-W3** | Ma Vương Bốn Tay ×1: **4B**; Nhãn Ma ×1: **4F** | W2 sạch; tự chuyển sau nghỉ 2 giây và báo 1 giây |

Khoảng chờ tương tác không sinh thêm địch. Nhãn Ma bắn đơn, Sói không dùng special/dash. Khi miniboss báo tia lớn, Nhãn Ma hoãn phát đạn để giữ đường né. Vị trí 4B cần kiểm tra thân/beam với bàn thờ khi đã có prefab thật. Nhận Ấn Điện sau khi cả miniboss và hộ vệ chết.

### Z5 — Lãnh Chúa Vực Thẳm: tối đa 3 quái

| Giai đoạn | Thành phần và điểm ưu tiên | Điều kiện |
|---|---|---|
| **Z5-P1** | Boss ×1: **5B** | Đủ 4 Ấn riêng + 4 khu sạch; Player ở trong phòng và tương tác T5; đóng cầu an toàn, nghi thức 1,5 giây, báo spawn 1 giây |
| **Z5-P2** | Giữ Boss hiện tại; thêm Tín Đồ ×2: **5A, 5C** | Boss còn sống, HP đi qua ngưỡng ≤50% lần đầu; portal 1 giây, lệch spawn 0,4 giây |

Khóa `addsTriggered` theo lượt Boss; hồi máu/đổi state không gọi thêm. Nếu Boss chết trước khi portal hoàn tất, hủy pending adds. Do đó **29 là mức tối đa**, không phải cam kết mọi lượt đều sinh đủ 29 cá thể. Boss chết thì ngừng giao tranh, thu hồi adds/hazard còn lại, không phát thưởng giết adds bị thu hồi; cho nhặt loot rồi tương tác cửa về Hub.

## 5. Trigger và rào tiến độ

### Trigger

| ID | Cell / world center | Size world đề xuất | Vai trò |
|---|---|---|---|
| **T1** | `(6,-12)` / `(13,-23)` | `10,2 × 1,2` | Qua chân Entry Stairway, mở Z1-W1 |
| **T2a** | `(17,-12)` / `(35,-23)` | `10,2 × 2,2` | Tiến về nhóm phía bắc hành lang, mở Z2-W1 |
| **T2b** | `(17,-15)` / `(35,-29)` | `10,2 × 2,2` | Ghi nhận tiến tới cụm phía nam; cho phép Z2-W2 |
| **T3** | `(20,-21)` / `(41,-41)` | `6 × 1,2` | Tiến vào sảnh nam, mở Z3-W1 |
| **T4** | `(31,-10)` / `(63,-19)` | `2 × 2` | Vùng tương tác thử thách điện thờ; W1 và W2 cần hai lần tương tác riêng |
| **T5** | `(44,-12)` / `(89,-23)` | `2 × 2` | Tương tác nghi thức bên trong phòng Boss, sau cầu |

Size là đề xuất authoring; chỉ tâm trigger đã kiểm tra sơ bộ, chưa nghiệm thu toàn bộ collider. T4 là điểm tương tác riêng ở phía nam bàn thờ, không thay collider của bàn thờ hiện hữu.

Sau G12, chỉ dẫn mục tiêu hướng lên cụm phía bắc/T2a trước khi quay xuống T2b; T2a là điểm tiếp cận nhóm quái, không phải toàn bộ bounds hành lang. Khi đặt scene phải kiểm tra người chơi theo tuyến chính luôn đi qua trigger và có chỉ dẫn nếu rẽ xuống quá sớm.

### Rào/cửa

Phương án baseline đề xuất đi tuần tự Z1 → Z2 → Z3 → Z4 → Z5, cho quay lại khu trước. Các rào là đối tượng mới cần đặt; không giả định sprite cửa có sẵn đã nằm đúng vị trí hoặc có logic tiến độ.

| Rào | World center | Size world | Điều kiện mở / tác dụng |
|---|---|---|---|
| **G12** | `(26,-27)` | `0,4 × 6,2` | Z1 sạch + nhận Ấn; chặn lối ngang sang hành lang |
| **G13** | `(26,-41)` | `0,4 × 6,2` | Z2 hoàn tất; chặn lối tắt từ phòng tây thẳng xuống sảnh Z3 |
| **G23** | `(40,-38)` | `8,2 × 0,4` | Z2 hoàn tất; cửa phía nam arena Nữ Vu, nằm **sau** vị trí wave 2/3 |
| **G23b** | `(44,-35)` | `0,4 × 6,2` | Mở cùng G23; chặn nhánh phía đông để không vòng qua G23 |
| **G34** | `(64,-30)` | `4,2 × 0,4` | Z3 hoàn tất; chặn eo hai ô bên dưới Sanctum Stairway |
| **G45** | `(86,-21)` | `0,4 × 6,2` | Đủ 4 khu sạch + 4 Ấn; mở cầu đông, đóng lại khi nghi thức bắt đầu và Player đã ở trong |

**G13 và G23b cần đi cùng các cửa chính**: chỉ khóa đường đi nhìn thấy đầu tiên sẽ còn lối vòng trên map hiện tại. `Door_N_Sealed` ở world `(65,-2)` là cửa phía bắc điện thờ, không phải cửa vào phòng Boss.

Đề xuất cho rút lui qua các khu đã đi: khi Player rời vùng leash của encounter đang đánh, chuyển sang `Suspended`, ngừng đòn/hazard, đưa địch còn sống về vị trí hợp lệ và giữ HP, ID, wave, số chết. Quay lại báo 1 giây rồi tiếp tục; không spawn lại bản sao, không hồi đầy hoặc cấp thưởng mới. Chỉ trận Boss khóa cửa sau nghi thức. Mỗi lần kiểm tra chuyển khu phải xét `alive == 0`, `pending == 0` và Ấn đã nhận.

Đây là lựa chọn thiết kế đề xuất. Checklist cũ có ý “bỏ qua miniboss 1 rồi quay lại”; nếu muốn bỏ qua để đi **sang khu sau**, cần đổi điều kiện G12 và điều kiện bắt đầu Z2. Trong baseline này có thể lùi về lối vào, nhưng phải hoàn tất miniboss 1 trước khi tiến sang Z2.

## 6. Nhịp độ và giới hạn giao tranh

| Đoạn | Ngân sách mục tiêu, gồm di chuyển nội khu |
|---|---:|
| Z1 | 55 giây |
| Z2 | 50 giây |
| Z3 | 50 giây |
| Z4 | 50 giây |
| Z5 | 65 giây |
| Nhặt đồ/chuyển tiếp ngoài các đoạn trên | 20 giây |
| **Tổng** | **290 giây ≈ 4 phút 50 giây** |

Đây là ngân sách, chưa đo trong game. Thời gian đứng chờ tương tác, đọc tutorial, chết và thử lại tính riêng. Grid ×2 làm tuyến đi dài; cần đo lượt chạy không giao tranh trước khi chốt HP. Mục tiêu ban đầu: quái nhỏ 2–3 đòn thường, tinh anh 5–6 đòn, miniboss khoảng 18–22 giây, Boss 50–55 giây theo loadout chuẩn sẽ chọn.

- Chỉ chuyển wave khi toàn bộ quái đã chết và không còn pending spawn. Không dồn wave theo đồng hồ để ép đủ 5 phút.
- Quái thường báo spawn tối thiểu 0,6 giây; elite 0,8; miniboss/Boss 1 giây. Sau khi hiện, có **0,8 giây chưa được gây sát thương**. Quái thường spawn lệch nhau 0,25 giây, hộ vệ/adds 0,4 giây.
- Tối đa 2 địch cùng ra đòn cận chiến, 8 đạn địch tồn tại và 1 skill lớn của miniboss/Boss tại một thời điểm. Telegraph và mép vùng nguy hiểm phải đọc được trong bóng tối.
- Enemy của encounter biết mục tiêu, có leash và đường tiếp cận; không chỉ tăng detection để địch bắn xuyên phòng. Hết line-of-sight hoặc Player ra ngoài camera thì ngừng bắt đầu đòn mới.
- Quái không tiến triển khoảng 5 giây: thử lại đường; khoảng 10 giây: chuyển về điểm cứu hộ hợp lệ có báo, giữ HP/ID. Không tự giết quái để mở cửa.
- Mỗi wave, Ấn, ngưỡng triệu hồi và thưởng dùng khóa một lần theo run/encounter. Quay lại khu đã sạch không tạo quái mới. Baseline chết/thoát thì kết thúc lượt; checkpoint giữa màn còn cần đặc tả riêng.

## 7. Số lượng theo loại để chuẩn bị prefab

| ID / loại | Số lượng tối đa trong một lượt |
|---|---:|
| `bone_rat` — Chuột Xương | 4 |
| `crypt_acolyte` — Tín Đồ Hầm Mộ | 6: Z1 ×2, Z4 ×2, Boss gọi ×2 |
| `crow_archer` — Quạ Xạ Thủ | 3 |
| `bat_mage` — Dơi Pháp Sư | 2 |
| `corpse_maggot` — Giòi Nuốt Xác | 2 |
| `poison_toad` — Cóc Độc | 2 |
| `blood_spider` — Nhện tinh anh | 1 |
| `hellhound` — Sói tinh anh | 1 |
| `evil_eye` — Nhãn Ma | 3 |
| Bốn miniboss | 4: mỗi loại 1 |
| `abyss_overlord` — Boss cuối | 1 |
| **Tổng** | **29** |

Đây là số xuất hiện trong lượt, không phải số cần prewarm đồng thời. Giới hạn alive vẫn là 3; pooling có thể tái dùng prefab cùng loại giữa các wave.

## 8. Việc cần làm trước khi đặt spawn vào game

1. **Hoàn thiện prefab và collider thật:** hiện mới có prefab Quạ/Sói/đạn Quạ. Import, duyệt animation đã chuẩn bị và gắn các loại còn lại, bốn miniboss, Boss; đo footprint, muzzle, tầm đánh và các frame gây damage.
2. **Thêm điều phối encounter:** spawner hiện chỉ có `count/positions` và spawn lúc Start, chưa có wave, pending, death counter, suspend hay điều kiện tiến độ. Tắt setup `Area01_EnemyTest` khi bật bố trí chính để tránh thêm Quạ/Sói ngoài định mức.
3. **Đặt marker, trigger và sáu rào trong Unity:** xác nhận collider thật, stairs surface, lớp va chạm, bounds camera, vùng leash và safe marker. JSON là dữ liệu lập kế hoạch, chưa phải định dạng Unity tự load được.
4. **Tách vai trò miniboss và Boss cuối:** không dùng một cờ `isBoss` vừa cho phép skill vừa báo thắng. Bốn miniboss chỉ cấp Ấn; Boss cuối mới điều khiển kết trận.
5. **Nối bốn Ấn, HUD và ritual:** Ấn là run flag riêng, không kẹt do túi đầy. Đóng cửa sau khi Player qua hẳn; không tiêu Ấn ở cửa trung gian, commit nghi thức một lần.
6. **Nối kết trận/loot/exit:** luồng thắng hiện có thể pause và khóa Player; cần cho nhặt đồ trước khi rời màn. Dọn adds/hazard không tính thành kill nhận thêm loot.
7. **Playtest có đo:** thử đi vòng qua mọi cửa; đi lùi giữa wave; đứng lên từng marker; bắn từ tối; dồn sát thương qua 50%/0% Boss; gây kẹt quái; chết/thoát ở từng khu. Chọn loadout Lv2–3 để đo thời gian và tinh chỉnh số lượng/HP.

Kiểm tra kế hoạch: **đếm đúng 29**, tham chiếu marker hợp lệ, 30 vị trí qua kiểm tra hình học tĩnh, sáu rào chia lưới sàn thành năm khu. Đã chạy Unity Play Mode cho **overview 29 actor idle**; **chưa kiểm thử combat, trigger, wave hoặc rào tiến độ**. Overview tách vị trí của những quái dùng chung marker giữa các wave để không đặt chồng khi hiện cùng lúc.

## 9. File đi kèm và cách cập nhật

- [Dữ liệu wave, marker, fallback, trigger, rào và vùng sàn theo khu](Artifacts/Level01SpawnPlan/level01-spawn-plan.json).
- [Sơ đồ vị trí](Artifacts/Level01SpawnPlan/level01-spawn-layout.png).
- [Kết quả kiểm tra và hash scene](Artifacts/Level01SpawnPlan/validation.json).
- [Script dựng dữ liệu/sơ đồ và kiểm tra](Artifacts/Level01SpawnPlan/build_plan.py); đọc scene qua [script khảo sát](Artifacts/Level01SpawnPlan/audit_spawn_layout.py). Chạy `python Artifacts/Level01SpawnPlan/build_plan.py` từ thư mục dự án; cần Pillow/PyYAML đã có trong môi trường khảo sát.

Bản này cụ thể hóa và thay thế **vị trí, wave, trigger, rào và cách rút lui của phần 5** trong [kế hoạch animation/VFX tổng thể](LEVEL01_ANIMATION_VFX_SPAWN_PLAN.md). Các phần animation/VFX của tài liệu đó vẫn là tham chiếu tích hợp.
