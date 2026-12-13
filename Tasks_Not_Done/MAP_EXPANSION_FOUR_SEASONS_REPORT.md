# BÁO CÁO THIẾT KẾ VÀ PHÁT TRIỂN MỞ RỘNG MAP TRUNG TÂM — BỐN MIỀN MÙA

## Hiện trạng triển khai 13/12/2026 (ưu tiên hơn giả định trong báo cáo cũ)

- Scene hiện có bounds X [-101,99], Y [-97,103], kích thước **200×200 unit**. Giữ địa hình đang dùng theo kế hoạch đặt pack; chưa mở rộng thành 512×512.
- [x] Bốn miền cảnh quan, 69 prefab minh họa, 177 placement và kiểm tra footprint; xem kế hoạch placement.
- [x] Minimap 2048×2048 xuất từ camera của scene thật, crop cục bộ 256px / toàn cảnh 768px bằng phím N. Marker người chơi, bia và portal; map giữ hướng Bắc ở trên, tự ẩn khi popup chặn input.
- [x] Khám phá bốn vùng lưu trong save v1 bằng trường tùy chọn `discoveredRegions`; nhiệm vụ có thể nhận sau khi đã khám phá.
- [x] Forage cộng vật phẩm thật, không mất node khi túi đầy, không cộng hai lần, giữ cooldown hồi node hiện có.
- [x] PlayerHealth chặn sát thương/knockback trong vùng Hub an toàn ở Gameplay; không áp dụng cho dungeon.
- [x] Nhiệm vụ khám phá và giao vật tư lặp lại; dùng ID vật phẩm hiện hữu.
- [x] 8 profile quái thường/4 tinh anh, 8 camp thường/4 camp elite; pool, ngân sách 12 thường + 1 elite, hồi 75/300 giây, spawn ngoài camera và cách người chơi 16m, leash và trở về. Cooldown giữ qua chuyển scene trong cùng phiên.
- [x] Melee/charge/projectile/area có báo đòn; Hub an toàn; chết ngoài trời trở về Hub và giữ inventory. Loot chống nhận hai lần, túi đầy giữ vật phẩm, không lưu loot đang nằm đất.
- [x] 8 nguyên liệu I142–I149, bảng loot, 8 đổi chác và 6 công thức phụ kiện; đồng bộ Items/Recipes/RecipeIngredients trong nguồn Excel.
- [x] Minimap góc trái, camp chỉ hiện ở vùng đã khám phá; tô vàng vùng bounty đang theo dõi. 4 bounty mùa bổ sung vào tổng 21 nhiệm vụ.
- [ ] Cân bằng tài nguyên/phút, hình quái/icon nguyên liệu riêng, ambience bốn vùng và nghiệm thu P95/bộ nhớ 20–30 phút trong Windows build.

Vòng săn → loot → đổi chác/rèn → nhiệm vụ đã được triển khai. Profile quái hiện tái sử dụng animation Crypt, icon nguyên liệu tái sử dụng icon hiện có; không coi đây là 12 bộ mỹ thuật mới. Kiểm thử tự động không thay thế nghiệm thu độ vui/cân bằng bằng lượt chơi thật. Xem `Artifacts/TaskCompletion/IMPLEMENTATION_REPORT.md`.

---

**Dự án:** DungeonMerchant  
**Ngày lập:** 06/12/2026  
**Phiên bản tài liệu:** 1.0  
**Trạng thái:** Đề xuất thiết kế và lộ trình triển khai, đối chiếu với mã nguồn và tài liệu hiện có.  
**Phạm vi của lần bàn giao này:** Báo cáo phát triển; không phải xác nhận rằng map mở rộng hoặc minimap đã chạy trong Unity.

## 1. Tóm tắt định hướng

Mở rộng map trang chủ thành một không gian ngoài trời liên tục, trong đó cụm tượng và các bia hiện tại là trung tâm an toàn. Bốn tuyến đường lớn dẫn tới bốn vùng Xuân, Hạ, Thu, Đông. Mỗi vùng có cảnh quan, quái, cách giao chiến và nhóm tài nguyên riêng.

Vòng chơi mục tiêu:

**Chuẩn bị tại các bia → chọn vùng theo nguyên liệu cần → săn quái và thu thập → khám phá sâu hơn nếu đủ sức → quay về chế tạo, giao dịch, nhận thưởng.**

Bốn mùa là bốn vùng địa lý tồn tại đồng thời. Bản đầu không yêu cầu hệ thống tự đổi mùa theo lịch. Các vùng ngang cấp về vai trò; độ khó tăng theo độ sâu bên trong mỗi vùng, không theo thứ tự Xuân → Hạ → Thu → Đông.

Khuyến nghị xây một vùng Xuân hoàn chỉnh trước để kiểm chứng di chuyển, chiến đấu, nhặt đồ, hồi quái, save và minimap. Chỉ nhân rộng sang ba vùng còn lại sau khi vòng chơi này hoạt động ổn định.

## 2. Cơ sở hiện trạng và giới hạn của tài liệu

### 2.1. Những thành phần đã quan sát trong dự án

| Thành phần | Hiện trạng có thể tận dụng | Điều cần làm khi mở rộng |
|---|---|---|
| Unity | ProjectVersion ghi Unity 6000.3.25f1 | Kiểm chứng trên đúng cấu hình renderer và build thực tế của dự án |
| Map trung tâm | Scene Gameplay có tượng, bia chức năng, cổng và nền đường đá | Thu gọn không gian trống, mở bốn lối ra nhưng giữ nhận diện và chức năng các bia |
| Di chuyển | TopDownCharacterController có tốc độ cơ sở 3 unit/giây và tính bounds từ Tilemap | Đồng bộ bounds mới; kiểm tra cả các lớp nền theo mùa và cầu |
| Combat chung | EnemyBrain nhận sát thương, có di chuyển/đánh, thưởng EXP/vàng, phát sự kiện nhiệm vụ khi chết | Bổ sung quản lý vùng, giới hạn truy đuổi và hành vi đặc trưng |
| Quản lý quái | EnemySpawner có pool theo prefab và đưa quái về pool | Chưa phải hệ thống hồi quái ngoài trời theo thời gian và khoảng cách |
| Dungeon | CryptLevelController và CryptEnemyCombat có logic riêng cho hầm mộ | Không sao chép nguyên vòng encounter của Crypt vào các bãi ngoài trời |
| Nhặt đồ | CryptPickup có nhặt item và xử lý túi đầy trong ngữ cảnh Crypt | Cần pickup ngoài trời dùng được mà không phụ thuộc CryptLevelController |
| Vật phẩm | Có ItemData, ItemDatabase, inventory, công thức chế tạo và trao đổi | Tạo/đối chiếu nguyên liệu mùa; không tự gán trùng ID |
| Nhiệm vụ | PlayerQuestLog hỗ trợ mục tiêu và sự kiện; quái có sự kiện kill theo enemyId | Tạo chuỗi khám phá và farm bốn vùng, tránh phát thưởng trùng |
| Lưu game | PlayerSaveAgent lưu inventory, equipment, EXP, nhiệm vụ, phép và các dữ liệu nhân vật | Chưa thấy các trường tiến trình khám phá bốn mùa trong PlayerSaveData đã đọc |
| Bản đồ dungeon | WorldMapProgress đang quản lý mở khóa/hoàn thành dungeon qua PlayerPrefs | Phân biệt với minimap địa hình ngoài trời |
| Môi trường | Có MapAmbienceController, profile Day/Dusk, đèn và particle | Giới hạn hiệu ứng theo khu vực đang hoạt động |

