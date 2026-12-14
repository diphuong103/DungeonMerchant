# Tiến độ triển khai

Nguồn phạm vi: [PLAN.md](../../PLAN.md). Cập nhật 14/12/2026.

| Giai đoạn | Trạng thái | Bằng chứng / bước tiếp theo |
|---|---|---|
| 0 — Audit | Đã audit nguồn và kiểm tra Editor; còn reference cũ ở Hub/backup/mẫu | 468 prefab không missing script; catalog 77 item, 28 recipe, 21 quest; bộ mùa 20 quái, 86 sheet; xem `Artifacts/PlanAudit/` |
| 1 — Nền tảng | Đã triển khai và kiểm thử tự động | Input/rebind, prefab Settings ở Hub/Crypt, Mixer/catalog/7 BGM, cấu hình riêng; test Play Mode và chuyển scene đạt |
| 2 — Hub/Hầm Mộ | Chưa bắt đầu | Chỉ chuyển sang khi gate giai đoạn 1 đạt |
| 3–4 — Bốn mùa | Chưa bắt đầu | Có 20 thiết kế quái/86 sheet; phải đối chiếu 8 ID nguyên liệu cũ |
| 5–6 — UI/Windows QA | Chưa bắt đầu | Cần playtest thật, build mới và kiểm tra process mới |
| 7 — Intro | Hoãn đến sau giai đoạn 6 | Không chặn bản game chính |

| Thành phần hiện có bị ảnh hưởng | Thành phần mới | Luồng dữ liệu |
|---|---|---|
| Controller, HUD, tương tác, minimap | `GameInputService`, `Resources/GameInput.inputactions` | Action → service → gameplay/UI; override JSON → file riêng |
| Settings ở hai scene build, âm thanh Hầm Mộ | `GameSettingsService`, `GameSettingsPanel`, `AudioService`, `AudioCatalog`, Mixer và prefab | Canvas có sẵn → thiết lập riêng; scene/vùng → crossfade; cue → pool/mixer |
| Scene/prefab và catalog hiện có | Công cụ `Tools/Plan/audit.py` | Nguồn → audit JSON/Markdown; không sửa asset |
| Compiler response file Unity | `Tools/Plan/compile_check.py` | Compiler Unity → DLL kiểm tra trong Artifacts; không thay DLL đang chạy |

Task tiếp theo theo phụ thuộc: hoàn thiện thắng/thua/lỗi lưu Hub–Hầm Mộ, bounty độc lập và minimap chung → vòng mùa Xuân → ba mùa còn lại → QA. SFX thay thế, kiểm tra giao diện đa độ phân giải và nghiệm thu điều khiển thật vẫn thuộc các mốc tiếp theo; test fixture không thay thế playtest người thật.

Tiêu chí nghiệm thu và phần việc còn thiếu nằm trong sáu tài liệu còn lại. Quyền UnityMCP đã được người dùng bật và kiểm tra hoạt động; không còn bị chặn. Xem `Artifacts/PlanAudit/IMPLEMENTATION.md` để biết chính xác thay đổi và bằng chứng.
