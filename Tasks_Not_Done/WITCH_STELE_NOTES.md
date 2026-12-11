# Ghi chú Hệ thống Bia Phù Thủy (`Service.Magic`)

> **Trạng thái:** Tạm dừng phát triển (đã hoàn thiện phần lõi, bộ 8 icon pixel-art, thanh gán phím `Magic Equip Bar` dạng Canvas thực và biên dịch sạch 0 lỗi trong Unity — sẽ tiếp tục tinh chỉnh & nối thêm chiêu vật lý từ Bia Chiến Lược về sau).

---

## 1. Danh mục Phép Thuật (`Assets/Game/Resources/SpellDefinitions.json` & `SpellCatalog.cs`)
- **8 phép thuật hoàn chỉnh** (4 phép khởi đầu + 4 phép có thể học tại Bia Phù Thủy), hỗ trợ nâng cấp từ **Cấp 1 → Cấp 5**:
  1. **Hỏa Cầu (`fireball`)** — *Mở sẵn (ô `Q`)*: Phóng cầu lửa theo hướng ngắm; Cấp 3+ xuyên 2 mục tiêu, Cấp 5 xuyên 3 mục tiêu.
  2. **Băng Tiễn (`ice_shard`)** — *Mở sẵn (ô `E`)*: Bắn chùm tia băng hình quạt (3 tia → 5 tia từ Cấp 4).
  3. **Hộ Thân (`arcane_barrier`)** — *Mở sẵn (ô `R`)*: Hồi Sinh Lực theo `MagicPower` + buff Phòng Thủ tạm thời.
  4. **Sóng Chấn (`shockwave`)** — *Mở sẵn (ô `T`)*: Xung chấn diện rộng quanh người chơi, gây sát thương và đẩy lùi.
  5. **Hắc Tiễn (`shadow_bolt`)** — *Học từ Cấp 2 (`I102` + `I108` + Vàng)*: Mũi tên hắc ám tốc độ cao, xuyên nhiều mục tiêu.
  6. **Phong Thuật (`wind_haste`)** — *Học từ Cấp 2 (`I109` + `I105` + Vàng)*: Buff đồng thời Tấn Công, Tốc Chạy và Tỷ Lệ Chí Mạng.
  7. **Hỏa Bạo (`flame_nova`)** — *Học từ Cấp 3 (`I104` + `I107` + Vàng)*: Phóng vòng cầu lửa tỏa tròn mọi hướng (`8` → `12` tia theo cấp).
  8. **Tinh Hồn Trận (`soul_vortex`)** — *Học từ Cấp 4 (`I106` + `I108` + Vàng)*: Pháp trận diện rộng gây sát thương lớn và hấp thụ Sinh Lực (cộng thêm HP theo số địch trúng đòn).

---

## 2. Sách Phép Người Chơi (`Assets/Game/Scripts/Magic/PlayerSpellbook.cs`)
- Tự động gắn lên nhân vật trong `PlayerHealth.Awake()` (tương tự `PlayerQuestLog` & `PlayerSaveAgent`).
- Quản lý:
  - Danh sách phép đã học & cấp độ từng phép (`1..5`).
  - 4 ô kỹ năng trang bị (`Q`, `E`, `R`, `T`), tự động hoán đổi ô nếu gắn phép đang nằm ở ô khác.
  - Kiểm tra đầy đủ điều kiện: cấp nhân vật (`PlayerStats.Level`), 2 nguyên liệu trong `PlayerInventory` (`I101`–`I109`), và Vàng (`I017`), có rollback an toàn nếu trừ tài nguyên thất bại.
  - Phát sự kiện nhiệm vụ `spell:learn` / `spell:upgrade`.
- **Lưu & Tải (`PlayerSaveAgent.cs`):**
  - Lưu `spells` (`List<SavedSpellProgress>`) và `equippedSpells` (`string[4]`) trong `player-save-v1.json`, tương thích ngược 100% với file save cũ.

---

## 3. Giao diện Bia Phù Thủy (`SteleServicePopupUI.cs` — `Service.Magic`)
- Giữ nguyên cấu trúc Canvas đã bake trong Scene (`Popup Canvas - Magic/Popup Frame/Popup Body/Magic Layout`), không ghi đè layout gốc:
  - **Lưới trái (`Spell Grid`):** 12 ô/trang có phân trang thật, hiển thị thanh màu hệ phép, tên phép, huy hiệu cấp độ (`C1`..`C5` hoặc `KHÓA`) và huy hiệu phím đang gắn (`Q`/`E`/`R`/`T` màu vàng kim).
  - **Chi tiết phải (`Spell Details`):**
    - Hiện tên phép, cấp hiện tại/tối đa, mô tả, chỉ số so sánh `hiện tại → cấp tiếp theo`, Mana, Thể lực và Hồi chiêu.
    - Hiện 2 ô nguyên liệu có icon thật + `đang có / cần` (xanh/đỏ), ô yêu cầu cấp nhân vật `Lv.N`, và chi phí Vàng.
    - **Chưa học:** Nút `HỌC PHÉP` khả dụng khi đủ điều kiện; nút `NÂNG CẤP` khóa (`CHƯA HỌC`).
    - **Đã học:** Nút `NÂNG CẤP (CẤP N)` (hoặc `ĐÃ TỐI ĐA`) + thanh **`Gắn phím: [Q] [E] [R] [T]`** ngay bên dưới để đổi nhanh bộ kỹ năng mang vào hầm ngục.

---

## 4. Liên kết Chiến đấu (`PlayerSkillBarUI.cs` & `TopDownCharacterController.cs`)
- Thanh kỹ năng HUD (`HUD - Skills`) tự động đồng bộ tên phép, cấp độ (`+2`..`+5`), chi phí Mana/Thể lực, hồi chiêu và hiệu ứng chiến đấu của cả 8 phép theo `PlayerSpellbook`.
- `TopDownCharacterController.DealAreaSkillDamage` trả về số mục tiêu trúng đòn để `Tinh Hồn Trận` tính lượng Sinh Lực hấp thụ thực tế.

---

## 5. Kiến trúc dùng chung Thanh Chiêu Thức 4 ô (`Q / E / R / T`) & Kế hoạch mở rộng
- Thanh chiêu thức 4 ô (`HUD - Skills` + `PlayerSpellbook`) là **khay kỹ năng dùng chung toàn nhân vật**:
  - Người chơi có thể gắn tùy ý 4 chiêu bất kỳ vào `Q / E / R / T` (pha trộn tự do giữa **Phép Thuật** từ Bia Phù Thủy và **Chiêu Vật Lý / Vũ Khí** từ Bia Chiến Lược sau này).
  - `SpellDefinition.category` đã sẵn sàng phân loại `"Magic"` (Bia Phù Thủy) và `"Physical"` (Bia Chiến Lược — chiêu đặc biệt của Kiếm, Cung, v.v.).
- **Các hạng mục dự kiến tiếp tục sau khi hoàn thiện Bia Chiến Lược:**
  - [ ] Thêm nhóm chiêu vật lý (`category = "Physical"`) học từ Bia Chiến Lược và hiển thị lọc theo nguồn/loại chiêu.
  - [ ] Bổ sung hiệu ứng VFX/SFX riêng khi học phép, nâng cấp và tung từng chiêu.
  - [ ] Kéo-thả (Drag & Drop) trực tiếp chiêu vào thanh `HUD - Skills` (tùy chọn).
