# Tài liệu Bàn giao & Lộ trình Hoàn thiện – Dungeon Merchant

> **Mục đích:** Tài liệu này là điểm khởi đầu (handoff spec) cho lập trình viên và **AI Agent** tiếp nhận dự án để hoàn thiện bản **Windows chơi đơn** (gồm Hub, Hầm Mộ `Level01_Crypt` và 4 miền Xuân–Hạ–Thu–Đông).  
> Mọi đường dẫn, tên class, số lượng và hiện trạng bên dưới đều đã được đối chiếu trực tiếp từ mã nguồn, Scene và Asset hiện tại của repo. Tham khảo thêm tầm nhìn dài hạn tại `PLAN_DaXong.md`.

---

Hãy kết nối UnityMcp trước khi thực hiện.

## 0. Bối cảnh kỹ thuật nhanh cho AI Agent (Project Context)

- **Engine & Render:** Unity `6.3 LTS (6000.3.25f1)`, Universal Render Pipeline (`com.unity.render-pipelines.universal` `17.3.0`), Input System (`1.20.0`), UnityMCP (`com.coplaydev.unity-mcp`).
- **Build Settings hiện tại (4 scene, trong `Assets/Game/Scenes/Gameplay/`):**
  - `[0]` `Intro.unity`: màn mở đầu.
  - `[1]` `Gameplay.unity`: Hub trung tâm + thế giới mở 4 mùa.
  - `[2]` `Level01_Crypt.unity`: Hầm Mộ Vong Hồn (Dungeon 1).
  - `[3]` `level2_v2.unity`: Tàn Tích Đầm Lầy (Dungeon 2).
- **Nguồn dữ liệu runtime chính (`Assets/Game/Resources/`):**
  - `CraftingRecipes.json` (`38` công thức) — nạp bởi `Assets/Game/Scripts/Inventory/CraftingRecipeCatalog.cs`.
  - `TradeExchanges.json` (`16` gói đổi, gồm `seasonal_1`–`seasonal_8`) — nạp bởi `Assets/Game/Scripts/Inventory/TradeExchangeCatalog.cs`.
  - `QuestDefinitions.json` (`27` nhiệm vụ) — nạp bởi `Assets/Game/Scripts/Quests/PlayerQuestLog.cs`.
  - `SeasonalMaterials.json` (`8` nguyên liệu `I142`–`I149`).
  - `PlayerProgression.json`, `SpellDefinitions.json`, `GameInput.inputactions`, `GameAudioCatalog.asset`, `PlayerWeaponVisualDatabase.asset`.
- **Database & Settings Assets:**
  - `Assets/Game/Data/Items/ItemDatabase.asset` — **Database duy nhất** (`85` items, được `PlayerInventory` và `PlayerSaveSettings` tham chiếu; đã xóa các asset rỗng dư thừa ở `Assets/Game/Scripts/Inventory/`).
  - `Assets/Game/Settings/OutdoorWorld.asset` — cấu hình quái (`12` profiles, hỗ trợ `lootTable` rơi đất có thời gian hiển thị `lootDisplaySeconds`) và bãi quái (`12` camps) ngoài trời 4 mùa.
  - `Assets/Game/Settings/SeasonalLayout.asset` — cấu hình bố cục vùng mùa.
- **Công cụ kiểm định & Importer Excel (`Assets/Editor/`):**
  - `Assets/Editor/DatabaseValidationTool.cs` — Menu **`Dungeon Merchant > Validate All Databases`** kiểm tra toàn bộ `ItemDatabase`, `CraftingRecipes`, `TradeExchanges`, `QuestDefinitions`, `SpellDefinitions`, `SkillPresentationCatalog`, `PlayerWeaponVisualDatabase`, `PlayerProgression`, `OutdoorWorld`, `GameAudioCatalog`.
  - `Assets/Editor/ItemDatabaseExcelImporter.cs` — Đã được bảo vệ chống ghi đè mất giá trị công thức khi file `Dungeon_Merchant_Items_Complete.xlsx` chưa có cache `<v>` và tự khớp theo `itemId` (không tạo bản trùng `I142_Seasonal`–`I149_Seasonal`). Nếu muốn import từ `.xlsx`, phải mở và Save (Ctrl+S) file `.xlsx` trong Microsoft Excel trước để Excel tính lại cache `<v>`.

