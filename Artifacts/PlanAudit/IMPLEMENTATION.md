# Mốc nền tảng — 14/12/2026

Đã triển khai phần nền tảng giai đoạn 1 theo PLAN.md. Chưa hoàn thành toàn bộ roadmap.

- Input Actions Gameplay/UI, runtime clone và backend rebind; chuyển keyboard/mouse của luồng gameplay chính sang service.
- Giữ Escape dự phòng; từ chối nút trùng và pointer motion; đổi từng hướng di chuyển; reset và rollback khi ghi lỗi. Ghi override riêng, giữ nguyên save v1.
- Settings Canvas/Prefab ba tab, 30 dòng binding; gắn vào Gameplay và Level01_Crypt. Các control dùng serialized references, chỉnh trực tiếp trong prefab.
- Settings lưu riêng; preview màn hình cần xác nhận 15 giây, tự hoàn tác cả khi pause; rung màn hình, VSync và mức ánh sáng hiệu ứng đã nối.
- AudioMixer Master/Music/SFX/UI, catalog 7 BGM đã cung cấp; dịch vụ persistent có hai music sources/crossfade 1,5 giây, debounce vùng và pool 12 SFX sources.
- CryptSound đi qua pool/mixer, không phát ambience riêng. SFX thật chưa được cung cấp; slot clip trong catalog còn trống, cue Hầm Mộ cũ vẫn làm fallback.
- Import asset mùa: 86 sheet, 142 AnimationClip, 28 Animator Controller. Chưa tích hợp AI/loot/trang bị mới; I142–I149 giữ nghĩa hiện có.

Bằng chứng:

| Kiểm tra | Kết quả | File |
|---|---|---|
| Runtime compiler đi kèm Unity | Đạt; 3 cảnh báo Physics2D obsolete có sẵn | `compile-result.json` |
| Edit Mode input/settings/catalog/prefab | Đạt | `foundation-validation.json` |
| Play Mode với keyboard giả lập + UI thật | 23 kiểm tra đạt | `foundation-playmode.json` |
| Khởi động từ Hub, vòng Hub–Crypt–Hub | 15 kiểm tra đạt | `foundation-scenes-Gameplay.json` |
| Khởi động trực tiếp từ Crypt rồi kiểm tra vòng scene | 16 kiểm tra đạt | `foundation-scenes-Level01_Crypt.json` |
| Profile/PlayerPrefs | Dùng file riêng ở Temp; đã khôi phục prefs và xóa cờ test | Các fixture + kiểm tra sau dừng Play |
| Console | 0 lỗi sau các lượt Play | UnityMCP read_console |
| Kiểm tra prefab và hai scene build qua Unity | 468 prefab không missing script; mỗi scene có 1 Settings view, 1 InputSystem UI module, không module legacy | `editor-audit.json` |

Ảnh `settings-hub-ui.png`, `settings-controls-ui.png` chụp UI overlay thật trong Game View 898×418. Đây chưa phải nghiệm thu 720p/1080p/1440p. Ảnh lấy trực tiếp từ camera không bao gồm overlay, không dùng làm bằng chứng bố cục Settings.

Audit nguồn ghi nhận các reference lịch sử ở backup/sample; bốn object preview hiệu ứng và sprite `forge` trong Hub có reference null đã có từ trước. Không dùng chúng làm gameplay mới. Cần rà nghệ thuật/cleanup ở giai đoạn UI/QA, không coi 0 missing script là mọi reference đều hợp lệ.

Lần audit nguồn cuối còn 70 cặp GUID/file không resolve (nhiều bản backup lặp cùng GUID), trong đó 6 GUID nằm trong Gameplay. Những reference này đã có trước khi triển khai; audit vẫn trả mã 1 để không che lỗi còn tồn tại. Kiểm tra logic Input/Settings/Audio là các báo cáo độc lập đã đạt.

Khi audit bằng cách mở scene preview cùng lúc với Hub, URP ghi bốn thông báo trùng global light cho các layer. Các preview đã đóng; đây là log của thao tác audit additive, không xuất hiện trong hai lượt kiểm thử Play Mode chuyển scene tuần tự. Không xóa lịch sử Console để che các log này.

Công cụ authoring: `FoundationSetup.CreateMissingAssets()` chỉ tạo asset còn thiếu; không ghi đè prefab/catalog đã chỉnh. `InstallInBuildScenes()` gắn view vào panel Settings hiện có, giữ nội dung cũ dưới dạng inactive và thống nhất InputSystemUIInputModule. Test menu ở `Dungeon Merchant/Foundation/`.

Bước tiếp theo: giai đoạn 2 — xử lý thắng/thua và lỗi lưu Hầm Mộ, nhiệm vụ bounty từng mùa độc lập, minimap dùng chung bằng prefab. Windows build/process restart, SFX thật, playtest người thật và QA đa độ phân giải chưa được nghiệm thu.
