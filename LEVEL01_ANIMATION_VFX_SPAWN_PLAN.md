> Implementation update: the playable scene now uses 14 combat prefabs and the 27-actor encounter definition. This document preserves the earlier asset/integration audit. Current setup and validation: `Assets/Game/Editor/CryptLevelSetup.cs`, `Assets/Game/Data/Levels/Level01Definition.asset`, `Artifacts/Level01Validation/README.md`.

# Màn 1 — Kế hoạch tích hợp animation, VFX và spawn quái

Ngày khảo sát: **05/12/2026**. Cập nhật lựa chọn Boss: **Lãnh Chúa Vực Thẳm (`abyss_overlord`) đã được người dùng chốt; portrait đã import, animation và gameplay còn trong kế hoạch**.

Kết luận: tái sử dụng hệ thống quái và pipeline PixelFX hiện tại. Bốn miniboss đã đủ sáu trạng thái animation theo metadata. Boss cuối đã chốt là **Lãnh Chúa Vực Thẳm**, dùng portrait và các sheet giáp đỏ. Còn thiếu idle/hurt riêng, các hướng đánh/skill/death và pivot cần chuẩn hóa. Các thông số chiến đấu/vị trí/wave vẫn là đề xuất, chưa playtest.

## 1. Phạm vi khảo sát và bằng chứng

Đã duyệt đệ quy `C:/Users/Admin/Downloads/quai-pixel-sprites`: **237 file = 181 PNG + 40 GIF + 14 JSON + 2 TXT**. Đã mở toàn bộ 221 ảnh/GIF trên 12 contact sheet; decoder đọc đủ **459 frame ảnh**, gồm 181 PNG và 278 frame GIF. Con số này không phải số sprite con trong các sheet. Đã đọc metadata, mở lớn các sheet quan trọng, kiểm tra lưới và ô đệm của bốn miniboss. Không có file ảnh lỗi giải mã trong lần khảo sát này.

Các tài liệu kiểm chứng đi kèm:

| Tệp | Nội dung |
|---|---|
| [asset-mapping.csv](Artifacts/Level01IntegrationPlan/asset-mapping.csv) | **237 dòng**, mỗi file nguồn có tên chuẩn hóa, đường dẫn đích dự kiến, hành động, SHA-256, kích thước và mục đích |
| [source-inventory.json](Artifacts/Level01IntegrationPlan/source-inventory.json) | Kiểm kê nguyên bản, kích thước, alpha, số frame và thời lượng GIF |
| [audit-summary.json](Artifacts/Level01IntegrationPlan/audit-summary.json) | Tổng số file, đối chiếu asset đã có, xác nhận nguồn không đổi |
| [grid-audit.json](Artifacts/Level01IntegrationPlan/grid-audit.json) | Kiểm tra ô frame miniboss và danh sách ô spawn đề xuất |
| [map-audit.json](Artifacts/Level01IntegrationPlan/map-audit.json) | Dữ liệu Ground/Walls và transform local trích từ scene lưu trên đĩa |
| [map-geometry.png](Artifacts/Level01IntegrationPlan/map-geometry.png) | Sơ đồ hình học với các nhóm spawn đề xuất; chưa kiểm tra va chạm prop |
| `Artifacts/Level01IntegrationPlan/contact-01.jpg` … `contact-12.jpg` | Toàn bộ ảnh nguồn, có mã chỉ mục tương ứng inventory |
| `Artifacts/Level01IntegrationPlan/*-inspection.png` | Các dải animation miniboss và bốn sheet quái nhỏ được mở rộng để đọc |
| [build_manifest.py](Artifacts/Level01IntegrationPlan/build_manifest.py) | Tạo lại bảng mapping, kiểm tra hash; không copy/import asset |

Đã đọc `.github/copilot-instructions.md`, `PROJECT_STRUCTURE.md`, `Assets/Game/README.md`, toàn bộ `kịch bản màn 1.md`, các script liên quan animation/combat/spawn, scene, prefab, metadata và công cụ map. Kịch bản xác nhận tuyến **4 miniboss → 4 Ấn → Boss**, phần lớn Khu 2–5 còn `[Điền]`. Tên và các cơ chế mới trong kế hoạch là đề xuất để lấp các khoảng trống đó.

### 1.1. Hiện trạng dự án

| Hạng mục | Đã xác minh | Ý nghĩa khi triển khai |
|---|---|---|
| Engine | Unity **6000.3.25f1**, 2D top-down, URP **17.3.0** | Giữ SpriteRenderer/Physics2D và workflow scene/prefab |
| Packages | 2D Animation 13.0.6, Aseprite 3.0.2, Tilemap, Input System, Timeline | Chưa cần thêm framework animation |
| Scene Màn 1 | `Assets/Game/Scenes/Gameplay/Level01_Crypt.unity` có trong Build Settings | Là scene mục tiêu theo kịch bản; `Level01_Crypt_Improved.unity` là scene khác, không tự thay thế |
| Editor lúc khảo sát | Chỉ `Gameplay.unity` đang mở; không Play, không compile; `playModeStartScene=null` | Khảo sát Màn 1 dựa trên scene đã lưu; chưa xác minh Play Mode của Màn 1 |
| Tổ chức quái | `Assets/Game/Art/Environments/Level01_Crypt/Enemies/enemy_roster.json` đã chia Area01–05 | Mở rộng roster và cấu trúc hiện có |
| Prefab | `CrowArcher.prefab`, `Hellhound.prefab`, `CrowArrow.prefab` tại `Assets/Game/Prefabs/Enemies/Level01_Crypt` | Chỉ hai loại quái có prefab hiện hữu trong thư mục này |
| Spawn hiện tại | `Area01_EnemyTest`, spawnOnStart, 1 Quạ + 1 Sói tại world `(12,-25)` và `(16,-25)` | Là nhóm thử tạm ở Khu 1, không phải kịch bản toàn màn |
| Animation quái | `EnemySpriteAnimator`: mảng Sprite theo state/hướng, tự đổi sprite trong Update | Không dùng Animation Event của Animator nếu tiếp tục kiến trúc này |
| Combat | `EnemyBrain`, `IDamageable`, `EnemyProjectile`; có melee/projectile, special mẫu | Cần thêm hành vi riêng cho từng miniboss và Boss |
| Pool | `EnemySpawner` pool EnemyBrain; projectile/VFX quái hiện Instantiate/Destroy | Có thể mở rộng pooling theo nhu cầu thực tế |
| PixelFX | Đã có export/import/catalog và PNG/JSON dưới `Assets/Game/Resources/PixelFX` | Thêm profile quái vào pipeline hiện tại |
| Sort/ánh sáng | `CryptDepthSorting`, `SortingGroup`, `CryptDarkness`, `SkillLightEmitter` | VFX quái phải theo đúng hệ sort và mask tối này |

Namespace thực tế của quái là `DungeonMerchant.Enemies`; hệ player/world/UI có namespace riêng. Không áp dụng máy móc ghi chú cũ rằng tất cả script đều thuộc `Cainos.PixelArtTopDown_Basic`.

### 1.2. Cấu trúc map và hệ tọa độ

Scene có `Dungeon Grid/Ground`, `Walls`, `Props` và `Stair Details`. `Props` có Tilemap rỗng nhưng chứa GameObject trang trí, collider và đèn. Trên đĩa, Ground có **658 ô**, Walls **416 ô**. Có collider và xử lý cầu thang hiện hữu; **không thiếu toàn bộ dữ liệu map**.

`ImproveMapLv1/map_layout.json` dùng lưới **54×30**, tile 32 px, `floorRects` và `placements` theo ảnh có Y hướng xuống. `Assets/Editor/ImproveMapBuilder.cs` đổi cell thành `(col, -row-1)`. Trong scene hiện tại **Dungeon Grid scale = (2,2,1)**; các con Ground/Walls đang identity transform.

- Tâm ô local `(c,r)` là `(c+0.5,r+0.5)`; world hiện tại là **`(2c+1, 2r+1)`**.
- Tâm ô theo layout `(col,row)` đổi sang world **`(2col+1, -2row-1)`**.
- Dùng `Ground.GetCellCenterWorld` khi implement để chịu được thay đổi transform, không hardcode phép nhân 2.
- Spawner hiện dùng **world position**; transform local của marker dưới parent khác không thể chép thẳng vào `positions`.
- Entry Stairway: local `(7,-10)` → world `(14,-20)`; Sanctum Stairway: `(32,-12.5)` → `(64,-25)`; Boss_Throne: `(48.02,-6.37)` → `(96.04,-12.74)`.
- Hai spawn thử hiện tại quy về ô `(6,-13)` và `(8,-13)`, đều có Ground, không có Walls. Kiểm tra này chưa chứng minh chúng không đè prop hoặc đủ khoảng trống collider.

**Zone hiện là phân chia thiết kế**, chưa có trigger/wave/arena tương ứng. Các cửa trang trí không đồng nghĩa đã có điều kiện mở. `Door_N_Sealed` ở world `(65,-2)` nằm phía bắc điện thờ, không phải cửa Boss ở cầu nối phía đông.

## 2. Phân loại, đổi tên và tổ chức file

### 2.1. Roster đề xuất theo hình ảnh

**Luật chiến đấu đã chốt:** quái thường nhỏ và tinh anh chỉ đánh thường, không có skill riêng. Đánh thường có thể là melee hoặc đạn đơn. Chỉ bốn miniboss và Boss cuối được có chiêu thức. Các dải special có sẵn trong sheet quái thường được giữ để bảo toàn asset, nhưng không sử dụng; thiếu animation skill của nhóm này không còn là thiếu sót.

Phân bậc là vai trò gameplay đề xuất; không suy ra chỉ từ tên file hoặc kích thước PNG. Giữ ID đã có để tránh làm hỏng prefab/quest. Giữ cả Sói và Nhện trong đường dẫn `Regular` hiện hữu, thêm trường `tier=Elite` trong dữ liệu thay vì đổi đường dẫn chỉ để biểu thị cấp bậc.

