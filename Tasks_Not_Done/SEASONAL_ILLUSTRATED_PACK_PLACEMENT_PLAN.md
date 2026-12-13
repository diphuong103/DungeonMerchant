# Kế hoạch tích hợp Công trình & Cây cối `Seasonal_Illustrated_Pack` vào 4 khu vực Xuân - Hạ - Thu - Đông

## Kết quả triển khai 13/12/2026

- [x] `SeasonalPackSetupTool`: 69 prefab, Sprite/Single 32 PPU, Point, không nén; pivot (0.5, 0.1), scale theo nhóm, vật liệu MapSpritesLit, Layer 3 và pivot sorting. Pivot chân đế dùng quy ước chung, chưa đo alpha riêng từng sprite.
- [x] `SeasonalLayoutData` + asset `Assets/Game/Settings/SeasonalLayout.asset`: 177 placement, cấu hình vị trí/scale/flip/clearRadius.
- [x] `SeasonalPackPlacer`: prepare, validate/resolve, place all/by season, ẩn prop chồng có Undo, sync vị trí từ scene, remove/restore prop cũ.
- [x] Đặt trong `MAP_CANVAS/05_SEASONAL_LANDMARKS`: 32 công trình, 145 cây/cụm thực vật. Bốn prefab cầu được tạo nhưng không đặt; chọn phương án A giữ cầu Tilemap.
- [x] Kiểm tra footprint theo generator mặc định và Tilemap Collision hiện tại; tránh nước/đường/vách/cầu/Hub/portal và overlap placement. 92 vị trí được dịch quanh điểm đề xuất, không còn vị trí lỗi trong 177 điểm.
- [x] 360 prop cũ được ẩn và ghi tham chiếu để phục hồi. Không xóa Tilemap/Hub.
- [x] Kiểm tra kết nối trên collider thực: 34.270 ô đi được nối từ Hub; cả 12 camp đều có vùng tiếp cận. Báo cáo `Artifacts/TaskCompletion/outdoor-navigation.json`.
- [x] Chụp và kiểm tra tổng thể scene; ảnh tại `Artifacts/TaskCompletion/seasonal-spring-detail.png`, nền toàn cảnh tại `Assets/Game/UI/WorldMap/SeasonalTerrain.png`.
- [ ] Cần nghiệm thu bằng điều khiển thực: đi sau mái nhà, qua cả bốn cầu, đổi Day/Dusk và chỉnh pivot riêng nếu cần.

Menu: `Tools > Four Seasons > Place Seasonal Illustrated Pack`. Nếu thay seed/kích thước generator, cần cập nhật validator trước khi dùng lại; không coi kiểm tra với GenSettings mặc định là chứng minh cho mọi bản đồ khác.

---

## Mục tiêu

Tích hợp đầy đủ bộ asset minh hoạ trong `Assets/Game/Art/Environments/Seasonal_Illustrated_Pack` gồm **36 công trình** (9 công trình/mùa) và **33 cây/thực vật** (9 Xuân gồm `FS_L_SakuraAncient`, 8 Hạ, 8 Thu, 8 Đông) vào 4 khu vực tương ứng trong `Assets/Game/Scenes/Gameplay/Gameplay.unity`:

- **Xuân (`Spring`)**: góc Tây-Bắc (`x: -101..-15, y: 21..103`) — xung quanh sông chính, cầu Xuân `(-44, 30)`, 3 bãi trống và `Portal_Spring_Center (-76.1, 90.6)`.
- **Hạ (`Summer`)**: góc Đông-Bắc (`x: 0..99, y: 21..103`) — xung quanh hồ lớn `(52, 46)`, 4 ao nhỏ, vùng `DarkForest` & `Swamp_Summer`, cầu Hạ `(31, 29)` và `Portal_Summer_Center (75, 84)`.
- **Thu (`Autumn`)**: góc Đông-Nam (`x: 5..99, y: -97..20`) — xung quanh suối Tây, cầu Thu `(27, -23)`, 3 vùng đồng cỏ `Meadow`, vùng `Swamp_Autumn` và `Portal_Autumn_Center (75.5, -67.0)`.
- **Đông (`Winter`)**: góc Tây-Nam (`x: -101..-5, y: -97..20`) — xung quanh sông Đông, cầu Đông `(-27, -19)`, 2 bãi trống lớn và `Portal_Winter_Center (-58, -58)`.

