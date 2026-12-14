Đã tạo bộ asset bổ sung cho plan "C:\Users\dinhphuong\Downloads\DungeonMerchantSeasons"
hãy xem và áp dụng vào trong quán trình thực hiện theo plan bên dưới.

# Kế hoạch hoàn thiện Dungeon Merchant

## 1. Phạm vi và nguyên tắc đã chốt

**Mốc bàn giao chính:** bản Windows chơi đơn gồm Hub, Hầm Mộ và bốn miền Xuân–Hạ–Thu–Đông. Bốn dungeon tiếp theo thuộc giai đoạn mở rộng; intro thực hiện sau cùng.

**Bốn miền mùa đi lại tự do ngay từ đầu.** Không có điều kiện cấp, nhiệm vụ hoặc clear dungeon để vào vùng. Độ khó, nguyên liệu và phần thưởng tạo động lực khám phá.

Các nguyên tắc triển khai:

- UI dựng sẵn bằng **Canvas và Prefab**; thay đổi bố cục trong Editor. Code xử lý dữ liệu, sự kiện và trạng thái.
- Nền map chỉnh bằng **Tilemap/Tile Palette**; công trình, cây, bia và collider chỉnh trực tiếp trong Scene/Prefab.
- Thông số quái, loot, hội thoại, âm thanh và nhiệm vụ được cấu hình bằng asset hoặc bảng dữ liệu.
- Giữ ID vật phẩm, nhiệm vụ và kỹ năng đã phát hành trong save hiện tại.
- Mỗi giai đoạn phải có kiểm thử đạt trước khi chuyển sang giai đoạn phụ thuộc.
- Triển khai gameplay bắt đầu sau khi thống nhất kế hoạch, đối chiếu asset và có yêu cầu thực hiện chính thức.

Các con số cân bằng bên dưới là **cấu hình khởi điểm để kiểm thử**, không phải kết quả cân bằng đã được nghiệm thu.

## 2. Hiện trạng và những vấn đề cần xử lý

| Hệ thống | Đã có | Công việc còn lại |
|---|---|---|
| Hub | Bảy bia/cổng, cảnh quan mới, Tile Palette | Hoàn thiện trải nghiệm chỉnh sửa, tương tác NPC, vùng hồi phục |
| Hầm Mộ | Bốn Ấn, nghi thức, boss, thắng/thua, lưu và về Hub | Nghiệm thu độ khó, hướng dẫn, minimap và luồng chơi đầy đủ |
| Bốn mùa | 12 profile quái, camp, respawn, loot, khám phá | Nâng thành 20 loại quái, mỹ thuật riêng, loot có cấu hình |
| Trang bị | Inventory, equipment, durability, cường hóa, 28 công thức | Trang bị mùa dễ tiếp cận, công thức nhiệm vụ, cân bằng kinh tế |
| Nhiệm vụ | 21 nhiệm vụ, nhận thưởng, theo dõi, lưu game | Tuyến chế tạo từng mùa và hội thoại dẫn dắt |
| Minimap | Bản đồ Hub từ ảnh bake, marker người chơi/camp | Dùng chung cho Hầm Mộ, marker động, Canvas chỉnh sẵn |
| Input | Input System đã cài, nhiều chỗ đọc phím trực tiếp | Actions tập trung, rebind, chống trùng, nhãn phím động |
| Audio | Cue tổng hợp bằng code | AudioMixer, nhạc/SFX thật, Settings và chuyển nhạc |
| Save | Save v1, inventory, skill, quest, khám phá, clear Crypt | Dữ liệu hướng dẫn, Settings và chính sách tương thích thống nhất |
| UI | Nhiều popup đã bake vào Canvas | Hoàn thiện phần còn tạo bằng code, chuẩn hóa reference và phong cách |

Các vấn đề đã thấy qua mã nguồn:

1. Bounty mùa đang phụ thuộc nhiệm vụ khám phá đủ bốn mùa. Cần mở chúng độc lập theo từng vùng.
2. Loot ngoài trời hiện dùng một `materialId` và số lượng cố định; chưa có bảng rơi nhiều mục với xác suất.
3. Nhiều chức năng vẫn đọc `Keyboard`, `Mouse` hoặc `KeyCode` trực tiếp; chỉ thêm trang rebind sẽ chưa đủ.
4. Một số giao diện vẫn được tạo lúc chạy, gây khó chỉnh sửa bằng Editor.
5. Nội dung mô tả Bia Tưởng Niệm và hành vi sửa vũ khí cần được rà soát cùng kinh tế lò rèn.
6. Bốn dungeon tương lai có node trên world map nhưng chưa có scene gameplay trong Build Settings.
7. Báo cáo build cũ trỏ tới đường dẫn Desktop; cần tạo bằng chứng build mới từ project ổ D.