Các kết luận trên dựa trên kiểm tra tĩnh mã nguồn và các artifact đã lưu. Báo cáo không thay thế một lượt kiểm thử Play Mode hiện tại. ROADMAP_CHECKLIST có một số mục chưa đánh dấu dù mã nguồn đã có chức năng tương ứng; khi xác định hiện trạng, cần ưu tiên mã nguồn và kiểm chứng runtime thay vì suy ra chỉ từ dấu checkbox.

### 2.2. Các hình tham chiếu hiện có

- [Ảnh concept v2: bốn vùng lớn, trung tâm nhỏ](Artifacts/SeasonalMapConcept/four-seasons-map-demo-v2.png).
- [Ảnh địa hình v3: nền định hướng cho minimap](Artifacts/SeasonalMapConcept/four-seasons-minimap-v3.png).
- [Thông số và quy đổi tọa độ v3](Artifacts/SeasonalMapConcept/four-seasons-minimap-v3.json).
- [Ghi chú tích hợp minimap](Artifacts/SeasonalMapConcept/four-seasons-minimap-v3-integration.txt).

![Bản đồ địa hình Bốn miền mùa — ảnh định hướng, chưa căn khớp scene thực tế](Artifacts/SeasonalMapConcept/four-seasons-minimap-v3.png)

**Ảnh v3 là bố cục mỹ thuật được tạo ra, không phải ảnh chụp hay bản xuất đo đạc từ scene Gameplay.** Kích thước vùng, vị trí cầu, đường, bia và ranh giới trong ảnh chưa được xác nhận bằng tọa độ scene. Không dùng hình này để khẳng định minimap đã chỉ đúng vị trí người chơi.

## 3. Mục tiêu trải nghiệm và phạm vi

### 3.1. Mục tiêu chính

1. Người chơi nhìn cảnh quan là phân biệt được bốn vùng.
2. Người chơi chọn nơi farm theo nhu cầu tài nguyên, không bị buộc luôn tới một vùng có lợi hơn tất cả vùng khác.
3. Trung tâm đủ gọn để sử dụng các bia thuận tiện; quái và đạn địch không gây sát thương trong khu an toàn.
4. Mỗi chuyến đi có quyết định: tiếp tục vào sâu, đổi bãi hay quay về cất/chế tạo.
5. Các tuyến di chuyển và mốc địa hình trên minimap khớp với không gian chơi.
6. Mở rộng nội dung mà vẫn giữ luồng đi dungeon, các bia, inventory và save hiện có.

### 3.2. Bản đầu nên bao gồm

- Một map ngoài trời liên tục với trung tâm và bốn vùng theo mùa.
- Hai loại quái thường và một loại tinh anh mỗi vùng: tổng cộng tám loại quái thường, bốn loại tinh anh.
- Hai bãi thường, một nhánh khám phá và một bãi tinh anh cho mỗi vùng.
- Tám nguyên liệu đặc trưng, tối thiểu hai nguyên liệu mỗi vùng.
- Chuỗi nhiệm vụ giới thiệu bốn vùng và một vòng farm có thể lặp lại.
- Minimap cục bộ, chế độ xem toàn map và các biểu tượng cơ bản.
- Hồi quái, giới hạn truy đuổi, nhặt tài nguyên, lưu tiến trình khám phá.

### 3.3. Hoãn sau bản đầu

- Thay đổi mùa theo thời gian thực; thời tiết tác động mạnh lên chiến đấu.
- Sinh map ngẫu nhiên, nhiều người chơi hoặc thị trường trực tuyến.
- Mount, fast travel giữa nhiều trạm và chuỗi boss thế giới lớn.
- Hệ thống kháng băng/kháng nhiệt mới nếu dữ liệu và combat hiện tại chưa hỗ trợ đầy đủ.
- Sương mù khám phá từng ô, nếu chưa cần cho trải nghiệm bản đầu; có thể lưu khám phá vùng/địa điểm trước.

Những hạng mục hoãn vẫn là hướng phát triển, không được coi là chức năng đã tồn tại.

## 4. Quy mô, tỷ lệ và hệ tọa độ

### 4.1. Kích thước cơ sở đề xuất

| Thông số | Giá trị định hướng |
|---|---|
| Diện tích bao toàn map | 512 × 512 m, tương đương khoảng 0,262 km² |
| Quy ước đơn vị | 1 Unity unit = 1 m trong thiết kế mới |
| Mặt phẳng gameplay | XY; hướng Bắc là +Y, hướng Đông là +X |
| Bounds chuẩn hóa đề xuất | X và Y từ -256 đến +256 |
| Trung tâm sử dụng bia | Khoảng 48 × 48 m |
| Bề ngang đường chính | 5–8 m, kiểm chứng theo collider và kích thước nhân vật |
| Đường nhánh | 3–5 m; vẫn đủ né đòn và quay đầu |
| Bãi quái thường | Khoảng 24–36 m mỗi chiều |
| Bãi tinh anh | Khoảng 36–48 m mỗi chiều |
| Khoảng đệm an toàn tại lối ra | Khoảng 12–20 m sau ranh giới khu bia, tùy địa hình |

Trung tâm 48 × 48 m chiếm khoảng 0,88% diện tích bao map. Tỷ lệ này giữ trọng tâm khám phá ở bốn vùng, nhưng diện tích chơi thực còn phụ thuộc sông, vách đá và vùng trang trí.

512 × 512 m là khung bao, không bắt buộc lát kín mọi ô thành đất đi được. Không ép bốn vùng thành bốn hình vuông bằng nhau; có thể phân bổ diện tích đi được tương đương bằng đường biên tự nhiên.

Bounds đối xứng là quy ước đề xuất. Khi triển khai phải đo footprint thực của cụm bia. Nếu giữ tọa độ gốc hiện tại, có thể dịch tâm bounds theo vị trí thực thay vì di chuyển toàn bộ đối tượng chỉ để ép về (0,0). Mọi phép quy đổi minimap phải lấy bounds cấu hình thực tế.

### 4.2. Ý nghĩa của tỷ lệ 1:10.000

Tỷ lệ 1:10.000 nghĩa là 1 cm trên bản in hoặc màn hình có kích thước vật lý cố định ứng với 100 m ngoài thực tế. Nó không tự quy định số pixel của ảnh.

Với map rộng 512 m, bản thể hiện đúng tỷ lệ này có bề ngang vật lý 5,12 cm. Khi người chơi thay đổi cửa sổ hoặc zoom minimap, tỷ lệ vật lý thay đổi. Vì vậy, trong game nên dùng kích thước thế giới và phép biến đổi tọa độ; có thể bổ sung thước đo khoảng cách khi giao diện ổn định.

### 4.3. Quãng đường và thời gian

Tốc độ cơ sở trong code hiện là 3 unit/giây. Với giả định không có override, trang bị, bonus hoặc chạy nhanh:

| Hành trình thẳng | Khoảng cách | Thời gian lý thuyết |
|---|---:|---:|
| Trung tâm đến giữa một vùng | 128 m | Khoảng 43 giây |
| Trung tâm đến giữa một cạnh map | 256 m | Khoảng 85 giây |
| Trung tâm đến góc map | Khoảng 362 m | Khoảng 121 giây |
| Đi ngang toàn map | 512 m | Khoảng 171 giây |

Đây là thời gian di chuyển lý thuyết, chưa tính đường vòng và chiến đấu. Mục tiêu chơi thử là tiếp cận được nhóm quái đầu tiên sau khoảng 20–40 giây rời khu bia. Nếu phải đi quá lâu qua đất trống, cần rút tuyến đường hoặc bổ sung nội dung, không chỉ tăng tốc độ người chơi.

## 5. Thiết kế tổng thể và mạng đường

### 5.1. Trung tâm an toàn

Giữ tượng làm điểm nhận diện chính, các bia bao quanh theo tương quan đã có: nền phế tích phía trên trái; bia giao dịch trên phải; lò rèn bên dưới; bia nhiệm vụ bên phải; bia chiến lược dưới trái; phù thủy và cổng ở phía dưới phải.

Thu gọn khoảng trống giữa các công trình nhưng không chồng collider, vùng tương tác hoặc bảng nhắc. Đường đá nối thành cụm rõ ràng; bốn lối ra không bị công trình che. Thử tương tác ở độ phân giải thấp để bảo đảm popup không bị chen bởi nhiều bia cùng lúc.

Khu an toàn cần được định nghĩa bằng vùng kiểm tra trong game. Đổi màu nền hay đặt biển báo không đủ tạo an toàn. Khi người chơi trong khu này, quái dừng truy đuổi; các nguồn sát thương địch xuyên vào vùng cũng phải được chặn. Không vô tình chặn tương tác bia hoặc thao tác thử kỹ năng vốn có.

### 5.2. Bốn tuyến chính

| Tuyến | Đích đến | Dấu mốc định hướng |
|---|---|---|
| Tây Bắc | Xuân | Cây nở hoa, cầu gỗ qua suối |
| Đông Bắc | Hạ | Tán cây xanh đậm, hồ lớn |
| Đông Nam | Thu | Lá cam đỏ, gốc cây mục và bãi nấm |
| Tây Nam | Đông | Thông tuyết, đá xanh xám và cầu qua dòng nước lạnh |

Mỗi tuyến từ trung tâm tới hai bãi thường rồi tách nhánh tới bãi tinh anh. Dùng một vòng đường nối hai bãi thường để người chơi có thể đổi bãi mà không phải luôn quay lại trung tâm.

Sông lớn phía Tây trung tâm là mốc định hướng của ảnh v3. Các cây cầu là điểm kiểm tra bắt buộc: nền đi được, collider, vị trí trên ảnh và đường tới bãi phải thống nhất. Tránh đặt quái dày ở cầu khiến tuyến đi thành nút thắt bắt buộc.

Bốn vùng kết nối qua trung tâm trong bản đầu. Chỉ bổ sung đường vòng liên vùng khi nó tạo lựa chọn có ích và không làm mất khả năng đọc bản đồ.

### 5.3. Phân tầng trong mỗi vùng

- **Vành ngoài gần trung tâm:** nhóm nhỏ, cơ chế dễ đọc, ít hiệu ứng khống chế.
- **Khu farm chính:** phối hợp hai loại quái, có không gian né và kéo nhóm.
- **Khu sâu:** mật độ hoặc tổ hợp khó hơn, dẫn tới tinh anh và nguyên liệu hiếm hơn.

Độ khó do bãi và tổ hợp quái quy định. Bản đầu không cần tự tăng sức mạnh toàn bộ vùng theo cấp người chơi; cách này giúp người chơi cảm nhận rõ sự tiến bộ khi quay lại.

## 6. Đặc trưng của bốn vùng

### 6.1. Xuân — Rừng Chồi Biếc

**Hình ảnh:** cỏ sáng, tán non, hoa trắng hồng, suối trong, cây thấp xen khoảng trống. Lá và cánh hoa là điểm nhấn cục bộ, không phủ màn hình.

**Quái thường:** Mộc linh di chuyển chậm và đánh cận chiến có báo trước; Ong rừng cơ động, lao theo đường ngắn rồi có khoảng hồi. Cảm giác chiến đấu nhấn vào chọn mục tiêu và tránh bị bao vây.

**Tinh anh:** Cổ Mộc Hộ Lâm, dùng quét rễ hoặc vùng đánh có dấu hiệu rõ. Giai đoạn đầu ưu tiên một cơ chế dễ kiểm chứng, chưa cần triệu hồi nhiều đợt.

**Tài nguyên:** nhựa linh mộc và phấn hoa, định hướng dùng cho thuốc hồi phục và vật phẩm hỗ trợ.

**Bố cục:** một bãi ở gần cầu suối; một bãi trong rừng hoa; nhánh khám phá tới phế tích nhỏ; bãi tinh anh nằm sâu ở góc Tây Bắc. Nhánh khám phá có thể dùng địa điểm/nhiệm vụ làm phần thưởng, không bắt buộc triển khai rương dùng một lần ngay.

### 6.2. Hạ — Rừng Nắng Hạ

**Hình ảnh:** rừng xanh đậm, bãi cỏ có ánh vàng, hồ và đá ấm. Giữ cảm giác mùa Hạ nhiều sức sống, không chuyển thành sa mạc hay vùng dung nham.

**Quái thường:** Lợn rừng báo hướng trước khi húc; Bọ giáp tiếp cận chậm, có đòn mạnh và khoảng nghỉ. Bản đầu không cần hệ thống sát thương theo mặt trước/sau nếu combat chưa có.

**Tinh anh:** Bọ Giáp Thái Dương, dùng cú lao hoặc đập đất theo vùng, tạo cơ hội đánh sau khi né.

**Tài nguyên:** da thú và mảnh giáp, dùng cho công thức trang bị và các giao dịch hỗ trợ sửa chữa. Nếu dịch vụ sửa chữa hiện chỉ dùng vàng, bổ sung trao đổi tại bia trước thay vì mặc định nó đã nhận nguyên liệu.

**Bố cục:** một bãi ven hồ; một bãi gần đá; tuyến vòng có bờ hồ đi được; bãi tinh anh ở rừng sâu Đông Bắc.

### 6.3. Thu — Rừng Lá Đồng

**Hình ảnh:** lá cam đỏ vàng, nền đất nâu, nấm, gốc cây mục; phân biệt nền chiến đấu với tán cây và hiệu ứng độc.

**Quái thường:** Nấm độc phóng đạn hoặc tạo vùng nguy hiểm ngắn; Quạ yêu áp sát nhanh rồi rút. Nếu chọn hiệu ứng độc theo thời gian, chỉ triển khai sau khi có đường xử lý status effect, giải độc và hiển thị rõ; bản thử có thể dùng sát thương trực tiếp với báo trước.

**Tinh anh:** Nấm Chúa Lá Đồng, tạo từng vùng bào tử có thời gian phản ứng, không phủ kín bãi.