| Bậc | ID chuẩn | Nhận diện qua ảnh | Khu/vai trò |
|---|---|---|---|
| Thường | `bone_rat` | Chuột tím đen, xương/gai trắng trên lưng | Z1; áp sát, nhóm nhỏ |
| Thường | `crypt_acolyte` | Nhân vật nhỏ trùm đầu tím, mặt tối; nguồn e1 gọi Small Ghost | Z1; đánh thường cận chiến; tên Tín Đồ là tên dự án đã đặt |
| Thường | `restless_spirit` | Nhân vật trùm đầu cầm **cung**, nguồn e2 gọi Small Archer | Z1; đề xuất tên hiển thị **Oán Hồn Xạ Thủ**, giữ ID cũ |
| Thường | `crow_archer` | Chim quạ đen, mỏ vàng, cầm cung | Z2; tầm xa, chặn đường bắn |
| Thường | `bat_mage` | Dơi tím, mắt hồng, cầu phép dưới thân | Z2; đạn phép đơn |
| Thường | `poison_toad` | Cóc xanh, mắt vàng, miệng có răng | Z3; đánh thường bằng đạn độc đơn, không tạo vùng độc hoặc skill riêng |
| Thường | `corpse_maggot` | Giòi trắng/tím nhạt, miệng đỏ tròn | Z3; áp sát, ép di chuyển |
| Thường | `evil_eye` | Mắt bay xanh, tua tím bên dưới | Z4; đạn phép. `Nhan-Ma` là **Nhãn Ma**, không phải nhân mã |
| Tinh anh | `blood_spider` | Nhện đen tím lớn, cụm mắt đỏ, bụng như sọ | Z3; một cá thể hạng nặng, không giữ Ấn |
| Tinh anh | `hellhound` | Sói/bộ xương bốn chân, gai và lửa tím | Z4; truy đuổi và đánh thường cận chiến, không có chiêu lao riêng, không giữ Ấn |
| Miniboss #1 | `chain_executioner` | Đao phủ đeo mặt nạ vàng, vũ khí lưỡi lớn/xiềng | Z1; cận chiến + quét xiềng |
| Miniboss #2 | `night_witch` | Phù thủy mũ tím, trượng, cầu phép hồng | Z2; đạn nguyền + vùng nổ |
| Miniboss #3 | `venom_serpent_priestess` | Nữ xà thân xanh, rắn/cuộn đuôi, hai lưỡi tím | Z3; chém đôi + phun độc |
| Miniboss #4 | `four_armed_demon` | Quỷ bốn tay, giáp tím đen, lõi hồng ở ngực | Z4; đánh lõi + tia năng lượng |
| Boss cuối đã chốt | `abyss_overlord` | Lãnh Chúa Vực Thẳm: giáp đỏ tím, áo choàng đỏ, kiếm và ma thuật tím | Z5; portrait đã import; Set B làm nền, Set A bổ sung skill |
| Tinh anh dự phòng | `brute_hammer` | Vệ binh giáp xanh có búa/khiên; nguồn m1 | Không spawn trong bản 4–5 phút đầu tiên |
| Tinh anh dự phòng | `greatsword_knight` | Kỵ sĩ giáp xám, đại kiếm; nguồn m1_v1 | Không spawn; tên cũ “shield knight” chưa phản ánh bộ attack mới |
| Tinh anh dự phòng | `lantern_reaper` | Áo choàng tím trùm đầu, đèn lồng; nguồn m2 | Không spawn; nguồn đạn linh hồn dự phòng |
| Tinh anh dự phòng | `spear_priest` | Tu sĩ sáng màu, trượng/giáo vàng; nguồn m2_v4 | Không spawn; biến thể phép dự phòng |

| Boss concept cũ | `legacy_throne_lord` | `b1_idle_down`: giáp tím, kiếm thẳng, sừng/trăng trắng | Chỉ tham chiếu; không có bộ animation kèm theo |

**Quyết định đã chốt:** dùng Lãnh Chúa Vực Thẳm (`abyss_overlord`) cho Boss cuối. Portrait, roster, kịch bản và mapping đã cập nhật. Hai file `boss_cuoi_Chua_Te_Gai_Sat*.png` bị loại khỏi game và kế hoạch copy; bản gốc Downloads được giữ. Portrait cũ trong Assets đã gỡ, không có scene/prefab tham chiếu GUID của nó lúc thay đổi.

### 2.2. Convention và bảng mapping chính

Kế thừa convention hiện tại: **file ASCII snake_case**, thư mục Zone/loại quái PascalCase, ảnh đơn `_portrait` hoặc `_idle_down`, sheet `_sheet`, prefab PascalCase. Tên sprite con: `{enemy_id}_{state}_{direction}_{frame:00}`; ID combat/quest giữ nguyên.

Gọi `R = Assets/Game/Art/Environments/Level01_Crypt/Enemies`. Đường dẫn trong bảng là tương đối dưới R. Tất cả thao tác sau này là **copy từ Downloads**; không move, không đổi tên file gốc. Các dòng “đã có” đã được đối chiếu SHA-256 khớp byte.

| File gốc | Tên chuẩn hóa | Đường dẫn đích dưới R | Xử lý |
|---|---|---|---|
| `Chuot-Xuong.png` | `bone_rat_portrait.png` | `Area01_Entrance/Regular/BoneRat/` | Đã có |
| `Chuot-Xuong_sheet.png` | `bone_rat_sheet.png` | `Area01_Entrance/Regular/BoneRat/` | Copy mới |
| `e1_idle_down.png` | `crypt_acolyte_idle_down.png` | `Area01_Entrance/Regular/CryptAcolyte/` | Đã có |
| `MonsterSprites/MonsterSprites/e1/e1_master_sheet.png` | `crypt_acolyte_sheet.png` | `Area01_Entrance/Regular/CryptAcolyte/` | Copy mới |
| `e2_idle_down.png` | `restless_spirit_idle_down.png` | `Area01_Entrance/Regular/RestlessSpirit/` | Đã có; là xạ thủ |
| `MonsterSprites/MonsterSprites/e2/e2_master_sheet.png` | `restless_spirit_sheet.png` | `Area01_Entrance/Regular/RestlessSpirit/` | Copy mới |
| `e2/e2_projectile_fly.png`, `e2/e2_projectile_hit.png` trong MonsterSprites | `restless_spirit_projectile_fly.png`, `restless_spirit_projectile_hit.png` | `Area01_Entrance/Regular/RestlessSpirit/` | Copy mới |
| `Qua-Xa-Thu.png`, `Quathu_spritesheet.png` | `crow_archer_portrait.png`, `crow_archer_sheet.png` | `Area02_AncientCorridor/Regular/CrowArcher/` | Cả hai đã có |
| `Doi-Phap-Su.png`, `Doi-Phap-Su_sheet.png` | `bat_mage_portrait.png`, `bat_mage_sheet.png` | `Area02_AncientCorridor/Regular/BatMage/` | Portrait đã có, sheet copy mới |
| `Coc-Doc.png`, `Coc-Doc_sheet.png` | `poison_toad_portrait.png`, `poison_toad_sheet.png` | `Area03_CursedChamber/Regular/PoisonToad/` | Portrait đã có, sheet copy mới |
| `Gioi-Nuot-Xac.png`, `Gioi-Nuot-Xac_sheet.png` | `corpse_maggot_portrait.png`, `corpse_maggot_sheet.png` | `Area03_CursedChamber/Regular/CorpseMaggot/` | Portrait đã có, sheet copy mới |
| `Nhen-Chua-Mau.png`, `Nhen-Chua-Mau_spritesheet.png` | `blood_spider_portrait.png`, `blood_spider_sheet.png` | `Area03_CursedChamber/Regular/BloodSpider/` | Portrait đã có, sheet copy mới; tier Elite |
| `Soi-Dia-Nguc.png`, `SoiDiaNguc_spritesheet.png` | `hellhound_portrait.png`, `hellhound_sheet.png` | `Area04_AncientSanctum/Regular/Hellhound/` | Cả hai đã có; tier Elite |
| `Nhan-Ma.png`, `Nhan-Ma_spritesheet.png` | `evil_eye_portrait.png`, `evil_eye_sheet.png` | `Area04_AncientSanctum/Regular/EvilEye/` | Portrait đã có, sheet copy mới |
| `miniboss_v2_1_Dao_Phu_Xieng_Xich.png` | `chain_executioner_portrait.png` | `Area01_Entrance/Miniboss/ChainExecutioner/` | Đã có |
| `files_miniboss/dao_phu_xieng_xich_sheet.{png,json}` | `chain_executioner_sheet.{png,json}` | `Area01_Entrance/Miniboss/ChainExecutioner/` | Copy cả cặp |
| `miniboss_v2_2_Da_Nu_Vu.png` | `night_witch_portrait.png` | `Area02_AncientCorridor/Miniboss/NightWitch/` | Đã có |
| `files_miniboss/da_nu_vu_sheet.{png,json}` | `night_witch_sheet.{png,json}` | `Area02_AncientCorridor/Miniboss/NightWitch/` | Copy cả cặp |
| `miniboss_v2_3_Xa_Nu_Doc.png` | `venom_serpent_priestess_portrait.png` | `Area03_CursedChamber/Miniboss/VenomSerpentPriestess/` | Đã có |
| `files_miniboss/xa_nu_doc_sheet.{png,json}` | `venom_serpent_priestess_sheet.{png,json}` | `Area03_CursedChamber/Miniboss/VenomSerpentPriestess/` | Copy cả cặp |
| `miniboss_v2_4_Ma_Vuong_Bon_Tay.png` | `four_armed_demon_portrait.png` | `Area04_AncientSanctum/Miniboss/FourArmedDemon/` | Đã có |
| `files_miniboss/ma_vuong_bon_tay_sheet.{png,json}` | `four_armed_demon_sheet.{png,json}` | `Area04_AncientSanctum/Miniboss/FourArmedDemon/` | Copy cả cặp |
| `files_miniboss/fx_projectiles.png` | `miniboss_projectiles_sheet.png` | `_Shared/` | Copy mới; không dùng ô fly làm impact |
| `Lãnh chúa vực thẳm pixel.png` | `abyss_overlord_portrait.png` | `Area05_FinalBoss/Boss/AbyssOverlord/` | Đã copy/import,1254×1254 |
| `boss/*-sheet.png` và JSON tương ứng | `abyss_overlord_<clip>_sheet.{png,json}` | `Area05_FinalBoss/Boss/AbyssOverlord/SetB/` | Mapping đã chọn; chưa copy/bind |
| `279f61894cfdce03a334-character-animations/*-sheet.png` và JSON | `abyss_overlord_<clip>_sheet.{png,json}` | `Area05_FinalBoss/Boss/AbyssOverlord/SetA/` | Mapping đã chọn; chưa copy/bind |
| `MonsterSprites/MonsterSprites/sprite_meta.json` | `monster_sprites_meta.json` | `_Metadata/` | Copy mới, dùng cho importer Editor |