---

## 1. Những phần ĐÃ hoàn thiện / Đang hoạt động (Không làm lại)

- **Save/Load v1 (`Assets/Game/Scripts/Player/PlayerSaveAgent.cs`):** Lưu/tải kinh nghiệm, HP/Mana, túi đồ, trang bị, độ bền, cường hóa, kỹ năng, quest, `cryptCleared`, `discoveredRegions`.
- **Input & Settings Service:**
  - `Assets/Game/Scripts/Core/GameInputService.cs` + `Assets/Game/Resources/GameInput.inputactions` (tách binding ra `input-bindings.v1.json`).
  - `Assets/Game/Scripts/Core/GameSettingsService.cs` + `Assets/Game/Scripts/UI/GameSettingsPanel.cs` (âm lượng, hiển thị, rebind).
- **Audio BGM:** `Assets/Game/Scripts/Core/AudioService.cs` + `Assets/Game/Resources/GameAudioCatalog.asset` đã gắn đủ **7 bản nhạc nền** (`Hub`, `Spring`, `Summer`, `Autumn`, `Winter`, `Crypt`, `CryptBoss` từ `Assets/Game/Audio/BGM_*.mp3`).
- **Cơ sở dữ liệu & Hệ thống rơi đồ ngoài trời (Ground Drop + LootTable):**
  - `Assets/Editor/DatabaseValidationTool.cs` (Menu `Dungeon Merchant > Validate All Databases`) xác nhận toàn bộ DB hiện tại đạt `Errors = 0` (`77` items, `31` recipes, `16` exchanges, `25` quests, `16` spells, `30` progression levels, `12` outdoor enemies).
  - `OutdoorWorldDefinition.cs`, `OutdoorCampController.cs` và `OutdoorPickup.cs` đã hỗ trợ `OutdoorLootDrop[] lootTable` (roll xác suất từng món rơi ra đất, giữ thời gian hiển thị `lootDisplaySeconds = 120s`, chạm để nhặt) và giữ fallback về `materialId`/`lootQuantity` cho dữ liệu hiện có.
- **Công dụng vật phẩm 4 mùa, Công thức & Nhiệm vụ mùa:**
  - `I142`–`I149` đã có công dụng cả ở Bia Giao Thương (`TradeExchanges.json`: `seasonal_1`–`seasonal_8`) lẫn Chế tạo (`CraftingRecipes.json`: `I127`, `I130` cho Xuân Lv1; `I136` cho Hạ Lv6; `I133`, `I137`, `I140` cho Thu; `I138`, `I139`, `I141` cho Đông).
  - 4 bounty mùa (`bounty_outdoor_spring/summer/autumn/winter`) và `bounty_seasonal_gathering` trong `QuestDefinitions.json` đã gỡ khóa `prerequisiteQuestId: "side_four_seasons"` để người chơi vào bất kỳ vùng nào cũng làm được độc lập.
  - Đã có 4 nhiệm vụ chế tạo theo mùa (`side_craft_spring/summer/autumn/winter`) dùng event `craft:<itemId>`.
  - Đã đồng bộ các dữ liệu trên vào `Assets/Game/Data/Items/Dungeon_Merchant_Items_Complete.xlsx` (`Items`, `Recipes`, `RecipeIngredients`, `Quests`).

---

> **Cập nhật 20/12/2026:** danh sách dưới đây là lộ trình cũ. P0-1 (hướng chém), P1-2 (SFX) và phần lớn P2-1 (UI sang Canvas) đã xong. Hiện trạng mới nhất nằm ở `PROJECT_STATUS.md`.

## 2. Danh sách công việc cần làm tiếp (Ưu tiên P0 → P3)

### [P0-1] Sửa Animation chém của Player sai hướng
- **Hiện trạng đã xác minh:**
  - File: `Assets/Game/Scripts/Player/TopDownCharacterController.cs`.
  - Hàm `GetDirectionIndex(Vector2 facing)` (dòng `2030–2036`) ánh xạ cứng: `0 = Down`, `1 = Left`, `2 = Right`, `3 = Up` và nhân với `8` frame/hướng (mảng `32` frame) tại `PlayMelee4DirAttack` (dòng `1314–1338`), `PlaySkillPresentation` (dòng `1870–1886`) và các hàm đánh cận chiến khác.
  - Trong `Gameplay.unity` (root) hiện vẫn còn **4 object test** đang bật (`player_attack_slash_8dir_256x512_0`, `_8`, `_9`, `_24`) và **3 object walk** đang tắt (`hooded_walk_dilen`, `hooded_walk_sangtrai`, `hooded_walk_sangphai`).
