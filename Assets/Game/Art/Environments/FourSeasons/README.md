# FourSeasons — Bộ Asset Môi Trường 4 Mùa (Đã Lọc Sạch & Bổ Sung)

Thư mục này tổng hợp các asset PNG đã chọn lọc từ `C:\Users\Admin\Downloads\Asset4mua`, `C:\Users\Admin\Downloads\bosungasset4mua` và `C:\Users\Admin\Downloads\bosungasset2`, loại bỏ file nguồn thiết kế (`.aseprite`, `.psd`, `.svg`, `.tmx`, `.tsx`, `.tres`, `.zip`, `.py`), thư mục trùng lặp (`godot/`, `large/`, `__MACOSX/`), preview/gif, asset AI mờ/răng cưa, đồ lễ hội không liên quan, nhân vật/quái và tài nguyên nghĩa địa/xương sọ.

**Tổng số lượng:** 480 file PNG sạch (+ `RiverBank_tile_layout.json`).

## Cấu trúc thư mục

- **`00_Common/`**
  - `Bridges/`: Bộ cầu gỗ, cầu treo dây thừng, cầu đá thường & cầu đá phủ tuyết (ngang + dọc, nền trong suốt) và animation trụ cầu dưới nước.
  - `Ground_And_Paths/`: Tileset nền cỏ, đất đường mòn, đá lát, hàng rào, vách đá tông lạnh.
  - `Water/`: Bờ nước, gợn sóng, nước xanh animated (`Frostpine_Water_Anim/`), `RiverBank_tile_layout.json` và thư mục `Advanced_WaterFX/` (`shoreline_sheet.png`, `waterfall_sheet.png` cho giai đoạn animation nâng cao).
  - `MultiSeason_Plants/`: Bảng cây & bụi 5 bảng màu mùa (`ResurrectedRPG_Plants_5Seasons.png`) + bóng.
  - `Props_And_Ruins/`: Tàn tích, tượng, cột đá, biển chỉ đường, gỗ mục, lau sậy, nấm, đá tảng (`Rocks/`, `Ruins/`, `BrokenLogs/`).
  - `Weather_And_Particles/`: Sprite hạt cánh hoa anh đào, lá rơi, đom đóm, sương mù, tuyết rơi (dùng cho giai đoạn nâng cao).
  - `UI_Minimap/`: Khung tròn minimap (`minimap_frame_256/512/1024.png`), mask (`minimap_mask_1024.png`) và atlas con trỏ người chơi + 4 huy hiệu 4 mùa (`minimap_icons_atlas.png`).
  - `UI_SeasonIcons/`: 4 icon mùa 16×16 (`season_*_16.png`).
- **`01_Spring_Xuan/`**: Cây nở hoa (`sakura_spreading`, `apple_orchard`, `sf_cherry_*`), cây lá non, bụi hoa (`lilac`), cỏ hoa, thảm cánh hoa/hoa dại (`GroundOverlays/`), `RiverBank/` (`RiverBank_Spring_f0.png` tĩnh + `Anim_Frames/f1..f3`) và `WindAnimations/`.
- **`02_Summer_Ha/`**: Cây tán xanh rậm, liễu rủ ven hồ, bụi tú cầu (`hydrangea`), cỏ hoa, vũng nước/bờ cát/bùn/thảm lá xanh (`GroundOverlays/`), `RiverBank/` (`RiverBank_Summer_f0.png` tĩnh + `Anim_Frames/f1..f3`) và `WindAnimations/`.
- **`03_Autumn_Thu/`**:
  - `Ground_Tilesets/`: `Autumn_Forest_Tiles.png` & `autumn_tileset.png`.
  - `GroundOverlays/`: Thảm lá vàng/đỏ/trộn và rơm rải.
  - `Trees/` & `Bushes_And_Stumps/`: Cây lá đỏ/cam/vàng (`nature-free-sample` + `sf_maple/birch/cherry`), gốc mục mọc nấm, bụi cháy thu.
  - `Props_And_Decor/`: `Autumn_Forest_Objects.png`, đống lá rụng, nấm thu, hạt dẻ, quả thông.
- **`04_Winter_Dong/`**:
  - `Ground_Tilesets/`: `winter_tileset.png`, bộ tile tuyết/băng/đất/vách đá `frostpine_*`, và `Frozen_Pond/`.
  - `GroundOverlays/`: Lớp phủ sương giá (`frost_crust`), đụn tuyết (`snow_drift*`), vũng nước đóng băng.
  - `Trees/` & `Bushes_And_Stumps/`: Thông tuyết, cây trụi lá, `DeadTrees/`, bụi tuyết & `WinterShrubs/`.
  - `Props_And_Ice/`: Tinh thể băng, trụ băng, nhũ băng, đống tuyết, dấu chân trên tuyết, đá xám, cột đèn, lửa trại, biển chỉ đường, giếng đóng băng.

## Phân tách Giai đoạn sử dụng

1. **Giai đoạn 1 — Dựng map cơ bản (Tĩnh):**
   - Dùng `00_Common/Ground_And_Paths`, `Bridges/Bridges_Sheet.png`, `RiverBank_Spring_f0.png`, `RiverBank_Summer_f0.png`, `03_Autumn_Thu/Ground_Tilesets`, `04_Winter_Dong/Ground_Tilesets`, các cây/bụi/đá/props tĩnh và `UI_Minimap/` để dựng địa hình + đường đi + cầu + khung minimap.
2. **Giai đoạn 2 — Nâng cao (Animation & Chi tiết sau khi xong map cơ bản):**
   - Bật animation nước `RiverBank_*_f1..3`, `Advanced_WaterFX/` (`shoreline_sheet.png`, `waterfall_sheet.png` — kèm 2 script setup `ShorelineSheetSetup.cs` và `WaterfallSheetSetup.cs` trong `C:\Users\Admin\Downloads\bosungasset2`), `WindAnimations/`, và `Weather_And_Particles/`.

## Lưu ý Import & Đồng bộ trong Unity

- **`RiverBank_Spring/Summer_f0..3.png`**, **`shoreline_sheet.png`**, **`waterfall_sheet.png`**: Slice `32×32`, `Pixels Per Unit = 32`, `Filter Mode = Point`, `Compression = None` (`1 tile = 1 unit`).
- **`ResurrectedRPG_*` + `nature-free-sample (small)`**: Khớp trực tiếp `32 PPU` của bộ `TX*` hiện có.
- **`Bridges_Sheet.png` / `frostpine_*` / `SeasonsFestivals`**: Đa số theo grid `16×16` (nên đặt `16 PPU` để `1 tile = 1 unit`).
