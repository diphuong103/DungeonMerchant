# Báo cáo hoàn thiện Release-Ready: Dungeon Merchant

**Ngày:** 23/12/2026 · **Unity:** 6.3 LTS (`6000.3.25f1`) · **Nhánh:** `fix/audit-remediation` (chưa commit)
**Đầu vào:** `UNITY_PROJECT_AUDIT_REPORT.md` (P0 = 0, P1 = 6, P2 = 14, P3 = 13)
**Phạm vi:** chỉ hoàn thiện 2 hầm ngục `Level01_Crypt` và `level2_v2`. Không tạo scene cho `eye`, `demon`, `moon`. Không refactor kiến trúc lớn.

---

## 1. Bảng trạng thái hạng mục

### P1

| Mã | Hạng mục | Trạng thái | File đã sửa |
|---|---|---|---|
| P1-01 | Thuốc giải độc `I043`: `CleanseDebuff` xóa độc và miễn độc 15 giây; `TemporaryInvincibility` cho bất tử tạm thời | DONE | `Inventory/PlayerConsumableUse.cs`, `Player/PlayerHealth.cs`, `Enemies/DaCatPoisonEffect.cs`, `Levels/CryptLevelController.cs` |
| P1-02 | Đẩy lùi (`knockbackTimer`) cho player | DONE | `Player/TopDownCharacterController.cs`, `Player/PlayerHealth.cs` |
| P1-03 | Bất tử khi né (`IsDodging`) | DONE | `Player/PlayerHealth.cs`, `Player/TopDownCharacterController.cs` |
| P1-04 | Khóa `eye`/`demon`/`moon` với nhãn "SẮP RA MẮT", chặn bấm; sau `level2_v2` về Hub hoặc bản đồ suôn sẻ | DONE | `UI/WorldMapNode.cs`, `UI/WorldMapScreen.cs` |
| P1-05 | Tầm đánh cận chiến nhân theo `lossyScale.x / 2` | DONE | `Player/TopDownCharacterController.cs` (`ReachScale`) |
| P1-06 + P3-02 | Thanh EXP và Thể lực trên `Level2V2CombatHUD`; Canvas Scaler 1920×1080 | DONE | `UI/Level2V2CombatHUD.cs`, `Scenes/Gameplay/level2_v2.unity` |

### P2

| Mã | Hạng mục | Trạng thái | File đã sửa |
|---|---|---|---|
| P2-01 | Số sát thương bằng `FSFloatingText`, có kiểu riêng cho chí mạng | PARTIAL | Mới: `Combat/CombatFeedback.cs`. Sửa: `World/FourSeasons/FSForageable.cs`, `Enemies/EnemyBrain.cs`, `Player/PlayerHealth.cs`, `Player/TopDownCharacterController.cs`. Số sát thương hiện cho mọi đòn. Kiểu chí mạng (vàng, "N!", to hơn 1,45 lần) chỉ có ở đòn cận chiến; mũi tên và kỹ năng diện rộng luôn hiện kiểu thường. |
| P2-02 | `RequestShake(intensity, duration)` tôn trọng cài đặt rung; hit-stop 40–50 ms | DONE | `Core/DungeonCameraController.cs`, `Combat/CombatFeedback.cs`. Hit-stop 45 ms khi đánh trúng quái, 40 ms khi player trúng đòn. |
| P2-03 + P2-04 | VFX trúng đòn và VFX chết cho 12 quái Level 2; thanh máu cho quái thường | DONE | Mới: `Prefabs/Level02_DaCat/PF_L2_EnemyHitVfx.prefab`, `PF_L2_EnemyDeathVfx.prefab`. Sửa: `level2_v2.unity` (12 `EnemyBrain`, 11 thanh máu), `Enemies/EnemyHealthBar.cs`, `Enemies/EnemyBrain.cs` |
| P2-05 | Thống nhất phòng thủ: `dmg*100/(100+Def)`, tối thiểu 1 | DONE | Mới: `Combat/DamageMath.cs`. Sửa: `Player/PlayerStats.cs`, `Enemies/EnemyBrain.cs` |
| P2-06 | EXP quái thường ở Crypt từ 3 lên 15 (tier1 35, tier2 70, boss 200) | DONE | `Data/Levels/Level01Definition.asset`, `Editor/CryptLevelSetup.cs`, `Editor/CryptLevelValidation.cs` |
| P2-07 | `dark_cultist_mage` thành quái bắn đạn | DONE | Mới: `Prefabs/Level02_DaCat/PF_L2_CultistBolt.prefab`. Sửa: `level2_v2.unity` |
| P2-08 + P3-01 | Bỏ `Keyboard.current` ở `IntroScreen` và `Level2V2TreasureChest`; nhãn hotbar lấy theo phím đang gán | DONE | `UI/IntroScreen.cs`, `Levels/Level2V2TreasureChest.cs`, `UI/PlayerSkillBarUI.cs` |
| P2-09 | Mờ dần + `LoadSceneAsync` có thanh tiến độ giữa Hub và hầm ngục | DONE | Mới: `Core/SceneLoader.cs`. Đã thay `LoadScene` ở: `GameSessionFlow`, `CryptLevelController`, `Level2CheckpointRespawn`, `Level2NorthDungeonEntrance`, `DungeonOverlayUI`, `ToastUI`, `WorldMapProgress`, `WorldMapScreen`, `OutdoorCampController` |
| P2-10 | Menu Intro: EventSystem (`InputSystemUIInputModule`), Tiếp tục / Chơi mới (có xác nhận) / Cài đặt / Thoát game; điều khiển bằng chuột và bàn phím | DONE | `UI/IntroScreen.cs`, `UI/GameSettingsPanel.cs` (sự kiện `Closed`), `Scenes/Gameplay/Intro.unity` |
| P2-11 | Hiệu ứng lên cấp dùng chung mọi scene: VFX, âm thanh, thông báo | DONE | Mới: `Player/LevelUpFeedback.cs`. Sửa: `Player/PlayerHealth.cs` (tự gắn component) |