- **Việc cần làm:**
  1. Kiểm tra thứ tự cắt frame thực tế của sprite sheet `player_attack_slash_8dir_256x512` và dữ liệu gán trong `Assets/Game/Resources/PlayerWeaponVisualDatabase.asset` + `TopDownCharacterController.attackSprites`.
  2. Sửa lại mapping trong `GetDirectionIndex` (hoặc sắp xếp lại mảng sprite 32 phần tử trong asset/prefab) để 4 hướng chém thường và `directionalSword` khớp đúng hướng nhân vật đang nhìn (`Down`, `Left`, `Right`, `Up`).
  3. Xóa 7 object test (`player_attack_slash_8dir_256x512_*` và `hooded_walk_*`) khỏi root của `Gameplay.unity` sau khi kiểm tra xong.
- **Nghiệm thu:** Đứng ở Hub/Crypt, quay mặt đủ 4 hướng Lên/Xuống/Trái/Phải và bấm đánh thường + sword skill; hướng vung kiếm, hitbox (`ApplyAttackDamage`) và hướng nhìn nhân vật khớp 100%.

---

### [P0-2] Ổn định & chuẩn hóa Minimap dùng chung (Hub + Hầm Mộ)
- **Hiện trạng đã xác minh:**
  - File: `Assets/Game/Scripts/UI/SeasonalMinimap.cs`.
  - Toàn bộ UI (`Seasonal Minimap Canvas`, `RawImage`, `Mask`, `Text`, `Frame`, `Markers`) đang được sinh bằng code trong `Start()`, dùng font cũ `LegacyRuntime.ttf`, không chỉnh sửa được từ Unity Editor.
  - Đang hardcode `worldMin = (-101, -97)`, `worldSize = (200, 200)` và 4 tọa độ portal `(-76.1, 90.6)`, `(75, 84)`, `(75.5, -67)`, `(-58, -58)`.
  - **Bug logic ở `Update()` (dòng `107–115`):** Gọi `Position(markers[i], ...)` bật `SetActive(true)` theo khung nhìn trước, sau đó check `if (!discovery.Contains(region)) markers[i].gameObject.SetActive(false);`, nhưng dòng ngay sau vẫn ghi đè `sizeDelta` và `color`.
  - Chỉ hoạt động cho `Gameplay.unity`; `Level01_Crypt.unity` chưa có minimap dùng chung.
- **Việc cần làm:**
  1. Dựng **1 Canvas/Prefab Minimap** chỉnh được trực tiếp trong Editor (khung nhỏ góc phải + bản đồ lớn mở rộng, dùng TMP font, icon marker).
  2. Tách dữ liệu bản đồ thành cấu hình theo scene (`MapDefinition` / ScriptableObject hoặc component cấu hình trên scene): `terrain` texture bake từ scene thực, `worldMin`, `worldSize`, nguồn marker tĩnh (bia/cổng/Ấn) và marker động (player, camp đã khám phá, mục tiêu quest đang theo dõi).
  3. Dùng chung Prefab/Controller này cho cả `Gameplay.unity` và `Level01_Crypt.unity` (Hầm Mộ hiện: player, điểm triệu hồi, Ấn chưa nhặt, cổng ra; không lộ toàn bộ quái thường).
  4. Sửa dứt điểm logic ẩn/hiện marker và test trên nhiều tỉ lệ màn hình (`1920x1080`, `1600x900`, `1280x720`, cửa sổ thay đổi kích thước).
- **Nghiệm thu:** Marker khớp chính xác vị trí nhân vật/bia/cổng/Ấn tại cả Hub và Hầm Mộ; bật/tắt phóng to (`UI/Map`) mượt mà, không lệch khi đổi độ phân giải hoặc chuyển scene.

---

### [P0-3] Tạo lại / Dọn dẹp Hub (`Gameplay.unity`)
- **Hiện trạng đã xác minh:**
  - Trong `Gameplay.unity`, `MAP_CANVAS` hiện chứa `01_HUB`, `02_BIOME_LANDMARKS`, `03_AMBIENCE`, `04_SEASONAL_PORTALS`, `05_SEASONAL_LANDMARKS` và **`99_LEGACY_DECOR` (86 child objects cũ)**.