**Tài nguyên:** bào tử và tinh chất phong diệp, phục vụ thuốc, bùa hoặc công thức hỗ trợ. Chọn đầu ra dựa trên hiệu ứng ItemData thực có để tránh thêm vật phẩm không sử dụng được.

**Bố cục:** hai bãi tách bởi gốc cây và đá thấp; nhánh khám phá trong rừng; bãi tinh anh ở sâu Đông Nam.

### 6.4. Đông — Rừng Sương Bạc

**Hình ảnh:** thông phủ tuyết, đất trắng xanh nhạt, đá xám, dòng nước đóng băng một phần. Đường đi và vùng báo đòn phải tương phản đủ trên nền tuyết.

**Quái thường:** Sói tuyết đánh theo nhóm nhỏ; Linh thể băng dùng đạn tầm xa với thời gian báo rõ. Có thể định hướng làm chậm về sau; bản đầu không bắt buộc thêm trạng thái mới.

**Tinh anh:** Linh Vương Sương Giá, tấn công theo hướng hoặc tạo vòng nguy hiểm có lối thoát.

**Tài nguyên:** nanh sói và tinh thể sương. Nanh dùng trong công thức trang bị; tinh thể là nguyên liệu cường hóa/trao đổi trước. Kháng băng là hướng mở rộng, chưa coi là một chỉ số đã tích hợp.

**Bố cục:** hai bãi tuyết thoáng, cầu hoặc đoạn bờ an toàn qua dòng nước lạnh; bãi tinh anh ở sâu Tây Nam. Tuyết và băng không mặc định đều đi được: phải có quy ước collider rõ.

## 7. Quái, hồi quái và bảo vệ trung tâm

### 7.1. Quy mô nội dung và mật độ thử nghiệm

Các số sau là cấu hình khởi điểm để chơi thử, chưa phải cân bằng cuối:

| Hạng mục | Đề xuất bản đầu |
|---|---|
| Bãi thường | 2 bãi/vùng, tổng 8 bãi |
| Nhóm quái một bãi | 3–5 con, điều chỉnh theo loại và kích thước bãi |
| Tinh anh | 1 bãi/vùng, tổng 4 bãi |
| Quái chiến đấu đồng thời gần người chơi | Bắt đầu thử với tối đa 12 con thường và 1 tinh anh |
| Hồi quái thường | Sau 60–90 giây kể từ lúc chết, có điều kiện khoảng cách |
| Hồi tinh anh | Sau khoảng 5 phút trong phiên chơi |
| Khoảng tránh spawn gần người chơi | Tối thiểu 16 m và ngoài camera mở rộng |
| Giới hạn truy đuổi | Khởi điểm khoảng 24–32 m tính từ bãi, kết hợp ranh giới vùng |

Không bắt buộc hiện đủ toàn bộ quái của cả map cùng lúc. Mật độ điều chỉnh theo số đòn gây áp lực, thời gian hạ nhóm và hiệu năng đo được.

### 7.2. Vòng đời bãi quái

Mỗi bãi cần có ID ổn định, vùng spawn hợp lệ, nhóm prefab, sức chứa và thời điểm được phép hồi. Khi quái chết, bãi ghi nhận thời gian hồi rồi chờ đủ điều kiện; đưa quái về pool không đồng nghĩa với hồi ngay.

Điểm hồi phải nằm trên nền đi được, không chồng vật cản, không trong vùng an toàn và không trước mặt người chơi. Nếu không tìm được điểm hợp lệ, trì hoãn rồi thử lại; không dùng một tọa độ mặc định có thể nằm dưới sông.

Tách rõ ba tình huống: quái chết, quái bị tạm ngừng vì quá xa và quái quay về bãi do mất mục tiêu. Chỉ cái chết thực sự được cấp loot/EXP và phát sự kiện kill.

### 7.3. Truy đuổi và trở về

Khi vượt phạm vi cho phép hoặc mục tiêu vào khu an toàn, quái hủy đòn đang chuẩn bị, ngừng tấn công, trở về bãi. Trạng thái trở về không cho phép người chơi tiếp tục gây sát thương miễn phí; quái hồi đầy khi hoàn tất reset.

Đạn đã phóng và vùng sát thương còn tồn tại cũng phải tuân thủ khu an toàn. Việc chỉ dừng AI quái sẽ không đủ bảo vệ các bia.

Cần tránh dùng cờ isBoss của EnemyBrain một cách máy móc cho tinh anh: code hiện có đường thông báo boss bị đánh bại và sự kiện boss. Tinh anh ngoài trời nên có phân loại riêng hoặc quy tắc thông báo riêng để không kích hoạt giao diện thắng dungeon.

### 7.4. Tạm ngừng theo khoảng cách

Ngừng AI và hiệu ứng xa người chơi theo cụm, nhưng giữ thời điểm hồi và trạng thái đã chết. Không reset quái đang giao chiến chỉ vì nó vừa ra ngoài khung hình; luôn có khoảng đệm.

Trong giai đoạn đầu, bãi tinh anh và đồng hồ hồi được quản lý trong phiên chơi. Tiến trình khám phá là dữ liệu lưu lâu dài. Việc chống farm bằng thoát/mở game và cooldown xuyên phiên là hạng mục cân bằng sau nếu cần; không hứa rằng cooldown phiên chơi giải quyết hành vi này.

## 8. Tài nguyên, loot và kinh tế

### 8.1. Danh mục tối thiểu

| Vùng | Nguyên liệu 1 | Nguyên liệu 2 | Vai trò kinh tế |
|---|---|---|---|
| Xuân | Nhựa linh mộc | Phấn hoa | Thuốc hồi phục và vật phẩm hỗ trợ |
| Hạ | Da thú | Mảnh giáp | Trang bị, giao dịch sửa chữa |
| Thu | Bào tử | Tinh chất phong diệp | Thuốc và công thức bùa |
| Đông | Nanh sói | Tinh thể sương | Trang bị, nguyên liệu cường hóa/trao đổi |

Tên là đề xuất. Trước khi tạo ItemData phải đối chiếu database và nguồn nhập Excel để quyết định tái sử dụng hay tạo mới. ID lưu trữ không phụ thuộc tên hiển thị có thể đổi.

Bản đầu dùng hai nguyên liệu mỗi vùng. Quái tinh anh có thể rơi nhiều hơn hoặc bảo đảm nguyên liệu đặc trưng, chưa cần thêm một bộ bốn nguyên liệu tinh anh riêng.

### 8.2. Vòng rơi và nhặt đồ

- Một lần chết chỉ phát một gói thưởng; không để EnemyBrain và bộ điều khiển vùng cùng cấp EXP/vàng.
- Loot dùng ItemDatabase làm nguồn ID và icon; bảng rơi được tách khỏi prefab hình ảnh.
- Pickup chỉ biến mất sau khi inventory nhận thành công. Khi túi đầy, giữ vật phẩm và thông báo có giới hạn tần suất.
- Đặt đồ rơi trên vị trí đi được gần nơi chết. Không làm tài nguyên rơi xuống sông hoặc bên kia vách.
- Đồ rơi và projectile cần có vòng đời hữu hạn, được thu hồi phù hợp với pool.
- Nếu lưu/tải khi còn đồ trên đất, bản đầu không lưu loot thường rơi trên mặt đất; các vật đã nhặt phải được lưu. Ghi rõ hành vi này trong kiểm thử để không vô tình tạo bản sao vật phẩm.

