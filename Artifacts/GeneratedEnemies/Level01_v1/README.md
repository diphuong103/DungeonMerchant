# Level 1 — Sprite bổ sung bằng image generation

Ngày tạo: 05/12/2026. Công cụ tạo hình: **built-in image_gen**, không dùng CLI/API key riêng. Asset nguồn và các prefab hiện hữu được giữ nguyên.

Gói gồm **10 sprite sheet PNG RGBA + 10 JSON**, tổng **608 frame / 128 clip**. Quái thường/tinh anh chỉ có đánh thường; kỹ năng chỉ có ở Boss. Bốn miniboss đã đủ animation nguồn nên không tạo lại.

## File và định dạng cuối cùng

| File PNG (cùng tên JSON) | Sheet | Frame | Số frame | Nội dung |
|---|---|---|---|---|
| `bone_rat_four_direction_sheet_v1.png` | 1024×1536 | 128×128 | 96 | idle, walk, attack, hurt, death |
| `poison_toad_four_direction_sheet_v1.png` | 1024×1536 | 128×128 | 96 | Như Chuột; đánh thường bằng đạn đơn |
| `bat_mage_four_direction_sheet_v1.png` | 1024×1536 | 128×128 | 96 | Như Chuột; đạn thường, không có skill |
| `corpse_maggot_four_direction_sheet_v1.png` | 1024×1536 | 128×128 | 96 | Như Chuột; cắn cận chiến |
| `crow_archer_hurt_four_direction_sheet_v1.png` | 1024×1024 | 256×256 | 16 | hurt riêng, bốn hướng |
| `hellhound_hurt_four_direction_sheet_v1.png` | 1024×1024 | 256×256 | 16 | hurt riêng, đã tạo lại hướng trước/sau |
| `blood_spider_idle_four_direction_sheet_v1.png` | 1024×1024 | 256×256 | 16 | idle riêng, bốn hướng |
| `evil_eye_idle_four_direction_sheet_v1.png` | 1024×1024 | 256×256 | 16 | idle riêng, bốn hướng |
| `abyss_overlord_idle_hurt_four_direction_sheet_v1.png` | 1280×1280 | 160×160 | 64 | idle/hurt, 8 frame/hướng/state |
| `abyss_overlord_actions_four_direction_sheet_v1.png` | 1152×1728 | 144×144 | 96 | melee, ranged, chém đất, AoE, summon, death; 4 frame/hướng/state |

**PNG ở ngay thư mục này là bản đã đóng gói đúng lưới.** Các PNG gốc trong `Raw/` có kích thước/baseline không đều; không Grid Slice chúng. Bước đóng gói chỉ cắt và chép các vùng frame vào ô trong suốt, không resize, vẽ thêm hoặc thay palette. Raw được giữ nguyên để đối chiếu.

## Hướng dẫn dùng trong Unity

1. Review chuyển động bằng [index.html](index.html), mở bằng trình duyệt. Chọn sheet, state và hướng để xem; đường xanh là ground anchor. Trang này chạy offline và không cần tải thư viện ngoài.
2. Khi chọn dùng một sheet, copy **PNG và JSON cùng tên** vào thư mục art của quái đó. Chưa tự thay prefab/source đang có trong lượt tạo này.
3. Import PNG: Sprite (2D and UI), Multiple, Point, Compression None, mipmap off, max texture size4096, Alpha Is Transparency.
4. Slice **Grid By Cell Size đúng cột Frame của bảng trên**; không áp cùng một cell size cho cả gói.
5. Đặt Custom pivot theo `frames[].pivot` trong JSON. JSON dùng rect từ góc trên-trái, pivot chuẩn Unity từ góc dưới-trái. Đổi tọa độ rect sang Unity: `y = sheetHeight - frame.y - frame.h`.
6. Bind theo `frames[].filename` và `clips[].frame_indices`, không dựa vào thứ tự trả về của AssetDatabase. `ppu_proposed` là giá trị khởi điểm để cân kích thước, chưa nghiệm thu trong scene.
7. Dùng `clips[].fps` và `loop`; chỉ idle/walk loop. Mốc thả đạn/hit frame vẫn cần review nên `release_frame` để null.

## Thứ tự và FPS

Các hàng/cột đều bắt đầu từ0.

- Bốn sheet quái nhỏ: 8 cột ×12 hàng. Idle ở hàng0–1, walk2–3, attack4–5, hurt6–7. Trong mỗi cặp: hàng đầu gồm down4f ở cột0–3 và left4f ở cột4–7; hàng sau là right4f và up4f. Death ở hàng8–11 lần lượt down/left/right/up, mỗi hàng8f. FPS: idle6, walk8, attack10, hurt10, death8.
- Quạ/Sói/Nhện/Nhãn Ma: 4 cột ×4 hàng; hàng down/left/right/up, mỗi hàng4f. Hurt10 FPS; idle6 FPS.
- Boss idle/hurt: 8 cột ×8 hàng. Hàng0–3 idle down/left/right/up, 8f mỗi hàng; hàng4–7 hurt cùng thứ tự. Idle6 FPS, hurt16 FPS.
- Boss actions: 8 cột ×12 hàng, mỗi state hai hàng: melee0–1, ranged2–3, earthquake_slash4–5, aoe_cast6–7, summon8–9, death10–11. Trong từng cặp dùng bố cục down/left rồi right/up như trên, mỗi hướng4f. Attack/skill8 FPS, death6 FPS.

**Clip Boss mới có4 frame/hướng, khác bộ nguồn8 frame.** Không thay trực tiếp rồi giữ nguyên release frame/timing cũ.

## Mức kiểm tra và giới hạn

Đã kiểm tra định dạng PNG RGBA có alpha, số lượng608 frame, kích thước sheet chia hết cho cell size, rect nằm trong ảnh, khoảng đệm trong suốt, tên sprite không trùng và các clip ánh xạ đủ frame. Các vùng ảnh được chép nguyên pixel, không resampling. Xem [validation.json](validation.json).

**Chưa coi là asset đã nghiệm thu gameplay.** Tư thế/hướng nhìn, chuyển động liên tục, tính nhất quán silhouette, độ khớp với animation nguồn, foot pivot và hit timing vẫn cần review trong preview/Unity. Ground anchor được ước lượng từ ảnh, chưa phải socket do họa sĩ author. Các bản tạo có thể đổi chi tiết hoặc thể tích thân giữa frame; không được đánh dấu “đã hết thiếu animation” trước khi duyệt.

Prompt ban đầu: [generation-prompts.json](generation-prompts.json). Prompt thực tế cuối của từng ảnh, kể cả các lần sửa padding/hướng Sói: [generation-results.json](generation-results.json). Công cụ đóng gói và tạo metadata: [build_sprite_metadata.py](build_sprite_metadata.py).