Bố cục được thiết kế theo **ngữ cảnh địa hình & sinh thái thực tế** của map đã sinh trong `FourSeasons World` (tôn trọng sông, suối, hồ, đường mòn, vách đá, cầu và khu Hub trung tâm `x: [-17..15], y: [-15..21]`), đồng thời giải quyết chênh lệch về tỷ lệ sprite (`256×256 px` tại 32 PPU), pivot Y-sort và va chạm.

---

## Các quyết định cần xác nhận trước khi triển khai

1. **Tỷ lệ kích thước (Scale) giữa ảnh gốc `256×256` và thế giới hiện tại**:
   - Ở `32 PPU` hiện tại, mỗi sprite trong `Seasonal_Illustrated_Pack` rộng/cao tới **`8.0 × 8.0` world units** (kể cả hoa bồ công anh hay nấm cũng cao `5.5–6.7u`, to hơn cả cây sồi cũ `3.9u` và cao gấp 4–6 lần nhân vật `~1.0–1.5u`).
   - **Đề xuất**: Giữ `32 PPU` theo `Assets/Game/Art/Environments/Seasonal_Illustrated_Pack/README.md` nhưng áp dụng hệ số `localScale` phân tầng trên Prefab:
     - Công trình biểu tượng (`hero_*`, `ice_cave`, `treehouse`, `windmill`, `forge`): `0.80 – 1.00` (~`5.5–7.5u`)
     - Công trình dân cư / phụ (`cottage`, `cabin`, `greenhouse`, `pavilion`, `herb_hut`, `fishing_hut`, `wishing_well`, `granary`, `bell_tower`, `watchtower`, `wind_shrine`, `beacon`, `stone_circle`, `pier_boat`, `mushroom_house`, `witch_house`, `ice_tower`): `0.60 – 0.80` (~`3.8–5.8u`)
     - Cây cổ thụ / đại thụ (`FS_L_SakuraAncient`, `cherry_large`, `moon_cherry`, `elder_tree`, `sun_oak`, `ginkgo`, `maple_red`, `oak_amber`, `haunted_tree`, `frost_tree`, `star_tree`, `ice_pine`, `pine_large`): `0.55 – 0.78` (`FS_L_SakuraAncient` ~`0.80`)
     - Cây cỡ vừa / nhỏ (`cherry_medium`, `cherry_sapling`, `wisteria`, `sun_fruit_tree`, `maple_gold`, `persimmon_lantern`, `pine_small`): `0.40 – 0.55`
     - Thực vật nền / bụi / hoa / nấm / lúa / tinh thể (`bellflowers`, `dandelion`, `glass_rose`, `giant_fern`, `sunflower`, `jade_bamboo`, `lake_reeds`, `firefly_mushroom`, `pumpkin_vine`, `wheat`, `snowdrop`, `ice_crystals`, `holly_bush`): `0.25 – 0.42` (`1.4–2.8u`)
2. **4 Sprite Cầu (`spring/summer/autumn/winter_building_bridge.png`)**:
   - Hiện tại `FourSeasons World/Grid/Bridges` đã có sẵn 4 cầu Tilemap đi bộ được qua sông tại `(-44, 30)`, `(-27, -19)`, `(31, 29)`, `(27, -23)`.
   - **Lựa chọn A (Đề xuất)**: Giữ nguyên 4 cầu Tilemap chính để đảm bảo pathfinding/collider ổn định, dùng 4 sprite cầu mới làm **cầu cảnh quan** bắc qua các nhánh suối/ao hẹp hoặc rạch cạn (hoặc bỏ qua không đặt đè lên cầu chính).
   - **Lựa chọn B**: Ẩn/thay thế phần hình ảnh của 4 cầu Tilemap chính bằng 4 sprite cầu mới (cần căn chỉnh kích thước khớp nhịp sông và giữ tile collider đi qua cầu).
3. **Filter Mode cho sprite minh hoạ**:
   - `README.md` ghi cấu hình hiện tại là `Point` filtering. Khi scale xuống `0.28–0.70`, `Point` trên nét vẽ outline mảnh có thể bị răng cưa nhẹ, trong khi `Bilinear` mượt hơn nhưng khác nhẹ với pixel art xung quanh. Cần chọn giữa `Point` và `Bilinear`.