**Giới hạn kiểm tra hiện tại:** đã đọc các hệ thống chính và kiểm tra scene đang mở có 0 component thiếu script. Chưa thể coi đó là nghiệm thu toàn bộ 467 prefab, mọi scene hoặc toàn bộ reference.

## 3. Kiến trúc chung và dữ liệu

### 3.1. Luồng gameplay

```text
Input Actions
    ↓
Di chuyển / chiến đấu / tương tác
    ↓
Quái chết → thưởng EXP/vàng + sinh loot
    ↓
Nhặt loot → Inventory → sự kiện tiến độ nhiệm vụ
    ↓
Chế tạo → Equipment/Inventory → nhiệm vụ chế tạo
    ↓
Nhận thưởng → Save
```

HUD, minimap, hội thoại hướng dẫn và âm thanh nhận sự kiện từ các hệ thống này. Chúng không tự cộng vật phẩm, thưởng EXP hoặc quyết định hoàn thành nhiệm vụ.

### 3.2. Nguồn dữ liệu

- **Items/Recipes:** tiếp tục dùng nguồn Excel hiện có và quy trình import. Không chỉnh asset sinh tự động mà bỏ quên nguồn.
- **Quái/camp/loot:** dùng ScriptableObject tham chiếu bằng ID ổn định, dễ đổi thông số trong Inspector.
- **Quest:** mở rộng catalog hiện có, không tạo hệ nhiệm vụ song song.
- **Dialogue/Guide:** asset hội thoại chứa speaker, nội dung và điều kiện sự kiện.
- **Audio:** catalog cue → AudioClip, nhóm mixer và thiết lập phát.
- **Settings:** tệp riêng theo người dùng, tách khỏi save nhân vật.

### 3.3. API và loại dữ liệu cần bổ sung

| Thành phần | Trách nhiệm |
|---|---|
| `GameInputService` | Cung cấp Input Actions, bật/tắt theo ngữ cảnh, thông báo thay đổi binding |
| `GameSettingsService` | Đọc/lưu âm lượng, hiển thị và binding |
| `AudioService` | Phát cue, quản lý nhạc và AudioMixer |
| `LootTableDefinition` | Danh sách item, xác suất và khoảng số lượng |
| `MapDefinition` / marker provider | Bounds, ảnh nền, marker tĩnh và động cho minimap |
| `SpiritStoneDialogue` | Nối bia hiện có với speaker và hội thoại |
| `GuideDirector` | Xếp hàng hướng dẫn, tránh phát trùng, lưu các mốc đã xem |
| `MemorialAura` | Hồi phục và phước lành khi đứng gần bia |

Các thành phần trên là phần mở rộng cho hệ thống hiện tại. Chưa cần đưa vào framework DI, event bus tổng quát hoặc hệ thống ECS.

### 3.4. Save và tương thích

- Giữ khả năng đọc save v1; bổ sung các trường tùy chọn cho hội thoại/hướng dẫn đã xem.
- Không thêm trạng thái khóa bốn mùa.
- Settings và rebind lưu riêng, không mất khi tạo nhân vật mới.
- Clear dungeon chỉ được công bố bền vững sau khi lưu nhân vật thành công.
- Không lưu quái, đạn hoặc loot đang nằm đất.
- Tiếp tục quy tắc hiện tại: đóng game giữa lượt Hầm Mộ sẽ bắt đầu lượt mới khi vào lại; chưa thêm checkpoint.
- Mọi bài test dùng profile riêng và phục hồi PlayerPrefs liên quan.

## 4. Các giai đoạn triển khai theo phụ thuộc

| Giai đoạn | Công việc chính | Điều kiện hoàn thành |
|---|---|---|
| **0. Audit và chốt asset** | Kiểm tra scene, prefab, dữ liệu, Input, UI, Audio và save; lập danh mục asset thiếu | Có danh sách lỗi, reference và asset được xác nhận |
| **1. Chuẩn hóa nền tảng** | Input Actions, Settings, AudioMixer, lưu cấu hình và ngữ cảnh UI | Rebind và Settings hoạt động xuyên scene |
| **2. Hoàn thiện luồng Hub–Hầm Mộ** | Chốt thắng/thua, chuyển cảnh, minimap chung, nhiệm vụ mùa độc lập | Chơi được vòng đầy đủ, không mất dữ liệu |
| **3. Làm trọn miền Xuân** | Quái, loot, trang bị, NPC, nhiệm vụ chế tạo và âm thanh | Một vùng hoàn chỉnh chứng minh kiến trúc |
| **4. Hoàn thiện ba mùa còn lại** | Nhân rộng cấu hình và nội dung, thêm special skill | Đủ 20 loại quái và bốn tuyến nhiệm vụ |
| **5. Hoàn thiện UI và trải nghiệm** | Canvas chỉnh sẵn, tooltip, nhãn phím, hướng dẫn và phản hồi | Chỉnh giao diện trong Editor, mọi luồng sử dụng rõ ràng |
| **6. Cân bằng và Windows QA** | Playtest, hiệu năng, save lỗi, build và chạy lại ứng dụng | Đạt checklist phát hành và không còn lỗi chặn |
| **7. Intro tùy chọn** | Dẫn nhập, trận mở đầu, skip/replay | Không ảnh hưởng save cũ hoặc chặn luồng chính |

