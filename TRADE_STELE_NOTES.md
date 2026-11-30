# Ghi chú Hệ thống Bia Giao Thương & Tiền tệ (Vàng)

> **Trạng thái:** Đã hoàn thiện và xác nhận hoạt động ổn định trong Unity Play Mode.

---

## 1. Hệ thống Tiền tệ (Vàng — `I017`)
- **Nguồn dữ liệu:** Sử dụng vật phẩm `I017_Vàng` (`Category = Currency`, `MaxStack = 999999`) trong `ItemDatabase` làm nguồn dữ liệu duy nhất.
- **Ví Vàng tập trung** (`Assets/Game/Scripts/Inventory/PlayerInventory.cs`):
  - `PlayerInventory.GoldItemId = "I017"`
  - `Gold`: Đọc tổng số vàng hiện có.
  - `AddGold(int)`: Cộng trực tiếp vào stack vàng (không bị chặn khi túi đồ đầy ô).
  - `TrySpendGold(int)`: Kiểm tra đủ vàng và trừ.
  - `UsedItemSlots`: Đếm số ô túi đồ đang dùng (loại trừ tiền tệ).
  - `startingGold = 150`: Tự cấp 150 Vàng khởi đầu cho nhân vật mới.
- **Ẩn khỏi lưới túi đồ** (`Assets/Game/Scripts/Inventory/InventoryPanelUI.cs`):
  - Lọc bỏ `ItemCategory.Currency` khỏi lưới ô túi đồ thông thường để Vàng không chiếm ô và không bị bán nhầm.
- **Hiển thị đặc trưng trên Avatar HUD** (`Assets/Game/Scripts/UI/HubPlayerStatsUI.cs`):
  - Tạo `Runtime Gold Badge` gắn ngay phía dưới khung **Avatar (`Player Portrait`)** trong `HUD - Player`.
  - Gồm khung tối viền vàng kim, icon đồng xu từ `I017.Icon` và số lượng vàng định dạng `N0`, tự cập nhật realtime theo sự kiện `PlayerInventory.Changed`.

---

## 2. Giao diện (UI) Bia Giao Thương (`Service.Trade`)
Quản lý trong `Assets/Game/Scripts/UI/SteleServicePopupUI.cs`:
- **3 Tab chính:** `MUA` (mặc định khi mở), `BÁN`, `TRAO ĐỔI`.
- **Bên trái (`Player Inventory`):**
  - Bộ lọc 4 nhóm (`TẤT CẢ`, `TRANG BỊ`, `TIÊU HAO`, `NGUYÊN LIỆU`) — tự ẩn ở tab `TRAO ĐỔI`.
  - Lưới 12 ô/trang có phân trang (`‹ 1 / N ›`), hiện icon + số lượng.
- **Bên phải (`Trade Details`):**
  - **`Offered Item Card`:** Hiện icon, tên, mã/số lượng đang có + thanh chọn số lượng **`Trade Quantity Bar`** (`-` · `×N` · `+` · `MAX`).
  - **`Trade Requirements`:** 2 dòng có icon thật ở cả `Requirement Slot 0` và `Requirement Slot 1`:
    - **Tab MUA:** Ô 0 (icon Vàng) = `Tổng Vàng cần` | Ô 1 (icon vật phẩm) = `Đang có trong túi`.
    - **Tab BÁN:** Ô 0 (icon Vàng) = `Vàng nhận được` | Ô 1 (icon vật phẩm) = `Đang có trong túi`.
    - **Tab TRAO ĐỔI:** Ô 0 (icon nguyên liệu cần đổi) = `Tên nguyên liệu (đang có / cần)` | Ô 1 (icon Vàng) = `Phí Vàng yêu cầu` (`Miễn phí` hoặc số Vàng cần).
  - **`Trade Status`:** Hiển thị trạng thái đủ/thiếu Vàng, thiếu nguyên liệu, túi đầy hoặc xác nhận giao dịch thành công.
  - **`Primary Action`:** Nút hành động tự cập nhật theo tab & số lượng (`MUA (×N)`, `BÁN (×N)`, `TRAO ĐỔI (×N)`), tự khóa khi chưa đủ điều kiện.