4. **Quan hệ với cây pixel art cũ & `02_BIOME_LANDMARKS`**:
   - Đề xuất giữ nguyên hệ sinh thái rừng pixel art hiện tại của `FourSeasons World` và các landmark nhỏ trong `MAP_CANVAS/02_BIOME_LANDMARKS` (`Spring_Shrine_Altar`, `Summer_Lakeside_Willow`, `Autumn_Rune_Ruin`, `Winter_Campfire`), **tự động dọn các cây/bụi cũ nằm trong bán kính footprint của công trình mới**, và thêm các **cụm cây/hoa minh hoạ mới** tại các bãi trống, xung quanh công trình, ven hồ và dọc đường mòn.
5. **Phạm vi chức năng**:
   - Giai đoạn này đặt công trình như bối cảnh môi trường (`SpriteRenderer` + `Collider2D` chân đế + `MapSpritesLit.mat`), chưa gắn UI/NPC tương tác trừ khi có yêu cầu bổ sung.

---

## Kiến trúc tổng thể & Dòng dữ liệu đặt cảnh quan

```mermaid
flowchart LR
    A["Seasonal_Illustrated_Pack PNGs<br/>(36 Buildings + 33 Plants)"] --> B["Asset Setup Tool<br/>(Pivot chân đế, 32 PPU, Uncompressed)"]
    B --> C["Prefabs/SeasonalIllustrated/<br/>(SpriteRenderer Layer 3, Pivot Y-Sort, Collider2D)"]
    C --> D["SeasonalWorldLayout Preset / Tool<br/>(Bố trí 4 khu vực + cụm cây tự nhiên)"]
    D --> E["MAP_CANVAS/05_SEASONAL_LANDMARKS<br/>(Spring / Summer / Autumn / Winter)"]
    D --> F["Dọn overlap trong FourSeasons World/Props<br/>(Tránh cây cũ xuyên vào công trình)"]
```

Lý do đặt dưới `MAP_CANVAS` thay vì trực tiếp dưới `FourSeasons World`:
- Trong `Assets/Game/Editor/FourSeasons/FourSeasonsMapBuilder.cs`, hàm `RemoveWorld()` sẽ xoá toàn bộ GameObject `"FourSeasons World"` mỗi khi rebuild map. Đặt dưới `MAP_CANVAS/05_SEASONAL_LANDMARKS` (tương tự `02_BIOME_LANDMARKS` và `04_SEASONAL_PORTALS`) giúp công trình và cây điểm nhấn không bị mất khi chỉnh sửa tilemap nền.

---

## Component 1: Chuẩn hoá Asset & Tạo Prefab

### `[NEW] Assets/Game/Editor/FourSeasons/SeasonalPackSetupTool.cs`

Editor utility thực hiện 2 bước chuẩn hoá cho toàn bộ 36 Buildings và 33 Plants trong `Assets/Game/Art/Environments/Seasonal_Illustrated_Pack/{Buildings,Plants}/{Spring,Summer,Autumn,Winter}`:

1. **TextureImporter normalization**:
   - `textureType = Sprite`, `spriteImportMode = Single`, `spritePixelsPerUnit = 32`, `textureCompression = Uncompressed`, `alphaIsTransparency = true`, `mipmapEnabled = false`.
   - `filterMode`: theo cấu hình chọn (`Point` hoặc `Bilinear`).
   - **Pivot chân đế (`SpriteAlignment.Custom`)**: Hiện tại toàn bộ `.meta` của pack đang để `Center (0.5, 0.5)`. Tính lại `pivot.y` dựa trên khoảng đệm đáy (`bot_pad` thực tế từ `0 px` đến `20 px` trên ảnh `256×256`) sao cho tâm Y-sort nằm đúng **mép chân đế phía trước** của công trình/gốc cây (trừ phần bóng đổ xám ở dưới cùng, khoảng `y = 0.06..0.12`).