### P3

| Mã | Hạng mục | Trạng thái | File đã sửa |
|---|---|---|---|
| P3-06 | Xóa `Area01_EnemyTest` và `Level01_EnemyOverview` khỏi Crypt | DONE | `Scenes/Gameplay/Level01_Crypt.unity` |
| P3-10 | Sửa 4 cảnh báo API lỗi thời | DONE | `Editor/ImproveMapBuilder.cs`, `.../SwampKitSetup.cs`, `Editor/Level02DungeonSceneBuilder.cs`, `Editor/FourSeasons/OutdoorNavigationValidation.cs` |
| P3-12 | Đổi lambda `Died +=` thành handler có tên và hủy đăng ký | DONE | `World/FourSeasons/OutdoorCampController.cs` |
| P3-13 | Bỏ `CameraFollow` đang tắt trên Main Camera; xóa `Assets/Settings/InputSystem_Actions.inputactions` (đã kiểm tra không có tham chiếu) | DONE | `Scenes/Gameplay/Gameplay.unity`, file `.inputactions` đã xóa |
| — | Cập nhật `PROJECT_STATUS.md`: 84 vật phẩm, 2 hầm ngục hoàn chỉnh, 3 hầm "Sắp ra mắt" | DONE | `PROJECT_STATUS.md` |

### Hạng mục audit khác không thuộc yêu cầu lần này

Gồm P2-12, P2-13, P2-14 và các P3 còn lại: tách `SteleServicePopupUI`, namespace, `.asmdef`, Blend Tree, JSON sang ScriptableObject. Trạng thái **SKIPPED**: mục 0 của yêu cầu cấm làm ở bước này.

### Lỗi phát hiện và sửa thêm trong lúc test Play Mode

