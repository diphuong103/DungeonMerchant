# Ghi chú Hệ thống Bia Chiến Lược (`Service.Combat`)

## Cập nhật triển khai 13/12/2026

Mục 5 bên dưới là ghi chú lịch sử, không còn phản ánh cấu hình hiện tại:

- [x] `bypassSkillWeaponRequirementsForTest` mặc định false; giữ kiểm tra loại/bậc vũ khí.
- [x] Dữ liệu chỉ mở sẵn bốn phép khởi đầu; võ kỹ học được mở qua giao dịch. Hai chiêu `sword_dash`/`bow_backstep` vẫn là weaponDefault dùng chuột phải, không cần học.
- [x] SFX riêng theo ID cho 16 chiêu, phát tại release; học/nâng cấp có âm thanh và flash riêng.
- [x] Kéo võ kỹ đã học từ danh sách vào HUD Q/E/R/T; dùng chung quy tắc trang bị/hoán đổi của PlayerSpellbook.
- [ ] Timing/animation nhiều hướng, cân bằng sát thương/tài nguyên và chất lượng âm thanh cuối vẫn cần nghiệm thu bằng lượt chơi thật.

Không đồng nhất test combat tự động với nghiệm thu cân bằng. Xem `Artifacts/TaskCompletion` và kết quả hồi quy `Artifacts/Level01Validation/combat-persistence.json`.

---

> **Trạng thái:** Tạm dừng phát triển — đã hoàn thiện đầy đủ phần lõi 2 tab (Tab 1: Võ Kỹ Kiếm & Cung + Tab 2: Bảng Chỉ Số Lưới Mạng Nhện 6 góc), bộ 8 icon võ kỹ, 42 sprite sheet animation (252 frames) cho cả 16 phép & võ kỹ, Canvas tĩnh chỉnh sửa được trong Scene và biên dịch sạch 0 lỗi. Các chiêu thức hiện ở mức tạm chấp nhận được và sẽ tiếp tục tinh chỉnh/nâng cấp về sau.

---

## 1. Tab 1 — Danh mục 8 Võ Kỹ Kiếm & Cung (`SpellDefinitions.json` & `SpellCatalog.cs`)

Tách biệt hoàn toàn với Bia Phù Thủy thông qua `category = "Physical"` (`SpellCatalog.PhysicalSpells` vs `SpellCatalog.MagicSpells`), có bộ lọc **`TẤT CẢ` / `KIẾM` / `CUNG`**, hỗ trợ nâng cấp **Cấp 1 → Cấp 5**, và yêu cầu đúng loại vũ khí + bậc vũ khí tối thiểu (`minWeaponRarity`: `0` Linh Mộc+, `1` Huyền Thạch+, `2` Hắc Thiết+, `3` Chỉ Hồn Tinh).

### 4 Chiêu Đặc Biệt Của KIẾM (`weaponRequirement = "Sword"`)
1. **Nguyệt Trảm (`sword_cleave`)** — *Kiếm Bậc 1+ (`SwordArcSlash`)*: Chém vòng cung rộng phía trước, gây sát thương vật lý mạnh và đẩy lùi.
2. **Lưu Ảnh Đột Kích (`sword_dash`)** — *Kiếm Bậc 2+ (`SwordDashStrike`)*: Lao lướt chớp nhoáng kèm vệt lướt & 3 tàn ảnh, chém xuyên tất cả kẻ địch trên đường đi.
3. **Cuồng Phong Kiếm Vũ (`sword_whirlwind`)** — *Kiếm Bậc 3+ (`SwordWhirlwind`)*: Xoay 360° chém liên hoàn 3–4 nhịp quanh bản thân.
4. **Đoạn Hồn Nguyệt Nha (`sword_soul_wave`)** — *Chỉ Kiếm Bậc 4 (`SwordWaveProjectile`)*: Phóng làn sóng kiếm khí trăng khuyết xuyên nhiều mục tiêu, cộng hưởng cả `Attack + MagicPower` và hồi HP.

