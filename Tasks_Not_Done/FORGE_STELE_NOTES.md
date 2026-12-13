# Ghi chú Hệ thống Bia Lò Rèn (`Service.Forge`)

## Cập nhật triển khai 13/12/2026

- [x] `CraftingRecipeCatalog.IsUnlocked` kiểm tra cấp nhân vật theo `max(recipe.requiredLevel, ItemData.RequiredLevel)` ngay trong giao dịch; công thức khóa không trừ tiền/nguyên liệu. Có trường `requiredDungeonClear` cho công thức cần mốc dungeon (chưa áp đặt lên công thức hiện tại).
- [x] Bổ sung sáu công thức phụ kiện I136–I141; tổng 28 công thức. Cấp 6/12/18/20/24/28, dùng nguyên liệu mùa I142–I149 và đồng bộ nguồn Excel.
- [x] Âm thanh riêng và flash Canvas khi chế tạo/cường hóa/sửa chữa thành công; thất bại không phát hiệu ứng thành công.
- [x] Kiểm tra tự động chuỗi mòn giáp → sửa giảm max → cường hóa hồi max và tuần tự serialize/restore.
- [ ] Nghiệm thu cảm giác UI bằng người chơi, cân bằng kinh tế dài hạn và bản vẽ rơi từ boss.
- [x] Giáp/mũ ở độ bền 0 không cộng chỉ số; cho phép sửa lại để khôi phục. Vũ khí giữ luật hủy khi hỏng hiện có.
- [ ] Phân tách/tái chế vẫn là đề xuất tùy chọn, chưa có quy tắc sản phẩm.

Công thức khóa vẫn có trong danh sách để xem nguyên liệu; phần trạng thái nêu cấp cần đạt và nút chế tạo bị vô hiệu hóa. Không thay bố cục Canvas đã chỉnh tay. Xem báo cáo `Artifacts/TaskCompletion/validation.json`.

---

> **Trạng thái:** Tạm dừng phát triển (đã hoàn thiện phần lõi, biên dịch sạch 0 lỗi trong Unity — sẽ tiếp tục bổ sung & tinh chỉnh về sau).

---

## 1. Giao diện (UI) Bia Lò Rèn (`Service.Forge`)
Quản lý trong `Assets/Game/Scripts/UI/SteleServicePopupUI.cs` & `Assets/Game/Editor/SteleServicePopupUIEditor.cs`:
- **Toàn bộ nút & thành phần đã được bake thành Canvas UI thực trong Scene (`Popup Canvas - Forge/Popup Frame/Popup Body`)** để dễ kéo thả, căn chỉnh trực tiếp trong Scene View/Inspector mà không bị script ghi đè `RectTransform` hay `fontSize` lúc runtime:
  - `Forge Tabs`: `Tab 0` (`CHẾ TẠO`), `Tab 1` (`CƯỜNG HÓA`), `Tab 2` (`SỬA CHỮA`).
  - `Forge Inventory`: `Inventory Heading`, `Forge Filters` (`Filter 0..3`: `TẤT CẢ`, `VŨ KHÍ`, `GIÁP`, `THUỐC`), `Weapon Row 0..4`, `Item Pages` (`Previous`, `Page Label`, `Next`).
  - `Forge Details`: `Empty Selected Item`, `Selected Weapon Name`, `Upgrade From`, `Upgrade Arrow`, `Upgrade To`, `Forge Quantity Bar` (`Qty Title`, `Qty Minus`, `Qty Value`, `Qty Plus`, `Qty Max`), `Stats Card`, `Materials Card/Materials List` (`Mat Row 0..3`), `Status`, `Action`.
  - Có nút **`Sync Editable Forge Canvas (Add Tabs/Filters/Buttons)`** trong Custom Inspector của `SteleServicePopupUI`.
- **Chế độ hiển thị danh sách bên trái:**
  - **Tab `CHẾ TẠO`:** Hiện toàn bộ 22 công thức đã mở khóa (hiện tại để mở toàn bộ trong giai đoạn phát triển), kèm bộ lọc 4 nhóm và thanh chọn số lượng `×N` / `MAX`.
  - **Tab `CƯỜNG HÓA` & `SỬA CHỮA`:** Chỉ liệt kê trang bị/vũ khí người chơi **đang sở hữu** (ưu tiên đồ đang mặc ở đầu danh sách, sau đó đến đồ trong túi).