2. **Tạo Prefab chuẩn hoá tại `Assets/Game/Prefabs/SeasonalIllustrated/{Buildings,Plants}/{Season}/`**:
   - Gắn `SpriteRenderer`:
     - `sortingLayerName = "Layer 3"` (cùng layer `uniqueID: 4189426099` với Player và Props của map).
     - `spriteSortPoint = SpriteSortPoint.Pivot`.
     - `sharedMaterial = MapSpritesLit.mat` (`Assets/Game/Materials/MapAmbience/MapSpritesLit.mat`) để đồng bộ ánh sáng Ngày/Hoàng hôn với `MapAmbienceController`.
   - Gắn `Collider2D` (chỉ đặt ở phần đế/thân để nhân vật đi vòng ra sau mái nhà/tán cây được):
     - **Buildings**: `BoxCollider2D` hoặc `PolygonCollider2D` ôm sát chân tường (`height ~ 25–35%` chiều cao sprite, lệch xuống sát chân). Các công trình phẳng mặt đất như `summer_building_stone_circle` không chặn lối đi ở giữa (hoặc chỉ đặt collider ở các trụ đá viền ngoài).
     - **Big/Medium Trees**: `CircleCollider2D` nhỏ tại gốc thân (`radius ~ 0.28–0.45` theo world unit sau scale).
     - **Ground plants (hoa, cỏ, nấm, sậy, lúa mì, bí ngô, tuyết điểm)**: **Không gắn Collider2D** để nhân vật đi xuyên qua tự nhiên; riêng `winter_plant_ice_crystals` và `summer_plant_jade_bamboo` gắn collider nhỏ ở tâm cụm.

---

## Component 2: Quy hoạch bố trí Công trình & Cây theo 4 Khu vực

### 1. Khu vực Xuân (`Spring` — Tây-Bắc, `x: -101..-15, y: 21..103`)

Đặc trưng địa hình: Sông chính chảy chéo từ Bắc xuống Cầu Xuân `(-44, 30)`, tách thành **Bờ Đông** (gần Hub, có bãi trống Đông-Bắc `(-29, 71)` và nhánh sông nhỏ phía Bắc) và **Bờ Tây** (bãi cỏ lớn `(-69, 34)`, thánh địa cũ `(-87, 72)`, góc Portal `(-76, 91)`).

| Nhóm vị trí | Công trình (Building) | Cây & Thực vật đi kèm (Plants) | Ý đồ bố cục tự nhiên |
|---|---|---|---|
| **Thánh địa Xuân & Portal** `(-77, 86)` quanh `P_Spring (-76.1, 90.6)` | `spring_building_hero_dai_hoa` (tại `~(-69, 89)`, chếch Đông-Nam Portal) | `spring_plant_moon_cherry` (2–3 cây), `spring_plant_cherry_large` (2), `spring_plant_bellflowers` | Đài Hoa làm điểm nhấn trung tâm trước/cạnh Portal; `moon_cherry` ánh lam-trắng tôn tính linh thiêng cùng cụm `Spring_Shrine_Altar (-87, 72)`. |
| **Vườn Cổ Thụ Bờ Đông** tại bãi trống `G2 (-34, 94)` & `(-29, 71)` | `spring_building_pavilion` (đình ngắm hoa tại `(-31, 72)`), `spring_building_wishing_well` (tại `(-36, 65)` cạnh lối mòn) | **`FS_L_SakuraAncient`** (cổ thụ ngay điểm `G2 (-34, 94)`), `spring_plant_wisteria` (quanh đình & bờ sông), `spring_plant_cherry_medium` | Bờ Đông gần Hub nhất — người chơi vừa từ Hub lên sẽ gặp Đình ngắm hoa, Giếng ước và Cây Sakura cổ thụ khổng lồ ở cực Bắc. |
| **Xóm Làng Hoa Bờ Tây** (bãi trống lớn `Spring_SW_Meadow (-69, 34)`) | `spring_building_cottage_a` `(-75, 36)`, `spring_building_cottage_b` `(-64, 37)`, `spring_building_greenhouse` `(-71, 29)`, `spring_building_windmill` `(-81, 41)` | `spring_plant_dandelion`, `spring_plant_bellflowers`, `spring_plant_glass_rose`, `spring_plant_cherry_sapling` (rải ven đường), `spring_plant_cherry_medium` | Bãi trống rộng 32×20u ngay sau khi qua Cầu Xuân `(-44, 30)`: nhà kính trồng hoa + 2 cottage + cối xay gió đón gió ven bãi tạo thành ngôi làng mùa Xuân hoàn chỉnh. |
| **Rừng Nấm Phía Tây** `(-88, 52)` (giữa bãi làng & Shrine) | `spring_building_mushroom_house` `(-89, 54)` | `spring_plant_glass_rose` (hoa hồng thuỷ tinh phát sáng), `spring_plant_wisteria`, `spring_plant_cherry_large` | Nhà nấm ẩn sâu ở bìa rừng Tây nối giữa xóm làng và miếu `Spring_Shrine (-87, 72)`. |
| **Cầu Xuân** | `spring_building_bridge` | — | Đặt qua nhánh sông nhỏ `RiverTop` ở phía Bắc `(-6, 94)` nếu chọn Phương án A, hoặc thay cầu chính `(-44, 30)` nếu chọn Phương án B. |

