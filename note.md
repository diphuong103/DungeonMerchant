/plan

## VAI TRÒ & MỤC TIÊU
Bạn là Senior Unity 2D Game Developer & Technical Designer đang làm việc trực tiếp trên project Unity 2D hiện tại thông qua **UnityMCP**.

Hãy đọc kỹ toàn bộ yêu cầu bên dưới, sau đó **review lại toàn bộ project hiện tại** (Scripts, Scenes, Prefabs, ScriptableObjects, Input Actions, UI Canvas, Audio, Build Settings...) bằng UnityMCP để:
1. Xác định rõ những gì project đã có, những gì còn thiếu, và những gì cần chỉnh sửa/refactor để hoàn thiện game.
2. Đề xuất các ý tưởng bổ sung hợp lý (khi được yêu cầu) và tổng hợp thành một kiến trúc thống nhất, **tuyệt đối không gây xung đột hoặc bất đồng logic** giữa các hệ thống.
3. Sắp xếp toàn bộ task theo **đúng thứ tự triển khai và phụ thuộc (dependency order)**.
4. Kiểm tra, rà soát toàn bộ lỗ hổng về luồng logic (logic flow), liên kết dữ liệu (references/links), và giao diện (UI/UX) để đồng bộ hóa toàn bộ game.

> **Lưu ý quan trọng:** Ở bước này CHỈ lập kế hoạch chi tiết và xuất ra các file `.md` (KHÔNG chỉnh sửa code hay scene Unity khi chưa được xác nhận).

---

## YÊU CẦU TÍNH NĂNG & NỘI DUNG CẦN HOÀN THIỆN

### 1. Tiến trình Màn chơi & Mở khóa Vùng đất (Progression & World)
- **Logic Màn 1:** Thiết kế và chốt rõ điều kiện hoàn thành để qua Màn 1 (kèm luồng chuyển cảnh/trạng thái sau khi qua màn).
- **Mở khóa từng vùng đất:** Xây dựng logic mở khóa tuần tự 4 vùng đất mới (điều kiện mở khóa, trạng thái khóa/mở trên map, lưu trạng thái mở khóa).
- **Mini-map đồng bộ:** Thêm hệ thống Mini-map đồng bộ thời gian thực với vị trí người chơi đang di chuyển, áp dụng cho cả **Map Trang chủ (Hub)** và **Map Màn chơi 1** (và sẵn sàng mở rộng cho các vùng đất mới).

### 3. Quái vật, Vật phẩm rớt & Mở rộng Trang bị (Combat, Loot & Equipment)
- **Quái vật & Drop Table theo vùng đất:** Thêm quái mới cho từng vùng đất và quy định bảng vật phẩm rớt (loot/drop table) gắn riêng với từng vùng đất để tạo động lực khám phá.
  - **Yêu cầu bắt buộc trước khi triển khai (ghi rõ trong file plan):** Liệt kê chi tiết danh sách quái mới cho từng vùng đất (mỗi vùng **4–5 loại quái**), bao gồm:
    - Mô tả đặc điểm & tạo hình/vai trò của từng loại quái.
    - **Phân cấp kích thước tùy chỉnh** (ví dụ: Nhỏ, Vừa, Lớn/Tinh anh) tương ứng với độ khó.
    - **Bộ kỹ năng (Moveset):** Quái nhỏ/vừa dùng đòn đánh thường; **quái kích thước lớn bắt buộc có thêm kỹ năng đặc biệt (Special Skill)** ngoài đòn đánh thường.
    - **Bảng vật phẩm rơi (Drop Table):** Quy định rõ vật phẩm/nguyên liệu rơi ra và tỉ lệ rơi dự kiến của từng loại quái.
- **Đề xuất mở rộng hệ thống Trang bị:** Dựa trên các vật phẩm/nguyên liệu đặc trưng rớt ra từ quái ở 4 vùng đất mới, đề xuất ý tưởng mở rộng trang bị (chỉ số, hiệu ứng đặc trưng, cấp bậc, công thức chế tạo) sao cho cân bằng và ăn khớp hoàn toàn với hệ thống Equipment/Inventory hiện tại.

### 2. Hệ thống NPC, Hội thoại & Tuyến nhiệm vụ (NPCs, Dialogue & Quest Routing)
- **NPC tương tác (Linh hồn nữ chỉnh binh ở bia tượng trưng cho hệ thống của thế giới này):** Thêm hệ thống tương tác và hội thoại với các NPC dạng Đá tương tác linh hồn (Spirit Stones).
- **NPC Hướng dẫn / Dẫn chuyện tự động (Non-interactive Guide):** Đề xuất thiết kế 1 NPC không cần bấm nút tương tác mà tự động xuất hiện (auto-trigger theo mốc sự kiện/vùng đất/tính năng mới) để hướng dẫn người chơi và dẫn dắt cốt truyện.
- **Nhiệm vụ Chế tạo gắn với Farm quái:** Thiết kế tuyến nhiệm vụ chế tạo (Crafting Quests) bắt buộc người chơi phải di chuyển đến các vùng đất tương ứng để farm quái lấy nguyên liệu đặc trưng.
- ** bia tưởng niệm khi ở trong khu vực gần sẽ được hồi hp, mana, tăng kn,.. cho người chơi.