- **Giữ nguyên mục đang chọn (`selectedForgeKey`):** Không bị nhảy selection sau mỗi thao tác.

---

## 2. Hệ thống Phân biệt Ô Icon dùng chung (`ItemSlotBadgeHelper.cs`)
Quản lý trong `Assets/Game/Scripts/Inventory/ItemSlotBadgeHelper.cs`, tích hợp đồng bộ vào **Túi đồ** (`InventoryPanelUI`), **Trang bị** (`EquipmentPanelUI`, `CharacterEquipmentPanelUI`), **Bia Lò Rèn** và **Bia Giao Thương** (`SteleServicePopupUI`):
- **Viền trên theo độ hiếm (`ItemRarity`):** Xám (`Common`), Xanh lá (`Uncommon`), Xanh lam (`Rare`), Tím (`Epic`), Vàng cam (`Legendary`), Đỏ hồng (`Mythic`).
- **Ký hiệu góc trên-trái (chữ cái đầu tiếng Anh chuẩn ASCII, không lỗi font):**
  - **`B`** (*Broken* — đỏ): Trang bị đã hỏng (`0/max`), kèm phủ đỏ mờ lên ô.
  - **`E`** (*Equipped* — vàng kim): Trang bị đang mặc.
  - **`O`** (*Owned* — xanh lá): Vật phẩm đã sở hữu khi xem ở Tab Chế tạo / Mua sắm.
- **Ký hiệu góc trên-phải:** Cấp cường hóa **`+1`…`+5`** (vàng kim ở `+1..+3`, cam rực ở `+4..+5`).
- **Thanh đáy độ bền (Durability Bar):** Xanh (`> 50%`), Vàng (`20–50%`), Đỏ (`< 20%`).
- **Phân biệt xem công thức / hàng mới (`isCatalogPreview = true`):**
  - Ở Tab `CHẾ TẠO` (và `MUA` / `TRAO ĐỔI`), vũ khí/trang bị luôn hiện độ bền **đầy 100% (xanh)**, không hiện độ bền mòn hay `+N` / `E` của món người chơi đang mặc.
- **Chi tiết vật phẩm tiêu thụ & trang bị (`InventoryPanelUI.cs`):**
  - **Vật phẩm tiêu thụ:** Hiển thị `Số lần sử dụng còn lại: N lần`, hiệu ứng, thời lượng hiệu lực và hồi chiêu.
  - **Vũ khí / Trang bị:** Hiển thị màu theo độ hiếm + `+cấp`, tách rõ `(+gốc, +cường hóa)`, và độ bền `cur/effMax [gốc X] (%)`.

---

## 3. Logic Chế tạo, Cường hóa & Sửa chữa giảm Độ bền tối đa

### Chế tạo (`Assets/Game/Scripts/Inventory/CraftingRecipeCatalog.cs`)
- Giữ nguyên 22 công thức trong `Assets/Game/Resources/CraftingRecipes.json`.
- Hỗ trợ chế tạo nhiều lần `times` (`GetMaxCraftable`, `CanCraft`, `TryCraft`).
- Dùng `PlayerInventory.Gold` / `TrySpendGold` / `AddGold` an toàn khi rollback lúc túi đầy.
- Gửi sự kiện nhiệm vụ `craft:any`.

### Cường hóa (`+0` → `+5`, tỷ lệ thành công 100%) — `Assets/Game/Scripts/Inventory/ForgeEnhancementCatalog.cs`
- Hệ số tăng chỉ số chính theo cấp: `+1: +12%`, `+2: +25%`, `+3: +40%`, `+4: +60%`, `+5: +85%` (tối thiểu `+level` cho chỉ số nguyên > 0).
- Dùng nguyên liệu hiện có (`I101`–`I106`) + Vàng tăng dần theo bậc hiếm và cấp.
- Tự động cộng vào `PlayerEquipment` (`AttackBonus`, `DefenseBonus`, `HPBonus`, `ManaBonus`, `MagicPowerBonus`, `MagicDefenseBonus`) → cập nhật realtime sang `PlayerStats` & HUD.
- **Rèn lại khi cường hóa:** Khi nâng cấp lên cấp mới, tự động hồi phục giới hạn độ bền tối đa về **100% gốc** (`RestoreFullMaxDurability`).
- Gửi sự kiện nhiệm vụ `enhance:any`.