Mapping đầy đủ **mọi PNG, GIF, JSON, TXT**, bao gồm từng frame rời và preview, nằm trong CSV. Bảng trên dùng `{png,json}` chỉ để rút gọn; CSV không dùng wildcard.

### 2.3. File trùng, biến thể và tài liệu tham chiếu

- **23 file đang có** trong game, gồm portrait Boss mới: tái sử dụng asset và `.meta`. **38 file mới** được đề xuất copy, gồm18 PNG/JSON animation Boss; **8 file dự phòng** là bốn master sheet m1/m1_v1/m2/m2_v4 và đạn hai caster, đặt trong `_Reference/LegacyConcepts/<Type>/`, không spawn.
- **165 file tham chiếu** có đích dự kiến tại `Artifacts/Level01IntegrationPlan/SourceArchive/`, ngoài Assets, chưa copy. Bao gồm animation riêng/GIF trùng nội dung master, concept, preview và frame Boss rời. Hai ảnh Gai Sắt là `excluded_by_user`, không có đích copy.
- `0605cd82-2ff0-4995-9aae-a34180f6b593.png` và `Boss pixel phép thuật và chém kiếm-1.png` **trùng SHA-256**. Bản thứ hai đánh dấu `duplicate_skip`; cả hai vẫn có dòng mapping.
- Bốn ảnh UUID 1774×887 là bảng concept nhiều tư thế, không có metadata đảm bảo lưới animation. Không cắt đều chỉ từ tỷ lệ ảnh.
- `miniboss_v2_sheet.png` là overview 2×2, alpha kín toàn ảnh; không dùng làm sheet chiến đấu. `overview_attack_special.png` phục vụ đối chiếu.
- Cả `boss_cuoi_Chua_Te_Gai_Sat.png` và bản2048px đã bị loại theo yêu cầu; không copy lại từ source inventory.
- Các frame rời, `*-sheet.png` và GIF trong hai bộ giáp đỏ là các cách đóng gói/biến thể của Boss đã chọn, không tính thành nhiều quái. Hai bộ walk có canvas và hình dáng khác nhau, chưa trộn clip.
- `enemy_roster.json` hiện đã lạc hậu với thư mục Downloads mới: ghi rằng phần lớn quái chỉ có ảnh đơn. Cần cập nhật trạng thái, metadata và tier sau khi import; một số chuỗi ghi chú bị lỗi dấu `?`, cần sửa UTF-8.

## 3. Kế hoạch tích hợp animation

### 3.1. Trạng thái thực sự có và cấu hình cắt frame

**Cập nhật asset tạo thêm:** đã tạo10 sheet PNG RGBA + JSON bằng image_gen, tổng608 frame/128 clip, tại [GeneratedEnemies/Level01_v1](Artifacts/GeneratedEnemies/Level01_v1/README.md). [Preview chuyển động](Artifacts/GeneratedEnemies/Level01_v1/index.html). Bảng dưới vẫn mô tả bộ nguồn Downloads; các sheet mới là ứng viên bổ sung, đã kiểm tra định dạng/lưới nhưng chưa nghiệm thu art hoặc nối prefab. Không coi mọi thiếu sót về hướng/timing đã được giải quyết chỉ vì có ảnh tạo mới.

Ký hiệu: **M** = có metadata; **Q** = suy luận qua ảnh, cần duyệt chuyển động; **F** = fallback đề xuất, không phải animation nguồn. FPS không có trong nguồn được ghi là đề xuất. Không có bộ `run` riêng được xác minh cho roster chính.

| Quái/bộ nguồn | Sheet và frame size | idle | walk/run | attack | hit/hurt | death | skill/special |
|---|---|---|---|---|---|---|---|
| Chuột Xương | 3072×1536; **512×384**, 6 cột ×4 hàng | F: giữ frame đầu | Q: hàng 0, 6f, đề xuất 8 FPS | Q: hàng 1, 6f, 10 FPS | Q: hàng 2, **4 ô có ảnh**, 10 FPS | Q: hàng 3, 6f, 8 FPS | Không dùng; không yêu cầu asset skill |
| Cóc Độc | Như Chuột | F | Q: 6f, 8 FPS | Q: 6f, 10 FPS; có độc trong ảnh | Q: 4f, 10 FPS | Q: 6f, 8 FPS | Không dùng; không yêu cầu asset skill |
| Dơi Pháp Sư | Như Chuột | F hoặc dùng chung loop bay | Q: 6f, 8 FPS | Q: 6f, 10 FPS; cầu phép có sẵn | Q: 4f, 10 FPS | Q: 6f, 8 FPS | Không dùng; không yêu cầu asset skill |
| Giòi Nuốt Xác | Như Chuột | F | Q: 6f, 8 FPS | Q: 6f, 10 FPS | Q: 4f, 10 FPS | Q: 6f, 8 FPS | Không dùng; không yêu cầu asset skill |
| Tín Đồ/e1 | 336×960; **56×48**, 6×20 | M: 4f, đề xuất 6 FPS | M: 6f, 10 FPS | M: 6f, 12 FPS | M: 3f, 10 FPS | M: 6f, 8 FPS | Không dùng; không yêu cầu asset skill |
| Oán Hồn Xạ Thủ/e2 | Như e1 | M: 4f, 6 FPS | M: 6f, 10 FPS | M: 6f, 12 FPS | M: 3f, 10 FPS | M: 6f, 8 FPS | Không dùng; không yêu cầu asset skill |
| Quạ Xạ Thủ | 384×1280; **64×64**, 6×20 | Đang gắn 6f, 6 FPS | Đang gắn 6f, 10 FPS | Đang gắn 6f, 12 FPS | **Không có hàng riêng**; prefab dùng attack frame 0 | Đang gắn 6f, 8 FPS | Không dùng; không yêu cầu asset skill |
| Sói Địa Ngục | 576×1920; **96×96**, 6×20 | Như Quạ | Như Quạ | Như Quạ | Không có hàng riêng; dùng flash đầu attack | Như Quạ | Không dùng; không yêu cầu asset skill |
| Nhện Chúa Máu | 576×1536; **96×96**, 6×16 | F: giữ frame đầu | Q: hàng 0–3, 6f/hướng, 8 FPS | Q: hàng 4–7, 6f, 12 FPS | Q: hàng 8–11, 3f, 10 FPS | Q: hàng 12–15, 6f, 8 FPS | Không dùng; không yêu cầu asset skill |
| Nhãn Ma | 288×864; **48×48**, 6×18 | F: giữ frame đầu hoặc dùng loop bay | Q: hàng 0–3, 6f, 8 FPS | Q: hàng 4–7, 6f, 12 FPS | Q: hàng 8–11, 3f, 10 FPS | Q: hàng 12–15, 6f, 8 FPS | Không dùng; không yêu cầu asset skill |
| Cả bốn miniboss | M: **896×2688**, frame **112×112**, 8×24 | 4f, **6 FPS** | 6f, **10 FPS** | 6f, **11 FPS** | 3f, **8 FPS** | 6f, **7 FPS** | 8f, **11 FPS** |
| Bốn elite dự phòng m1/m1_v1/m2/m2_v4 | M: 672×1920; **112×96**, 6×20 | 4f, đề xuất 6 FPS | 6f, 10 FPS | 6f, 12 FPS | 3f, 10 FPS | 6f, 8 FPS | Không dùng; không yêu cầu asset skill |
| Lãnh Chúa Vực Thẳm | Canvas theo bảng3.2 | F: giữ frame walk đầu; thiếu riêng | M:4f/hướng @8 FPS hoặc8f một góc @10 | M:melee/ranged8f @10 FPS | Thiếu riêng; F:flash | M:fall8f @10 FPS, cần duyệt death | M:AoE/chém đất/triệu hồi8f @10 FPS |
| Boss b1 cũ | 128×128 ảnh đơn | F: ảnh đứng | Thiếu | Thiếu | Thiếu | Thiếu | Thiếu |

Bốn sheet 3072×1536 đã được kiểm tra: **có thể thu nhỏ đúng nearest-neighbor ×8 và phóng lại khớp byte pixel**, tương ứng sheet 384×192, frame 64×48. Hai lựa chọn hợp lệ: giữ bản copy nguyên kích thước và PPU 256, hoặc sinh bản runtime 1/8 tại đường dẫn Derived với PPU 32. Đề xuất bước đầu giữ nguyên bản copy, không tự thay kích thước file đang review. Nhóm này chỉ có **một góc nhìn**, không được gắn nhãn bốn hướng thật bằng cách lặp lại ảnh.

Với e1/e2 và bốn humanoid dự phòng, README nguồn nói rõ các hướng up/side được dựng từ ảnh down, là nền dùng tạm. Có đủ hàng theo hướng về cấu trúc, nhưng chưa tương đương bộ vẽ bốn góc hoàn chỉnh. Quạ/Sói cũng phải duyệt lại góc up/down vì nhiều tư thế là ảnh side được biến đổi.

**Thứ tự hàng, đều tính từ trên xuống và bắt đầu 0:**

| Nhóm | Quy tắc |
|---|---|
| MonsterSprites master | State-major: idle, walk, attack, hurt, death; trong mỗi state: **down, left, right, up**. Lấy đúng 4/6/6/3/6 frame, bỏ ô đệm |
| Quạ/Sói hiện có | idle, walk, attack, special (dữ liệu nguồn, không dùng), death; mỗi state **down, left, right, up**, 6f/hướng. Đây là mapping hiện tại, cần review chất lượng, không phải metadata gốc mới |
| Nhện/Nhãn Ma | Q: movement, attack, hurt, death; mỗi nhóm **down, left, right, up**. Nhãn Ma thêm hai hàng đạn cuối |
| Miniboss | **idle, walk, attack, special, hurt, death**, mỗi state **down, up, left, right**. Không dùng thứ tự của Quạ/Sói |
| Bốn quái nhỏ khổ lớn | Q: locomotion, attack, hurt, death, một hàng mỗi state, một góc nhìn |