---

## 3. Logic Giao dịch & Trải nghiệm người dùng
- **Giữ nguyên vật phẩm đang chọn (`selectedTradeKey`):** Khi bấm Mua / Bán / Trao đổi, UI không bị nhảy về ô đầu tiên (chỉ chuyển khi người chơi tự click ô khác hoặc bán hết sạch món đó).
- **Tab MUA (`tab == 0`):**
  - Nguồn hàng: toàn bộ vật phẩm trong `ItemDatabase` thỏa `RuntimeEnabled && !IsLegacy && IsTradable && Category != Currency && BuyPrice > 0`.
  - Kiểm tra đủ `BuyPrice * qty` Vàng → `TrySpendGold` → `AddItem(item, qty)` (tự hoàn vàng nếu túi đầy).
- **Tab BÁN (`tab == 1`):**
  - Nguồn hàng: các vật phẩm trong `PlayerInventory.Stacks` có `Category != Currency && SellPrice > 0`.
  - Trừ `sellQty` khỏi túi → cộng `SellPrice * sellQty` Vàng vào ví.
- **Tab TRAO ĐỔI (`tab == 2`):**
  - Dữ liệu từ `Assets/Game/Resources/TradeExchanges.json` đọc qua `Assets/Game/Scripts/Inventory/TradeExchangeCatalog.cs`.
  - Gồm **8 gói trao đổi Thương nhân** (có hỗ trợ đổi nhiều lần `times` và phí giao dịch `goldFee`):
    1. `1× Thỏi bạc cổ (I013)` → `120 Vàng` (Miễn phí)
    2. `3× Linh Mộc (I101)` + `10 Vàng` → `1× Huyền Thạch (I102)`
    3. `3× Huyền Thạch (I102)` + `25 Vàng` → `1× Hắc Thiết (I104)`
    4. `3× Hắc Thiết (I104)` + `50 Vàng` → `1× Tinh Hồn Thạch (I106)`
    5. `3× Vân Tơ (I105)` + `15 Vàng` → `1× Thanh Đồng Cổ (I103)`
    6. `2× Huyết Thảo (I107)` + `5 Vàng` → `1× Bình Huyết Nguyên I (I127)`
    7. `2× Nguyệt Lộ Thảo (I108)` + `5 Vàng` → `1× Bình Nguyệt Hoa I (I130)`
    8. `2× Phong Diệp (I109)` + `5 Vàng` → `1× Bình Phong Hành I (I133)`

---

## 4. Bản đồ Liên kết giữa các Hệ thống
- **Bia Giao Thương ↔ `PlayerInventory`:** Đọc/ghi trực tiếp Vàng (`I017`) và vật phẩm.
- **Bia Giao Thương ↔ `HubPlayerStatsUI`:** Mọi giao dịch phát `PlayerInventory.Changed`, cập nhật ngay số Vàng trên Avatar HUD.
- **Bia Giao Thương ↔ `PlayerSaveAgent`:** Vàng (`I017`) và vật phẩm mua/bán/đổi được tự động lưu và khôi phục khi chuyển scene (`Gameplay ↔ Level01_Crypt`) hoặc khởi động lại game.
- **Bia Giao Thương ↔ `EnemyBrain`:** Quái và Boss trong hầm ngục rơi Vàng (`AddGold`) + nguyên liệu (`I101`–`I110`), tạo nguồn cung trực tiếp cho Tab `BÁN` và `TRAO ĐỔI`.
- **Bia Giao Thương ↔ Lò Rèn (`CraftingRecipes.json`):** Nguyên liệu mua/đổi từ Bia Giao Thương liên thông 100% với công thức chế tạo vũ khí, giáp, mũ và thuốc cấp cao ở Lò Rèn.
