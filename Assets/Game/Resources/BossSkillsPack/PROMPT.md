# PROMPT – dán vào Claude Code / Cursor (đã mở project Unity)

Bạn là kỹ sư Unity 2D. Hãy đọc file `SKILL.md` trong thư mục `boss_skills_pack` và làm đúng theo đó để đưa gói asset vào scene dungeon của tôi.

**Bối cảnh:** game 2D top-down, tileset 16×16 px (PPU 16, 1 ô = 1 unit), scene `Level01_Crypt` đang có `Dungeon Grid` với các Tilemap Ground/Walls. Gói asset nằm ở `Assets/Art/BossSkillsPack/` (boss/, traps/, mobs/).

**Việc cần làm (làm lần lượt, báo cáo sau mỗi bước):**
1. Viết Editor script `PackImporter.cs` tự động: đặt Texture Type = Sprite, Filter = Point, Compression = None, tắt mipmap cho toàn bộ PNG trong `BossSkillsPack`; với `*_strip.png` tự Slice Grid By Cell Count theo số frame trong tên/manifest; đặt Pivot Bottom Center cho `boss/`(frame nhân vật) và `mobs/`, Center cho VFX/rune/terrain/tiles; PPU theo bảng trong SKILL.md (boss 32, golem 32, mage/viper/bat 48–56).
2. Tạo Animation Clip + Animator Controller cho: Orc Warlord (GroundSlam, WhirlwindSpin, EnragedRoar, WeaponSlash), 4 loại quái (Idle/Windup/Attack), bẫy gai, bẫy lửa, rune, đuốc, brazier. FPS và Loop theo mục 4 của SKILL.md.
3. Tạo prefab: `Boss_OrcWarlord` (VFX là child, Animation Event bật hitbox đúng frame), `Mob_*`, `Trap_Spike`, `Trap_FireJet`, `Prop_WallTorch`, `Prop_Brazier`, `Rune_Teleport` (kèm Light 2D cho đuốc/brazier, Collider theo mục 5.8).
4. Thiết lập Sorting Layers: Ground, Decals, Walls, Props, Entities, VFX, Lighting; Transparent Sort Mode Custom Axis (0,1,0).
5. Đặt vào `Level01_Crypt`: boss ở phòng trung tâm; 6–8 quái rải ở hành lang/phòng phụ (không chồng lên tường); bẫy gai/lửa ở hành lang hẹp và quanh phòng boss; đuốc gắn mặt tường mỗi 4–6 ô; brazier ở ngã rẽ; rune teleport ở lối vào; decal lava/blood rải nhẹ ở phòng boss.
6. Tạo scene check: log cảnh báo nếu sprite nào Filter ≠ Point, PPU lệch, hoặc object nằm trên ô tường.

**Ràng buộc:** không đổi tên/cắt lại PNG; không dùng Additive cho nhân vật/quái, chỉ cho lửa/rune/glow; giữ nguyên tileset hiện có; không tạo file demo hay scene mẫu riêng — chỉ chỉnh trong `Level01_Crypt`.

**Kết quả mong đợi:** danh sách file đã tạo, các giá trị PPU/FPS đã dùng, và các chỗ cần tôi kiểm tra bằng mắt.
