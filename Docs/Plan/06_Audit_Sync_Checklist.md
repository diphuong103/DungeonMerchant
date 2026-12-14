# Audit và kiểm thử tích hợp

| Hiện có bị ảnh hưởng | Thành phần mới | Luồng dữ liệu |
|---|---|---|
| 467 prefab/20 scene trong Assets/Game, catalog | `Tools/Plan/audit.py` và báo cáo PlanAudit | Metadata/serialized text/JSON/PNG → lỗi và danh mục |
| Runtime sources và Unity response file | `Tools/Plan/compile_check.py` | Compiler đi kèm Editor → DLL kiểm tra trong Artifacts |
| Gói mùa và 7 BGM người dùng thêm | Danh sách mapping/nguồn cần đối chiếu | Asset nguồn → xác minh → import có kiểm soát |

Phạm vi audit hiện tại là **nguồn trên đĩa**. Kiểm tra GUID, script null, ID item/quest, reference recipe/quest/drop, vòng prerequisite, số lượng/xác suất, kích thước sheet/frame. Không kiểm tra được local fileID, reference bắt buộc theo từng component, tính đúng của prefab loaded, hitbox/animation runtime hoặc giấy phép.

Kết quả ban đầu: không thấy ID item/quest trùng hay recipe/drop tham chiếu item thiếu; có GUID sprite/Animator không resolve ở scene Hub và các backup/sample, xem báo cáo JSON theo `unresolvedReferences.inBuild`. Không tự thay reference chưa rõ nguồn bằng asset gần giống. Build Settings chỉ chứa Gameplay và Level01_Crypt; backup/sample không nằm trong build.

Task theo phụ thuộc:

1. Xác minh reference Hub bằng Unity Inspector/AssetDatabase, sửa khi xác định đúng nguồn.
2. Import bộ mùa, kiểm tra clip/Animator và lập mapping I142–I149 giữ tương thích save.
3. Chạy input/rebind/context test trên profile riêng sau import/compile.
4. Chạy save lỗi, craft/pickup/claim không trùng và vòng Hub–Crypt.
5. Playtest kiếm/cung và bốn mùa theo thứ tự tự do; đo Windows 30 phút với cấu hình máy và P95.
6. Build từ ổ D, chạy process mới; ghi ảnh/video và trạng thái từng gate.

Chạy lại từ root: `python Tools/Plan/audit.py`, `python Tools/Plan/compile_check.py`. Máy hiện tại cần dùng Python thật tại `C:/Users/dinhphuong/AppData/Local/Programs/Python/Python312/python.exe` vì alias `python` không chạy được. Audit trả mã khác 0 khi còn lỗi; đó là kết quả cần xử lý, không phải nghiệm thu đạt.

Các chỉnh sửa có sẵn trước lượt làm này: PLAN.md, thư mục DungeonMerchantSeasons, 7 BGM và meta. Đã import bộ mùa (142 clip, 28 controller), dùng khung UI và 7 BGM; giữ nguyên ID/nguồn dữ liệu vật phẩm đang phát hành. Quyền UnityMCP đã hoạt động sau khi người dùng bật. Edit Mode, fixture Play Mode và hai smoke test scene đạt; bằng chứng trong `Artifacts/PlanAudit/`. Chưa có build Windows mới hoặc playtest người thật. Font fallback TMP được bổ sung glyph khi render giao diện tiếng Việt.