### Giai đoạn 0 — Audit và asset

- Đọc các scene chính qua UnityMCP; kiểm tra prefab bằng chế độ đọc hoặc prefab contents tạm.
- Kiểm tra missing script, reference bắt buộc, ID trùng, item không tồn tại, công thức không có nguyên liệu, nhiệm vụ tham chiếu sai.
- Phân biệt scene chính, scene mẫu và scene backup; chỉ đưa nội dung bàn giao vào build.
- Ghi nhận các thay đổi người dùng đang chỉnh trước khi làm công cụ hoặc refactor.
- Lập bảng asset: tên, vai trò, kích thước/PPU, animation, pivot, hitbox, nguồn, giấy phép và trạng thái sẵn sàng.

**Cổng nghiệm thu:** không còn quyết định gameplay hoặc asset bắt buộc chưa rõ trong phần sắp triển khai.

### Giai đoạn 1 — Input, Settings và Audio nền tảng

Thực hiện trước nội dung mới để tránh mỗi NPC/UI lại đọc một bộ phím khác nhau.

- Chuẩn hóa action map `Gameplay` và `UI`.
- Chuyển tất cả điểm đọc phím gameplay sang service chung.
- Thêm Canvas Settings có tham chiếu serialize; không tạo trang Settings lúc chạy.
- Dựng AudioMixer và catalog cue.
- Kiểm tra khởi động trực tiếp từ Hub hoặc Hầm Mộ đều có đủ service, không sinh bản trùng.

### Giai đoạn 2 — Hub, Hầm Mộ và minimap

- Hoàn thiện luồng chiến thắng hiện có, lỗi lưu và quay về Hub.
- Bốn mùa luôn mở, khám phá chỉ là tiến độ và thông tin map.
- Tách điều kiện nhiệm vụ từng mùa khỏi yêu cầu khám phá đủ cả bốn.
- Dựng minimap Hầm Mộ và dùng chung giao diện với Hub.
- Đưa minimap thành Canvas/Prefab chỉnh được trong Editor.

### Giai đoạn 3–4 — Nội dung mùa

Thực hiện Xuân trước với toàn bộ vòng:

**Gặp bia → nhận nhiệm vụ → đi săn → nhặt nguyên liệu → chế tạo → nhận thưởng → lưu/tải lại.**

Sau khi vòng này đạt mới triển khai Hạ, Thu và Đông theo cùng cấu trúc dữ liệu.

### Giai đoạn 5–6 — Hoàn thiện và nghiệm thu

- Đồng bộ tất cả nhãn phím và trạng thái UI.
- Thay asset tạm bằng asset đã duyệt.
- Chơi thật với kiếm và cung; kiểm tra toàn bộ dịch vụ.
- Build Windows từ project ổ D, chạy process mới để kiểm tra save và Settings.
- Hoàn thiện hướng dẫn chỉnh Canvas, Tile Palette, Prefab và catalog.

## 5. Tiến trình, Màn 1 và minimap

### 5.1. Điều kiện hoàn thành Hầm Mộ

Giữ luồng đã có:

1. Hoàn thành bốn khu chiến đấu.
2. Nhặt đủ bốn Ấn.
3. Thực hiện nghi thức mở khu boss.
4. Hạ boss.
5. Lưu cờ chiến thắng cùng dữ liệu nhân vật.
6. Hiện cổng về Hub, cho người chơi nhặt đồ trước khi rời.

Quy tắc bổ sung:

- Khi ghi save thất bại, hiển thị trạng thái và cho thử lại; không báo hoàn thành bền vững hoặc chuyển scene trước khi lưu được.
- Retry hoặc tải lại không phát lại phần thưởng nhiệm vụ đã nhận.
- Dungeon tương lai hiện “Nội dung sắp có” và không cho tải scene chưa được đưa vào build.
- Hầm Mộ không quyết định quyền vào bốn mùa.

### 5.2. Minimap dùng chung