- **Việc cần làm:**
  1. Dựng lại cảnh quan Hub sạch sẽ bằng Tilemap & Tile Palette sẵn có tại `Assets/Game/Art/Environments/CentralHubV2/`, loại bỏ các object thừa trong `99_LEGACY_DECOR` sau khi đã thay thế xong.
  2. Kiểm tra toàn bộ `Collider2D` / `TilemapCollider2D` quanh tường, cây, nước, bậc thang để đảm bảo nhân vật không bị kẹt và `OutdoorCampController.Walkable` không spawn quái/loot vào vùng không đi được.
  3. Kiểm tra vị trí & tương tác của 7 bia/cổng (`SteleInteractable`) và vùng hồi phục quanh Bia Hồi Hương.
  4. Sau khi chốt layout Hub mới: **bake lại ảnh nền minimap** và cập nhật `worldMin`/`worldSize` cho khớp.
- **Nghiệm thu:** Đi hết chu vi Hub và 4 lối ra 4 mùa không bị kẹt collider; tương tác đủ 7 bia/cổng; minimap khớp 100% địa hình Hub mới.

---

### [P1-1] Chuyển Project Settings sang New Input System thuần
- **Hiện trạng đã xác minh:**
  - `ProjectSettings/ProjectSettings.asset` dòng `945` đang để `activeInputHandler: 2` (`Both`), nên Unity Console liên tục báo cảnh báo deprecated Input Manager (`This project uses Input Manager...`).
  - Kiểm tra mã nguồn `Assets/`: đã chuyển sang `GameInputService` (chỉ còn `Assets/Game/Scripts/Core/FoundationPlayModeProbe.cs` đọc `Keyboard.current` cho test probe, và `Assets/_Recovery/*.unity` có `StandaloneInputModule` cũ).
- **Việc cần làm:**
  1. Đổi `Project Settings > Player > Active Input Handling` sang `Input System Package (New)` (`activeInputHandler: 1`).
  2. Chạy Play Mode kiểm tra toàn bộ điều khiển gameplay (di chuyển, đánh, skill Q/E/R/T, dùng bình 1/2/3/4, UI popup, `WorldMapScreen`, rebind phím) để chắc chắn không còn lỗi do tắt Legacy Input Manager.
- **Nghiệm thu:** Console sạch cảnh báo Input Manager cũ; mọi phím và rebind hoạt động bình thường.

---

### [P1-2] Gắn SFX thật cho `GameAudioCatalog.asset`
- **Hiện trạng đã xác minh:**
  - `Assets/Game/Resources/GameAudioCatalog.asset` đã có mixer (`music`, `sfx`, `ui`) và 7 BGM thật, nhưng **toàn bộ SFX cues** (`attack`, `weapon-skill`, `hurt`, `death`, `pickup`, `service`, `npc`, `ui`, `warning`, ...) hiện đều đang để `clip: {fileID: 0}` (chưa gắn file âm thanh).
- **Việc cần làm:**
  1. Tìm/bổ sung AudioClip SFX thật cho combat, skill, nhặt đồ, nâng cấp/chế tạo ở bia, nút UI, cảnh báo.
  2. Gắn vào `cues` trong `Assets/Game/Resources/GameAudioCatalog.asset`, kiểm tra lại cooldown/volume từng cue và test các thanh trượt Master / Music / SFX / UI + nút Mute khi mất focus trong `GameSettingsPanel`.
- **Nghiệm thu:** Có tiếng SFX rõ ràng cho các hành động chính; chỉnh slider và mute trong Settings có tác dụng ngay và được lưu lại.

---

### [P1-3] Mở rộng Quái 4 mùa (12 → 20 loại) & Điền dữ liệu `lootTable` rơi đất
- **Hiện trạng đã xác minh:**
  - `Assets/Game/Settings/OutdoorWorld.asset` hiện có **12 loại quái** (3 loại/mùa) và 12 camp. Theo `PLAN_DaXong.md` (mục 6), mục tiêu là **20 loại quái** (5 loại/mùa: nhỏ, vừa, lớn, tinh anh) và thay mỹ thuật tạm.
  - Hệ thống code đã hỗ trợ `OutdoorLootDrop[] lootTable` (roll xác suất rơi nhiều vật phẩm ra đất, giữ thời gian hiển thị `lootDisplaySeconds`, người chơi chạm để nhặt) trong `OutdoorWorldDefinition.cs` / `OutdoorCampController.cs` / `OutdoorPickup.cs`, nhưng `12` quái trong `OutdoorWorld.asset` hiện vẫn đang để `lootTable` rỗng (chạy fallback 1 `materialId` cố định).