Bốn miniboss mỗi sheet có **132 ô hữu dụng**, không phải 192 frame animation; kiểm tra thấy **0 ô hữu dụng rỗng, 0 ô đệm có ảnh**. Chỉ lấy số frame trong JSON. Hurt 3f/8 FPS dài 0.375 s; death 6f/7 FPS dài khoảng 0.857 s, phải giữ đủ clip.

### 3.2. Boss đã chọn — Lãnh Chúa Vực Thẳm

Gọi Set A là `279f61894cfdce03a334-character-animations`, Set B là `boss`. Các kích thước dưới đây lấy từ JSON và ảnh.

| File nguồn | Frame | Số frame | FPS/loop theo metadata | Vai trò trong Boss đã chọn |
|---|---|---|---|---|
| Set A `walk-4dir-sheet.png` | 256×277 | 16 = 4×4 | 8, loop | Bốn hàng quan sát được: down, left, right, up; cần lưu metadata hướng bổ sung |
| Set A `aoe-attack-sheet.png` | 396×306 | 8 | 10, không loop | Cast AoE, một góc |
| Set A `earthquake-slash-sheet.png` | 326×344 | 8 | 10, không loop | Chém đất, một góc |
| Set A `summon-sheet.png` | 286×305 | 8 | 10, không loop | Triệu hồi, một góc |
| Set B `walk-4dir-sheet.png` | 284×277 | 16 = 4×4 | 8, loop | Biến thể walk khác Set A; không đổi ngẫu nhiên giữa hai bộ |
| Set B `walk-sheet.png` | 254×280 | 8 | 10, loop | Walk một góc |
| Set B `melee-attack-sheet.png` | 332×331 | 8 | 10, không loop | Attack kiếm, VFX tím đã vẽ trong ảnh |
| Set B `ranged-attack-sheet.png` | 330×272 | 8 | 10, không loop | Cast đạn phép, một góc |
| Set B `fall-sheet.png` | 320×422 | 8 | 10, không loop | Ứng viên death; xác minh ý nghĩa “fall”, không mặc định là hurt |

Set A/B chưa có idle/hurt riêng; attack/skill/death chưa đủ bốn hướng. `anchor=bottom` chỉ là nhãn, không có foot pivot từng clip; riêng fall dùng `anchor=cell`. Canvas thay đổi mạnh nên ghép thẳng bằng Bottom Center sẽ dễ giật chân và đổi scale. Chọn **Set B làm nền** cho walk4dir/melee/ranged/fall; **Set A bổ sung** aoe/earthquake-slash/summon sau khi căn pivot và scale. Hai walk còn lại là biến thể tham chiếu. Các sheet đã chọn nhưng chưa copy/bind prefab. Idle giữ pose walk đầu và hurt dùng flash là phương án tạm; clip riêng vẫn là phần thiếu.

### 3.3. Import, pivot, entity và đồng bộ combat

1. **Import từng họ sheet theo metadata riêng.** Texture Type Sprite, Multiple, Point, không mipmap, Compression None, Alpha Is Transparency; max texture size **4096** cho sheet rộng 3072/cao 2688 để tránh Unity tự giảm còn 2048. Không cắt tất cả bằng một cell size.
2. PPU khởi điểm: sheet pixel gốc 32; bốn sheet phóng ×8 là 256 nếu giữ nguyên; VFX tiếp tục PPU **80** theo `PixelFxImporter` và dùng width theo world unit. README miniboss gợi ý PPU 16, nhưng không áp dụng trực tiếp: thử PPU 32 rồi cân kích thước thân trong scene, vì PPU16 cho cell112 rộng7 world unit. Scale Visual riêng, không kéo cả hitbox theo độ lớn VFX.
3. Miniboss JSON có `pivot_px=(56,99)`. Cần xác nhận hệ tọa độ pivot nguồn; nếu từ trên xuống, Unity pivot **(0.5, 13/112 ≈0.1161)**. README lại gợi ý Bottom Center. Ưu tiên thông số JSON sau khi kiểm tra chân, ghi rõ quyết định vào importer. Không nhầm tọa độ đỉnh ảnh với đáy Unity.
4. MonsterSprites cung cấp Unity pivot **(0.5,0.0417)**. Nhóm khác chưa có pivot chính xác: đo một điểm chân/ground anchor cố định qua toàn state, không auto-crop từng frame rồi đặt lại pivot.
5. Dùng importer Editor nhỏ riêng cho quái, theo mẫu stable Sprite ID trong `PixelFxImporter`; hỗ trợ schema rows/dictionary khác nhau. Không đưa JSON quái vào importer PixelFX. Với hàng r, cell `(w,h)`, rect Unity là `(c*w, H-(r+1)*h, w,h)`.
6. Mở rộng prefab hiện có: `EnemyBrain`, `EnemySpriteAnimator`, Rigidbody2D gravity0/freeze rotation, collider chân, `SortingGroup`/`CryptDepthSorting`, healthbar. Tạo các prefab mới tại `Assets/Game/Prefabs/Enemies/Level01_Crypt/<PascalCase>.prefab`. Thêm `GroundAnchor`, `Muzzle`, `AttackOrigin` để tách đạn/hiệu ứng khỏi tâm sprite.
7. Bind `Down/Up/Side/Left` bằng **tên sprite**, không dựa vào thứ tự `LoadAllAssetsAtPath`. Side = right; chỉ flip khi thiếu left và ngoại hình cho phép. Nhóm một góc dùng fallback công khai trong dữ liệu; ưu tiên bổ sung art nếu yêu cầu chất lượng bốn hướng.
8. Quái thường/tinh anh chỉ bind idle/walk/attack/hurt/death; special không kích hoạt, dù sheet có sẵn. Chỉ miniboss/Boss bind special. Loop **chỉ idle/walk**. Attack/hurt/death/special one-shot; giữ frame cuối hoặc pose hold có chủ ý, không vô tình chạy lại special gây thêm damage.

Các sửa đổi runtime cần làm trước khi nối kỹ năng:

| Vấn đề trong code hiện tại | Thay đổi dự kiến |
|---|---|
| `EnemyBrain.UpdateAttack` hardcode `/12`, lấy `(FrameCount-1)/12` | Dùng FPS/độ dài của clip thật; thời gian hoàn thành là **N/FPS**, không kết thúc ngay khi mới vào frame cuối |
| `attackHitTime` là tỷ lệ duration, chưa có release frame chuẩn | Thêm mốc `releaseFrame`, `activeFrames`, phát event khi **đi qua mốc**, có cờ một lần; vẫn chạy đúng khi render bỏ frame |
| `EnemySpriteAnimator` là custom player | Thêm callback frame/completion trong player này; không thêm Animator chỉ để dùng Animation Event |
| Hurt hiện cố định 0.22 s, death trả pool dựa `/8` | Dựa thời lượng clip, tách stagger gameplay khỏi hurt visual; miniboss death7 FPS không bị trả pool sớm |
| `BeginSpecial` chạy sprite ngay, damage lại đợi 1.2 s | Điều phối Telegraph → Cast/pose → Release → Active → Recovery trên cùng timeline; giữ pose nếu active dài hơn clip |
| Facing đang bám player trong attack/special | Khóa hướng/điểm ngắm khi hết báo đòn; beam không quay theo người chơi trong thời gian active |
| `isBoss` vừa bật special vừa báo thắng toàn màn trong Die | Tách `tier`, khả năng special và **`isFinalBoss`/completion owner**. Miniboss không gọi chiến thắng |
| Special mẫu mọi Boss dùng AoE 30/36 damage + 8/12 đạn | Thay bằng profile riêng từng miniboss/Boss; quái thường/tinh anh không có profile skill và không bật special |
| Spawner chỉ SpawnAll/Return | Thêm spawn một wave, danh sách cá thể đang sống, sự kiện chết duy nhất và wave complete |
| Reset pool chưa chuẩn hóa mọi timer/action/callback | Hủy invoke/VFX/đạn sở hữu khi reset, đặt lại state/facing/timers, ID wave và cờ thưởng; không coi disable/cull là kill |

Giữ cấu trúc nhỏ theo dự án: mở rộng các component hiện tại; thêm `Level01EncounterController`, `EncounterZone`, `MinibossAbilityController`, `FinalBossAbilityController` nếu cần. Các tên này là **đề xuất, chưa tồn tại**. Wave có thể serialize trực tiếp trong scene hoặc dùng một Encounter asset nhỏ dưới `Assets/Game/Data/Encounters/Level01_Crypt`; không cần framework service mới.

### 3.4. Đạn và hitbox

| Nguồn | Cắt và phát |
|---|---|
| Miniboss `fx_projectiles.png` | 256×96, ô32×32: hàng0 Night Witch, hàng1 Venom Serpent, hàng2 Four Armed Demon; cột0–3 fly loop, 4–7 impact one-shot. Đề xuất 12 FPS, xoay từ hướng phải |
| e2 | Fly16×8, 2f; impact16×16, 3f; FPS đề xuất12. `sprite_meta` có muzzle theo hướng |
| m2/m2_v4 dự phòng | Fly16×16, 4f; impact24×24, 4f; không spawn mặc định |
| Nhãn Ma | Q: hàng16 fly4f, hàng17 impact4f, ô48×48; tách khỏi body frames |
| Quạ | Hiện dùng `CrowArrow` lấy art `SkillFX/FX/fx_bow_multishot_arrow_cream`; giữ cho prototype, kiểm tra màu đạn địch khác đạn người chơi |

Collider di chuyển đặt ở chân/đáy thân; hurtbox là vùng thân; hitbox tấn công là arc/capsule/beam/pool theo đòn. Kích thước PNG hoặc glow **không phải hitbox**. Muzzle, footprint, tầm đánh và damage window của phần lớn quái chưa được author; phải đo trước khi chốt combat. Đạn phải va tường/prop hợp lệ, hết hạn, không tự trúng owner và không tính damage nhiều lần vì nhiều collider con.

## 4. Tùy chỉnh VFX với PixelFX

### 4.1. Tái sử dụng pipeline đang có