**Giao diện:** một Prefab Canvas gồm khung nhỏ, bản đồ lớn, tên vùng, chú giải và marker.

**Hub:**

- Giữ ảnh bake từ scene thật và bounds hiện có.
- Theo người chơi theo thời gian thực.
- Hiển thị bia, portal, vùng đã khám phá và mục tiêu đang theo dõi.
- Camp chỉ hiện sau khi khám phá vùng tương ứng.

**Hầm Mộ:**

- Ảnh nền bake từ Tilemap thực.
- Marker người chơi, điểm triệu hồi, Ấn chưa nhặt, điểm nghỉ và cổng ra.
- Marker thay đổi theo trạng thái lượt chơi.
- Không hiện toàn bộ vị trí quái thông thường.

**Mặc định:** Bắc ở trên, `N` mở/thu bản đồ; đổi theo binding mới. Kích thước, màu marker, vị trí khung và font chỉnh trong Prefab.

**Nghiệm thu:** kiểm tra các góc bounds, cửa, cầu và vị trí Ấn; marker không lệch khi đổi độ phân giải hoặc chuyển scene.

## 6. Quái, loot và trang bị

### 6.1. Quy mô và phân cấp

Mục tiêu **5 loại mỗi mùa, tổng 20 loại**: giữ các ID quái hiện có phù hợp, bổ sung tám loại còn thiếu và thay mỹ thuật tạm.

| Nhóm | Chiều cao hình tham chiếu | HP tương đối | Hành vi |
|---|---:|---:|---|
| Nhỏ | Khoảng 0,7 lần nhân vật | 0,6× | Một đòn thường dễ đọc |
| Vừa | Khoảng 1–1,3 lần | 1× | Đòn thường cận chiến hoặc tầm xa |
| Lớn | Khoảng 1,7–2 lần | 2,5× | Đòn thường và special có báo trước |
| Tinh anh | Khoảng 2–2,4 lần | 5× | Đòn thường và special rõ ràng |

Scale hình, collider chân và hitbox nhận đòn cấu hình riêng. Không tăng collider theo toàn bộ tán cây, cánh hoặc vùng trong suốt của sprite.

### 6.2. Danh sách quái và bảng rơi khởi điểm

Mỗi dòng loot được roll độc lập, một lần khi quái chết. Ví dụ `70% ×1` nghĩa là xác suất 70% rơi một vật phẩm. Vàng và EXP trao trực tiếp, không chiếm ô túi.

| Vùng / quái | Hình dáng và vai trò | Bộ đòn | Loot nguyên liệu |
|---|---|---|---|
| **Xuân: Mộc Linh — nhỏ** | Chồi cây có tay rễ, quái mở đầu | Quật cành cận chiến | I142 70% ×1; I143 10% ×1 |
| Ong Rừng — nhỏ | Ong hoa, tiếp cận nhanh | Chích thường, dừng ngắn trước khi đánh | I143 75% ×1 |
| Hoa Gai — vừa | Hoa ăn thịt mọc chân rễ | Bắn một gai thẳng | I142 35% ×1; I143 40% ×1 |
| Lợn Rêu — lớn | Thú phủ rêu, thân nặng | Húc thường; **lao thẳng** sau báo đòn | I142 100% ×2; I143 35% ×1 |
| Cổ Mộc Hộ Lâm — tinh anh | Cây cổ thụ lõi sáng | Quật tay; **rễ lan theo ba dải** | I142 100% ×4; I143 100% ×2 |
| **Hạ: Bọ Giáp — nhỏ** | Bọ vỏ vàng, cận chiến | Cắn thường | I145 70% ×1 |
| Lợn Rừng — vừa | Thú da sẫm, cặp nanh ngắn | Húc cận chiến | I144 80% ×1 |
| Thằn Lằn Nắng — vừa | Bò sát màu đất đỏ | Bắn một viên lửa nhỏ | I144 40% ×1; I145 35% ×1 |
| Cự Giáp Nắng — lớn | Bọ sừng, giáp dày | Cắn; **giậm đất vòng tròn** | I145 100% ×2; I144 40% ×1 |
| Bọ Giáp Thái Dương — tinh anh | Bọ cánh sáng, biểu tượng mặt trời | Húc; **lao qua ba điểm báo trước** | I145 100% ×4; I144 100% ×2 |
| **Thu: Nấm Độc — nhỏ** | Nấm chân ngắn, mũ đồng | Phun một bào tử | I146 75% ×1 |
| Quạ Yêu — nhỏ** | Quạ lá phong, bay thấp | Mổ thường | I147 65% ×1 |
| Bù Nhìn Lá — vừa | Gỗ, vải và lá khô | Quật tay cận chiến | I146 35% ×1; I147 45% ×1 |
| Hươu Mục — lớn | Hươu vỏ cây, sừng lá đồng | Húc sừng; **quét sừng hình quạt** | I147 100% ×2; I146 40% ×1 |
| Nấm Chúa Lá Đồng — tinh anh | Nấm lớn nhiều tầng | Đập thân; **ba vùng bào tử nổ chậm** | I146 100% ×4; I147 100% ×2 |
| **Đông: Sói Tuyết — nhỏ** | Sói trắng xám, truy đuổi | Cắn thường | I148 75% ×1 |
| Linh Thể Băng — nhỏ | Linh hồn xanh nhạt | Bắn một tia băng | I149 65% ×1 |
| Giáp Băng — vừa | Sinh vật bọc tinh thể | Đập tay | I149 50% ×1; I148 25% ×1 |
| Gấu Sương — lớn | Gấu trắng có giáp băng | Vả thường; **đập đất ba khe băng** | I148 100% ×2; I149 40% ×1 |
| Linh Vương Sương Giá — tinh anh | Linh thể vương miện băng | Bắn tia; **vòng băng mở dần có khe né** | I149 100% ×4; I148 100% ×2 |

