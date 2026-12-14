<!-- Rà soát task: 13/12/2026 -->
> **Đã hoàn thành phạm vi chức năng hiện tại.** Đã đối chiếu mã/dữ liệu trong D:/projects/DungeonMerchant và báo cáo kiểm thử có sẵn: Artifacts/TaskCompletion/validation.json (117 kiểm tra đạt), outdoor-playmode.json (67 kiểm tra đạt). Lần rà soát này không chạy lại Play Mode. Các ghi chú cũ bên dưới là lịch sử; ưu tiên phần cập nhật 13/12/2026. Nghiệm thu cân bằng và âm thanh/mỹ thuật cuối tiếp tục được theo dõi trong Tasks_Not_Done/ROADMAP_CHECKLIST.md và STRATEGY_STELE_NOTES.md.

# Ghi chú Hệ thống Bia Nhiệm Vụ (`Service.Quest`)

## Cập nhật triển khai 13/12/2026

Danh mục hiện có **21 nhiệm vụ**, bổ sung tám mục so với ghi chú lịch sử 13 nhiệm vụ bên dưới:

- `main_05_crypt_liberation`: hoàn thành Hầm Mộ, sau main_04; 120 EXP, 180 vàng, 2 I106. Nhận biết cờ clear đã lưu.
- `side_crypt_hunt`: hạ 10 quái thực trong scene Level01_Crypt sau khi nhận nhiệm vụ; 60 EXP, 75 vàng, 2 I127. EnemyBrain phát `kill:crypt` cùng giao dịch chết có sẵn.
- `side_four_seasons`: khám phá Xuân/Hạ/Thu/Đông theo thứ tự tùy chọn; 70 EXP, 90 vàng, 3 I101. Vùng khám phá trước khi nhận nhiệm vụ vẫn được tính.
- `bounty_seasonal_gathering`: sau nhiệm vụ khám phá, giao 4 I107 + 3 I102, lặp lại; 30 EXP, 65 vàng. Dùng collect/consumeOnClaim hiện có.
- `bounty_outdoor_spring/summer/autumn/winter`: bốn bounty lặp lại sau khám phá; mỗi nhiệm vụ hạ 6 quái và 1 tinh anh đúng vùng, nhận 60 EXP/80 vàng. Minimap đánh dấu camp của vùng đang theo dõi.

`SeasonalDiscoveryProgress` lưu `discoveredRegions` qua PlayerSaveAgent, chấp nhận save v1 không có trường mới. Thu thập ngoài trời chỉ tiêu hao node sau khi inventory nhận đủ, túi đầy giữ nguyên node. Forage cũ ánh xạ sang ItemData hiện có; tám nguyên liệu mùa mới I142–I149 nhận qua quái ngoài trời.

---

> **Trạng thái:** 13 nhiệm vụ hiện có. Nội dung quái và các nhiệm vụ tiêu diệt quái ở Hầm Mộ đã được gỡ; phần kịch bản quái sẽ được bổ sung lại sau.

---

## 1. Cốt Truyện & Cơ Cấu 13 Nhiệm Vụ (`Assets/Game/Resources/QuestDefinitions.json`)

