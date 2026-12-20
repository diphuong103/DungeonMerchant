# Level 02 — Tàn Tích Đầm Lầy

Scene: `Assets/Game/Scenes/Gameplay/Level02_SwampRuins.unity`

## Dựng lại scene

Trong Unity chọn **Dungeon Merchant → Levels → Build Playable Level 02 - Swamp Ruins**. Builder tạo lại sáu phòng nối liền nhau, thêm scene vào Build Settings, và giữ prefab nhân vật cũ `Assets/Game/Prefabs/Characters/Player.prefab`.

## Nội dung hiện có

- Trại checkpoint, đầm nước độc có lối đá bước, hang nấm, ba trụ rune, phòng hộ vệ, và đấu trường boss.
- Bào tử mùa thu được dùng làm quái đầm lầy tạm thời; `autumn_spore_king` làm hộ vệ và boss.
- Tile nền, tường rêu, nước, nấm, rương, đèn đá, đá và gốc cây lấy từ asset đã có trong dự án.
- Script `SwampRuinsController` xử lý rune theo thứ tự, cổng, checkpoint, vật phẩm, các pha boss, rương cuối và lối thoát.
- Node `spider` trên bản đồ thế giới được giữ nguyên ID để tương thích với save cũ, nhưng đổi tên hiển thị thành Tàn Tích Đầm Lầy và mở scene Level 02.

Các sheet hero/quái đầm lầy trong ảnh tham khảo chưa được nhập thành asset Unity trong dự án. Vì vậy scene giữ nguyên hero cũ và dùng sprite có sẵn làm proxy cho đến khi có file sprite sheet nguồn.