### 4 Chiêu Đặc Biệt Của CUNG (`weaponRequirement = "Bow"`)
5. **Tán Hoa Tiễn (`bow_multishot`)** — *Cung Bậc 1+ (`BowFanVolley`)*: Bắn chùm 3 mũi tên hình quạt (lên 5 mũi từ Cấp 4).
6. **Ảnh Bộ Hồi Tiễn (`bow_backstep`)** — *Cung Bậc 2+ (`BowBackstepShot`)*: Bật nhảy lùi né đòn (để lại tàn ảnh + dấu gió) đồng thời bắn mũi tên uy lực đẩy lùi kẻ địch.
7. **Phá Không Xuyên Giáp (`bow_pierce`)** — *Cung Bậc 3+ (`BowPiercingShot`)*: Bắn mũi tên siêu tốc xuyên thủng hàng loạt kẻ địch, tạo vòng vỡ năng lượng khi trúng.
8. **Thiên Lạc Tinh Vũ (`bow_soul_rain`)** — *Chỉ Cung Bậc 4 (`BowArrowRain`)*: Bắn tên lên trời tạo vòng pháp trận tại vị trí con trỏ chuột, gọi mưa tên ánh sao cyan/tím rơi nhiều đợt.

- **Trang bị phím nhanh (`Combat Equip Bar`):** Dùng chung 4 ô `Q / E / R / T` với `PlayerSpellbook` và `PlayerSkillBarUI`, cho phép phối hợp tự do cả Phép thuật lẫn Võ kỹ.

---

## 2. Tab 2 — Phân Bổ Chỉ Số Lưới Mạng Nhện 6 Góc (`PlayerStats.cs` & `RadarChartGraphic.cs`)

