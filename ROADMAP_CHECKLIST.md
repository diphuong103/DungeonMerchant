# Dungeon Merchant - Development Checklist

## Hệ thống item và Inventory

- [x] Tạo `ItemData` và các enum item
- [x] Tạo `ItemDatabase`
- [x] Import dữ liệu từ Excel vào ItemDatabase
- [x] Kết nối `PlayerInventory` với ItemDatabase
- [x] Hiển thị item trong Inventory UI
- [x] Tạo `PlayerEquipment`
- [x] Kết nối Equipment với Inventory
- [x] Tạo `PlayerConsumableUse`
- [x] Dùng consumable Heal HP và Restore Mana
- [x] Tạo UI Equipment với các slot trang bị
- [x] Thêm nút Use/trang bị cho item trong Inventory
- [x] Thêm phím tắt dùng nhanh consumable (1, 2, 3)
- [ ] Hoàn thiện buff theo thời gian: Attack, Defense, Move Speed, Crit Rate

## Player Stats và tiến trình

- [x] Tạo hệ thống Player Stats tập trung
- [x] Kết nối HP, Mana, Attack, Defense và Magic Power vào nguồn chỉ số
- [x] Kết nối Crit Rate, Crit Damage và Attack Speed cho đòn đánh thường
- [ ] Hoàn thiện Level và EXP (đã có 30 cấp và API cộng EXP; chưa gán phần thưởng EXP cho quái/nhiệm vụ)
- [ ] Hiển thị Level, EXP, HP và Mana trên HUD (đã nối HUD sảnh; cần xác nhận trong Unity và hoàn thiện HUD dungeon)
- [ ] Cân bằng EXP cần cho từng cấp

## Combat

- [ ] Player gây sát thương ổn định lên quái
- [ ] Quái nhận sát thương và chết
- [ ] Hiển thị damage number
- [ ] Thêm cooldown và trạng thái đánh
- [ ] Thêm EXP khi hạ quái
- [ ] Thêm logic rơi item từ quái

## Loot và Inventory Gameplay

- [ ] Tạo item drop trên map
- [ ] Cho Player nhặt item
- [ ] Tự động thêm item vào Inventory
- [ ] Xử lý khi Inventory đầy
- [ ] Hiển thị thông báo nhặt item

## Object tương tác

- [ ] Hoàn thiện bia hồi HP/Mana
- [ ] Hoàn thiện bia mở khóa cửa
- [ ] Hoàn thiện bia dịch chuyển
- [ ] Hiển thị popup hướng dẫn tương tác
- [ ] Đồng bộ chi phí và phần thưởng với ItemDatabase

## Level 1

- [x] Thay map cải tiến cho map Level 1 hiện tại
- [x] Mở rộng kích thước map
- [x] Import Player vào map
- [x] Thêm nền cho map
- [x] Thêm collider cho object trang trí
- [x] Thay các thanh xanh bằng lối đi đá
- [ ] Đặt quái theo từng khu vực
- [ ] Thêm checkpoint
- [ ] Thêm cửa và khóa
- [ ] Thêm mini boss hoặc boss cuối màn
- [ ] Thêm phần thưởng hoàn thành màn

## UI Gameplay

- [ ] Hoàn thiện Inventory panel (đã làm và kiểm tra tại Gameplay; cần xác nhận trong dungeon)
- [ ] Hoàn thiện Equipment panel (đã nối trang bị/tháo và kéo thả; cần kiểm tra UI trong Unity)
- [ ] Hoàn thiện Consumable quick bar (đã nối 4 ô bên phải; cần kiểm tra UI trong Unity)
- [ ] Hiển thị quest/objective
- [ ] Hiển thị thông báo item, EXP và level up
- [ ] Hiển thị trạng thái tương tác với bia và cửa

## Lưu dữ liệu

- [x] Lưu Inventory (tự động; cần kiểm thử trong Unity)
- [x] Lưu Equipment và các ô vật phẩm nhanh
- [x] Lưu Level và EXP
- [x] Lưu HP và Mana
- [ ] Lưu trạng thái cửa, bia và checkpoint
- [ ] Tạo nút Save/Load trong game

## Cân bằng và kiểm thử

- [ ] Cân bằng sát thương và máu quái
- [ ] Cân bằng chỉ số item
- [ ] Cân bằng giá mua/bán
- [ ] Kiểm thử vòng chơi Level 1 từ đầu đến cuối
- [ ] Kiểm thử chết và hồi sinh
- [ ] Kiểm thử Inventory đầy
- [ ] Kiểm thử Save/Load
- [ ] Xử lý toàn bộ lỗi Console còn lại

## Bước kế tiếp được đề xuất

- [ ] **Kiểm thử Save/Load trong Unity: sảnh → hầm ngục → sảnh và mở lại game**