Tên gọi và thiết kế trên là nội dung đề xuất để sản xuất asset. Các quái nhỏ/vừa chỉ dùng đòn thường; quái lớn/tinh anh có special riêng.

Quy tắc chiến đấu:

- Special có báo trước tối thiểu 0,8 giây trong cấu hình ban đầu.
- AI ngừng khi menu hoặc hội thoại chặn gameplay.
- Quái không gây sát thương/knockback trong Hub an toàn.
- Không sinh quái ngay trên người chơi hoặc giữa màn hình.
- Duy trì ngân sách hoạt động ban đầu 12 thường + 1 tinh anh; quái lớn tính vào ngân sách thường.
- Giữ hồi camp thường 75 giây, tinh anh 300 giây làm cấu hình khởi điểm.

### 6.3. Hành vi loot và kinh tế

- Thay trường loot đơn bằng tham chiếu `LootTableDefinition`.
- Khi inventory đầy, loot vẫn nằm đất; nhặt lại không cộng hai lần.
- Loot mặt đất hết hạn theo quy tắc hiện có, không nhân bản qua đổi scene.
- Giữ tám nguyên liệu I142–I149 và đồng bộ mô tả, icon, Excel, công thức.
- Nguyên liệu nhiệm vụ chính có nguồn chắc chắn từ quái lớn/tinh anh; không bắt người chơi phụ thuộc vật phẩm hiếm.
- Cân bằng cả chuỗi săn → bán/đổi → chế tạo → sửa/cường hóa để tránh vòng đổi chác sinh lợi vô hạn.

### 6.4. Trang bị mùa mới

Đề xuất tám phụ kiện ở hai bậc. Dự kiến dùng I150–I157; bước audit ID sẽ xác nhận chúng còn trống trước khi cấp phát.

| Mùa | Phụ kiện bậc I — cấp 1, Uncommon | Phụ kiện bậc II — cấp 6, Rare | Công thức I / II |
|---|---|---|---|
| Xuân | +15 HP, +10 Mana | +30 HP, +20 Mana | 6 I142 + 4 I143 + 50 vàng / 14 I142 + 10 I143 + 150 vàng |
| Hạ | +2 Attack, +1 Defense | +4 Attack, +2 Defense | 6 I144 + 4 I145 + 50 vàng / 14 I144 + 10 I145 + 150 vàng |
| Thu | +2% CritRate, +0,03 AttackSpeed | +4% CritRate, +0,06 AttackSpeed | 6 I146 + 4 I147 + 50 vàng / 14 I146 + 10 I147 + 150 vàng |
| Đông | +2 MagicPower, +1 MagicDefense | +4 MagicPower, +2 MagicDefense | 6 I148 + 4 I149 + 50 vàng / 14 I148 + 10 I149 + 150 vàng |

Các chỉ số này dùng trường có sẵn trong `ItemData` và một ô Accessory hiện tại. Sáu phụ kiện I136–I141 tiếp tục là lựa chọn cao cấp; kiểm tra để đồ mới không lấn át chúng ở mọi mặt.

Hiệu ứng kích hoạt mới như hút máu hoặc đóng băng dành cho lần mở rộng sau, sau khi hệ buff và chiến đấu đã được nghiệm thu.

## 7. Đá linh hồn, hướng dẫn và tuyến nhiệm vụ

### 7.1. NPC dạng Đá linh hồn

Mỗi bia dịch vụ có linh hồn nữ xuất hiện khi tương tác:

- Một nhân vật “Linh Nữ Giữ Ấn”, với biến thể biểu tượng/màu theo dịch vụ.
- Dùng bia hiện tại, không tạo điểm tương tác chồng lên nhau.
- Lần đầu: hội thoại giới thiệu ngắn → mở dịch vụ.
- Các lần sau: mở dịch vụ trực tiếp; có nút xem lại hội thoại.
- Giữ nguyên trách nhiệm của lò rèn, giao thương, chiến lược, phù thủy và nhiệm vụ.

**Asset mới:** portrait, sprite hiện hình, hiệu ứng xuất hiện và Prefab hộp thoại.

### 7.2. NPC hướng dẫn tự động

Đề xuất **Đốm Hồn**, linh thể nhỏ tự xuất hiện cạnh HUD.

Mốc kích hoạt:

1. Khởi đầu tại Hub.
2. Tiếp cận bia đầu tiên.
3. Nhận nhiệm vụ đầu tiên.
4. Nhặt nguyên liệu mùa đầu tiên.
5. Chế tạo lần đầu.
6. Vào Hầm Mộ lần đầu.
7. Thu đủ bốn Ấn.
8. Hoàn thành Hầm Mộ.

Quy tắc:

- Chỉ phát một hướng dẫn tại một thời điểm, có hàng đợi và ưu tiên.
- Không chen lên menu/hội thoại đang mở hoặc special nguy hiểm.
- Các mẹo thông thường không khóa điều khiển.
- Có đóng, bỏ qua và tùy chọn tắt mẹo.
- Lưu mốc đã xem; save cũ không phát toàn bộ hướng dẫn cùng lúc.
- Phím trong câu hướng dẫn lấy từ binding hiện tại.

### 7.3. Nhiệm vụ chế tạo bốn mùa

Bốn tuyến độc lập, nhận ở Bia Nhiệm Vụ ngay từ đầu:

1. Hạ sáu quái trong mùa tương ứng sau khi nhận nhiệm vụ.
2. Thu nguyên liệu cho phụ kiện bậc I.
3. Chế tạo đúng phụ kiện.
4. Quay lại nhận thưởng: khởi điểm 50 EXP và 50 vàng.
5. Mở hợp đồng lặp lại của riêng mùa đó.

Mỗi mùa có nhiệm vụ săn và chế tạo riêng; không cần hoàn thành mùa khác.

- Hạ quái tính theo sự kiện sau lúc nhận.
- Mục tiêu sở hữu nguyên liệu kiểm tra inventory.
- Chế tạo tính theo sự kiện thành công có ID đầu ra; mua hoặc có sẵn phụ kiện không tự hoàn thành bước này.
- Không yêu cầu giữ nguyên liệu sau khi chúng đã được dùng để chế tạo.
- Claim thưởng là một giao dịch; túi đầy hoặc lỗi lưu không được tạo thưởng trùng.

### 7.4. Bia Tưởng Niệm

Cấu hình ban đầu:

- Bán kính 4 unit, đứng trong vùng 2 giây để bắt đầu hồi.
- Hồi 5% HP tối đa và 5% Mana tối đa mỗi giây.
- Khi hồi đầy, nhận phước lành **+10% EXP từ hạ quái trong 120 giây**.
- Đứng lại chỉ làm mới thời gian; hiệu ứng không cộng dồn.
- Phước lành không tăng EXP nhiệm vụ.
- Không phát EXP trực tiếp theo thời gian đứng gần bia.
- Buff hết khi chết hoặc đóng game; không tạo lợi thế bằng cách chỉnh đồng hồ hệ thống.
- Dịch vụ sửa trang bị tiếp tục được xử lý tại nơi đã được thiết kế; mô tả trên Bia Tưởng Niệm phải khớp hành vi cuối cùng.

HUD có icon và thời gian hiệu lực. Hồi phục không kích hoạt lại nhiệm vụ hoặc âm thanh mỗi frame.

## 8. Input, Settings và âm thanh

### 8.1. Input mặc định

Giữ bộ điều khiển hiện tại để giảm thay đổi thói quen:

| Action | Mặc định |
|---|---|
| Di chuyển | WASD và phím mũi tên |
| Đánh thường / chiêu vũ khí | Chuột trái / chuột phải |
| Tương tác | F |
| Kỹ năng | Q / E / R / T |
| Vật phẩm nhanh | 1 / 2 / 3 / 4 |
| Chạy / né / nhảy | Ctrl / Shift / Space |
| Đổi vũ khí | X; con lăn là binding phụ |
| Túi / nhân vật / bản đồ | B / Tab / N |
| Đóng cửa sổ, hủy chọn | Escape |