PixelFX cung cấp hiệu ứng sinh bằng JavaScript; với Unity dùng PNG sheet/JSON xuất trước. Không cần chạy JS/Node trong game. Nguồn chính thức mô tả cách xuất sheet, pivot và timing: [PixelFX README](https://github.com/patch-gg/pixelfx/blob/5294518ce7c72e48b6100a744596e0acf57f2826/README.md).

Project đang ghim commit **`5294518ce7c72e48b6100a744596e0acf57f2826`** trong `Tools/PixelFX/manifest.json`; `export.mjs` từ chối checkout khác commit. Tại đường dẫn mặc định `D:/Game/pixelfx` chưa thấy checkout trong lần khảo sát. Không tự nâng phiên bản hoặc clone/import trong bước lập kế hoạch.

Luồng triển khai:

1. Chuẩn bị checkout đúng commit ngoài `Assets`; dùng Node >=18 theo [package gốc](https://github.com/patch-gg/pixelfx/blob/5294518ce7c72e48b6100a744596e0acf57f2826/package.json). GIF review cần ffmpeg theo công cụ project.
2. Bổ sung mục manifest có prefix **`enemy_`**, ví dụ `enemy_executioner_chain_impact`, `enemy_witch_hex_telegraph`, `enemy_serpent_poison_pool`, `enemy_demon_beam_loop`, `enemy_overlord_thorn_impact`. Không đổi profile skill người chơi.
3. Đặt recipe remix mới cạnh `soul-remix.mjs`, chỉnh màu, seed, hướng, source time window, duration và opacity. Export vẫn vào `Assets/Game/Resources/PixelFX`; `PixelFxImporter` hiện chỉ quét PNG ngay dưới thư mục này, không tự chuyển sang thư mục con.
4. Mở rộng thư viện/profile VFX cho quái để tham chiếu trực tiếp Sprite đã import. Có thể dùng runner/pool chung từ `SkillVfxLibrary` sau khi kiểm tra owner lifecycle; không sửa `SpellCatalog` để đăng ký chiêu của quái.
5. Giữ `ThirdParty/PixelFX/LICENSE` và NOTICE; phần font gallery không thuộc MIT của repo, không copy font gallery. [Thông báo nguồn](https://github.com/patch-gg/pixelfx/blob/5294518ce7c72e48b6100a744596e0acf57f2826/NOTICE.md).

`export.mjs` có crop chung cho cả clip, pivot shift, envelope và lựa chọn thời gian nguồn; FPS mặc định của project là24 nếu manifest không ghi. Đặt rõ FPS **24** cho các VFX mới, và duration start/loop/end riêng. Không tự dùng FPS animation body cho VFX. Recipe beam cần đồng bộ điểm phát thật: source [arcane-beam](https://github.com/patch-gg/pixelfx/blob/5294518ce7c72e48b6100a744596e0acf57f2826/src/fx/arcane/arcane-beam.js) có phần tay/origin lệch nhau, phải căn Muzzle sau crop.

### 4.2. Ma trận thêm/sửa/lược bỏ hiệu ứng

Các ID nguồn dưới đây đã đối chiếu trong [catalog tại commit ghim](https://github.com/patch-gg/pixelfx/blob/5294518ce7c72e48b6100a744596e0acf57f2826/docs/CATALOG.md). Mô tả gameplay là thiết kế riêng cho Màn 1.

| Chủ thể/đòn | Nguồn PixelFX ứng viên | Thêm hoặc sửa | Lược bỏ/tránh trùng |
|---|---|---|---|
| Đao Phủ — chém thường | `melee/heavy-cleave`, `impacts/hit-spark` | Chỉ thêm impact nhỏ vàng xám tại nơi trúng; giữ arc có sẵn trong sheet | Không chồng hai đường chém đầy đủ lên arc đã vẽ |
| Đao Phủ — quét xiềng | `melee/whip-crack`, `impacts/ground-slam` | Remix dây thành mắt xích thép, bụi thấp; telegraph hình quạt cùng góc hitbox | Không dùng nguyên roi da làm xiềng; giảm bụi che chân. [Nguồn roi](https://github.com/patch-gg/pixelfx/blob/5294518ce7c72e48b6100a744596e0acf57f2826/src/fx/melee/whip-crack.js) là nguyên liệu cần sửa |
| Dạ Nữ Vu — đạn nguyền | `shadow/void-orb`, `impacts/hit-spark` | Ưu tiên đạn32×32 nguồn miniboss; PixelFX làm impact/charge phụ | Chọn một visual fly, không dùng đồng thời hai orb |
| Dạ Nữ Vu — vùng nguyền | `shadow/hex-sigil`, `arcane/rune-circle` | Remix glyph thành decal mặt sàn tím, tách vòng báo và burst, ngắn hóa thời gian | Bỏ dummy/nhân vật minh họa; không nhầm rune xoay trang trí là biên damage |
| Xà Nữ — chém/phun độc | `nature/acid-splash`, `nature/poison-cloud` | Độc xanh vàng, impact0.25–0.35 s; pool start/loop/end tồn tại3 s | Giữ lưỡi tím và tia độc sẵn trong body; cloud mờ, không phủ kín arena |
| Ma Vương — xung lõi | `impacts/ground-slam` | Vòng mặt đất tím, đường biên rõ, burst ngắn | Không bật special AoE + 8/12 đạn mặc định của EnemyBrain |
| Ma Vương — tia lõi | `arcane/arcane-beam` | Charge/endpoint bên ngoài thân, beam start/loop/end và hướng cố định nếu đã có bản body sạch | Sheet special đã có beam ở frame5–7: không thêm beam thứ hai chồng lên; xem phương án dưới |
| Lãnh Chúa Vực Thẳm — bổ kiếm | `melee/heavy-cleave` | Tím đậm/đỏ rượu; bám pose melee Set B và chém đất Set A | Giữ slash tím có sẵn trong body, chỉ thêm impact ngoài thân |
| Lãnh Chúa Vực Thẳm — chấn địa/gai vực thẳm | `nature/thorns`, `nature/earth-spike` | Đá tối/năng lượng tím hợp phép chấn địa, bỏ lá hữu cơ; báo trước0.9 s | Không lấy toàn canvas làm hitbox |
| Boss — tia đài | `arcane/arcane-beam` | Hai điểm đầu/cuối, clip theo collider chắn tia, giữ lane né | Không kéo sprite dài xuyên cột trong khi hitbox dừng ở cột |
| Boss — triệu hồi/chết | `spawn/spawn-portal`, `shadow/dark-explosion` | Chỉ lấy portal/burst, không nhân vật nguồn; ưu tiên silhouette Boss thật | Không dùng effect có dummy/body minh họa; death Boss chưa có thì ghi placeholder |

Nhiều sheet đã gộp VFX vào body: flash trắng trong attack/death của Quạ/Sói; vệt chém của Đao Phủ/Xà Nữ; rune và tia lõi của miniboss; phép tím của Boss giáp đỏ. **Không thể xóa một màu tím toàn ảnh** mà vẫn bảo toàn nhân vật. Nếu chưa có PSD/Aseprite tách lớp, phương án mặc định là giữ VFX body, chỉ thêm telegraph/impact ngoài thân và bỏ overlay trùng. Muốn thay hẳn tia/chém cần bản body sạch hoặc mask theo frame được duyệt; tạo bản Derived, không sửa ảnh nguồn.

### 4.3. Timing cụ thể cho miniboss

Tất cả chỉ số frame dưới đây **bắt đầu từ0**; đây là mốc đề xuất sau khi quan sát dải down, cần scrub lại đủ hướng. Telegraph là bước riêng trước clip, không phải bật hitbox trong lúc báo đòn. Thời điểm release = `telegraph + releaseFrame/FPS`; hit-stop nếu có phải tạm dừng body, hitbox timeline và VFX nhất quán.

| Đòn | Báo trước | Mốc body | Gây sát thương/VFX | Sơ hở đề xuất |
|---|---|---|---|---|
| Đao Phủ thường | Windup trong clip; không thêm báo dài | attack f3–4 @11, bắt đầu khoảng0.273 s | Arc phía trước, một hit mỗi mục tiêu | 0.35 s |
| Đao Phủ quét xiềng | 0.70 s, khóa hướng trước release | special f4 @11 | Impact khoảng**1.064 s** sau bắt đầu báo; quạt2.2 world unit, 120° | 0.65 s |
| Nữ Vu đạn thường | Vung trượng trong clip | attack f3 @11, khoảng0.273 s | Sinh đạn tại Muzzle; impact khi va chạm, không lúc thả đạn | 0.25 s |
| Nữ Vu vùng nguyền | 0.75 s, khóa điểm khi bắt đầu báo | special f5 @11 | Nổ tại khoảng**1.205 s**, bán kính1.6; chỉ một điểm trong bản đầu | 0.65 s |
| Xà Nữ chém đôi | Trong clip | attack f4 @11, khoảng0.364 s | Hai lưỡi là một cửa sổ damage, tránh double-hit ngoài ý muốn | 0.30 s |
| Xà Nữ phun độc | 0.80 s, cone xanh | special f4 @11 | Thả3 đạn chậm tại khoảng**1.164 s**; tối đa2 pool, tồn tại3 s, tick0.5 s | 0.60 s |
| Ma Vương xung lõi | Trong clip | attack f4 @11 | Xung nhỏ phía trước/tiệm cận, biên1.5 | 0.35 s |
| Ma Vương tia lõi | 1.00 s, đường cảnh báo cố định | special f5 @11 | Active khoảng**1.455 s**, giữ pose beam1 s, damage tick0.25 s | 0.80 s |

Với Ma Vương, chọn một trong hai cách triển khai có kiểm soát: **(a)** giữ beam vẽ sẵn, giới hạn damage theo đúng chiều dài beam quan sát được và thêm PixelFX ở endpoint; **(b)** có body sạch rồi dùng beam PixelFX dài theo raycast. Cách (b) phụ thuộc asset bổ sung; chưa được xem là sẵn sàng.

Đề xuất cooldown special: Đao Phủ8 s, Nữ Vu7 s, Xà Nữ8 s, Ma Vương9 s, không tự tăng tốc theo ngưỡng30% của EnemyBrain mẫu. Các giá trị bán kính/cooldown là điểm bắt đầu cân bằng, phải đo với tốc độ di chuyển và footprint của player.

### 4.4. Timing Boss cuối và độ rõ trong bóng tối

Boss đã có melee/ranged/fall (Set B) và AoE/chém đất/triệu hồi (Set A), mỗi clip8f @10 FPS. Timing dưới đây vẫn là đề xuất gameplay; cần scrub để chốt release frame/pose hold, chưa coi metadata là hit-frame spec:

| Đòn Boss | Telegraph | Active | Recovery | Quy tắc |
|---|---|---|---|---|
| Bổ kiếm | 0.60 s | 0.15 s | 0.65 s | Cone120°, tầm2.4; khóa hướng trước khi chém |
| Chấn địa/gai vực thẳm | 0.90 s | Cụm bật lần lượt cách0.18 s; mỗi cụm1 hit | 0.75 s | P1 hai cụm, P2 ba cụm; không khóa kín tất cả lối chạy |
| Tia đài | 1.10 s | 1.00 s | 0.80 s | P1 một đài, P2 tối đa hai đài luân phiên; clip ở cột/tường |
| Triệu hồi tại50% HP | 1.00 s | Hai portal, ra đúng2 Tín Đồ | 0.60 s | Chỉ một lần mỗi lượt; không cộng thêm tia/gai trong lúc portal ra quái |

Phase2 đề xuất bắt đầu **50% HP**, không bật thêm tăng tốc30% ngoài ý muốn. Chỉ một đòn lớn đang active. Sau chuyển phase có ít nhất1 s để người chơi định hướng. Ánh sáng và âm thanh báo đòn phải còn rõ khi camera mask tối; không chỉ đổi SpriteRenderer sang unlit vì mask hiện cũng làm tối sprite unlit. Gắn light emitter/bổ sung cách render telegraph phù hợp, dành ngân sách nguồn sáng cho cảnh báo. Mask hiện giới hạn64 nguồn, không để đèn trang trí chiếm hết slot của đạn và telegraph.

Beam, poison và AoE có **damage volume riêng**, không tự damage từ pixel VFX. Telegraph biến mất/đổi kiểu đúng lúc active bắt đầu; tắt VFX trình diễn không được làm mất cảnh báo gameplay.

## 5. Kịch bản spawn từ đầu màn đến Boss

> **Bản spawn cụ thể mới nhất:** [LEVEL01_SPAWN_PLAN.md](LEVEL01_SPAWN_PLAN.md), kèm [sơ đồ](Artifacts/Level01SpawnPlan/level01-spawn-layout.png) và [dữ liệu wave/marker](Artifacts/Level01SpawnPlan/level01-spawn-plan.json). Bản mới thay thế vị trí, wave, trigger, rào và cách rút lui của phần 5 bên dưới: 30 marker có đối chiếu collider hộp, sáu rào kiểm tra lối vòng, tối đa 29 quái/lượt. Các bảng dưới giữ làm tham chiếu bản phác thảo ban đầu.

### 5.1. Khu vực và các marker cụ thể

![Sơ đồ Tilemap và marker đề xuất](Artifacts/Level01IntegrationPlan/map-geometry.png)

Giữ bố cục scene hiện hữu. Ranh giới dưới đây là vùng authoring gần đúng, chưa phải collider trigger cuối cùng. **20 marker đề xuất đều đã qua kiểm tra có Ground và không có ô Walls ở cell tương ứng**. Chưa chạy Physics2D để xác nhận footprint prop, khoảng trống player, line-of-sight, cầu thang hoặc kết nối đường đi. Khi implement, kiểm tra cả collider và các surface cầu thang, không chỉ hỏi HasTile.

| Zone | Vùng local Tilemap dự kiến | Marker ô `(c,r)` → world center | Vai trò vị trí |
|---|---|---|---|
| Z1 Lối vào | Cụm phía tây, quanh local x4–12/y-9…-21, dưới Entry Stairway | **1A** `(6,-13)`→`(13,-25)`; **1B** `(8,-14)`→`(17,-27)`; **1C** `(5,-17)`→`(11,-33)`; **1D** `(9,-19)`→`(19,-37)` | 1A/B quái hướng dẫn; 1C/D wave sau, Đao Phủ ở điểm xa player đã kiểm tra |
| Z2 Hành lang cổ | Dải local x15–21/y-8…-19 | **2A** `(16,-10)`→`(33,-19)`; **2B** `(17,-13)`→`(35,-25)`; **2C** `(19,-17)`→`(39,-33)`; **2D** `(20,-18)`→`(41,-35)` | 2A/B xạ thủ; 2C/D vùng tụ và Nữ Vu; tránh đặt thân Boss trong cửa hẹp |
| Z3 Phòng nguyền | Sảnh nam, local x13–33/y-19…-27 | **3A** `(18,-23)`→`(37,-45)`; **3B** `(23,-22)`→`(47,-43)`; **3C** `(27,-24)`→`(55,-47)`; **3D** `(21,-20)`→`(43,-39)` | 3A/B quái nhỏ; 3C elite; 3D Xà Nữ sau khi dọn hành lang tới đây |
| Z4 Điện thờ cổ | Phòng bắc, local x26–38/y-4…-11 | **4A** `(28,-7)`→`(57,-13)`; **4B** `(32,-6)`→`(65,-11)`; **4C** `(36,-8)`→`(73,-15)`; **4D** `(31,-10)`→`(63,-19)` | Các phía bàn thờ; quái phép ở rìa, Ma Vương ở khoảng sàn trống sau khi kiểm tra props |
| Z5 Phòng Boss | Phòng đông local x43–51/y-5…-17 | **5A** `(45,-10)`→`(91,-19)`; **5B** `(48,-12)`→`(97,-23)`; **5C** `(46,-15)`→`(93,-29)`; **5D** `(49,-7)`→`(99,-13)` | Boss ứng viên5B; adds5A/C; 5D điểm dự phòng, tránh throne collider |

Trong code, lưu một danh sách marker hợp lệ cho từng entry, tránh `i % positions.Length` làm nhiều quái chồng cùng tọa độ. Nếu cần nhiều con hơn marker, có offset riêng đã validate. Không scale actor ×2 vì là con Dungeon Grid: đề xuất root `Level01_Encounters` identity ngoài Grid, marker lấy world bằng Tilemap API.

Trigger đặt trên tuyến đi sau chân cầu thang Z1, đoạn vào hành lang Z2, đầu sảnh nam Z3, sau Sanctum Stairway Z4 và cầu đông Z5. Dùng trigger chỉ bắt Player, yêu cầu điều kiện tiến độ, chốt một lần theo encounter ID. Kích thước trigger và vị trí cửa collider phải được vẽ/đo trong scene; không lấy bounds cả phòng làm trigger khởi động sớm từ phía sau tường.

### 5.2. Wave và điều kiện kích hoạt

Tổng bản chính: **22 quái thường/tinh anh +4 miniboss +1 Boss**, thêm **2 Tín Đồ** được gọi đúng một lần trong trận Boss = **29 cá thể tối đa mỗi lượt**, chưa tính nhánh tùy chọn. Bốn elite humanoid dự phòng không tham gia. Với wave trộn miniboss, giới hạn đồng thời tối đa3; toàn màn không bật tất cả Zone ngay Start.

| Zone/wave | Thành phần chính xác | Vị trí | Kích hoạt/chuyển wave |
|---|---|---|---|
| Z1-W1 | **2 Chuột Xương** | 1A/B, cách Player tối thiểu3 world unit | Player đi qua trigger sau cầu thang; chỉ lần đầu lượt |
| Z1-W2 | **1 Chuột +1 Tín Đồ** | 1B/C | W1 chết hết, nghỉ1.5 s |
| Z1-W3 | **1 Đao Phủ +1 Chuột +1 Tín Đồ** | Boss1D, hộ vệ1A/B hoặc marker dự phòng hợp lệ | W2 chết hết, báo miniboss1.0 s rồi xuất hiện; tổng Z1 có6 quái nhỏ |
| Z2-W1 | **2 Quạ Xạ Thủ +1 Dơi Pháp Sư** | 2A/B/C | Đủ điều kiện vào Z2; báo điểm spawn0.6 s |
| Z2-W2 | **1 Quạ +1 Dơi** | 2B/D | W1 chết hết, nghỉ1.5 s |
| Z2-W3 | **1 Dạ Nữ Vu** | 2C hoặc cụm sàn rộng đã đo | W2 chết hết, nghỉ2.0 s; không ép miniboss vào chỗ đứng của ranged cũ |
| Z3-W1 | **2 Giòi Nuốt Xác +1 Cóc Độc** | 3A/B/D | Vào sảnh nguyền, camera/đèn giới thiệu nguy hiểm0.8 s |
| Z3-W2 | **1 Cóc +1 Nhện Chúa Máu tinh anh** | 3A/C | W1 chết hết, nghỉ1.5 s; cảnh báo elite0.8 s |
| Z3-W3 | **1 Xà Nữ Độc** | 3D hoặc vị trí trống trung tâm | W2 chết hết, nghỉ2.0 s; quái thường không tạo pool độc; giữ arena trống trước miniboss |
| Z4-W1 | **1 Nhãn Ma +2 Tín Đồ** | 4A/C/D | Player tương tác điện thờ; không tự bắn khi player còn trên cầu thang |
| Z4-W2 | **1 Sói Địa Ngục tinh anh +1 Nhãn Ma** | 4A/C | W1 chết hết, đài lửa nhấp báo; tương tác bắt đầu đợt2; chờ không phát sinh quái |
| Z4-W3 | **1 Ma Vương Bốn Tay +1 Nhãn Ma** | Boss4B, hộ vệ4D | W2 chết hết, nghỉ2.0 s; tự bắt đầu, báo miniboss1.0 s |
| Z5-P1 | **1 Lãnh Chúa Vực Thẳm** | 5B, không đè ngai | Có đủ4 Ấn và tương tác nghi thức; đóng cửa cầu đông rồi gọi Boss |
| Z5-P2 | Boss đang sống + **2 Tín Đồ**, không thêm Boss mới | Adds5A/C | HP qua50% lần đầu; portal báo1.0 s, không lặp khi hồi HP/đổi state |

Không dùng thời gian cố định để mở wave tiếp theo khi quái cũ còn sống. Điều kiện hoàn tất là toàn bộ cá thể thuộc wave chết thật và hết pending spawn. Nếu Player yếu, thời gian kéo dài; game không dồn wave để ép đạt mục tiêu4–5 phút.

### 5.3. Nhịp độ mục tiêu và cân bằng ban đầu

Kịch bản vừa muốn 4–5 phút toàn màn, vừa nói trung bình mỗi Zone1 phút và Boss có thể lâu hơn; hai kỳ vọng này dễ vượt5 phút. Đề xuất lấy **290 s** làm ngân sách baseline, các khoảng dưới đây **đã bao gồm di chuyển trong khu**, chưa tính chết, dừng đọc hướng dẫn hoặc đứng chờ tương tác.

| Đoạn | Thời gian mục tiêu | Nhịp độ |
|---|---|---|
| Z1 | 55 s | Hai lượt nhỏ12–16 s tổng; giới thiệu2–4 s; miniboss18–22 s; còn lại đi/nhận Ấn |
| Z2 | 50 s | Đạn đơn dễ đọc; hai nhóm trước miniboss; miniboss18–22 s |
| Z3 | 50 s | Giới thiệu độc, một elite; miniboss18–22 s, tối đa2 pool |
| Z4 | 50 s | Người chơi chủ động khởi động đợt, một elite; miniboss18–22 s |
| Z5 | 65 s | Nghi thức ngắn, Boss50–55 s gồm phase2/adds |
| Nhặt loot/chuyển tiếp ngoài các đoạn trên | 20 s | Đi qua cửa, nhận thưởng, về Hub |
| **Tổng** | **290 s ≈4 phút50 giây** | Là mục tiêu cần đo, không phải kết quả đã chạy |

Player code mặc định speed3; Grid ×2 làm đường đi dài hơn so với nhìn cell. Đo thời gian chạy tuyến không giao tranh trước khi chốt ngân sách. Nếu riêng thời gian đi đã vượt ngân sách, chỉnh vị trí trigger/đường đi hoặc số wave, không che bằng cách giảm telegraph nguy hiểm. Thời gian tutorial/modal và chờ người chơi tự kích hoạt nên đo riêng.

Chưa chốt HP/damage tuyệt đối vì loadout demo chưa chọn. Dùng số đòn hạ mục tiêu để tune: quái nhỏ2–3 đòn cơ bản, ranged2–3, elite5–6; miniboss sống khoảng18–22 s, Boss50–55 s với bộ trang bị chuẩn Lv2–3. Điều chỉnh theo DPS thực tế, thời gian bất khả xâm phạm và khoảng né; không sao chép damage30/36 trong special mẫu.

Giới hạn đọc trận ban đầu: Z1 tối đa3 địch, Z2 tối đa3, Z3 tối đa3, Z4 tối đa3, Boss+2 adds. Tối đa2 địch đánh cận chiến cùng lúc; trong lúc miniboss/Boss báo skill lớn, hộ vệ hoãn thả đạn nguy hiểm. Đề xuất tổng đạn địch bay≤8, pool độc từ Xà Nữ≤2, một telegraph lớn đang active; giữ vùng né đủ rộng cho footprint player.

### 5.4. Bốn Ấn, cửa, ánh sáng và kết màn

Trạng thái encounter đề xuất: `Dormant → Telegraph → WaveActive → Intermission → Miniboss → AwaitSeal → Cleared`. Boss: `Locked → Ready → Ritual → Phase1 → Transition → Phase2 → Defeated → Loot → ExitReady → Completed`. Mỗi lần chuyển kiểm tra run ID và chỉ thực hiện một lần.

- Mỗi miniboss rơi một Ấn định danh riêng: Cổng/Bóng/Nguyền/Điện, không dùng số lượng4 vật phẩm giống nhau. HUD0/4…4/4. Đề xuất lưu như **quest/run flag**, không chiếm ô túi, không bán/bỏ, không mất vì loot collider rơi ngoài sàn.
- Miniboss chết chưa tự cho phép bỏ qua hộ vệ: Ấn có thể hiện ở chân Boss, nhưng chỉ xác nhận `Cleared` sau khi các quái còn lại của encounter đã chết và Ấn đã nhận. Có cơ chế đưa Ấn về marker nếu rơi kẹt; nhặt2 lần không nhân đôi tiến độ.
- Sau Ấn1, fade giảm tối Z1 theo yêu cầu kịch bản. Quy tắc bóng tối ở Z2–4 và Lõi Lửa Xanh chưa chốt: đề xuất lần đầu chỉ dùng đài sáng cố định, bổ sung co vòng sáng/Lõi sau khi có spec. `CryptDarkness` hiện hỗ trợ SetDarkness nhưng chưa có gameplay tiêu hao ánh sáng.
- Cửa Z1→Z2, Z2→Z3, Z3→Z4 và cầu Z4→Boss phải có collider tiến độ và HUD thiếu điều kiện. Rà mọi đường vòng, kể cả hành lang trên/bên hông; không chỉ khóa một sprite cửa. Cửa Boss kiểm tra **đủ bốn ID Ấn + bốn Zone clear** ngay lúc nghi thức.
- Đề xuất chỉ dâng Ấn khi tương tác nghi thức; chuyển nguyên tử `sealsOwned → ritualCommitted`, tránh xóa Ấn rồi load lỗi khiến mất quyền gọi Boss. Không tiêu Ấn ở cửa trung gian.
- Khóa arena sau khi Player đã vào trong và vị trí không chồng cửa. Địch có leash trong Zone; không truy đuổi xuyên các khu và không bắn từ Zone chưa active. Chết/thoát phải giải phóng khóa và VFX theo run lifecycle.
- `EnemyBrain.Die` hiện gọi `NotifyBossDefeated` với mọi `isBoss`, và UI thắng disable player + `Time.timeScale=0`. Cần chuyển trách nhiệm thắng về controller của **Boss cuối**, đợi death clip xong, clear hazard/adds và cho Player nhặt đồ.
- Boss chết: `Defeated`, ngừng damage, hoàn tất death/VFX, thả loot một lần, bật cổng. Player vẫn di chuyển. Chỉ khi tương tác cổng mới gọi hoàn thành dungeon/quest rồi về Hub qua cơ chế `WorldMapProgress` hiện có. Không kích hoạt overlay thắng dừng game trước bước nhặt đồ.

Khóa arena khi bắt đầu combat là đề xuất để giải quyết kéo miniboss khỏi phòng. Checklist kịch bản lại có mục “bỏ qua miniboss1 rồi quay lại”; cần chốt ý nghĩa này trước implement. Nếu phải cho rút lui, dùng `Suspended` và reset combat có kiểm soát, giữ final gate yêu cầu đủ4 Ấn; không vừa yêu cầu khóa cứng vừa nghiệm thu bỏ qua.

### 5.5. Quái kẹt, chết, thoát và chống nhận thưởng trùng

- Wave controller đếm chết bằng death event mang `spawnInstanceId/waveId`, không đếm số GameObject đang active. Enemy về pool, culling và scene unload không được giả thành một kill mới.
- Nếu quái không tiến triển khoảng5 s, thử đổi đường/steering; khoảng10 s mới chuyển nó về marker gần nhất hợp lệ trong arena, có báo xuất hiện, giữ HP và ID. Nếu hết marker, ghi diagnostic và dùng một vị trí cứu hộ đã author. Không tự giết để mở cổng hoặc phát thêm loot.
- Pending spawn lỗi không được treo vô hạn hoặc im lặng mở wave; retry giới hạn và log thiếu prefab/marker, kèm recovery path.
- Theo phần đã điền của kịch bản, **HP0 và thoát giữa lượt đều là thua**. Baseline đề xuất retry toàn màn: reset wave, Ấn và ritual của lượt; character save theo luật game. Checkpoint/lưu giữa dungeon là mục chưa chốt, không mặc định đã có.
- `PlayerSaveData` hiện không có schema run gồm wave/Ấn/miniboss/cửa/ritual/reward ledger. Nếu cần resume/checkpoint phải bổ sung dữ liệu versioned và quy tắc commit, không chỉ lưu một số `currentWave`.
- Dùng khóa thưởng theo `(runId, encounterId, rewardId)`; Boss/miniboss reset không phát thưởng hai lần. Cần chốt khi chết có giữ vàng/XP/loot không để tránh farming từ reload. Không chạy validation trên save thật.
- Nguồn hồi phục chắc chắn đề xuất: một bình sau Z1 và một điểm chuẩn bị trước Boss, không phụ thuộc RNG; loại item, lượng hồi và giới hạn phải chốt theo hệ inventory hiện có.

## 6. Báo cáo thiếu sót và việc cần bổ sung trước implement

P0: chặn bản hoàn chỉnh; P1: chặn chất lượng/cơ chế tương ứng; P2: có thể để sau. Phân biệt rõ **asset thiếu**, **metadata thiếu**, **logic chưa có** và **quyết định thiết kế chưa chốt**.

| Ưu tiên | Thiếu/xung đột đã xác minh | Cần bổ sung/quyết định cụ thể | Có thể làm phần nào trước |
|---|---|---|---|
| **P1** | Boss đã chốt Lãnh Chúa Vực Thẳm; thiếu idle/hurt riêng, hướng attack/skill/death và pivot thống nhất | Duyệt fallback idle/flash và đủ hướng cần dùng; căn Set B với skill Set A, xác nhận release frame | Portrait đã import; có thể tích hợp animation nguồn, không cần đổi mẫu Boss |
| **P0** | `isBoss` đồng thời special và thắng; UI thắng dừng ngay | Tách final completion, death/loot/exit và phân biệt miniboss | Thiết kế/kiểm tra luồng controller trước art cuối |
| **P0** | Chưa có encounter Zone/wave/4 Ấn/gate controller | Dữ liệu wave, collider cửa/trigger, luật clear/ritual và callback chết | Author các marker đã đo và test một Zone |
| **P0** | Còn nhiều `[Điền]` trong kịch bản; loadout demo chưa chốt | Xác nhận 4 miniboss/4 Ấn, khóa arena hay cho rút lui, baseline gear/DPS, chết/thoát/retry | Dùng đề xuất ở tài liệu làm cấu hình draft, không coi đã chốt |
| **P1** | Bốn quái nhỏ khổ lớn chỉ một góc; idle không có dải độc lập | Nếu cần top-down bốn góc thật: vẽ down/up/left/right cho walk/attack/hurt/death; thêm idle hoặc duyệt fallback | Prototype một góc có cảnh báo trong data |
| **P1** | Nhện/Nhãn Ma thiếu metadata state/pivot và idle riêng; skill không dùng | JSON xác nhận row mapping, clip lengths, foot pivot, release frame; idle fallback hoặc asset mới | Cắt thử đúng lưới, review scrub trước prefab |
| **P1** | Quạ/Sói attack có flash hurt ngay frame0, không có hurt riêng; mapping được suy luận | Duyệt giữ style này hoặc cung cấp attack sạch/hurt riêng; duyệt các hướng đánh; special nguồn không sử dụng | Dùng prefab thử hiện có, không tuyên bố animation đã đúng hoàn toàn |
| **P1** | MonsterSprites các hướng được dựng từ ảnh down; e2 thực sự cầm cung | Duyệt chất lượng hướng, tên hiển thị và hành vi e1/e2; giữ ID nếu không có migration quest | Tái sử dụng ID, cập nhật mô tả |
| **P1** | Miniboss README Bottom Center khác `pivot_px=(56,99)`; FPS death/hurt khác runtime mẫu | Xác nhận hệ tọa độ pivot, scrub chân; runtime đọc FPS thật | Không cần xin thêm animation miniboss nếu chấp nhận art hiện có |
| **P1** | VFX đã dính trong body, thiếu lớp/mask để thay hoàn toàn | Aseprite/PSD/layer sạch hoặc mask theo frame; đặc biệt beam Ma Vương | Giữ baked VFX, thêm telegraph/impact, bỏ effect chồng |
| **P1** | Phần lớn quái chưa có prefab/hurtbox/muzzle/attack geometry | Bảng kích thước thân theo world unit, offset chân, socket theo hướng, hit frame, cooldown, damage, knockback | Đo và author trong Unity, không suy từ kích thước canvas |
| **P1** | Map đã có layout/collider nhưng chưa có Zone bounds, marker navigation/arena/cổng và whitelist raycast | Đặt trigger/cửa, kiểm tra footprint props/cầu thang, đường vòng và line-of-sight; chốt cột chặn/vỡ | Dùng20 điểm qua tile-check làm ứng viên, chưa dùng production |
| **P1** | Bốn sheet3072 có thể bị importer max2048 giảm kích thước; miniboss cao2688 cũng vậy | Preset importer theo họ, max4096 hoặc bản derived nearest đã kiểm chứng | Copy nguyên và audit trước slicing |
| **P1** | PixelFX đã có công cụ nhưng chưa có profile đòn quái, checkout mặc định chưa sẵn | Checkout đúng commit, recipe/remix mới, review màu/seed/start-loop-end, nối runner/lights | Soạn manifest/profile trước khi export |
| **P1** | Không có luật co vòng sáng, Lõi Lửa Xanh, hồi phục chuẩn trong phần kịch bản đã chốt | Spec bán kính/hao sáng, nguồn nạp, đạn luôn thấy, bảo hiểm hồi phục; hoặc hoãn cơ chế này trong đợt1 | Giữ darkness/đèn cố định; Ấn1 làm sáng Z1 |
| **P1** | Chưa có run save/checkpoint/reward ledger | Chốt retry toàn màn hay checkpoint; vàng/XP/bình/Ấn/ritual/loot khi chết và thoát | Baseline retry toàn màn, tránh hứa resume chưa có |
| **P1** | Bản quyền/nguồn phát hành của gói quái Downloads chưa có trong2 README/14 JSON | Ghi tác giả, nguồn và quyền dùng của từng họ quái trước phát hành | Không chặn kiểm kê/thiết kế nội bộ |
| **P2** | Chưa xác minh bộ SFX riêng cho miniboss/Boss/Ấn/portal | Cue telegraph, release, hit, phase transition, seal pickup; mix ưu tiên tiếng báo đòn | Dùng placeholder có ID, không bỏ qua thông tin báo đòn |
| **P2** | Bốn elite dự phòng, nhánh rương, cột vỡ/lối tắt chưa có thiết kế cuối | Chốt có dùng và thời gian mục tiêu; elite chỉ đánh thường, không yêu cầu special | Không đưa vào baseline29 cá thể |

Quái thường/tinh anh đã chốt không có skill: không yêu cầu bổ sung animation skill, không tạo cooldown hay VFX cho skill của nhóm này. Run riêng không bắt buộc; idle có thể giữ frame đầu nếu được duyệt. Boss đã có các sheet nguồn ở3.2; việc bind prefab, fallback và chuẩn hóa pivot vẫn phải hoàn tất.

## 7. Thứ tự triển khai và điều kiện nghiệm thu

| Bước | Công việc | Đầu ra review được | Điều kiện chuyển bước |
|---|---|---|---|
| 1 | Chốt các P0 và baseline loadout; giữ scene/script đang chỉnh dở | Roster phiên bản mới, quyết định Boss, luật Ấn/cửa/retry | Danh tính Boss đã chốt; luật kết màn và các P0 còn lại được chốt |
| 2 | Copy chọn lọc theo CSV; importer theo4 họ sheet; giữ GUID cũ | Sprite names/rects/pivot đúng, ảnh trước/sau slice | Không crop sai, không downscale ngoài ý muốn, không lấy ô đệm |
| 3 | Sửa timing/state/completion, tạo prefab quái và miniboss | Một scene thử không đụng save, scrub đủ state/hướng | Hit/release/death đúng FPS, reset pool không nhân damage/loot |
| 4 | Làm hoàn chỉnh Z1 với2 wave nhỏ+wave miniboss, Ấn1 và ánh sáng | Một đoạn chơi end-to-end với UI rõ | Clear đúng6 quái nhỏ+1 miniboss, không bật victory |
| 5 | Author Z2–4, gate/trigger, spawn markers và khả năng riêng | Toàn tuyến đủ4 Ấn, chống đi tắt, chống quái kẹt | Không treo wave, không sinh trùng khi quay lại |
| 6 | Export/remix PixelFX từng đòn, kiểm tra trên body thật và darkness | Contact sheet/GIF, timing capture, profile có seed | Biên telegraph khớp damage, không dummy/beam chồng, không che đường né |
| 7 | Boss đúng mẫu, phase2/adds, loot rồi cổng về Hub | Một lượt hoàn chỉnh tới Completed | Chỉ final Boss kết màn; dâng Ấn/loot một lần |
| 8 | Cân thời gian và Play Mode validation | Báo cáo thời gian từng Zone, đường chạy, số frame và lỗi còn lại | Mục tiêu4–5 phút với loadout chuẩn; ghi riêng tutorial/chết |

Checklist kiểm thử khi implement, **chưa được chạy trong bước lập kế hoạch**:

- Import lặp lại không đổi reference sprite cũ; đủ132 frame mỗi miniboss, đúng thứ tự hướng khác nhau; không có tên trùng hoặc ô đệm được bind.
- Kiểm tra attack11 FPS, death7 FPS, hurt8 FPS; ở30/60/120 FPS render, đi qua release frame vẫn phát đúng một lần. Pause/hit-stop không làm body/hitbox/VFX lệch nhau.
- Quái thường/tinh anh chỉ đánh thường, không tự vào state Special hoặc tạo AoE/pool độc/đòn lao riêng; các hàng special nguồn không sử dụng.
- Idle/walk loop; special của miniboss/Boss không loop gây lại damage; cast bị ngắt hoặc owner chết phải hủy damage còn chờ và VFX tương ứng.
- Scene spawn đúng tối đa29 cá thể theo thiết kế; không có quái Zone khác spawn ngay Start; quay lại Zone clear không phát lại wave/Ấn.
- Đủ4 ID Ấn mới gọi Boss, không mở bằng4 bản sao; túi đầy, nhặt hai lần, Ấn rơi ngoài sàn không khóa tiến độ.
- Miniboss chết không hiện victory; Boss chết không đóng băng loot; chỉ tương tác exit mới hoàn tất và trở về Hub.
- Kiểm tra đường đi, solid prop/cầu thang, cửa đóng khi Player đứng gần, retreat/leash, quái kẹt và marker không còn hợp lệ.
- Beam dừng ở collider cột/tường; poison có giới hạn pool và tick; projectile không xuyên vật chắn hoặc gây nhiều hit từ collider con.
- Trong bóng tối vẫn đọc được đạn, silhouette địch nguy hiểm và telegraph; mức giảm hiệu ứng chỉ bỏ trang trí, giữ thông tin gameplay.
- Chết/thoát ở từng Zone, giữa nghi thức và sau Boss: reset/khôi phục theo luật đã chốt; không mất quyền mở Boss, không nhận thưởng trùng.
- Dùng `node Tools/PixelFX/verify.mjs` cho sheet mới và các kiểm tra Editor/Play Mode phù hợp. Validator hiện có tập trung skill player, cần bổ sung phạm vi quái; báo pass của player không thay cho kiểm tra encounter.

Giới hạn khảo sát: đã kiểm kê, nhìn ảnh và đối chiếu code/scene trên đĩa; **chưa chạy chiến đấu, đo performance, scrub live animation hoặc validate collider trong Màn 1**. Cập nhật sau khảo sát: đã thay portrait Boss trong Assets và cập nhật roster/kịch bản/mapping. Chưa sửa scene, prefab hoặc script gameplay; bản gốc Downloads và các thay đổi đang có được giữ nguyên. Boss chưa được nối vào combat trong scene.

## 8. Asset bổ sung bằng image generation

Đã tạo bộ bốn hướng cho Chuột/Cóc/Dơi/Giòi (idle/walk/attack/hurt/death), hurt riêng cho Quạ/Sói, idle riêng cho Nhện/Nhãn Ma và hai sheet Lãnh Chúa Vực Thẳm (idle/hurt và melee/ranged/chém đất/AoE/summon/death). Quái thường không có skill. Không tạo lại bốn miniboss vì đã đủ các state nguồn.

Gói có10 PNG +10 JSON,608 frame/128 clip. PNG đã đóng gói lưới đều bằng cách cắt và chép frame, không resize hoặc vẽ lại pixel; raw image_gen được giữ riêng. Thông số frame/sheet/FPS/loop/pivot và cảnh báo nằm trong [README](Artifacts/GeneratedEnemies/Level01_v1/README.md), [validation](Artifacts/GeneratedEnemies/Level01_v1/validation.json) và JSON từng sheet. Có [preview offline](Artifacts/GeneratedEnemies/Level01_v1/index.html) và [prompt cuối từng ảnh](Artifacts/GeneratedEnemies/Level01_v1/generation-results.json).

Trạng thái: **đã có ứng viên, chưa thay asset đang chạy**. Cần review độ nhất quán nhân vật, hướng nhìn, chuyển động, anchor và thời điểm hit. Clip actions Boss mới4f/hướng, không tương đương bộ nguồn8f; phải retime khi tích hợp.