### Sửa chữa & Giảm Độ bền tối đa (`MaxDurability` Degradation)
- Áp dụng cho cả **Vũ khí**, **Giáp** và **Mũ** (mọi trang bị có `Durability > 0`).
- **Mòn độ bền thực tế & vỡ vũ khí:**
  - Vũ khí mòn khi tấn công (`ConsumeWeaponDurability`); khi độ bền về **`0`** vũ khí sẽ **tự biến mất hoàn toàn** (xóa khỏi ô trang bị/túi và reset dữ liệu độ bền/cường hóa của `ItemId` đó).
  - Chỉ trang bị có độ bền **`>= 1`** mới được tính là còn tồn tại và hiển thị để sửa chữa tại Bia Lò Rèn.
  - Giáp & Mũ mòn khi nhận sát thương (`PlayerHealth.TakeDamage` → `PlayerEquipment.ConsumeArmorDurability(1)`).
- **Hao hụt độ bền tối đa mỗi lần sửa (`ForgeEnhancementCatalog.GetRepairPreview`):**
  - Mức giảm trần theo độ hiếm: `Common -12.5%`, `Uncommon -10%`, `Rare -8%`, `Epic -6%`, `Legendary/Mythic -4%`.
  - Tỷ lệ theo lượng mòn thực tế (`missing * 0.5f`, kẹp trong `[1, capLoss]`): VD `60/80` sửa thành `70/70 (-10 tối đa)`, còn `76/80` chỉ giảm nhẹ thành `78/78 (-2 tối đa)`.
  - Mỗi cấp cường hóa (`+1..+5`) giảm **10%** lượng hao hụt tối đa (ở `+5` giảm 50%).
  - Ngưỡng sàn an toàn: không tụt dưới **25% độ bền gốc** (tối thiểu `10`).

### Lưu dữ liệu (`Assets/Game/Scripts/Player/PlayerSaveAgent.cs`)
- Lưu & khôi phục cả `enhancements` (`List<SavedItemEnhancement>`) và `durabilities` (`List<SavedItemDurability>` gồm `current` và `max`), tương thích ngược 100% với file save v1 cũ.

---

## 4. Hạng mục tạm dừng — Kế hoạch tiếp tục về sau
- [x] **Ràng buộc mở khóa công thức chế tạo (cập nhật theo mục đầu tài liệu):** 28 công thức kiểm tra cấp nhân vật; có trường mốc dungeon, chưa có hệ bản vẽ rơi từ boss.
- [x] **Công thức chế tạo phụ kiện (`I136`–`I141`, đã bổ sung):** Bổ sung vào `CraftingRecipes.json` khi cân bằng xong trang bị giữa/cuối game.
- [ ] **Kiểm thử Play Mode tổng thể & cân chỉnh layout trong Scene `Gameplay`:** Chỉnh vị trí/cỡ chữ các nút trong `Popup Canvas - Forge` cho vừa mắt và test đủ vòng lặp: nhận sát thương mòn giáp → sửa chữa giảm max → cường hóa hồi max → chuyển scene & Save/Load.
- [x] **Phản hồi âm thanh & hiệu ứng (SFX/VFX):** Cue tổng hợp và hiệu ứng lóe sáng khi chế tạo / cường hóa / sửa chữa thành công; âm thanh mỹ thuật cuối vẫn cần sản xuất.
- [x] **Giáp/Mũ hỏng:** `0/max` không cộng chỉ số; sửa lại để phục hồi.
- [ ] **Mở rộng (tùy chọn):** Tab Phân tách / Tái chế (Salvage), cần quy tắc đầu vào/đầu ra.
