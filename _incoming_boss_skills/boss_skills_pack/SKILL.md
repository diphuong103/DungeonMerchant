---
name: dungeon-boss-skills-unity-import
description: Quy tắc đưa gói asset Orc Warlord boss skills, bẫy/VFX và quái (Cultist Mage, Stone Golem, Poison Viper, Shadow Bat) vào map dungeon Unity 2D top-down cho đúng. Dùng khi import sprite, tạo animation, đặt boss/bẫy/quái/đuốc lên Tilemap, chỉnh PPU, sorting layer, VFX.
---

# Dungeon Boss Skills – Unity import skill

## 1. Cấu trúc gói
```
boss/   ground_slam, whirlwind_spin, enraged_roar, weapon_slash   (mỗi skill: frame lẻ + *_strip.png)
traps/  wall_torch, brazier, spike_trap, fire_jet, fire_fx, rune, decals_lava, decals_blood, tiles
mobs/   dark_cultist_mage, stone_golem, poison_viper, shadow_bat  (portrait + <section>_NN.png + *_strip.png)
manifest.json  (kích thước từng PNG)
```
Tất cả PNG nền trong suốt. Frame của cùng một animation có CÙNG kích thước canvas, nên không bị giật khi phát.
Riêng `tiles/` và `ground_slam/*terrain*` là ô vuông đục (opaque), không phải sprite trong suốt.

## 2. Import settings (bắt buộc)
- Texture Type: Sprite (2D and UI) | Sprite Mode: Single cho frame lẻ; Multiple cho `*_strip.png`
- Filter Mode: **Point (no filter)** | Compression: **None** | Generate Mip Maps: tắt
- Strip: Sprite Editor → Slice → Grid By Cell Count, Columns = số frame (xem `manifest.json` / tên file), Rows = 1
- Pivot: nhân vật/quái = **Bottom Center**; VFX, vòng sóng, rune, terrain = **Center**; đuốc treo tường = Center

## 3. PPU – giữ đúng tỉ lệ với tileset 16px (1 ô = 1 unit)
Công thức: `PPU = chiều cao sprite (px) / chiều cao mong muốn (số ô)`.
| Nhóm | Chiều cao mong muốn | PPU gợi ý |
|---|---|---|
| Orc Warlord (thân ~100px) | ~3 ô | 32 |
| Stone Golem | ~2 ô | 32 |
| Mage / Viper / Bat | ~1.2–1.5 ô | 48–56 |
| Wall torch / brazier | ~1 ô | ~96 |
| Trap tiles (floor, spike, fire jet, rune) | đúng 1 ô vuông | = số px cạnh ô (~70–105) |
Cả nhóm boss skill dùng CÙNG một PPU (32) để VFX không lệch so với thân boss.
Lưu ý: tile bẫy độ phân giải cao hơn tileset 16px → mật độ pixel không đồng nhất. Cách xử lý: đặt trap tile lên Tilemap/prefab riêng, hoặc giảm xuống 32×32 bằng Point filter.

## 4. Animation
- Boss skill: 12 fps cho windup/raise, 15–20 fps cho spin/slash/impact. Tắt Loop trừ whirlwind_spin (frame 2–9 loop) và aura của enraged_roar.
- Idle quái: 6–8 fps, Loop. Attack/windup: Loop off, đưa về idle bằng Animator transition (Has Exit Time).
- Bẫy: spike_1→4 (hidden→trigger→extended→retract) và fire_jet 1→4 (idle→start→fullburst→cooldown) chạy bằng state machine; rune_1–4 loop 8 fps; torch/brazier loop 8–10 fps.
- Dùng Animation Event để bật hitbox đúng frame: ground_slam = frame 5 (slam) → bật vùng sát thương ở shockwave 1–3; weapon_slash = slash 2–4; whirlwind = spin 1–8 (xoay tick damage mỗi 0.25s); enraged_roar = chestbeat → aura → shockwave 1–2.

## 5. Cách đặt vào map (đúng thứ tự)
1. **Tilemap layers** (Sorting Layer từ dưới lên): `Ground` → `Decals` → `Walls` → `Props` → `Entities` → `VFX` → `Lighting`.
2. `Ground`: sàn từ tileset (TP_Crypt_Brown) hoặc `traps/tiles/tile_floor*`.
3. `Decals` (Order 0–1): `decals_lava`, `decals_blood`, `ground_slam terrain1–3` – đặt dưới nhân vật, alpha giữ nguyên, KHÔNG dùng additive.
4. `Props`: wall torch gắn vào **mặt tường (wall_face)**, cách mặt đất 1 ô; brazier đặt trên sàn cạnh cửa/ngã rẽ; bẫy gai/lửa đặt ở hành lang hẹp và quanh phòng boss; rune teleport ở lối vào/ra cầu thang.
5. `Entities`: quái đặt rải ở hành lang và phòng phụ; **Orc Warlord ở phòng trung tâm** (ngai/rune tím). Sorting Order theo trục Y: dùng Transparent Sort Mode = Custom Axis (0,1,0) để vật thể phía dưới che vật thể phía trên.
6. `VFX`: shockwave/aura/spin/slash/impact là con (child) của boss, vị trí (0,0) theo pivot Center; riêng vòng ground_slam và roar shockwave đặt dưới chân boss (offset Y ≈ -0.3 ô).
7. VFX lửa/rune/glow: Material = Sprite-Default hoặc Sprite-Lit với **Additive** (Particles/Standard Unlit, Blending Additive) chỉ cho `fire_fx`, `rune_*`, `brazier`, `wall_torch`; Light 2D (Point, màu cam #FF8A2A, radius 3–4 ô) gắn kèm mỗi đuốc/brazier.
8. Collider: boss/quái = CapsuleCollider2D nhỏ ở chân (≈ 60% rộng sprite); bẫy = BoxCollider2D Trigger đúng 1 ô; VFX không có collider, hitbox tách riêng.

## 6. Quy ước đặt tên & prefab
- Prefab: `Boss_OrcWarlord`, `Mob_DarkCultistMage`, `Mob_StoneGolem`, `Mob_PoisonViper`, `Mob_ShadowBat`, `Trap_Spike`, `Trap_FireJet`, `Prop_WallTorch`, `Prop_Brazier`, `Rune_Teleport`.
- Animation clip: `<Entity>_<Skill>` (ví dụ `OrcWarlord_GroundSlam`).
- Không đổi tên/crop lại frame đã cắt; nếu cần chỉnh, chỉnh Pivot trong Sprite Editor.

## 7. Giới hạn đã biết
- Nhiều frame VFX glow chồng lên nhau trong sheet gốc nên đã cắt tại điểm giữa hai frame; một vài mép glow có thể bị cắt phẳng.
- Frame của mobs (đặc biệt `poison_viper_lunge`, `shadow_bat_swoop`, `stone_golem_attack`) cắt tự động theo khoảng trống; cần kiểm tra bằng mắt và dời ranh giới nếu thấy lệch.
- Viền tối gần màu nền có thể hơi nhạt ở vài sprite; đặt trên nền sàn tối sẽ không thấy.

## 8. Checklist trước khi chạy thử
- [ ] Mọi texture: Point + No Compression
- [ ] PPU boss skill thống nhất = 32
- [ ] Pivot đúng (Bottom Center cho nhân vật)
- [ ] Sorting Layer / Order đúng thứ tự mục 5
- [ ] Animation Event đúng frame hitbox
- [ ] Bẫy dùng Trigger, boss không đứng trên bẫy khi spawn