| Lỗi | Cách sửa | File |
|---|---|---|
| `PackMob_dark_cultist_mage` và `PackMob_shadow_bat` có `SortingGroup` order 0 và không được sắp xếp theo trục Y, nên mage bị nền đất che (vô hình nhưng vẫn bắn) | Thêm `CryptDepthSorting` cho 2 quái này giống các quái khác | `level2_v2.unity` |
| Chữ "Icon Mark" 1–4 còn sót trên icon kỹ năng ở level2_v2 và Hub, dễ nhầm với phím vật phẩm 1–4 | Ẩn lúc chạy | `UI/PlayerSkillBarUI.cs` |
| Nút CHIẾN ĐẤU của hầm đang khóa vẫn có chữ sáng, trông như bấm được | Làm mờ chữ khi nút bị khóa | `UI/WorldMapScreen.cs` |
| Bảng Cài đặt mở từ Intro có nút "Thoát" của trong game (gồm cả "Về màn hình chính") | Ẩn nút này khi mở từ Intro, vì Intro đã có THOÁT GAME | `UI/IntroScreen.cs` |
| Menu `Validate Level 01 Flow` và `Validate Boss Summon Cancellation` chép save thật, nên kết quả kiểm tra EXP phụ thuộc save trên máy | Hai menu luôn dùng save mới cấp 1 riêng. `Preview ... With Isolated Save` vẫn chép save thật. | `Editor/CryptLevelValidation.cs` |
| Validator của Crypt dừng ở bước 12 vì lần tải Hub giờ không đồng bộ | Gia hạn thời gian chờ khi `SceneLoader.IsLoading` | `Editor/CryptLevelValidation.cs` |
| Validator ngoài trời dùng thời gian hồi sinh cũ (75/300 giây) sau khi dữ liệu đổi sang 45/180 giây | Đọc `camp.respawnSeconds` thay vì số cố định | `World/FourSeasons/OutdoorValidationRunner.cs` |

---

## 2. Kết quả validation

Tất cả chạy lại sau các thay đổi cuối cùng, ngày 23/12/2026, từ 02:47 đến 03:27.

| Validator | Kết quả | Số kiểm tra |
|---|---|---|
| Validate All Databases | PASS | Items 84, Recipes 38, Trades 16, Quests 27, Spells 16, Levels 30, OutdoorEnemies 12; 0 lỗi, 0 cảnh báo |
| Validate Save System | PASS | 31 |
| Foundation: Validate Input Settings Audio (phần editor) | PASS | 164 |
| Validate Pending Task Implementation (TaskCompletion) | PASS | 154 |
| Player Animations: Validate Four Direction Locomotion | PASS | 154 (216 case playback, 432 case di chuyển) |
| Validate Outdoor Gameplay | PASS | 71 |
| Validate Outdoor Routes (navigation) | PASS | 31.329 ô đi được |
| Level 01 Flow (chạy từ menu) | PASS | 50 (27 quái, EXP 850, vàng 196) |
| Boss Summon Cancellation (chạy từ menu) | PASS | 38 (25 quái, EXP 820, vàng 192) |
| Level 01 Combat And Persistence | PASS | 403 (8 vũ khí, 16 kỹ năng) |
| Skills: Validate Presentation | PASS | 166 |
| **Tổng** | **11/11 PASS, 0 FAIL** | |

Các probe Play Mode và scene probe của Foundation chưa chạy lại: chúng cần cờ SessionState do runner khác đặt. Artifact của chúng vẫn là bản cũ.

**Console:** 0 lỗi compile, 0 cảnh báo CS, 0 lỗi hoặc cảnh báo runtime trong toàn bộ phiên Play Mode.

**Missing script / missing reference:** 0 ở cả 4 scene build (`Intro`, `Gameplay`, `Level01_Crypt`, `level2_v2`), 3 prefab mới và `GameSettings.prefab`.

---

## 3. Kết quả test Play Mode

Cách test: điều khiển bằng code trong Editor qua MCP (gọi hàm, bấm nút qua `onClick`, đặt vị trí), kèm ảnh chụp màn hình. Ảnh nằm ở `Library/ReleaseTestShots/`. **Không có test bằng bàn phím hoặc chuột thật.**

Save: save thật được sao lưu trước khi test, khôi phục sau test, và đã so sánh bằng `cmp` là trùng khớp từng byte. Crypt test bằng save cách ly cấp 1.