### 4. Hệ thống Input & Màn hình Setting (Input System & Settings)
- **Unity Input System:** Rà soát và chuẩn hóa hệ thống Input.
- **Hoàn thiện Setting:** Ngoài các chức năng cơ bản (âm thanh, hiển thị/đồ họa, v.v.), bổ sung tính năng cho phép người chơi **tự tùy chỉnh phím (Key Rebinding)** cho các nút điều khiển và nút sử dụng vật phẩm.
- **Ràng buộc chống trùng phím:** Bắt buộc có logic kiểm tra và ngăn chặn trùng phím (validation/cảnh báo hoặc tự động hoán đổi) giữa các hành động, kèm nút Reset về mặc định và lưu cấu hình (Save/Load).

### 5. Giao diện (UI/UX) & Âm thanh (Audio)
- **Cập nhật UI:** Thiết kế/cập nhật lại giao diện HUD nút bấm và các túi đồ (Inventory, Quick-slots, Equipment UI) cho đồng bộ visual và ăn khớp với phím tắt đã rebind.
- **Âm thanh (SFX & Music):** Bổ sung hệ thống quản lý âm thanh (BGM theo từng map/vùng đất, SFX cho chiến đấu, tương tác NPC, UI, nhặt đồ, chế tạo...) kết nối trực tiếp với thanh chỉnh âm lượng trong Setting.

### 6. Mở màn Game (Stretch Goal — Ưu tiên sau cùng)
- **Intro vào game:** Chuỗi dẫn nhập đầu game kết hợp phân đoạn đánh bại quái mở đầu (xếp vào giai đoạn cuối, triển khai nếu còn thời gian).

### 7. Rà soát lỗ hổng & Đồng bộ toàn bộ Game (Audit & Sync)
- Tự động phát hiện và liệt kê các phần còn thiếu để game đạt trạng thái hoàn chỉnh (Save/Load data, Scene transitions, Missing References trên Prefab/Scene, Edge cases...).
- Kiểm tra toàn bộ liên kết giữa: **Vùng đất ↔ Quái ↔ Drop Table ↔ Nhiệm vụ chế tạo ↔ Trang bị ↔ NPC dẫn chuyện ↔ Mini-map ↔ UI/Input ↔ Audio**.

---

## YÊU CẦU ĐẦU RA (CẤU TRÚC FILE `.md`)
Tạo thư mục `Docs/Plan/` (hoặc thư mục docs tương ứng của project) và ghi chi tiết từng phần vào các file `.md` tách biệt như sau:

1. `00_Master_Roadmap.md` — Kết quả review project hiện tại, kiến trúc tổng thể (tránh xung đột), và **thứ tự triển khai chi tiết từng phase/task**.
2. `01_Progression_Regions_Minimap.md` — Logic qua Màn 1, hệ thống mở khóa 4 vùng đất, thiết kế Mini-map (Hub & Màn 1).
3. `02_Enemies_Loot_Equipment.md` — Danh sách quái, Drop Table theo vùng đất, và đề xuất mở rộng hệ thống trang bị.
4. `03_NPC_Dialogue_Quests.md` — Hệ thống Đá linh hồn, đề xuất NPC hướng dẫn tự động, và tuyến nhiệm vụ chế tạo gắn với farm quái.
5. `04_InputSystem_Settings_Audio.md` — Thiết kế Input System, rebind phím + logic chống trùng, màn hình Setting, và kiến trúc SFX/Music.
6. `05_UI_HUD_Inventory_Intro.md` — Kế hoạch update HUD, túi đồ, đồng bộ icon/keybind hiển thị, và thiết kế Intro (stretch goal).
7. `06_Audit_Sync_Checklist.md` — Danh sách lỗ hổng logic, missing links, xung đột tiềm ẩn cần xử lý và checklist kiểm thử đồng bộ toàn game trước khi chốt.

Trong mỗi file `.md`, hãy chỉ rõ: **File/Script/Prefab/Scene nào hiện có sẽ bị ảnh hưởng**, **Script/Asset nào cần tạo mới**, **Data flow / Architecture**, và **Acceptance Criteria** để dễ kiểm tra khi bắt đầu code.

> **QUY TẮC TRIỂN KHAI (BẮT BUỘC):**
> Sau khi hoàn thành toàn bộ các file `.md` kế hoạch, **TUYỆT ĐỐI DỪNG LẠI** và không tự ý chỉnh sửa code, prefab hay scene trong Unity. Chỉ bắt đầu thực hiện triển khai khi:
> 1. Tôi đã cung cấp đầy đủ các asset còn thiếu cho các phần trên.
> 2. Hai bên đã rà soát, đối chiếu (check qua lại) để chốt thống nhất toàn bộ kế hoạch và asset.
> 3. Tôi chính thức gửi yêu cầu bắt đầu thực hiện.