### 8.2. Rebind và chống trùng

- Cho đổi từng hướng của tổ hợp di chuyển và các nút gameplay.
- Chỉ nhận nút bàn phím/chuột phù hợp; không nhận chuyển động con trỏ.
- Escape dùng để hủy quá trình gán và là phím UI dự phòng.
- Phím trùng trong các action có thể hoạt động cùng lúc sẽ bị từ chối, hiển thị action đang dùng.
- UI và Gameplay được đánh giá theo ngữ cảnh; không báo trùng sai giữa hai map loại trừ nhau.
- Trong lúc gán, khóa gameplay; nút vừa gán không kích hoạt hành động ngay khi đóng hộp thoại.
- Có Reset từng action và Reset toàn bộ.
- Lưu bằng override JSON của Input System; lỗi đọc khôi phục mặc định và thông báo.
- HUD, tooltip, tương tác và hướng dẫn cập nhật ngay sau rebind.
- EventSystem dùng Input System UI module thống nhất, tránh xử lý nút hai lần.

### 8.3. Settings

Canvas có ba tab:

- **Âm thanh:** Master, Music, SFX, UI và mute khi mất focus.
- **Hiển thị:** độ phân giải, fullscreen/windowed, VSync và mức hiệu ứng.
- **Điều khiển:** danh sách action, binding, đổi phím, reset.

Đổi độ phân giải có hộp xác nhận 15 giây; quá hạn tự quay về thiết lập trước.

### 8.4. Audio

- Mixer chia Music, SFX và UI dưới Master.
- Nhạc riêng cho Hub, mỗi mùa, Hầm Mộ và boss.
- Chuyển nhạc crossfade khoảng 1,5 giây, chống đổi liên tục tại ranh giới.
- Cue cho đánh thường, skill, trúng đòn, chết, nhặt đồ, dịch vụ, NPC và nút UI.
- Thay cue tổng hợp bằng clip đã duyệt theo từng nhóm.
- Giới hạn số tiếng đồng thời và dùng AudioSource tái sử dụng.
- Mở menu, chết, retry và đổi scene không làm âm lượng hoặc nhạc bị nhân đôi.

## 9. UI, asset và kiểm thử bàn giao

### 9.1. UI chỉnh bằng Editor

- Bake minimap, tooltip, nhãn phụ của thanh skill, Settings và hộp thoại vào Canvas/Prefab.
- Dùng serialized references cho phần ổn định, giảm tìm object bằng chuỗi tên.
- Không ghi đè font, kích thước hoặc vị trí người dùng đã chỉnh ở mỗi lần mở popup.
- Danh sách động dùng mẫu dòng/ô Prefab; số lượng ô do dữ liệu quyết định.
- Tách phần hiển thị của popup lớn thành các controller nhỏ theo dịch vụ khi chỉnh tới chức năng đó, tránh viết lại toàn bộ cùng lúc.

Các trạng thái phải hiển thị rõ:

- Chưa học, thiếu cấp, thiếu nguyên liệu, túi đầy.
- Sai vũ khí, thiếu Mana/Stamina và cooldown.
- Đồ hỏng, đang mặc, đã sở hữu và cấp cường hóa.
- Đang lưu, lưu thất bại, nhiệm vụ nhận thưởng được.
- Binding mới và chuột/bàn phím đang dùng.

Kiểm tra bố cục ở 1280×720, 1920×1080, 2560×1440 và màn hình rộng; tiếng Việt không thiếu glyph hoặc bị cắt chữ.

### 9.2. Danh mục asset cần cung cấp

| Nhóm | Nội dung cần chuẩn bị |
|---|---|
| Quái | 20 thiết kế; idle/move/attack/hurt/death; special cho tám quái lớn/tinh anh |
| VFX | Báo đòn và special phù hợp bốn mùa, hiệu ứng aura/linh hồn |
| NPC | Linh Nữ, Đốm Hồn, portrait và hiệu ứng xuất hiện |
| Vật phẩm | Tám icon nguyên liệu riêng và tám icon phụ kiện mới |
| UI | Hội thoại, Settings/rebind, trạng thái lỗi/khóa công thức, marker minimap |
| Audio | Nhạc các vùng, Hầm Mộ/boss và bộ cue chiến đấu/UI/dịch vụ |
| Intro | Minh họa, animation và âm thanh riêng; chuẩn bị sau cùng |

Mỗi asset cần thống nhất hướng nhìn, PPU, kích thước tham chiếu, pivot, số frame, FPS và license. Asset hiện có chỉ được coi là đã đáp ứng sau khi kiểm tra thực tế.

### 9.3. Kiểm thử theo hệ thống

**Dữ liệu và logic**