| Khu vực | Tính năng | Kết quả |
|---|---|---|
| Intro | Menu 4 nút, focus mặc định TIẾP TỤC, module `InputSystemUIInputModule` | PASS |
| Intro | Mở và đóng Cài đặt; focus quay về nút CÀI ĐẶT | PASS |
| Intro | CHƠI MỚI mở bảng xác nhận, focus mặc định HỦY; HỦY quay về menu | PASS |
| Intro → Hub | TIẾP TỤC tải `Gameplay` | PASS |
| Hub | Bản đồ có 5 node: crypt và spider (level2) chơi được; eye, moon, demon hiện "SẮP RA MẮT", nút CHIẾN ĐẤU tắt, bấm không tải scene | PASS |
| Hub → Crypt | Màn hình tải (thanh vàng, "ĐANG TẢI... 100%") rồi vào `Level01_Crypt`, `timeScale` = 1 | PASS |
| Hub | Rèn, chế tạo, trao đổi | Kiểm tra bằng TaskCompletion (154 PASS), không click tay |
| Crypt | Né: `IsDodging` = true, trúng 10 sát thương trong lúc né, máu vẫn 100 | PASS |
| Crypt | Đẩy lùi: `TakeDamage(10, phải, 3)` làm máu 100 → 90, player trượt +0,54 đơn vị | PASS |
| Crypt | Hit-stop: `timeScale` 0,05 rồi về 1 | PASS |
| Crypt | Số sát thương: đòn thường hiện "9" màu trắng; chí mạng hiện "9!" màu vàng, chữ to hơn 1,45 lần | PASS |
| Crypt | `I043`: ở cấp 1 bị từ chối (yêu cầu cấp 8, đúng thiết kế). Ở cấp 8: dùng được, số lượng 1 → 0, xóa độc, miễn độc; trúng độc từ 2 nguồn sau đó máu vẫn 47 → 47 | PASS |
| Crypt | Lên cấp: banner "LÊN CẤP 8!", thông báo nhỏ, HUD cập nhật | PASS |
| Crypt | `KeepClearOfHotbar`: thông báo nhỏ nằm bên trái hotbar, không đè chữ | PASS (ảnh chụp) |
| level2_v2 | HUD có Máu, Năng lượng, Thể lực, EXP; Canvas Scaler 1920×1080 | PASS |
| level2_v2 | Cận chiến: `ReachScale` = 2, tầm tối đa 1,72 (trước đây 0,86); đánh trúng goblin cách mép collider 0,82 | PASS |
| level2_v2 | Thanh máu hiện trên goblin, skeleton, slime và mage; ẩn khi quái chết | PASS |
| level2_v2 | Mage bắn `PF_L2_CultistBolt` liên tục (khoảng 1,8 giây một phát); thấy đạn bay trong ảnh | PASS (sau khi sửa lỗi mage vô hình) |
| level2_v2 | VFX khi quái chết xuất hiện ở tâm hình quái | PASS |
| level2_v2 | Hạ boss: bảng CHIẾN THẮNG → VỀ TRANG CHỦ → màn hình tải → `Gameplay`, `timeScale` = 1 | PASS |

---

## 4. Cảnh báo còn lại và mức sẵn sàng phát hành

### Còn tồn tại

- **Chưa build lại** `Builds/Release/DungeonMerchant.exe`: bản trong thư mục là bản cũ, chưa có các sửa đổi này.
- **Chưa commit**: toàn bộ thay đổi vẫn nằm trong working tree của `fix/audit-remediation`, lẫn với các thay đổi chưa commit từ trước.
- Chí mạng chỉ hiện kiểu riêng cho đòn cận chiến (xem P2-01).
- Quái Crypt không gây đẩy lùi (thiết kế hiện tại); quái và đạn Level 2 có.
- `Intro` → `Gameplay` dùng `LoadSceneAsync` riêng có sẵn trong `IntroScreen` (cũng có mờ dần), không qua `SceneLoader`.
- `SwampRuinsController` (scene mẫu cũ, không có trong build) vẫn dùng `Keyboard.current`.
- Các prop `Pack_*` trong phòng boss Level 2 (lò lửa, đuốc, rune, đá vụn) vẫn có `SortingGroup` order 0. Hiện vẫn hiển thị đúng, nhưng thứ tự vẽ so với nền là không xác định; nên gắn `CryptDepthSorting` hoặc đặt order cố định cho chúng ở lần sửa sau.
- Probe Play Mode của Foundation chưa chạy lại.

### Kết luận

Code và nội dung của 2 hầm ngục đạt mức **Release Candidate**:
- 0 lỗi compile.
- 0 missing script hoặc missing reference.
- 11/11 validator PASS.
- Mọi hạng mục P1 và P2 được giao đều chạy đúng trong Play Mode.

Trước khi phát hành:
1. Commit thay đổi.
2. Build lại bản Windows release.
3. Chơi tay một vòng bằng bàn phím và chuột trên file `.exe`: Intro → Hub → Crypt → level2_v2 → Hub.
