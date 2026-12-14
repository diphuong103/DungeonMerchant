# Dungeon Merchant – gói asset 4 mùa

## Cài vào Unity
1. Giải nén, chép thư mục `DungeonMerchantSeasons` vào `Assets/` (giữ đúng tên).
2. Cần package **2D Sprite** (project 2D thường có sẵn).
3. Menu **Tools > Dungeon Merchant > Import Season Assets**: tự đặt PPU, Point filter, pivot, cắt sprite, tạo Animation Clip và Animator Controller trong `Animations/`.

## Dùng quái
- GameObject có `SpriteRenderer` + `Animator` (kéo controller của quái vào).
- Sprite nhìn **sang phải**; đi sang trái thì `flipX = true`.
- Tham số: `Speed` (float), `Attack`, `Hurt`, `Special` (trigger), `Dead` (bool).
- Đòn đặc biệt: hiện VFX `*_warn` (0.8 giây trở lên) -> trigger `Special` -> phát VFX `*_hit` / `trail` và tính sát thương.
- VFX dạng lane/quạt có pivot ở mép trái: đặt tại chân quái rồi xoay theo hướng đánh. 3 dải rễ/băng = tạo 3 bản, lệch góc.
- Vòng băng Linh Vương: khe né ở phía dưới, xoay object để đổi hướng khe.

## Dữ liệu
`Data/items.json` (chỉ số, công thức, vàng) và `Data/monsters.json` (hệ số HP, bảng rơi). Bảng rơi giữa 2 sheet đã đối chiếu: khớp.

## Giả định
- Nhân vật cao 32 px (PPU 32). Nếu khác, sửa `TIER` trong `Source~/monsters.py` rồi chạy `build.py`.
- Một hướng nhìn cho quái.

## Chưa có trong gói
- File BGM/SFX: lấy từ nguồn có license rõ ràng (ví dụ Kenney.nl, OpenGameArt – kiểm tra license từng file). Đã có `DMMusicPlayer.cs` crossfade 1.5 giây.
- Prefab Settings/Rebind và font tiếng Việt: mới có khung 9-slice, cần dựng Canvas trong Unity.
- Script AI/sát thương của quái.

Script C# chưa được chạy thử trong Unity.