---

### 2. Khu vực Hạ (`Summer` — Đông-Bắc, `x: 0..99, y: 21..103`)

Đặc trưng địa hình: Có **Hồ lớn `(52, 46)`**, chuỗi 4 ao nhỏ phía Đông hồ, **2 vùng rừng sâu (`DarkForest_1` tại `(20, 81)` & `DarkForest_2` tại `(79, 55)`)**, **1 đầm lầy (`Swamp_Summer` tại `(47, 32)`)**, bãi trống Trung tâm `(24, 66)`, bãi Đông-Nam `(68, 25)` và góc Portal `(75, 84)`.

| Nhóm vị trí | Công trình (Building) | Cây & Thực vật đi kèm (Plants) | Ý đồ bố cục tự nhiên |
|---|---|---|---|
| **Hồ Lớn Mùa Hạ** `(~42..62, 39..54)` | `summer_building_pier_boat` (đặt **sát mép bờ Tây/Nam hồ** tại `~(41, 45)` hoặc `(52, 38)`) | `summer_plant_lake_reeds` (6–8 cụm dọc mép hồ và các ao nhỏ), `summer_plant_firefly_mushroom` (bụi nấm phát sáng ven bờ ẩm) | Bến thuyền nằm đúng mép nước hồ lớn, xung quanh có sậy hồ tạo chuyển tiếp nước-bờ tự nhiên. |
| **Rìa Đầm Lầy & Rừng Sâu** (`Swamp_Summer (47, 32)` & `DarkForest_2 (79, 55)`) | `summer_building_herb_hut` (chòi thảo dược tại `~(56, 33)` rìa Đông đầm lầy), `summer_building_treehouse` (nhà trên cây trong rừng tại `~(65, 72)` hoặc `(34, 77)`) | `summer_plant_giant_fern` (dương xỉ khổng lồ), `summer_plant_firefly_mushroom`, `summer_plant_elder_tree` (cây cổ thụ xanh rêu trong `DarkForest`) | Chòi thảo dược gần đầm lầy nấm/dương xỉ; nhà trên cây nằm giữa tán rừng Hạ với `elder_tree` bao quanh. |
| **Bãi Trống Trung Tâm & Ngã Ba** (`R0 (17, 66)` & đường mòn `(36, 52)`) | `summer_building_stone_circle` (đặt đúng tại bãi phế tích `R0 (17, 66)` đang trống), `summer_building_watchtower` (tháp canh tại `~(36, 51)` nhìn ra giao lộ và bờ hồ) | `summer_plant_jade_bamboo` (rặng trúc ngọc quanh vòng đá & suối), `summer_plant_sun_oak` | Khớp hoàn toàn với ý đồ `RuinSite R0` của generator; tháp canh gỗ canh giữ tuyến đường từ Cầu Hạ `(31, 29)` đi lên. |
| **Xóm Trại Đông-Nam** (`Summer_SE_Clearing (68, 25)`) | `summer_building_cottage_a` `~(64, 27)`, `summer_building_cottage_b` `~(73, 25)` | `summer_plant_sunflower` (cụm hoa hướng dương rực rỡ trước nhà), `summer_plant_sun_fruit_tree`, `summer_plant_sun_oak` | Bãi trống nắng ráo ở Đông-Nam thích hợp cho nhà dân, vườn hướng dương và cây ăn quả nắng Hạ. |
| **Thánh Địa Mặt Trời & Portal** (`Summer_NE_Corner (70.5, 87)` quanh `P_Summer (75, 84)`) | `summer_building_hero_sun_temple` (tại `~(66, 86)` gần `P_Summer` và phía Nam `Summer_Lakeside_Willow (78, 98)`) | `summer_plant_sun_oak`, `summer_plant_sun_fruit_tree`, `summer_plant_sunflower` | Đền Mặt Trời uy nghi làm điểm kết thúc hành trình phía Đông-Bắc cạnh Portal Hạ. |
| **Cầu Hạ** | `summer_building_bridge` | — | Đặt qua suối `StreamE` hoặc kênh nối ao phía Đông hồ `~(70, 44)` (Phương án A), hoặc thay cầu chính `(31, 29)` (Phương án B). |