Bối cảnh thống nhất với file [Dungeon_Merchant_Items_Complete.xlsx](file:///d:/Game/DungeonMerchant/Assets/Game/Data/Items/Dungeon_Merchant_Items_Complete.xlsx): sau một biến cố/cuộc tấn công bất ngờ, nhân vật chính bị cuốn lạc vào **Sảnh Cây Cổ Thụ** (`D00`) và phải dùng 7 Bia Tương Tác rèn luyện, lần lượt vượt qua 5 Hầm Ngục để phá ấn **Cổng Hồi Hương** trở về quê hương.

### Tab 0 — `CHÍNH TUYẾN` (`Main`, 4 chương mở khóa tuần tự)
1. **`main_01_sanctuary_awakening` — THỨC TỈNH NƠI LẠC LỐI:** Kích hoạt **Bia Hồi Hương** (`memorial:any`, 1/1) → `+25 EXP`, `+50 Vàng`, `2× Bình Huyết Nguyên I (I127)`.
2. **`main_02_merchant_guild` — CHUẨN BỊ HÀNH TRANG:** Giao dịch tại **Bia Giao Thương** (`trade:any`, 1/1) + Chế tạo 1 vật phẩm tại **Bia Lò Rèn** (`craft:any`, 1/1) → `+40 EXP`, `+80 Vàng`, `3× Linh Mộc (I101)`.
3. **`main_03_arts_of_war` — TINH THÔNG VÕ PHÁP:** Thăm **Bia Chiến Lược** (`service:Combat`) + **Bia Phù Thủy** (`service:Magic`) + Phân bổ điểm chỉ số hoặc học/nâng kỹ năng (`growth:any`) → `+50 EXP`, `+100 Vàng`, `2× Huyền Thạch (I102)`.
4. **`main_04_crypt_expedition` — BƯỚC VÀO HẦM MỘ VONG HỒN:** Vào `Level01_Crypt` qua **Cổng Dịch Chuyển** (`scene:Level01_Crypt`) → `+80 EXP`, `+120 Vàng`, `2× Bình Huyết Nguyên II (I128)`.

### Tab 1 — `NHIỆM VỤ PHỤ` (`Side`, 7 nhiệm vụ chuyên sâu từng hệ thống)
- **`side_forge_enhance`** (*Tôi Luyện Thần Binh*): Cường hóa 1 trang bị (`enhance:any`).
- **`side_forge_repair`** (*Bảo Dưỡng Chiến Giáp*): Sửa chữa 1 trang bị bị mòn (`repair:any`).
- **`side_trade_barter`** (*Nghệ Thuật Trao Đổi*): Đổi 1 gói tại tab `TRAO ĐỔI` (`trade:exchange`).
- **`side_magic_mastery`** (*Bí Thuật Phù Thủy*): Học/nâng cấp 1 phép (`spell:magic_progress`) + Thi triển kỹ năng 5 lần (`combat:cast_skill`).
- **`side_combat_tactics`** (*Sáu Nhánh Chiến Lược*): Phân bổ 3 điểm chỉ số trên Lưới Mạng Nhện (`stat:allocate`, 0/3).
- **`side_alchemist_brew`** (*Dược Sư Sinh Tồn*): Chế tạo 2 bình thuốc (`craft:consumable`, 0/2) + Dùng 1 vật phẩm tiêu hao (`consumable:use`).
- **`side_herb_delivery`** (*Đơn Hàng Dược Thảo*): Thu thập & giao nộp `3× Huyết Thảo (I107)` + `2× Nguyệt Lộ Thảo (I108)` (`consumeOnClaim = true`).

### Tab 2 — `SĂN THƯỞNG` (`Bounty`, 2 nhiệm vụ lặp lại `repeatable = true`)
- **`bounty_ore_supply`** (*Cung Ứng Khoáng Thạch*): Giao nộp `3× Linh Mộc (I101)` + `2× Huyền Thạch (I102)`.
- **`bounty_merchant_flow`** (*Luân Chuyển Chiến Lợi Phẩm*): Bán 3 vật phẩm tại Bia Giao Thương (`trade:sell`, 0/3).

---

## 2. Bản Đồ Sự Kiện (`NotifyEvent`) Liên Kết Toàn Game

| Hệ thống | File nguồn | Sự kiện phát ra |
|---|---|---|
| Mở các Bia Sảnh | `SteleServicePopupUI.cs` | `service:Combat`, `service:Magic`, `service:Forge`, `service:Trade`, `service:Memorial`, `service:Quest` |
| Bia Hồi Hương | `SteleServicePopupUI.cs` | `memorial:restore`, `memorial:blessing`, `memorial:any` |
| Bia Giao Thương | `SteleServicePopupUI.cs` | `trade:buy`, `trade:sell`, `trade:exchange`, `trade:any` (kèm số lượng) |
| Bia Lò Rèn | `CraftingRecipeCatalog.cs`, `ForgeEnhancementCatalog.cs` | `craft:any`, `craft:weapon`, `craft:armor`, `craft:consumable`, `craft:<itemId>`, `enhance:any`, `repair:any` |
| Bia Phù Thủy & Chiến Lược | `PlayerSpellbook.cs`, `SteleServicePopupUI.cs` | `spell:learn`, `spell:upgrade`, `spell:magic_progress`, `skill:physical_progress`, `stat:allocate`, `growth:any` |
| Cổng Dịch Chuyển & Hầm Ngục | `WorldMapScreen.cs`, `PlayerQuestLog.cs`, `DungeonOverlayUI.cs` | `service:WorldMap`, `scene:<sceneName>`, `dungeon:clear:<id>`, `dungeon:clear:any` |
| Chiến đấu & Tiêu hao | `EnemyBrain.cs` (khung dùng lại), `PlayerSkillBarUI.cs`, `PlayerConsumableUse.cs` | Sự kiện hạ quái chỉ phát khi có prefab quái được dựng lại; `combat:cast_skill`, `consumable:use` vẫn hoạt động |
| Đồng bộ Realtime | `PlayerQuestLog.cs` | `collect:<itemId>` (đồng bộ theo `PlayerInventory.Changed`), `level:<N>` (đồng bộ theo `PlayerStats.Changed`) |

---

## 3. Giao Diện (`Popup Canvas - Quest`), HUD & Save/Load

- **UI Bia Nhiệm Vụ (`SteleServicePopupUI.cs` & `SteleServicePopupUIEditor.cs`):**
  - 3 Tab (`CHÍNH TUYẾN`, `NHIỆM VỤ PHỤ`, `SĂN THƯỞNG`) có chỉ báo `(N!)` khi có nhiệm vụ chờ nhận thưởng.
  - Danh sách 5 dòng/trang có phân trang (`‹ 1 / N ›`), tự sắp xếp ưu tiên (`NHẬN THƯỞNG` → `ĐANG LÀM` → `MỚI` → `KHÓA` → `XONG`), giữ nguyên `selectedQuestId`.
  - Chi tiết hiển thị địa điểm (`Quest Meta`), mô tả, từng dòng mục tiêu có dấu `✓`/`•` + tiến độ `(cur/target)`, khay phần thưởng gồm **EXP + Vàng + 2 ô vật phẩm có icon thật & `UIHoverTooltip`**, nút chính (`Accept Action`) và nút ghim theo dõi (`Track Action`).
  - Có nút **`Sync Editable Quest Canvas (3 Tabs, Pagination & Rewards)`** trong Custom Inspector của `SteleServicePopupUI` để bake thành Canvas tĩnh chỉnh sửa trực tiếp trong Scene View.
- **HUD Tracker:** `HubPlayerStatsUI` & `DungeonHUDController` tự hiển thị nhiệm vụ đang ghim kèm tiến độ từng mục tiêu `(cur/target)` hoặc nhắc quay về Bia Nhiệm Vụ nhận thưởng.
- **Save/Load (`PlayerSaveAgent.cs`):** Lưu `quests` (`id`, `state`, `objectiveProgress[]`, `completedCount`) và `trackedQuestId`, tương thích ngược 100% với file save cũ (an toàn bỏ qua các ID nhiệm vụ prototype cũ).
