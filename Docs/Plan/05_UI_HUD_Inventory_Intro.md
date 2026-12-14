# UI, HUD, inventory và intro

| Hiện có bị ảnh hưởng | Thành phần mới dự kiến | Luồng dữ liệu |
|---|---|---|
| Hub Canvas, skillbar/quickbar, tooltip, SeasonalMinimap | Prefab Settings/minimap/dialogue, mẫu dòng động | Dữ liệu/sự kiện binding → controller → serialized view |
| Inventory/craft/forge UI | Controller nhỏ theo dịch vụ khi chỉnh tới | Kết quả giao dịch → trạng thái đủ/thiếu/đầy/hỏng/lưu lỗi |
| Scene khởi động/save | Intro sau giai đoạn 6 | Nhân vật mới → intro có skip → Hub; replay không cấp thưởng |

Đã nối nhãn skill và tooltip quick item với binding; subscribe thay đổi binding cho các HUD đã chỉnh. Settings đã có prefab thật với serialized references và được gắn vào Hub/Crypt. Dùng khung panel từ gói mùa, nền tối để chữ có tương phản. Minimap/tooltip và một số nhãn phụ vẫn còn tạo lúc chạy, chưa bake ở mốc này.

Task theo phụ thuộc: backend Input → prefab Settings và EventSystem thống nhất → bake minimap/tooltip/nhãn phụ → rà reference/style → kiểm tra đa độ phân giải và tiếng Việt → intro khi QA đạt.

Nghiệm thu: sửa bố cục trong Editor và giữ qua mở/đóng popup; danh sách dùng prefab mẫu; trạng thái học/cấp/nguyên liệu/túi/Mana/Stamina/cooldown/sai vũ khí/lưu lỗi rõ ràng; 720p/1080p/1440p/màn rộng không cắt chữ, thiếu glyph. Intro có skip ngay lần đầu, replay không thay save hoặc phát thưởng.