### 8.3. Vai trò của dungeon

Ngoài trời cung cấp nguyên liệu tiêu hao, chế tạo cơ bản và một phần hỗ trợ nâng cấp. Dungeon giữ vật phẩm hoặc nguyên liệu tiến trình đặc biệt, phần thưởng boss và trải nghiệm encounter riêng.

Không đặt tất cả tài nguyên ngoài trời thành nguyên liệu bắt buộc cho mọi công thức. Nên có công thức chuyên vùng và một số công thức kết hợp hai vùng để tạo lựa chọn. Các công thức dùng đủ bốn vùng chỉ dành cho mục tiêu dài hơn, tránh biến mọi chuyến chơi thành danh sách việc phải làm.

Mục tiêu chơi thử là một chuyến farm ngắn tạo được thay đổi nhìn thấy trong inventory và đủ đóng góp cho ít nhất một mục tiêu chế tạo. Chỉ chốt tỉ lệ rơi, vàng và số lượng công thức sau khi đo tài nguyên/phút, sát thương nhận và chi phí thuốc.

## 9. Nhiệm vụ và tiến trình khám phá

Chuỗi giới thiệu đề xuất:

1. Nhận hướng dẫn tại bia nhiệm vụ; chọn một trong bốn vùng theo nhu cầu.
2. Đi qua một cửa vùng, nhận tên khu vực và đánh dấu đã khám phá.
3. Hạ nhóm quái đầu, nhặt nguyên liệu; phân biệt sự kiện kill với sự kiện inventory nhận đồ.
4. Quay về dùng nguyên liệu ở một công thức hoặc giao dịch.
5. Khám phá ba vùng còn lại theo thứ tự tự chọn.
6. Sau khi đã trải nghiệm bãi thường, giới thiệu tinh anh và nhiệm vụ lặp.

Nhiệm vụ chiến đấu nên tiếp tục dùng sự kiện kill theo enemyId của hệ thống chung. Sự kiện phát hiện vùng và địa điểm cần ID ổn định. Với mục tiêu thu thập, quy định rõ là sở hữu số lượng hiện tại hay nhặt mới sau khi nhận nhiệm vụ; không đánh đồng hai dạng.

Lưu các vùng/địa điểm đã khám phá, nhiệm vụ đã nhận/hoàn thành và mốc tinh anh đầu tiên nếu có. Tránh cộng tiến độ hoặc thưởng thêm khi load lại save, tái kích hoạt vùng hoặc lấy quái ra khỏi pool.

Bản đầu không tự khóa cả vùng chỉ vì thiếu cấp. Có thể cảnh báo độ khó ở bãi sâu và dẫn người chơi quay lại chuẩn bị.

## 10. Triển khai trong Unity

### 10.1. Cấu trúc scene

Khuyến nghị giữ Gameplay là scene đầu mối cho map ngoài trời, cùng bốn vùng trong một scene ở giai đoạn đầu. Tổ chức root riêng cho trung tâm, từng vùng, hệ thống quái, pickup, minimap và hiệu ứng.

Chia nội dung tác giả thành các cụm khoảng 64 × 64 unit để dễ chỉnh và bật/tắt có kiểm soát. Đây là cách tổ chức và kích hoạt nội dung, chưa đồng nghĩa với hệ thống streaming bằng scene additive. Chỉ chuyển sang streaming khi đo đạc cho thấy cần thiết.

Đánh dấu đường đi, nước, vật cản và nền trang trí bằng lớp rõ ràng. Giữ renderer, collider và sorting nhất quán. Không dùng tán lá trang trí làm vật cản toàn bộ nếu nhân vật cần đi phía sau thân cây.

### 10.2. Nền đi được và giới hạn bản đồ

TopDownCharacterController hiện ưu tiên các Tilemap có tên Grass, rồi tới Floor/Ground khi tính bounds. Nếu mỗi mùa có tên và lớp nền mới, chỉ tăng kích thước Tilemap không bảo đảm nhân vật đi được toàn vùng.

Cần một nguồn định nghĩa thống nhất cho bounds và nền đi được, dùng bởi người chơi, quái, spawn, nhặt đồ và minimap. Khi chưa tái cấu trúc đầy đủ, tối thiểu phải xác nhận các lớp tuyết, lá, cầu và mép nước được xử lý đúng, không để bounds của một mảng cỏ cũ giới hạn toàn thế giới.

Đường qua cầu phải kiểm chứng cả hai chiều, khi chạy, né và bị đẩy lùi. Không chỉ kiểm tra bằng cách kéo nhân vật qua trong Scene View.

### 10.3. Các khối chức năng cần bổ sung

Tên dưới đây là đề xuất thiết kế, chưa phải lớp đã tồn tại:

| Khối đề xuất | Trách nhiệm chính |
|---|---|
| SeasonalWorldDefinition | Bounds, ID bốn vùng, dữ liệu tuyến và vùng an toàn |
| SeasonalRegionDefinition | Cảnh quan, bãi quái, nguyên liệu và các địa điểm của một mùa |
| OutdoorCampController | Quản lý nhóm quái, hồi quái, trạng thái bãi và kích hoạt theo khoảng cách |
| OutdoorLeashController hoặc phần mở rộng AI tương đương | Truy đuổi, trở về, reset và bảo vệ khu an toàn |
| OutdoorLootTable và OutdoorPickup | Rơi tài nguyên theo dữ liệu, nhặt đồ và xử lý túi đầy |
| MinimapMapDefinition và MinimapController | Bounds, texture, crop và lớp biểu tượng |
| SeasonalDiscoveryProgress | Tiến trình khám phá được lưu qua PlayerSaveAgent |

Tái sử dụng EnemyBrain, IDamageable, animation và các giao dịch inventory phù hợp. Không tạo một luồng thưởng, inventory hoặc save thứ hai cạnh hệ thống nhân vật hiện có.

### 10.4. Tương thích luồng hiện tại

Bốn vùng là nội dung ngoài trời cùng map; không tự thêm chúng vào danh sách node dungeon hiện tại. Giữ WorldMapScreen phục vụ lựa chọn dungeon cho đến khi có quyết định UI khác.

Khi đi dungeon rồi quay về, xác nhận đúng scene Gameplay và một điểm trở về an toàn. Không để thay đổi bounds hoặc đặt lại player làm sai vị trí cổng hiện có.

Các menu đang chặn input thế giới cần tiếp tục hoạt động. Không để quái tấn công trong khi hệ thống có quy ước tạm dừng, hoặc pickup liên tục nhận phím khi một popup đang mở.

## 11. Thiết kế minimap và bản đồ toàn cảnh

### 11.1. Bộ tài sản