---

### 3. Khu vực Thu (`Autumn` — Đông-Nam, `x: 5..99, y: -97..20`)

Đặc trưng địa hình: Có **3 bãi trống đồng cỏ (`Meadow_5 (56, -14)`, `Meadow_7 (25, -46)`, `Meadow_6 (75, -73)`)**, vùng **đầm lầy u tối `Swamp_Autumn (7.5, -56.5)`**, bãi phế tích `R5_Aut (10.6, -77.2)` & `R2 (85.6, -41.3)`, và `Portal_Autumn_Center (75.5, -67.0)`.

| Nhóm vị trí | Công trình (Building) | Cây & Thực vật đi kèm (Plants) | Ý đồ bố cục tự nhiên |
|---|---|---|---|
| **Cánh Đồng Mùa Gặt** (`Autumn_North_Clearing / Meadow_5 (56, -14)`) | `autumn_building_windmill` `~(50, -11)`, `autumn_building_granary` `~(61, -13)` | **`autumn_plant_wheat`** (12–16 cụm lúa mì thành ruộng bên cối xay gió & kho thóc), **`autumn_plant_pumpkin_vine`** (vườn bí ngô), `autumn_plant_ginkgo` | Bãi trống lớn 33×18u gần Hub phía Đông-Nam: tạo cảnh quan nông trại mùa thu vàng rực với cối xay gió, kho thóc, ruộng lúa mì và giàn bí. |
| **Thị Trấn Thợ Rèn Thu** (`Autumn_West_Clearing / Meadow_7 (25, -46)`) | `autumn_building_forge` `~(20, -44)`, `autumn_building_bell_tower` `~(26, -40)`, `autumn_building_cottage_a` `~(31, -48)`, `autumn_building_cottage_b` `~(22, -52)` | `autumn_plant_persimmon_lantern` (cây hồng đèn lồng ấm áp quanh lò rèn & nhà), `autumn_plant_maple_gold`, `autumn_plant_maple_red`, `autumn_plant_oak_amber` | Nằm dọc trục đường chính đi xuống từ Cầu Thu `(27, -23)`; lò rèn + tháp chuông + 2 cottage tạo thành cụm làng buôn bán/chế tác mùa Thu. |
| **Rừng Tối & Nhà Phù Thuỷ** (`Swamp_Autumn (7.5, -56.5)` / `R5_Aut (10.6, -77.2)`) | `autumn_building_witch_house` `~(13, -75)` (tại bãi `R5_Aut` rìa đầm lầy) | **`autumn_plant_haunted_tree`** (3–4 cây ma ám tím phát sáng đèn lồng xung quanh nhà phù thuỷ), `autumn_plant_pumpkin_vine`, `autumn_plant_maple_red` | Góc Tây-Nam của vùng Thu giáp `Swamp_Autumn` là nơi âm u nhất — hoàn hảo để đặt Nhà Phù Thuỷ và cây ma ám không làm lạc tông khu làng nông trại. |
| **Thánh Địa Mùa Gặt & Portal** (`Autumn_SE_Clearing (75, -73)` quanh `P_Autumn (75.5, -67.0)`) | `autumn_building_hero_harvest_altar` `~(68, -68)` (phía Tây Portal, cạnh cụm di tích `Autumn_Rune_Ruin (71, -74)`) | `autumn_plant_ginkgo` (2 cây lớn đối xứng), `autumn_plant_maple_red`, `autumn_plant_wheat`, `autumn_plant_pumpkin_vine` | Bàn thờ Bí Ngô Mùa Gặt làm biểu tượng thánh địa ngay trước Portal Thu. |
| **Cầu Thu** | `autumn_building_bridge` | — | Đặt bắc qua đoạn hạ lưu `StreamS` quanh `~(12, -37)` (Phương án A), hoặc thay cầu chính `(27, -23)` (Phương án B). |

---

### 4. Khu vực Đông (`Winter` — Tây-Nam, `x: -101..-5, y: -97..20`)