- **Component đồ họa:** [RadarChartGraphic.cs](file:///d:/Game/DungeonMerchant/Assets/Game/Scripts/UI/RadarChartGraphic.cs) (`MaskableGraphic` vẽ trực tiếp trên uGUI):
  - 4 vòng lưới lục giác đồng tâm + 6 đường nan.
  - Đa giác hiện tại màu **xanh cyan** + đa giác xem trước màu **vàng kim** khi bấm `+`/`-`, có chuyển động nội suy mượt.
- **6 nhánh chỉ số (`PlayerStats.StatAxisCount = 6`, dùng `SkillPoints` khi lên cấp):**
  0. **TẤN CÔNG**: `+2 Attack` / điểm
  1. **CHÍ MẠNG**: `+1.5% CritRate`, `+5% CritDamage` / điểm
  2. **NHANH NHẸN**: `+0.04 AttackSpeed`, `+0.08 MoveSpeed`, `+4 MaxStamina` / điểm
  3. **SINH LỰC**: `+18 MaxHP` / điểm
  4. **PHÒNG THỦ**: `+2 Defense`, `+1 MagicDefense` / điểm
  5. **TINH THẦN**: `+2 MagicPower`, `+10 MaxMana` / điểm
- **Giao dịch & Lưu trữ:**
  - Nút **`XÁC NHẬN`** gọi `PlayerStats.TryCommitStatAllocations(...)`.
  - Nút **`TẨY ĐIỂM (50V)`** gọi `PlayerStats.TryResetStatAllocations(...)` hoàn trả toàn bộ điểm về `SkillPoints`.
  - Lưu mảng `statAllocations` (`int[6]`) trong [PlayerSaveAgent.cs](file:///d:/Game/DungeonMerchant/Assets/Game/Scripts/Player/PlayerSaveAgent.cs) (`player-save-v1.json`), tương thích ngược với file save cũ.

---

## 3. Assets & Hệ Thống Animation VFX

- **8 Icon Võ Kỹ:** `Assets/Game/Resources/SpellIcons/` (`sword_cleave.png`, `sword_dash.png`, `sword_whirlwind.png`, `sword_soul_wave.png`, `bow_multishot.png`, `bow_backstep.png`, `bow_pierce.png`, `bow_soul_rain.png`).
- **42 Sprite Sheet Animation (252 frames, `FilterMode.Point`, đã căn chỉnh PPU & pivot khớp Player):**
  - **18 Spell FX:** `Assets/Game/Resources/SpellFX/` (đấu nối cho đủ 8 phép ở Bia Phù Thủy).
  - **8 Character Skill Animations:** `Assets/Game/Resources/SkillFX/Character/` (`PPU = 132`, khớp `Player` `localScale = 2`).
  - **16 Skill FX:** `Assets/Game/Resources/SkillFX/FX/`.
- **Scripts cốt lõi:**
  - [SkillVfxLibrary.cs](file:///d:/Game/DungeonMerchant/Assets/Game/Scripts/Magic/SkillVfxLibrary.cs): Cache & spawn VFX One-Shot, 3-pha `Start → Loop → End` (bám theo nhân vật), và Ghost Afterimage.
  - [PlayerArrowProjectile.cs](file:///d:/Game/DungeonMerchant/Assets/Game/Scripts/Player/PlayerArrowProjectile.cs): Hỗ trợ chạy sprite animation khi bay và sinh VFX nổ/vỡ khi trúng mục tiêu.
  - [TopDownCharacterController.cs](file:///d:/Game/DungeonMerchant/Assets/Game/Scripts/Player/TopDownCharacterController.cs) & [PlayerSkillBarUI.cs](file:///d:/Game/DungeonMerchant/Assets/Game/Scripts/UI/PlayerSkillBarUI.cs): Thực thi đủ 16 chiêu + hỗ trợ chí mạng.

---

## 4. Giao Diện Canvas Tĩnh (`Gameplay.unity`)

- Đã bake thành Canvas thực có thể chỉnh sửa trực tiếp trong Hierarchy:
  - `UI - Rough Frame / Popup Canvas - Combat / Popup Frame / Popup Body / Combat Layout`
  - Gồm: `Combat Tabs`, `Skills Tab Content` (Tab 1) và `Radar Tab Content` (Tab 2).
- Có Context Menu **`Create Editable Combat Popup Canvas`** trên `SteleServicePopupUI` để tái tạo nhanh trên scene khác.

---

## 5. Lưu Ý Cấu Hình Tạm Để Test (Cần Khôi Phục Khi Hoàn Thiện)

> [!IMPORTANT]
> Hai thiết lập dưới đây là ghi chú test cũ, đã được xử lý theo phần cập nhật đầu tài liệu; không phải cấu hình hiện tại.
> 1. **`TopDownCharacterController.bypassSkillWeaponRequirementsForTest = true`** ([TopDownCharacterController.cs](file:///d:/Game/DungeonMerchant/Assets/Game/Scripts/Player/TopDownCharacterController.cs#L111)) → Bỏ tick / đổi về `false` để bật lại kiểm tra loại vũ khí & bậc vũ khí (Bậc 1–4).
> 2. **`"unlockedByDefault": true`** trên cả 16 chiêu trong [SpellDefinitions.json](file:///d:/Game/DungeonMerchant/Assets/Game/Resources/SpellDefinitions.json) → Đổi lại thành `false` cho 4 phép nâng cao + 8 võ kỹ để người chơi phải học bằng Vàng & Nguyên liệu.

---

## 6. Dự Kiến Phát Triển Tiếp Sau

- Tinh chỉnh thêm timing `hit_frame`, hitbox, góc xoay, khoảng cách lướt/nhảy lùi và độ mượt của animation từng chiêu Kiếm / Cung.
- Bổ sung hiệu ứng âm thanh (SFX) riêng cho từng võ kỹ và phép thuật.
- Cân bằng lại sát thương, tiêu hao Thể lực / Mana, thời gian hồi chiêu và chi phí học / nâng cấp.
- Tắt 2 cờ test ở mục 5 và kiểm thử luồng mở khóa tự nhiên từ Cấp 1 đến cuối game.