| Tài sản | Trạng thái / mục tiêu |
|---|---|
| four-seasons-minimap-v3.png | Ảnh gốc 1254 × 1254 px, đã có trong dự án |
| Metadata v3 | Đã có bounds đề xuất và công thức UV; chưa được căn theo scene |
| Bản sản xuất sau khi khóa địa hình | Đề xuất 2048 × 2048 px, ưu tiên xuất từ geometry hoặc dữ liệu bản đồ chuẩn |
| Minimap HUD | Đề xuất 256 × 256 px, crop cục bộ |
| Bản đồ toàn cảnh ngoài trời | Khung hiển thị khoảng 768 px, điều chỉnh theo màn hình |

2048 px là mục tiêu sản xuất, không phải độ phân giải thực của ảnh v3. Phóng lớn ảnh 1254 lên 2048 không tự bổ sung độ chính xác địa lý.

Ảnh nền không chứa tên vùng, con trỏ người chơi và marker nhiệm vụ. Các ký hiệu bia ở trung tâm đang nằm trong PNG như nét vẽ địa danh; nếu cần bật/tắt từng bia, phải thay chúng bằng lớp icon độc lập ở bản sản xuất.

### 11.2. Quy đổi tọa độ

Với bounds đề xuất X/Y từ -256 đến +256:

    u = (worldX + 256) / 512
    v = (worldY + 256) / 512

Công thức tổng quát dùng bounds thực:

    u = (worldX - minX) / (maxX - minX)
    v = (worldY - minY) / (maxY - minY)

UV có gốc dưới trái; tọa độ ảnh PNG thường có gốc trên trái. Tọa độ tâm pixel tương ứng:

    imageX = u * imageWidth - 0.5
    imageY = (1 - v) * imageHeight - 0.5

Nếu UI map toàn cảnh có pivot giữa:

    markerX = (u - 0.5) * rectWidth
    markerY = (v - 0.5) * rectHeight

| Điểm thế giới theo bounds đề xuất | UV |
|---|---|
| (-256, -256) | (0, 0) |
| (0, 0) | (0.5, 0.5) |
| (+256, +256) | (1, 1) |
| (-256, +256) | (0, 1) |

Đây là kiểm tra phép toán; việc công thức đúng không chứng minh vị trí các cầu trong ảnh đã khớp scene.

### 11.3. Minimap cục bộ và lớp biểu tượng

Chế độ HUD đề xuất hiển thị phạm vi 128 × 128 m quanh người chơi. Với toàn thế giới 512 × 512 m, cửa sổ UV là 0,25 × 0,25. Khi crop chạm mép map, giới hạn vị trí crop vào ảnh và tính marker theo crop thực, không ép marker luôn ở chính giữa.

Nếu crop bắt đầu tại (cropU, cropV), kích thước (cropWidth, cropHeight):

    localU = (u - cropU) / cropWidth
    localV = (v - cropV) / cropHeight

Marker ngoài cửa sổ được ẩn hoặc chuyển thành chỉ hướng có quy tắc rõ. Không clamp tất cả marker vào viền vì có thể tạo hiểu nhầm vị trí.

Minimap giữ Bắc ở phía trên trong bản đầu; xoay mũi tên theo hướng nhân vật. Lớp thông tin ưu tiên: người chơi, nhiệm vụ đang theo dõi, cửa vào dungeon/cổng, bia chức năng và tên vùng khi xem toàn cảnh. Không hiển thị mọi quái hoặc mọi vật phẩm rơi mặc định.

### 11.4. Quy trình căn khớp bắt buộc

1. Dùng ảnh v3 để dựng nền thô và khóa mạng đường, cầu, trung tâm, bounds.
2. Lấy tọa độ scene của tượng, bốn lối ra và ít nhất bốn mốc ngoài vùng.
3. Kiểm tra phép quy đổi tại các mốc phân bố trên toàn map.
4. Chỉnh scene hoặc vẽ/xuất lại ảnh nền theo địa hình đã khóa.
5. Nếu sai lệch khác nhau giữa các vùng, sửa geometry/ảnh hoặc dữ liệu bản đồ; không chỉ kéo một marker để che sai lệch.
6. Kiểm tra minimap cục bộ ở bốn góc, tại cầu và khi quay về từ dungeon.
7. Đề xuất sai lệch vị trí mốc tối đa 2 m trong bản đã căn, tương đương 4 px ở ảnh sản xuất 2048. Đây là tiêu chí tương lai, chưa có kết quả đạt.

### 11.5. Thiết lập ảnh đề xuất

Cho ảnh nền dùng RawImage: Texture Type Default, NPOT Scale None, Max Size 2048, Wrap Clamp, Filter Bilinear, tắt Read/Write nếu runtime không cần đọc CPU. Mipmap cân nhắc theo mức zoom và độ nét thực tế; kiểm tra chữ/icon riêng trên lớp UI.

Không đặt ảnh và mã runtime chỉ trong Artifacts. Khi triển khai, đưa tài sản đã chốt vào nhóm UI/Minimap trong Assets/Game; Artifacts giữ tài liệu và bản thử. Chưa cần tự import ảnh vào Unity trong phạm vi báo cáo này.

## 12. Lưu game và tương thích dữ liệu

Tiến trình mới tối thiểu gồm ID vùng đã khám phá, ID địa điểm đã phát hiện, mốc tinh anh đầu tiên nếu dùng và tùy chọn minimap. Không lưu trực tiếp tham chiếu GameObject hoặc instance ID vào file save.

Mở rộng PlayerSaveData theo trường bổ sung, có mặc định rỗng cho save cũ và bộ đọc tương thích. Không đổi tên hoặc xóa ID item/quest đã lưu chỉ để tổ chức bốn mùa. Không cần đổi phiên bản schema một cách máy móc nếu thay đổi tương thích; nếu phải đổi, có chuyển đổi và kiểm thử rõ.

Bản đầu tải game tại điểm an toàn trung tâm; chưa lưu vị trí giữa bãi quái và trạng thái từng con. Giữ inventory và phần thưởng đã nhận qua đường save hiện có. Nếu về sau lưu vị trí ngoài trời, phải kiểm tra nền đi được và có fallback an toàn.

Không ghi thêm tiến trình mùa vào các khóa hoàn thành dungeon của WorldMapProgress. Nếu tiến trình nhân vật và dungeon hiện đang ở hai nơi, bảo đảm thao tác quay scene không xóa hoặc ghi đè lẫn nhau.

Lưu theo giao dịch: nhận đồ/chế tạo/giao nhiệm vụ xong mới chụp dữ liệu. Nếu không ghi được save, giữ thông báo và cơ chế thử lại theo hệ thống hiện có; không coi dữ liệu trên RAM là đã được ghi thành công.

## 13. Mỹ thuật, âm thanh và hiệu năng

### 13.1. Danh mục sản xuất

- Bốn bộ nền và chuyển tiếp: cỏ non, cỏ Hạ, lá Thu, tuyết/đá Đông.
- Cây có silhouette riêng, nhưng cùng tỷ lệ nhân vật và quy ước bóng.
- Sông, bờ, cầu, hồ, mép băng, đá thấp và vách giới hạn.
- Bốn biển chỉ đường, trang trí trung tâm và điểm nhận diện mỗi vùng.
- Tám loại quái thường, bốn tinh anh cùng animation tối thiểu cho hành vi thực dùng.
- Tám icon nguyên liệu; icon người chơi, mục tiêu và điểm quan tâm cho minimap.
- Ambience riêng từng vùng và âm thanh chiến đấu đủ báo trước đòn nguy hiểm.