Đặc trưng địa hình: Sông chính chảy dọc phía Đông ngăn với Thu, băng qua tại **Cầu Đông `(-27, -19)`**; có **2 bãi trống (`Winter_NW_Clearing (-77, -13)` & `Winter_South_Clearing (-58.7, -58.1)`)**, bãi phế tích `R4_Win (-83.5, -64.5)`, trại lửa cũ `Winter_Campfire (-66, -57)` và `Portal_Winter_Center (-58, -58)`.

| Nhóm vị trí | Công trình (Building) | Cây & Thực vật đi kèm (Plants) | Ý đồ bố cục tự nhiên |
|---|---|---|---|
| **Bến Câu Băng Ven Sông** (bờ Tây `RiverMain`, quanh `(-26, -42)` hoặc `(-36, -6)`) | `winter_building_fishing_hut` (đặt **sát mép bờ sông** tại `~(-26, -44)`), `winter_building_beacon` (ngọn hải đăng tuyết tại `~(-34, -22)` ngay đầu cầu Đông dẫn đường) | `winter_plant_ice_pine`, `winter_plant_snowdrop`, `winter_plant_ice_crystals` | Lều câu cá có hố băng tròn đặt sát bờ sông rất tự nhiên; ngọn hải đăng đặt gần đầu cầu Đông `(-27, -19)` như cột mốc dẫn lối từ Hub sang xứ tuyết. |
| **Làng Tuyết Tây-Bắc** (`Winter_NW_Clearing (-77, -13)`) | `winter_building_cabin_a` `~(-80, -10)`, `winter_building_cabin_b` `~(-72, -16)`, `winter_building_wind_shrine` `~(-77, -5)` | `winter_plant_pine_large`, `winter_plant_pine_small`, `winter_plant_holly_bush` (bụi quả đỏ nổi bật trên nền tuyết trắng), `winter_plant_snowdrop` | Bãi trống Tây-Bắc cách biệt hẳn vùng băng giá cực đoan, phù hợp cho 2 căn nhà gỗ ấm áp và miếu gió nhỏ. |
| **Đỉnh Băng Giá & Hang Băng** (`R4_Win (-83.5, -64.5)` & vùng sâu Tây-Nam `(-84, -42)`) | `winter_building_ice_cave` (tại `~(-84, -64)` tựa vào rìa núi/rừng sâu), `winter_building_ice_tower` (tại `~(-82, -39)` trên điểm cao phía Tây) | `winter_plant_ice_crystals` (mọc thành cụm quanh hang & tháp băng), `winter_plant_ice_pine`, `winter_plant_frost_tree` | Tạo một phân khu "Vùng Băng Cổ" tách biệt ở rìa Tây: tháp băng tinh thể + hang băng + tinh thể băng phát sáng. |
| **Thánh Địa Thiên Văn & Portal** (`Winter_South_Clearing (-58.7, -58)` quanh `P_Winter (-58, -58)`) | `winter_building_hero_observatory` `~(-51, -54)` (phía Đông-Bắc Portal, đối xứng với trại lửa `Winter_Campfire (-66, -57)`) | **`winter_plant_star_tree`** (2 cây sao phát sáng cạnh Đài Thiên Văn), `winter_plant_frost_tree`, `winter_plant_snowdrop` | Đài Thiên Văn mái vòm + cây sao băng phát sáng tạo chủ đề "bầu trời đêm mùa Đông" ngay tại trung tâm Portal Đông. |
| **Cầu Đông** | `winter_building_bridge` | — | Đặt bắc qua rạch hẹp/ao băng hoặc bỏ qua nếu giữ cầu Tilemap `(-27, -19)` (Phương án A), hoặc thay cầu chính (Phương án B). |

---

## Component 3: Rải cây & thực vật bổ trợ tự nhiên (Natural Clustering)

Thay vì đặt từng cây đơn lẻ đều tăm tắp, các thực vật từ `Seasonal_Illustrated_Pack/Plants` được bố trí theo **3 lớp tự nhiên**:
1. **Lớp khung quanh công trình (Architectural Framing)**: mỗi công trình có 2–4 cây lớn/vừa đứng chếch phía sau và hai bên (tuyệt đối không che trước cửa ra vào), cùng 2–5 cụm hoa/bụi thấp sát góc tường hoặc dọc lối nối ra đường mòn.
2. **Lớp ven đường & ven sông/hồ (Edge & Path Accents)**:
   - Ven hồ/sông: `spring_plant_wisteria`, `summer_plant_lake_reeds`, `summer_plant_firefly_mushroom`, `winter_plant_ice_crystals`.
   - Dọc ngã ba đường mòn & bìa bãi trống: `spring_plant_cherry_large/medium/sapling` (xếp theo nhóm 3 cây lớn–vừa–non), `summer_plant_sun_oak`, `autumn_plant_maple_red/gold`, `autumn_plant_ginkgo`, `winter_plant_pine_large/small`.
