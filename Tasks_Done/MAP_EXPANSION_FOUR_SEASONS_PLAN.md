# Kế hoạch Mở rộng Bản đồ Trang chủ (Hub) thành Bản đồ 4 Mùa (Xuân – Hạ – Thu – Đông)

> **Trạng thái:** Đã chốt thông số cho **Giai đoạn 1 (Map cơ bản tĩnh)** — Sẵn sàng thực thi qua UnityMCP (`mcpUnity` / `unityMCP`).
> **Dự án:** `DungeonMerchant` (`D:\Game\DungeonMerchant`) · **Unity:** `6000.3.25f1` · **URP:** `17.3.0` · **2D Tilemap Extras:** `6.0.3`.

---

## Mục tiêu & Quyết định Kiến trúc Đã Chốt

Mở rộng scene trang chủ `Assets/Game/Scenes/Gameplay/Gameplay.unity` từ đảo cỏ hiện tại (`33 × 33` tiles) thành **bản đồ ngoài trời 4 mùa liên tục**, giữ nguyên toàn bộ cụm bia đá chức năng và cổng dịch chuyển ở trung tâm, mở 4 tuyến đường mòn lớn dẫn ra 4 vùng có ranh giới tự nhiên (sông/suối, cầu, vách đá).

### Các quyết định đã khóa cho Giai đoạn 1:
1. **Kích thước tổng thể:** **`104 × 104` tiles** quanh tâm Hub `(-1, 5)` (`X = [-53 .. +50]`, `Y = [-47 .. +56]`), bảo đảm thời gian đi bộ từ cổng Hub ra rìa từng mùa đạt **`10.5 – 14.5 giây`**.
2. **Bố cục 4 hướng:** **Xuân (Tây Bắc / NW)** · **Hạ (Đông Bắc / NE)** · **Thu (Đông Nam / SE)** · **Đông (Tây Nam / SW)**.
3. **Phong cách chính của mùa Thu:** Dùng `autumn_tileset.png` (`16×16`) + `leaf_carpet_*` làm nền chính để đồng bộ với `winter_tileset.png` & `frostpine`, kết hợp cây từ `Autumn_Forest_Objects.png` và `03_Autumn_Thu/Trees/`; đồng thời đưa **cả** `Autumn_Forest_Tiles.png` (`32×32`) vào `TP_FS_Autumn` để người dùng tùy chọn khi tự tô vẽ thêm.
4. **Hạn chế tối đa Code (0 dòng code C# runtime):**
   - **KHÔNG** sửa `TopDownCharacterController.cs`, `CameraFollow.cs`, `DungeonCameraController.cs` hoặc các script gameplay khác (trừ trường hợp phát hiện bug runtime bắt buộc).
   - Dùng quy ước đặt tên mọi Tilemap nền đi được chứa chữ **`"Grass"`** (`TM_Spring_Grass`, `TM_Summer_Grass`, `TM_Autumn_Grass`, `TM_Winter_Grass`) để `CacheSceneMapBounds()` tự động mở rộng giới hạn di chuyển.
   - Tận dụng 100% công cụ chuẩn Unity: `Grid`, `Tilemap`, `RuleTile`, `Tile Palette`, `TilemapCollider2D` (`CompositeOperation.Merge`), `CompositeCollider2D`, `Prefab`, URP 2D `CustomAxis (0, 1, 0)` Y-Sort.
5. **Phạm vi loại trừ ở Giai đoạn 1 (để làm ở giai đoạn sau):**
   - Chưa thêm quái từng vùng, chưa làm 8 icon nguyên liệu.
   - Chưa xử lý animation/hiệu ứng nâng cao: `RiverBank/Anim_Frames` (`f1..f3`), `00_Common/Water/Advanced_WaterFX/` (`shoreline_sheet.png`, `waterfall_sheet.png`), `00_Common/Water/Frostpine_Water_Anim/`, `*/WindAnimations/`, `00_Common/Weather_And_Particles/`.

---

## 1. Báo cáo Hiện trạng Dự án (Đã khảo sát qua UnityMCP)

### 1.1. Scene `Gameplay.unity` — Grid, Tilemap, Hub, Camera & Player

| Thành phần | Giá trị thực tế trong dự án |
|---|---|
| **Phiên bản Unity & Pipeline** | Unity `6000.3.25f1`, URP `17.3.0` (`MapURP`), `2D Tilemap Extras 6.0.3` |
| **Cấu hình Y-Sort URP 2D** | `Assets/New Universal Render Pipeline Asset_Renderer.asset` đã bật sẵn `m_TransparencySortMode = 2` (`CustomAxis`) và `m_TransparencySortAxis = (0, 1, 0)` |
| **Grid hiện tại** | `SCENE/LAYER 1/Tilemap`: `Cell Size = (1, 1, 0)`, `Rectangle`, `Tile Anchor = (0.5, 0.5, 0)` |
| **Tilemap đang có (2 cái)** | 1. `Layer 1 - Grass`: `1,089` tiles (`X = [-17..15]`, `Y = [-11..21]`, `33×33`), `Sorting = Layer 1 / Order 0`, `Mode = Individual`, `Mat = MapLitStencil.mat`, không collider.<br>2. `Layer 1 - Stone Ground`: `280` tiles (`X = [-17..15]`, `Y = [-15..21]`, `33×37`), `Sorting = Layer 1 / Order 1`, `Mode = Individual`, `Mat = MapLitStencil.mat`, không collider. |
| **Khu vực trung tâm (Hub)** | Tâm địa lý khoảng `(-1, 5)`. Cụm bia/tượng (`statue_plaza_asset`, `stone_swords_256`, `stone_trade_stele_64x96`, `quest_stele_preview_304x332`, `forge_stele_76x96`, `magic_stele_76x100`, `portal_preview_256x256`) nằm trong `X = [-12.98..13.80]`, `Y = [-6.40..18.65]`. Toàn bộ `89` prefab `PF Plant`/`PF Props`/`PF Struct` nằm trong `X = [-16.07..14.87]`, `Y = [-10.65..20.84]`. |
| **Player** | Vị trí `(0, 0, 0)`, `localScale = (2, 2, 1)`, `idle-01` (`216×280`, `PPU = 530` → `0.82 × 1.06` unit), `CapsuleCollider2D` (`0.84 × 0.84` world), hiện `Sorting = Layer 3 / Order 0`, `SpriteSortPoint = Pivot` (`pivot = (0.5, 0.5)`). |
| **Tốc độ di chuyển** | `Assets/Game/Scripts/Player/TopDownCharacterController.cs`: `speed = 3.0` u/s (`+0.45` khi tay không = `3.45` u/s; Sprint `×1.55` = `4.65–5.35` u/s). |
| **Camera** | `Main Camera` ở `(0, 0, -10)`, dùng `DungeonCameraController` (`defaultZoom = 7`, `minZoom = 3.5`, `maxZoom = 11`, tầm nhìn mặc định `~24.9 × 14.0` unit). |
| **Tile Palette & RuleTile cũ** | `Assets/Game/Art/Tile Palette/` có `TP Grass.prefab`, `TP Stone Ground.prefab`, `TP Wall.prefab`, `TP Crypt.prefab` và `Assets/Game/Art/Tile Palette/Rule Tiles/Stone Path Rule Tile.asset`. |
| **Ánh sáng & Material** | Tilemap/Props dùng `Assets/Game/Materials/MapAmbience/MapLitStencil.mat` (`DungeonMerchant/Map Lit Stencil`, ghi Stencil `33` để nhận bóng `MT Shadow`); Player/Steles dùng `Assets/Game/Materials/MapAmbience/MapSpritesLit.mat` (`URP/2D/Sprite-Lit-Default`). `MapAmbienceController` quản lý đèn, lamp emission, contact shadow và particle lá/đom đóm quanh camera. |
| **Sorting Layers hiện có** | `ProjectSettings/TagManager.asset`: `Default` (`0`), `Layer 1` (`2425651459`), `Layer 2` (`4250941897`), `Layer 3` (`4189426099`). Không có script C# nào hardcode chuỗi `"Layer 1"`, `"Layer 2"`, `"Layer 3"`. |

### 1.2. Các vấn đề kỹ thuật cần xử lý ngay khi thực thi

1. **Lỗi đè hình Player vs Cây (`Layer 3` vs `Layer 2`):**
   - Hiện `Player` & `Stele` đang ở `Layer 3 / Order 0`, còn `PF Plant - Tree 03/Upper` ở `Layer 2 / Order 2` và `Lower` ở `Layer 1 / Order 2`. Cần chuyển `Player`, `Steles`, thân cây và mọi vật thể có độ sâu về cùng một layer **`Actors_YSort` (`Order = 0`)** để URP 2D `CustomAxis (0,1,0)` tự Y-Sort theo chân (`Pivot`).
2. **Ràng buộc của `CacheSceneMapBounds()`:**
   - Trong `TopDownCharacterController.cs` (dòng 259–317), `CacheSceneMapBounds()` gộp bounds của mọi active `Tilemap` có tên chứa `"Grass"` (và nếu tìm thấy ít nhất 1 `"Grass"`, nó bỏ qua `"Floor"` và `"Ground"`). Do đó mọi Tilemap nền mở rộng bắt buộc có `"Grass"` trong tên (`TM_Spring_Grass`, `TM_Summer_Grass`, `TM_Autumn_Grass`, `TM_Winter_Grass`).
   - Vì `TopDownCharacterController`, `PlayerSkillCaster` và `PlayerArrowProjectile` đọc động `sortingLayerID` từ `SpriteRenderer` của `Player`, nên khi chuyển `Player` sang `Actors_YSort`, toàn bộ VFX chém/mũi tên tự động đồng bộ theo.
3. **Bộ asset `FourSeasons` (`480` PNG + `RiverBank_tile_layout.json`) chưa được import chuẩn:**
   - Toàn bộ file trong `Assets/Game/Art/Environments/FourSeasons/` hiện mang thiết lập mặc định của Unity (`PPU = 100`, `Bilinear`, `Compressed`, chưa slice).

---

## 2. Quy chuẩn Kích thước, PPU & Thứ tự Vẽ (Standardization)

### 2.1. Đối chiếu & Quy chuẩn PPU — Giữ `Grid Cell Size = (1, 1, 0)`

Tất cả sprite dùng trong Stage 1 đặt `FilterMode = Point`, `Compression = None` (`TextureImporterCompression.Uncompressed`):

| Nhóm Asset | Đường dẫn / Nhận diện | Độ phân giải gốc | Chuẩn hóa PPU & Slice | Kích thước sau chuẩn hóa |
|---|---|---|---|---|
| **TX\* cũ** (`TX Grass`, `TX Plant`, `TX Props`, `TX Struct`) | Asset hiện có trong project | `32×32` px/ô | **Giữ nguyên `PPU = 32`, `Point`** | 1 ô = `1.0 × 1.0` u (cây cao `3.5–4.3` u) |
| **Hub Steles / Plaza / Portal / Player** | Hub hiện tại | `64..480` px | **Giữ nguyên PPU & Sprite Pivot cũ** (tránh lệch collider/animation/camera) | Giữ nguyên 100% |
| **`ResurrectedRPG_*`** (`Grass_Tileset`, `GrassDetails_And_Paths`, `Plants_5Seasons`, `Props`, `Wall_And_Ruins`) | `00_Common/Ground_And_Paths`, `00_Common/MultiSeason_Plants`, `00_Common/Props_And_Ruins` | `32×32` px/ô | **`PPU = 32`**, Slice lưới `32×32` (tileset) hoặc rect theo grid / Pivot chân (plants/props) | 1 ô = `1.0 × 1.0` u |
| **`RiverBank_Spring_f0.png`**, **`RiverBank_Summer_f0.png`** | `01_Spring_Xuan/RiverBank/`, `02_Summer_Ha/RiverBank/` | `32×32` px/ô | **`PPU = 32`**, Slice lưới `32×32` (đối chiếu `00_Common/Water/RiverBank_tile_layout.json`) | 1 ô = `1.0 × 1.0` u |
| **`Autumn_Forest_Tiles.png`**, **`Autumn_Forest_Objects.png`** | `03_Autumn_Thu/Ground_Tilesets/`, `03_Autumn_Thu/Props_And_Decor/` | `32×32` px/ô (`640×320`) | **`PPU = 32`**, `Tiles`: slice lưới `32×32`; `Objects`: slice Connected Rects / Auto, Pivot đáy chân (`Y ≈ 0.08`) | 1 ô = `1.0 × 1.0` u |
| **`nature-free-sample` (nhóm `small`)** (cây, bụi, gốc mục, đá, cỏ hoa + `*_shadow.png`) | `01..04/Trees/`, `Bushes_And_Stumps/`, `GroundCover/`, `00_Common/Props_And_Ruins/{BrokenLogs,Rocks,Ruins}` | Cây `103..159` px, cỏ hoa `13..26` px | **`PPU = 32`**, `SpriteMode = Single`, cây/bụi/đá đặt **Pivot chân đáy** `(0.5, 0.08)` | Cây cao `3.2–4.2` u (khớp tỷ lệ cây `TX Plant`) |
| **`Bridges_Sheet.png`** | `00_Common/Bridges/` | `16×16` px/ô | **`PPU = 16`**, Slice lưới `16×16` | 1 ô = `1.0 × 1.0` u (cầu rộng `2–3` ô = `2–3` u) |
| **`TopDownForest_Tileset.png`**, `TopDownForest_Decorations.png` | `00_Common/Ground_And_Paths/`, `00_Common/Props_And_Ruins/` | `16×16` px/ô | **`PPU = 16`**, Slice `16×16` (tileset) / Connected Rects + Pivot đáy (decor) | 1 ô = `1.0 × 1.0` u |
| **`autumn_tileset.png`**, **`winter_tileset.png`** | `03_Autumn_Thu/Ground_Tilesets/`, `04_Winter_Dong/Ground_Tilesets/` | `16×16` px/ô (`256×128`) | **`PPU = 16`**, Slice lưới `16×16` | 1 ô = `1.0 × 1.0` u |
| **`frostpine_*`** (`base_terrain`, `trans_*`, `walls_*`, `Frozen_Pond/*`, `GroundOverlays`, props) | `04_Winter_Dong/` | `16×16` px/ô | **`PPU = 16`**, Tilesets/Walls slice `16×16`; props (`pine_1..3`, `bare_tree`, `lamp_post`, `rock_*`, `ice_crystal`, v.v.) đặt `Single` (hoặc slice nếu là `_strip`), Pivot chân `(0.5, 0.08)` | 1 ô = `1.0 × 1.0` u (`pine_1..3` cao `1.9–2.5` u; prefab có thể scale `1.25–1.5` nếu cần cây thông cao) |
| **`SeasonsFestivals`** (`sf_*`, `blossom_carpet`, `wildflower_carpet`, `leaf_carpet_*`, `mud*`, `puddle*`, `sand_drift`, `snow_drift*`, `frost_crust`, `straw_scatter`) | Rải đều trong `01..04/{Trees, Bushes_And_Stumps, GroundOverlays, Props_And_*}` | `16×16` px/ô | **`PPU = 16`**, `GroundOverlays` slice `16×16` (hoặc `32×32` nếu sprite ô là 16px lặp — kiểm tra kích thước ảnh thực tế trước khi slice); cây/bụi `sf_*` đơn lẻ đặt `Single`, Pivot chân `(0.5, 0.08)` | 1 ô = `1.0 × 1.0` u |

> **Lưu ý kỹ thuật khi Slice `GroundOverlays` và `Bridges_Sheet`:**
> Kiểm tra `Texture2D.width × height` thực tế của từng file trước khi viết logic slice để đảm bảo kích thước chia hết cho `16` (hoặc `32`); nếu là sheet nhiều frame như `frostpine_lamp_post_strip.png` / `sf_leaf_pile_*_2f.png`, chỉ cắt frame đầu tĩnh cho Prefab Stage 1.

### 2.2. Kích thước Tổng thể `104 × 104` tiles & Điều hướng

| Thông số bố cục | Kích thước | Thời gian đi bộ (`3.0–3.45 u/s`) | Sprint (`4.65 u/s`) |
|---|---|---|---|
| **Tổng khung bao map** | `104 × 104` (`X: [-53..50]`, `Y: [-47..56]`) | — | — |
| **Khu Trung tâm (Hub bia đá)** | `34 × 34` (`X: [-17..16]`, `Y: [-12..21]`) | `~5s` từ tâm ra cổng Hub | `~3.5s` |
| **Cổng thoát Hub → Rìa ngoài mỗi vùng mùa (theo đường mòn)** | `36 – 46` tiles | **`10.5 – 14.5 giây`** | `8 – 10 giây` |
| **Bề ngang đường mòn / cầu** | Đường chính `4–5` ô · Đường nhánh `3` ô · Cầu `3` ô | Thoáng cho Player (`0.84` u) đi 2 chiều | — |

### 2.3. Bảng Thứ tự Vẽ (`TagManager.asset` Sorting Layers) Chuẩn Top-Down

Giữ nguyên 4 `uniqueID` cũ trong `ProjectSettings/TagManager.asset` để không vỡ scene `Level01_Crypt` / `SC Demo`:

| Thứ tự Render | Tên Sorting Layer | `uniqueID` | Order in Layer | Dùng cho đối tượng nào? | Thiết lập Renderer / Ghi chú |
|---|---|---|---|---|---|
| **1** | `Default` | `0` *(giữ nguyên)* | `0` | Mặc định hệ thống | Giữ nguyên |
| **2** | `Ground` *(Mới)* | Mới sinh | `0` = Nền cỏ/tuyết/đất chính<br>`1` = Viền chuyển mùa / thềm đá | `Layer 1 - Grass`, `TM_Spring_Grass`, `TM_Summer_Grass`, `TM_Autumn_Grass`, `TM_Winter_Grass` | `TilemapRenderer.Mode = Chunk`, `Mat = MapLitStencil.mat` |
| **3** | `Water` *(Mới)* | Mới sinh | `0` = Mặt nước sông/hồ (`TM_Water_Blocked`, `TM_Water_UnderBridge`)<br>`1` = Mặt băng (`TM_Winter_IceOverlay`) | Sông, suối, hồ, mặt băng đi được | `TilemapRenderer.Mode = Chunk` |
| **4** | `Paths` *(Mới)* | Mới sinh | `0` = Đường mòn & đá lát (`Layer 1 - Stone Ground`, `TM_Paths_Main`)<br>`1` = Thảm cánh hoa/lá/tuyết (`TM_Seasonal_Overlays`)<br>`2` = Mặt sàn cầu (`TM_Bridges_Deck`) & Bóng (`Shadow`, alpha `0.35`)<br>`3` = Cỏ thấp/hoa nhỏ sát đất | Đường mòn, thảm phủ, sàn cầu, cỏ thấp, bóng chân | Tilemap dùng `Mode = Chunk`, `Mat = MapLitStencil.mat` |
| **5** | `Layer 1` *(Cũ)* | `2425651459` *(giữ nguyên)* | `0..2` | Props phẳng cũ của Hub (nếu cần giữ lại) | Giữ nguyên ID |
| **6** | `Actors_YSort` *(Mới)* | Mới sinh | **`0` (đồng nhất mọi vật thể!)** | `Player`, `Interactables` Hub (`statue_plaza_asset`, `stone_swords_256`, `*_stele*`, `portal_preview_256x256`), cây 1 mảnh, thân cây 2 mảnh, đá tảng, bụi rậm, tàn tích, cột đèn thân, lan can cầu, `TM_Cliffs_Walls_Blocked` | **BẮT BUỘC `Order = 0`** trên mọi vật thể Y-Sort, `SpriteSortPoint = Pivot`. Cây chỉ đặt Collider ở gốc thân! |
| **7** | `Layer 2` *(Cũ)* | `4250941897` *(giữ nguyên)* | `0..2` | Tán cây tách rời Hub cũ (`PF Plant - Tree 01..03/Upper`) | Giữ nguyên ID |
| **8** | `Canopy_Overhead` *(Mới)* | Mới sinh | `0` = Tán cây cao che đầu / vòm cổng trên<br>`1` = `MapLampEmission`<br>`2` = Particle trên cao | Tán cao, ánh sáng đèn, particle sau này | Luôn vẽ trên Player |
| **9** | `Layer 3` *(Cũ)* | `4189426099` *(giữ nguyên)* | `0` | Giữ cho các legacy scene khác (`Gameplay.unity` chuyển `Player`/`Steles` sang `Actors_YSort`) | Giữ nguyên ID |

---

## 3. Cấu trúc Module `MAP_CANVAS`, Tile Palette & Prefabs

### 3.1. Sơ đồ Hierarchy trên `Gameplay.unity`

Giữ nguyên 100% tọa độ thế giới của Hub cũ (`worldPositionStays = true` khi chuyển parent):

```text
SCENE
└── MAP_CANVAS
    ├── 00_Grid_World                      [Grid (Cell Size: 1, 1, 0)]
    │   ├── Layer 1 - Grass                [Giữ tên cũ | Ground / 0 | Chunk | MapLitStencil]
    │   ├── Layer 1 - Stone Ground         [Giữ tên cũ | Paths / 0 | Chunk | MapLitStencil]
    │   ├── TM_Spring_Grass                [Ground / 0 | Chunk | MapLitStencil]
    │   ├── TM_Summer_Grass                [Ground / 0 | Chunk | MapLitStencil]
    │   ├── TM_Autumn_Grass                [Ground / 0 | Chunk | MapLitStencil]
    │   ├── TM_Winter_Grass                [Ground / 0 | Chunk | MapLitStencil]
    │   ├── TM_Water_Blocked               [Water / 0 | Chunk | TilemapCollider2D(Merge) + Static RB2D + CompositeCollider2D]
    │   ├── TM_Water_UnderBridge           [Water / 0 | Chunk | KHÔNG collider]
    │   ├── TM_Winter_IceOverlay           [Water / 1 | Chunk | KHÔNG collider (đi được)]
    │   ├── TM_Paths_Main                  [Paths / 0 | Chunk | MapLitStencil]
    │   ├── TM_Seasonal_Overlays           [Paths / 1 | Chunk | MapLitStencil]
    │   ├── TM_Bridges_Deck                [Paths / 2 | Chunk | MapLitStencil | KHÔNG collider]
    │   └── TM_Cliffs_Walls_Blocked        [Actors_YSort / 0 | Chunk | TilemapCollider2D(Merge) + Static RB2D + CompositeCollider2D]
    │
    ├── 01_Hub_Center
    │   ├── Interactables                  [statue_plaza_asset, stone_swords_256, trade/quest/forge/magic_stele, portal -> Actors_YSort / 0]
    │   ├── Structures_And_Lamps           [Gate 02, Wells, Lamp Posts cũ (thân Actors_YSort / 0, glow giữ Canopy_Overhead / 1)]
    │   └── Hub_Decor_Plants               [89 prefab PF Plant/Props/Struct cũ; Tree Lower -> Actors_YSort / 0, Tree Upper -> Layer 2]
    │
    ├── 02_Region_Spring_Xuan              [Tây Bắc (NW)]
    │   ├── Bridges
    │   ├── Trees_And_Rocks
    │   └── Props_Flowers
    │
    ├── 03_Region_Summer_Ha                [Đông Bắc (NE)]
    │   ├── Bridges
    │   ├── Trees_And_Rocks
    │   └── Pond_Props_Reeds
    │
    ├── 04_Region_Autumn_Thu               [Đông Nam (SE)]
    │   ├── Bridges
    │   ├── Trees_And_Rocks
    │   └── Mushrooms_Logs_Ruins
    │
    └── 05_Region_Winter_Dong              [Tây Nam (SW)]
        ├── Bridges
        ├── Trees_Pine_Dead
        └── IceCrystals_Rocks_Lamps
```

> **Lưu ý Unity 6 Collider API:** Khi gắn `TilemapCollider2D` cho `TM_Water_Blocked` và `TM_Cliffs_Walls_Blocked`, sử dụng:
> `tilemapCollider.compositeOperation = Collider2D.CompositeOperation.Merge;` (KHÔNG dùng `usedByComposite` đã deprecated trên Unity 6).

### 3.2. Bộ 5 Tile Palette & 4 RuleTile mới

Tạo thư mục `Assets/Game/Art/Tile Palette/FourSeasons/` (và tham khảo đúng format của `TP Grass.prefab` & `Stone Path Rule Tile.asset`):
1. **`TP_FS_Common_Water_Bridges.prefab`**: Mặt cầu (`Bridges_Sheet.png`), vách đá (`TX Tileset Wall` hoặc `frostpine_walls_stone.png`, `frostpine_walls_logs.png`), đường đất/đá (`TopDownForest_Tileset.png`, `ResurrectedRPG_GrassDetails_And_Paths.png`, `ResurrectedRPG_Wall_And_Ruins.png`).
2. **`TP_FS_Spring.prefab`**: `RiverBank_Spring_f0.png`, `blossom_carpet.png`, `wildflower_carpet.png`, `ResurrectedRPG_Grass_Tileset.png`.
3. **`TP_FS_Summer.prefab`**: `RiverBank_Summer_f0.png`, `leaf_carpet_green.png`, `sand_drift.png`, `mud.png`, `mud_fill_1.png`, `mud_fill_2.png`, `puddle.png`.
4. **`TP_FS_Autumn.prefab`**: `autumn_tileset.png`, `Autumn_Forest_Tiles.png`, `leaf_carpet_gold.png`, `leaf_carpet_red.png`, `leaf_carpet_mixed.png`, `straw_scatter.png`.
5. **`TP_FS_Winter.prefab`**: `winter_tileset.png`, `frostpine_base_terrain.png`, `frostpine_trans_snow_dirt.png`, `frostpine_trans_snow_ice.png`, `frostpine_trans_snow_path.png`, `frostpine_trans_ice_water.png`, `Frozen_Pond/*` (bỏ qua `*_anim_4f.png`), `snow_drift*.png`, `frost_crust.png`, `puddle_frozen.png`.
6. **4 `RuleTile` (`UnityEngine.RuleTile`):** `RT_Spring_River.asset`, `RT_Summer_River.asset`, `RT_Autumn_LeafDirt.asset`, `RT_Winter_SnowIce.asset` (cấu hình tiling rule 4/8 hướng khớp `RiverBank_tile_layout.json` / tileset).

### 3.3. Bộ Prefab Trang trí Tĩnh (`Assets/Game/Prefabs/FourSeasons/`)

Chia thành 5 thư mục con: `00_Common`, `01_Spring`, `02_Summer`, `03_Autumn`, `04_Winter`:
- **Cấu trúc chuẩn mỗi Prefab cây/bụi/đá/tàn tích/trụ băng:**
  - Root GameObject: `SpriteRenderer` (`SortingLayer = Actors_YSort`, `Order = 0`, `SpriteSortPoint = Pivot`, material `MapLitStencil.mat` để đồng bộ ánh sáng/bóng đổ với map hiện tại).
  - `Collider2D` (`BoxCollider2D` hoặc `CapsuleCollider2D`) đặt nhỏ gọn **chỉ quanh gốc thân / chân đá** (phần tán lá phía trên không có collider để Player đi ra phía sau thân cây).
  - Child `Shadow` (nếu asset có file `*_shadow.png` tương ứng như nhóm `nature-free-sample`, hoặc dùng `ResurrectedRPG_PlantShadow.png`): `SortingLayer = Paths`, `Order = 2`, alpha `0.35`, đặt tại gốc `(0,0,0)`.
  - Nhóm cỏ thấp / hoa nhỏ (`GroundCover/*`): `SortingLayer = Paths`, `Order = 3`, **không collider**.
- **4 Prefab Bridge Crossing (`00_Common/Bridges/`):**
  - `PF_Bridge_Wood_Horizontal`, `PF_Bridge_Wood_Vertical`, `PF_Bridge_Stone`, `PF_Bridge_SnowStone`: chỉ chứa thành lan can 2 bên (`Actors_YSort / 0` hoặc collider vô hình `BoxCollider2D` ở 2 mép lan can để chặn Player rơi xuống nước, giữ trống khoảng giữa để đi trên `TM_Bridges_Deck`).

---

## 4. Danh sách 6 Bước Thực hiện qua UnityMCP

1. **Bước 1 — Kiểm tra tiền điều kiện, Backup & `TagManager.asset`:**
   - Đảm bảo Play Mode tắt, Console sạch (`0` error), đang mở `Gameplay.unity`.
   - Đọc mẫu `TP Grass.prefab` & `Stone Path Rule Tile.asset` để lấy đúng YAML/type signature của Unity `6000.3`.
   - Nhân bản `Gameplay.unity` → `Assets/Game/Scenes/Gameplay/Gameplay_PreExpansion_Backup.unity`.
   - Cập nhật `ProjectSettings/TagManager.asset` với đủ 9 Sorting Layers (giữ nguyên 4 ID cũ).
2. **Bước 2 — Chuẩn hóa Import, PPU & Slicing `FourSeasons` (Stage 1 Static):**
   - Áp dụng đúng bảng `PPU` (`32` / `16`), `FilterMode = Point`, `Compression = None`, slice tileset & đặt Pivot chân đáy cho các sprite đứng. Bỏ qua toàn bộ folder/file animation & particle (`Anim_Frames`, `Advanced_WaterFX`, `Frostpine_Water_Anim`, `WindAnimations`, `Weather_And_Particles`).
3. **Bước 3 — Tạo 4 `RuleTile` & 5 `Tile Palette`:**
   - Tạo đủ 5 Tile Palette và 4 RuleTile trong `Assets/Game/Art/Tile Palette/FourSeasons/` để user có thể mở cửa sổ Tile Palette tô vẽ trực tiếp ngay.
4. **Bước 4 — Đóng gói Bộ Prefab Trang trí Tĩnh:**
   - Tạo bộ Prefab đại diện cho `00_Common` (đá tảng, gỗ mục, tàn tích, 4 Bridge Crossing), `01_Spring` (hoa anh đào/sakura, táo, bạch dương, sồi, liễu, bụi hoa, cỏ hoa), `02_Summer` (cây xanh tán rộng, liễu rủ, bụi tú cầu, cỏ hoa), `03_Autumn` (cây lá đỏ/vàng/cam, nấm thu, đống lá, gốc mục, cây `Autumn_Forest_Objects`), `04_Winter` (thông tuyết `frostpine_pine_1..3`, cây trụi lá, cây khô `DeadTrees`, bụi tuyết, tinh thể/trụ/nhũ băng, cột đèn tuyết, đá xám, giếng/biển chỉ đường).
5. **Bước 5 — Dựng Cấu trúc `MAP_CANVAS` trên `Gameplay.unity`:**
   - Gom các object hiện có vào `MAP_CANVAS` với `worldPositionStays = true`.
   - Cấu hình toàn bộ Sorting Layer, `Mode = Chunk`, `MapLitStencil.mat`, `CompositeCollider2D` cho `TM_Water_Blocked` & `TM_Cliffs_Walls_Blocked`.
   - Chuyển `Player` và Hub `Interactables` sang `Actors_YSort / 0` (giữ nguyên sprite pivot của `Player`).
6. **Bước 6 — Dựng Khung Blockout `104 × 104` tiles 4 Mùa:**
   - Phủ nền 4 góc phần tư vào `TM_Spring_Grass` (`NW`), `TM_Summer_Grass` (`NE`), `TM_Autumn_Grass` (`SE`), `TM_Winter_Grass` (`SW`) khớp liền mạch quanh `Layer 1 - Grass` của Hub (`[-17..15] × [-11..21]`).
   - Vẽ 4 tuyến đường mòn chính rộng `4–5` ô từ 4 phía Hub ra 4 mùa trên `TM_Paths_Main`.
   - Vẽ dòng sông ranh giới chia tách tự nhiên trên `TM_Water_Blocked` và đường bao vách đá biên map (`104 × 104`) trên `TM_Cliffs_Walls_Blocked`.
   - Tại các điểm đường mòn giao sông: khoét ô nước tương ứng từ `TM_Water_Blocked` sang `TM_Water_UnderBridge`, vẽ sàn cầu rộng `3` ô lên `TM_Bridges_Deck`, đặt Prefab Bridge Crossing vào `Bridges` của vùng tương ứng.
   - Đặt mẫu hồ băng đi được trên `TM_Winter_IceOverlay`, mảng thảm phủ trên `TM_Seasonal_Overlays`, và rải mẫu `5–8` cụm cây/đá/hoa ở mỗi vùng để kiểm chứng tỷ lệ PPU & Y-Sort.
   - Nếu có tạo Editor helper script tạm trong `Assets/Editor/`, bắt buộc **xóa sạch script tạm** sau khi chạy xong và `Refresh` AssetDatabase.

---

## 5. Tiêu chuẩn Kiểm chứng Bắt buộc (Verification)

Sau khi hoàn thành Bước 1–6:
1. **Console & Scene Validation:** Lưu `Gameplay.unity`, kiểm tra `manage_scene(action="validate")` và `read_console` → `0` error, `0` warning mới từ tài sản/scene vừa sửa.
2. **Play Mode Check (qua UnityMCP):**
   - Vào Play Mode, di chuyển `Player` từ Hub `(0, 0)` ra cả 4 hướng Xuân (NW), Hạ (NE), Thu (SE), Đông (SW) để xác nhận `CacheSceneMapBounds()` đã tự động mở rộng theo `TM_*_Grass` (không còn bị chặn tại `33×33` cũ).
   - Đi qua lại các cây cầu (không kẹt giữa cầu, không đi lọt xuống sông `TM_Water_Blocked`).
   - Kiểm tra va chạm mép sông & vách đá biên ngoài bản đồ.
   - Đi ra phía trước và phía sau thân cây/đá mới ở các mùa + kiểm tra qua `manage_camera` để xác nhận Y-Sort đúng (`Player` ở trước thân khi `Y < pivot.y`, ở sau thân khi `Y > pivot.y`).
   - Kiểm tra tương tác bia trung tâm & cổng Dungeon Hub vẫn hoạt động bình thường.
   - Thoát Play Mode sạch sẽ và kiểm tra `read_console` lần cuối.