- **Việc cần làm:**
  1. Điền `lootTable` (danh sách vật phẩm + xác suất + min/max số lượng) trong `Assets/Game/Settings/OutdoorWorld.asset` cho cả quái cũ lẫn quái mới (vật phẩm vẫn rơi ra đất với `lootDisplaySeconds`, người chơi chạm để nhặt).
  2. Bổ sung 8 loại quái còn thiếu (2 loại mỗi mùa) vào `Assets/Game/Settings/OutdoorWorld.asset` và cấu hình camp, đòn đánh (special của quái lớn/tinh anh có báo trước tối thiểu `0.8s`), collider chân & hitbox tách riêng.
  3. Cập nhật kiểm tra số lượng enemy/camp trong `Assets/Game/Scripts/World/FourSeasons/OutdoorValidationRunner.cs` (dòng `38` đang assert `enemies.Length==12 && camps.Length==12`; dòng `73` giả định rơi `1` pickup khi đánh chết).
- **Nghiệm thu:** Cả 4 mùa đủ 5 loại quái/mùa; hạ quái rơi đúng bảng loot xác suất ra đất và nhặt khi chạm; `Dungeon Merchant > Validate All Databases` và `OutdoorValidationRunner` pass.

---

### [P2-1] Chuyển các UI còn tạo bằng code sang Prefab/Canvas
- **Hiện trạng đã xác minh:** Các script UI sau vẫn dùng `new GameObject(...)` để dựng UI runtime:
  - `SteleServicePopupUI.cs` (10 chỗ), `HubPlayerStatsUI.cs` (9 chỗ), `WorldMapScreen.cs` (3 chỗ), `DungeonHUDController.cs` (2 chỗ), `PlayerSkillBarUI.cs` (2 chỗ), `SkillEffectsSettings.cs` (2 chỗ), `UIHoverTooltip.cs` (2 chỗ), `SeasonalMinimap.cs` (2 chỗ).
- **Việc cần làm:** Tách dần phần dựng layout ra Canvas/Prefab trong Editor (ưu tiên `SeasonalMinimap`, `DungeonHUDController`, `HubPlayerStatsUI`, `PlayerSkillBarUI`, `SteleServicePopupUI`) để designer chỉnh sửa trực tiếp được trong Inspector mà không đụng code.

---

### [P2-2] Hoàn thiện Hầm Mộ, World Map & Kinh tế/Art phụ trợ
- **Hầm Mộ (`Level01_Crypt.unity`):** Kiểm tra trọn vẹn vòng: 4 khu chiến đấu → 4 Ấn → nghi thức mở boss → hạ boss → **lưu game thành công (`PlayerSaveAgent`)** → mở cổng về Hub (không đánh dấu clear vĩnh viễn hoặc chuyển scene nếu save thất bại).
- **World Map (`Assets/Game/Scripts/UI/WorldMapScreen.cs`):** Hiện tại dòng `279–286` hiển thị thông báo kỹ thuật `"SCENE CHƯA CÓ TRONG BUILD SETTINGS"` cho các node dungeon chưa làm. Đổi sang thông báo thân thiện với người chơi (ví dụ `"Nội dung sắp có"`) và giữ nguyên việc chặn load scene chưa có trong Build Settings.
- **Icon riêng cho nguyên liệu 4 mùa (`I142`–`I149`):** Hiện đang dùng icon tạm từ `I101`, `I103`–`I109` (trong `SeasonalMaterials.json`, `I142_Seasonal.asset`–`I149_Seasonal.asset` và `Dungeon_Merchant_Items_Complete.xlsx`). Thay bằng icon riêng khi có art chính thức.
- **Cân bằng kinh tế & lò rèn:** Rà soát chi phí sửa/cường hóa trong `ForgeEnhancementCatalog.cs`, `BlacksmithPopupUI.cs` và giá mua/bán ở 4 mùa.