3. **Lớp điểm nhấn vùng đặc thù (Biome Accents)**:
   - `DarkForest`: `summer_plant_elder_tree`, `summer_plant_giant_fern`.
   - `Swamp`: `summer_plant_firefly_mushroom`, `autumn_plant_haunted_tree`.
   - `Meadow`: `autumn_plant_wheat`, `autumn_plant_pumpkin_vine`, `spring_plant_dandelion`.

---

## Component 4: Editor Placement Tool & Dọn Overlap

### `[NEW] Assets/Game/Editor/FourSeasons/SeasonalLayoutData.cs`
Lưu danh sách toạ độ, loại prefab, scale, flipX, collider override và bán kính dọn cây cũ (`clearRadius`) cho toàn bộ 4 khu vực, tách biệt dữ liệu bố trí khỏi code dựng scene để dễ tinh chỉnh trực tiếp bằng số hoặc di chuyển tay trên Scene rồi sync lại.

### `[NEW] Assets/Game/Editor/FourSeasons/SeasonalPackPlacer.cs`
Cửa sổ Editor (`Tools > Four Seasons > Place Seasonal Illustrated Pack`) với các chức năng:
- **1. Prepare Sprites & Build Prefabs**: chạy `SeasonalPackSetupTool` chuẩn hoá pivot, import settings và tạo toàn bộ 69 Prefab.
- **2. Validate Coordinates**: kiểm tra tự động mọi vị trí công trình/cây so với lưới sông/hồ, vách đá, đường mòn, khu Hub `[-17..15, -15..21]` và Portal (cảnh báo ngay nếu điểm nào chạm nước/vách đá/đường mòn).
- **3. Place All / Place By Season**: sinh các object vào `MAP_CANVAS/05_SEASONAL_LANDMARKS/{Spring,Summer,Autumn,Winter}/{Buildings,Plants}` dưới dạng **Prefab Instance**.
- **4. Clear Overlapping Old Props**: tự động ẩn hoặc xoá các cây/bụi pixel cũ trong `FourSeasons World/Props` nằm trong vùng `clearRadius` của công trình mới (không đụng tới Hub hay Tilemap).
- **5. Remove Placed Pack**: xoá sạch `05_SEASONAL_LANDMARKS` (có Undo) nếu muốn chạy lại.

---

## Kế hoạch kiểm thử (Verification Plan)

### Kiểm tra tự động (Editor Tool)
1. Chạy bước **Validate Coordinates** trong `SeasonalPackPlacer`: xác nhận 100% công trình & cây không nằm đè lên ô nước (`water != 0`, trừ `pier_boat` / `fishing_hut` / `lake_reeds` đặt sát mép bờ), không đè lên `Paths` / `Cliffs` / `Bridges` / `Plaza [-17..15, -15..21]` / `Portal`.
2. Kiểm tra Unity Console không có warning/error về missing sprite, missing material, hoặc collider rỗng.

### Kiểm tra thủ công trong Unity Editor & Play Mode
1. Mở `Assets/Game/Scenes/Gameplay/Gameplay.unity`, quan sát toàn cảnh 4 khu vực ở Scene View:
   - Tỷ lệ công trình và cây mới hài hoà với cây cũ và nhân vật.
   - Không có cây cũ đâm xuyên qua mái nhà hay thân công trình mới.
2. Chạy Play Mode và điều khiển nhân vật đi tới cả 4 khu vực:
   - Kiểm tra **Y-Sort**: nhân vật đi **phía trước** cửa nhà/gốc cây thì hiển thị đè lên chân công trình; đi **ra phía sau** mái nhà/tán cây thì bị mái nhà/tán cây che tự nhiên.
   - Kiểm tra **Va chạm (Collider2D)**: nhân vật không đi xuyên vào thân nhà, nhưng vẫn di chuyển mượt quanh công trình, qua cầu và tới các Portal.
   - Chuyển chế độ **Day / Dusk** trên `MapAmbienceController` để xác nhận `MapSpritesLit.mat` nhận ánh sáng đúng tông màu cùng môi trường.