Các mùa cần khác cả màu, hình cây và mặt đất. Kiểm tra khả năng phân biệt vùng khi giảm độ bão hòa màu; không dựa duy nhất vào xanh/đỏ.

### 13.2. Ngân sách vận hành

Không bật AI, đèn, tuyết rơi, lá rơi và âm thanh của cả bốn vùng cùng lúc. Hiệu ứng môi trường nên tập trung quanh camera và vùng chuyển tiếp. Tái sử dụng pool, tránh tìm toàn scene hoặc cấp phát bộ nhớ mỗi frame cho mọi quái.

Giữ collider nền và vật cản đủ đơn giản; kiểm tra TilemapCollider/Composite theo cách dự án đang dùng trước khi đổi hàng loạt. Không tắt nền đi được chỉ vì tile nằm ngoài camera khi quái hoặc projectile còn cần dữ liệu đó.

### 13.3. Vấn đề hiện có phải theo dõi

Artifact MapUpgradeReview ghi trạng thái nghiệm thu hiệu năng trước đó là **chưa đạt**, với chỉ số P95 tăng vượt ngân sách tương đối 15% của lần nâng cấp hình ảnh. Phép đo là offscreen Camera.Render kèm ReadPixels, không phải FPS gameplay tương tác.

Do đó không suy ra map hiện tại đã có dư ngân sách cho bốn vùng. Cần đo baseline hiện tại trên máy mục tiêu, cùng độ phân giải, API đồ họa và tuyến di chuyển; sau đó so sánh với bản mở rộng. Giữ riêng số liệu benchmark offscreen và gameplay build.

Mục tiêu đề xuất cho build Windows là P95 frame time không vượt 33,3 ms trên cấu hình tối thiểu được ghi rõ, hướng tới 16,7 ms trên cấu hình khuyến nghị. Đây là mục tiêu kiểm chứng, không phải kết quả hay cam kết hiện có. Trước khi nghiệm thu cần ghi cấu hình GPU/CPU, độ phân giải, preset và số lượng quái hoạt động.

Đo tối thiểu: CPU/GPU frame time, số quái đang AI, projectile/pickup còn sống, bộ nhớ, GC, số đèn/hạt và thời gian đi qua ranh giới vùng. Ưu tiên sửa điểm nghẽn đo được trước khi giảm chất lượng toàn bộ.

## 14. Lộ trình triển khai theo cổng nghiệm thu

| Giai đoạn | Công việc chính | Đầu ra và điều kiện chuyển bước |
|---|---|---|
| 0. Khảo sát và baseline | Đo footprint các bia, player/collider, bounds; sao lưu scene; đo build hiện tại; kiểm tra item và save | Chốt thông số thực và xác định rõ dữ liệu nào cần giữ |
| 1. Dựng nền thô | Khung bao 512 m, trung tâm, bốn lối, sông/cầu và các bãi bằng hình đơn giản | Đi hết cả bốn hướng; không mắc cầu, không vượt mép; tương tác bia bình thường |
| 2. Hoàn thiện vùng Xuân mẫu | Hai quái thường, một tinh anh, hai nguyên liệu, spawn/loot/return, nhiệm vụ ngắn | Chơi được toàn vòng ra ngoài → farm → về chế tạo → save/load |
| 3. Hoàn thiện ba vùng còn lại | Áp dụng cùng cấu trúc bãi, thêm hành vi và tài nguyên từng mùa | Đủ 8 bãi thường và 4 bãi tinh anh; lý do chọn từng vùng rõ |
| 4. Minimap và khám phá | Bounds chung, lớp biểu tượng, crop, bản toàn cảnh, lưu khám phá | Mốc trên map khớp scene; marker hoạt động ở mép/cầu và sau đổi scene |
| 5. Mỹ thuật và âm thanh | Thay nền thô, chuyển tiếp mùa, ánh sáng, ambience | Không che đường hoặc báo đòn; phân biệt vùng rõ |
| 6. Cân bằng và tối ưu | Đo tài nguyên/phút, độ khó, hiệu năng, kiểm tra save cũ và dungeon | Đạt ma trận kiểm thử; ghi lại giới hạn và số liệu build |

Không gán thời hạn theo ngày khi chưa có số người thực hiện, tình trạng asset và kết quả vùng mẫu. Ước lượng sau giai đoạn 2 đáng tin hơn việc chia đều thời gian cho bốn mùa ngay từ đầu.

## 15. Ma trận kiểm thử và tiêu chí nghiệm thu

| Nhóm | Tình huống | Kết quả cần đạt |
|---|---|---|
| Di chuyển | Trung tâm tới từng bãi, đi hai chiều qua mọi cầu, chạy/né sát mép | Không kẹt, không rơi khỏi nền, bounds bao đủ bốn vùng |
| Trung tâm | Kéo quái và đạn về tượng/bia | Không nhận sát thương địch trong khu an toàn; bia vẫn dùng được |
| AI | Rời bãi, mất mục tiêu, trở lại, đi qua ranh giới kích hoạt | Quái trở về đúng; không thưởng kill khi chỉ reset/tạm ngừng |
| Spawn | Người chơi đứng tại bãi khi hết giờ hồi | Không spawn chồng người chơi/trong camera; trì hoãn hợp lệ |
| Pool | Hạ và hồi cùng prefab nhiều lần | HP, collider, target, timer và sự kiện được reset đúng; không nhân subscription |
| Tinh anh | Hạ tinh anh ngoài trời | Một gói thưởng; không mở giao diện thắng dungeon sai ngữ cảnh |
| Loot | Túi đầy rồi dọn chỗ; quái chết gần sông/cầu | Không mất đồ vì nhận thất bại, không nhân đôi đồ |
| Nhiệm vụ | Hạ quái, nhận đồ, vào vùng, load game | Đúng loại tiến độ, không thưởng lặp |
| Chế tạo | Nguyên liệu đủ/thiếu, output inventory đầy | Không trừ nguyên liệu hoặc vàng khi giao dịch thất bại |
| Minimap | Bốn góc, tâm, bridge anchors, đổi kích thước UI | Đúng hướng XY, không lật Y, marker khớp theo mức sai lệch đã chọn |
| Crop | Người chơi ở sát từng cạnh map | Không hiện vùng ngoài ảnh; marker tính theo crop đã clamp |
| Save | Save cũ, save mới, đổi scene, thoát/mở lại | Giữ inventory/quest/EXP; trường khám phá mới có mặc định an toàn |
| Hồi sinh | Chết tại bốn vùng và trở về từ dungeon | Về điểm an toàn; không chồng quái hoặc sai luồng scene |
| Hiệu năng | Đi liên tục qua bốn vùng, chiến đấu đông, nhiều pickup | Đạt ngân sách trên cấu hình ghi rõ; không tăng đối tượng/bộ nhớ vô hạn |
| Hồi quy | Mở toàn bộ bia, vào/ra Crypt, dùng phím tắt UI | Các chức năng cũ tiếp tục hoạt động |