- ID không trùng, reference không thiếu, mọi item/drop/recipe/quest liên kết hợp lệ.
- Tổng xác suất và khoảng số lượng loot hợp lệ.
- Phần thưởng, chết, claim và pickup không thực hiện hai lần.
- Công thức thất bại không trừ tiền hoặc nguyên liệu.
- Không còn điều kiện khóa bốn mùa hoặc vòng phụ thuộc nhiệm vụ.

**Save và chuyển scene**

- Save v1 thiếu trường mới vẫn tải được.
- Save mới → Hub → Hầm Mộ → Hub → đóng/mở ứng dụng giữ đúng tiến độ.
- Save lỗi không báo thành công giả.
- Khám phá, nhiệm vụ, kỹ năng, độ bền và hướng dẫn không reset ngoài ý muốn.

**Input/UI/Audio**

- Rebind toàn bộ action và các phím di chuyển; thử phím trùng, hủy, reset, tệp lỗi.
- Mở popup không đánh hoặc dùng vật phẩm phía sau.
- Gán phím mới cập nhật mọi nơi.
- Âm lượng giữ qua scene và khởi động lại; không trùng nhạc hoặc AudioListener.

**Gameplay**

- Hoàn thành Hầm Mộ bằng kiếm và cung trong các lượt chơi thật.
- Hoàn thành bốn tuyến farm/chế tạo theo thứ tự tùy ý.
- Đọc được báo đòn trong ánh sáng ngày/tối.
- Đi qua bốn lối ra, các cầu và tiếp cận đủ bia, camp, loot.
- Túi đầy, quái chết cạnh vật chắn, chết khi đang nhặt đồ và mở menu giữa đòn.

**Hiệu năng**

- Đo phiên Windows 30 phút trên cấu hình máy được ghi rõ.
- Kiểm tra bộ nhớ sau nhiều vòng đi vùng và chuyển scene.
- Theo dõi giới hạn quái/đạn/AudioSource và số lần cấp phát.
- Mục tiêu ban đầu 60 FPS ở 1080p; kết luận phải kèm cấu hình máy và số đo P95.

### 9.4. Điều kiện bàn giao

- Không có lỗi chặn hoàn thành vòng chơi.
- Build Windows mới thành công; cảnh báo còn lại được giải thích.
- Tất cả chức năng trong phạm vi có kiểm thử và bằng chứng mới.
- Có nghiệm thu điều khiển thật, không chỉ báo cáo bot hoặc fixture.
- Có ảnh UI, minimap, scene và video/lượt ghi nhận gameplay cần thiết.
- Người chỉnh nội dung có thể thay Canvas, Prefab, Tile Palette và thông số dữ liệu mà không sửa code.

## 10. Intro và bộ tài liệu cuối

Intro chỉ triển khai sau khi giai đoạn 6 đạt:

- Dẫn nhập ngắn → trận mở đầu bằng cơ chế chiến đấu thật → chuyển tới Hub.
- Có Skip ngay từ lần đầu và xem lại từ menu.
- Chỉ tự phát với nhân vật mới.
- Không cấp lại đồ hoặc thưởng khi xem lại.
- Dùng asset intro riêng; thiếu asset không chặn bản game chính.

Bộ tài liệu kế hoạch được tổ chức theo đúng `note.md`:

| Tài liệu trong `Docs/Plan/` | Nội dung |
|---|---|
| `00_Master_Roadmap.md` | Hiện trạng, phạm vi, kiến trúc, phụ thuộc và cổng nghiệm thu từng giai đoạn |
| `01_Progression_Regions_Minimap.md` | Màn 1, bốn mùa tự do, save và minimap chung |
| `02_Enemies_Loot_Equipment.md` | 20 quái, moveset, kích thước, loot, trang bị và công thức |
| `03_NPC_Dialogue_Quests.md` | Linh Nữ, Đốm Hồn, aura và nhiệm vụ từng mùa |
| `04_InputSystem_Settings_Audio.md` | Actions, rebind, Settings, lưu cấu hình và AudioMixer |
| `05_UI_HUD_Inventory_Intro.md` | Canvas/Prefab, luồng UI, inventory, nhãn phím và intro |
| `06_Audit_Sync_Checklist.md` | Asset còn thiếu, reference, giao dịch, save và kiểm thử xuyên hệ thống |

Mỗi tài liệu phải có bảng **thành phần hiện có bị ảnh hưởng, thành phần mới, luồng dữ liệu, task theo phụ thuộc và tiêu chí nghiệm thu**. Các lựa chọn mặc định ở trên là cơ sở triển khai; mọi thay đổi phạm vi hoặc công thức sau playtest phải cập nhật vào tài liệu tương ứng.