---

### [P3-1] Dọn dẹp dự án & Kiểm thử Build Windows độc lập
- **Dọn scene thừa:** Trong `Assets/Game/Scenes/Gameplay/` hiện có 10 scene backup (`Gameplay_PreCongDc_20261209.unity`, `Gameplay_PreExpansion_Backup.unity`, `Gameplay_PreGroundBlend_20261210.unity`, `Gameplay_PreHubIntegration_20261209.unity`, `Gameplay_PreHubPolish_20261210.unity`, `Gameplay_PreLandmarks_Backup.unity`, `Gameplay_PreMap2_20261209.unity`, `Gameplay_PreMapCanvas_20261209.unity`, `Gameplay_PrePortalCenterOnly_20261209.unity`, `Level01_Crypt_Improved.unity`) và thư mục `Assets/_Recovery/`. Rà soát và chuyển ra ngoài / xóa bản backup không dùng trước khi đóng gói.
- **Build & QA:** Build bản Windows (`windows64`) từ `d:\projects\DungeonMerchant`, chạy file `.exe` độc lập để test toàn bộ checklist bên dưới.

---

## 3. Quy tắc an toàn dành cho AI Agent khi chỉnh sửa

1. **Giữ ổn định ID đã phát hành:** Không đổi `itemId` (`I001`–`I149`), `quest.id`, `skillId`, `region` (`Spring`, `Summer`, `Autumn`, `Winter`), hoặc cấu trúc field của `PlayerSaveData` (`Assets/Game/Scripts/Player/PlayerSaveAgent.cs`) để không làm hỏng file save v1 cũ.
2. **Không khóa 4 miền mùa:** Người chơi phải đi lại tự do giữa Hub và 4 miền mùa ngay từ đầu; không thêm điều kiện khóa vùng hay khóa bounty mùa theo tiến độ khám phá cả 4 mùa.
3. **Đồng bộ JSON & ScriptableObject:** Khi sửa `SeasonalMaterials.json` / `CraftingRecipes.json` / `QuestDefinitions.json`, luôn kiểm tra đối chiếu ID với `Assets/Game/Data/Items/ItemDatabase.asset` (77 items) và cập nhật tương ứng vào `Dungeon_Merchant_Items_Complete.xlsx`.
4. **Hạn chế UI tạo bằng code:** Nếu sửa hoặc làm mới giao diện, ưu tiên tạo/chỉnh Prefab hoặc Canvas trong scene và gán reference qua `[SerializeField]`.
5. **Kiểm tra sau mỗi thay đổi:**
   - Chạy **`Dungeon Merchant > Validate All Databases`** (`Assets/Editor/DatabaseValidationTool.cs`) và kiểm tra compile + Unity Console không phát sinh lỗi mới (`read_console`).
   - Có thể tận dụng các runner/test sẵn có trong repo để kiểm chứng: `OutdoorValidationRunner.cs`, `FoundationPlayModeProbe.cs`, `FoundationSceneProbe.cs`, `Level01CombatPlaytest.cs` (lưu ý cập nhật assertion nếu thay đổi số lượng quái/item mặc định).

---

## 4. Checklist nghiệm thu bàn giao cuối (Windows Build)
- [ ] Playtest trọn vẹn: Hub → 4 miền mùa (săn quái, nhặt nguyên liệu, đổi đồ tại Bia Giao Thương, chế tạo tại Bia Lò Rèn, nhận & trả bounty + quest chế tạo mùa) → Hầm Mộ → hạ Boss → lưu game → quay lại Hub.
- [ ] Animation chém kiếm 4 hướng, bắn cung, skill và va chạm collider hoạt động chuẩn ở cả Hub và Hầm Mộ; không còn object test thừa trong scene.
- [ ] Minimap hoạt động ổn định cho cả Hub và Hầm Mộ, không lệch marker ở mọi độ phân giải.
- [ ] Console sạch cảnh báo Input Manager cũ (`Active Input Handling` = New Input System); rebind phím & Settings âm thanh/hiển thị lưu/tải chuẩn.
- [ ] Đủ 20 loại quái 4 mùa + bảng loot có xác suất; có SFX thật cho các hành động chính.
- [ ] Đã dọn scene backup thừa; build Windows chạy `.exe` độc lập không lỗi, lưu/tải game hoạt động bình thường.