Kiểm tra Play Mode để xác nhận hành vi và build Windows để đánh giá hiệu năng thực. Kiểm thử tự động tập trung vào giao dịch thưởng, công thức tọa độ, cooldown/respawn và đọc save; không dùng số lượng test thay thế một lượt chơi hoàn chỉnh.

Đề xuất chạy tuyến hiệu năng ít nhất ba lần sau warmup với điều kiện giống nhau. Theo dõi thêm một phiên 20–30 phút để phát hiện tăng bộ nhớ hoặc số đối tượng do respawn/pickup.

## 16. Rủi ro và cách giảm

| Rủi ro | Ảnh hưởng | Cách giảm |
|---|---|---|
| Map lớn nhưng ít hoạt động | Người chơi mất nhiều thời gian đi bộ | Khóa nhịp tiếp cận quái, hoàn thiện vòng bãi trước khi trang trí |
| Bốn vùng chỉ khác màu | Lựa chọn vùng không có ý nghĩa | Hành vi quái, địa hình, tài nguyên và nhiệm vụ phải khác nhau |
| Một vùng farm lợi nhất | Ba vùng còn lại bị bỏ | So sánh tài nguyên/chi phí theo mục đích, không chỉ vàng mỗi phút |
| Ảnh đẹp nhưng lệch tọa độ | Minimap chỉ sai cầu và vị trí | Scene geometry là nguồn chuẩn; căn mốc phân bố hoặc xuất lại ảnh |
| Bounds cỏ cũ giới hạn nhân vật | Không thể vào tuyết/đất Thu dù có hình nền | Rà lại nguồn bounds và nền đi được của toàn hệ thống |
| Bật đồng thời toàn thế giới | Frame time và bộ nhớ tăng | Kích hoạt cụm, ngân sách quái/hiệu ứng, đo trên build |
| Loot và thưởng chạy hai nơi | Nhân EXP, vàng hoặc nguyên liệu | Một nguồn phát giao dịch thưởng cho mỗi cái chết |
| Tái dùng flag boss cho tinh anh | Kích hoạt UI/tiến trình dungeon sai | Tách vai trò tinh anh và boss encounter |
| Save mới làm hỏng nhân vật cũ | Mất tiến trình | Trường bổ sung có mặc định, ID ổn định, kiểm thử profile cũ |
| Chốt công thức trước khi có hiệu ứng | Vật phẩm tạo ra không dùng được | Tận dụng hiệu ứng hiện có; cơ chế mới có hạng mục triển khai riêng |

## 17. Danh sách bàn giao và quyết định mặc định

### 17.1. Các quyết định thiết kế đang dùng

- Bốn vùng tồn tại đồng thời, ngang cấp về vai trò, tăng khó theo độ sâu.
- Trung tâm nhỏ là vùng an toàn; không thay bằng một thị trấn có nhiều nhà.
- Khung bao 512 × 512 m, trung tâm mục tiêu 48 × 48 m; đo lại trước khi đặt asset thật.
- Bố cục: Xuân Tây Bắc, Hạ Đông Bắc, Thu Đông Nam, Đông Tây Nam.
- Bản đầu dùng scene ngoài trời liên tục; chưa mặc định phải có scene streaming.
- Tám loại quái thường, bốn tinh anh; tám nguyên liệu là mục tiêu nội dung tối thiểu.
- Hồi quái quản lý trong phiên; khám phá và phần thưởng đã nhận lưu lâu dài.
- Minimap Bắc ở trên, ảnh nền và lớp thông tin tách nhau.
- Ảnh v3 được giữ gốc 1254 px; ảnh 2048 px là mục tiêu sau khi địa hình được khóa.
- Các con số mật độ, cooldown, phạm vi và ngân sách hiệu năng trong báo cáo là điểm khởi đầu để kiểm chứng, không phải thông số đã có trong game.

### 17.2. Bộ bàn giao khi hoàn thành triển khai

- Scene Gameplay mở rộng, prefab và dữ liệu bốn vùng.
- Bảng quái, spawn, loot, item, công thức và nhiệm vụ đã liên kết.
- Hệ thống khu an toàn, hồi quái và pickup hoạt động.
- Ảnh minimap khớp địa hình cùng bounds/mốc tọa độ và các lớp biểu tượng.
- Save tương thích profile cũ và ghi được tiến trình khám phá mới.
- Kết quả kiểm thử, cấu hình đo hiệu năng và build kiểm chứng.
- Hướng dẫn chỉnh dữ liệu, thêm bãi và cập nhật ảnh minimap khi đường đi thay đổi.

## 18. Nguồn đối chiếu

### 18.1. Tài liệu và hình trong dự án

- [Cấu trúc dự án](PROJECT_STRUCTURE.md).
- [Checklist hiện có — cần đối chiếu lại với runtime](ROADMAP_CHECKLIST.md).
- [Ảnh concept bốn mùa v2](Artifacts/SeasonalMapConcept/four-seasons-map-demo-v2.png).
- [Nền minimap v3](Artifacts/SeasonalMapConcept/four-seasons-minimap-v3.png).
- [Metadata minimap v3](Artifacts/SeasonalMapConcept/four-seasons-minimap-v3.json).
- [Báo cáo kiểm chứng nâng cấp hình ảnh trước đó](Artifacts/MapUpgradeReview/validation-summary.json).
- [Số liệu hiệu năng trước đó](Artifacts/MapUpgradeReview/performance-summary.json).

### 18.2. Mã nguồn đã kiểm tra

- [Điều khiển người chơi và logic bounds](Assets/Game/Scripts/Player/TopDownCharacterController.cs).
- [AI quái và đường cấp thưởng](Assets/Game/Scripts/Enemies/EnemyBrain.cs).
- [Spawner và pool hiện có](Assets/Game/Scripts/Enemies/EnemySpawner.cs).
- [Pickup đang gắn với dungeon Crypt](Assets/Game/Scripts/Levels/CryptPickup.cs).
- [Save nhân vật](Assets/Game/Scripts/Player/PlayerSaveAgent.cs).
- [Công thức chế tạo](Assets/Game/Scripts/Inventory/CraftingRecipeCatalog.cs).
- [Trao đổi vật phẩm](Assets/Game/Scripts/Inventory/TradeExchangeCatalog.cs).
- [Nhiệm vụ](Assets/Game/Scripts/Quests/PlayerQuestLog.cs).
- [Tiến trình bản đồ dungeon](Assets/Game/Scripts/UI/WorldMapProgress.cs).
- [Điều khiển môi trường](Assets/Game/Scripts/World/MapAmbienceController.cs).

### 18.3. Tài liệu Unity dùng cho hướng tích hợp ảnh

- [TextureImporterNPOTScale.None — giữ kích thước ảnh gốc](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityeditor/textureimporternpotscale/none).
- [RawImage — hiển thị texture và vùng UV](https://docs.unity3d.com/Packages/com.unity.ugui@2.0/api/UnityEngine.UI.RawImage.html).

**Ghi chú phạm vi:** Báo cáo này tổng hợp thiết kế đã trao đổi và đề xuất công việc tiếp theo dựa trên trạng thái file đã đọc. Nó không ghi nhận nghiệm thu map mở rộng, cân bằng bốn vùng, minimap runtime hoặc hiệu năng của một bản triển khai chưa được thực hiện.

