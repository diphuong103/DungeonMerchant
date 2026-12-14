# Tiến trình, vùng và minimap

| Hiện có bị ảnh hưởng | Thành phần mới dự kiến | Luồng dữ liệu |
|---|---|---|
| CryptLevelController, CryptPickup, PlayerSaveAgent | Trạng thái lưu thất bại/thử lại | Boss chết → lưu nhân vật thành công → công bố clear → cổng Hub |
| SeasonalMinimap, SeasonalDiscoveryProgress | MapDefinition, prefab minimap chung và provider marker Crypt | Trạng thái vùng/lượt chơi → marker → Canvas |
| QuestDefinitions | Điều kiện bounty từng vùng độc lập | Khám phá một vùng → tuyến nhiệm vụ vùng đó |

Task theo phụ thuộc:

1. Gate Input/Settings đạt; giữ quyền vào bốn mùa ngay từ đầu.
2. Kiểm thử lưu thất bại, retry, phần thưởng không nhận hai lần, chuyển Hub–Crypt.
3. Gỡ phụ thuộc `side_four_seasons` của bốn bounty mà không đổi ID quest.
4. Bake nền Crypt; dựng minimap Canvas/Prefab; cấu hình marker Ấn/đài nghỉ/cổng theo lượt.
5. Kiểm tra góc bounds, cầu, cửa và độ phân giải.

Đã đổi phím N và nhãn minimap sang binding. Minimap vẫn tạo Canvas lúc chạy; chưa đạt tiêu chí UI chỉnh bằng Editor. Chưa sửa điều kiện bounty vì giai đoạn nền tảng chưa nghiệm thu.

Nghiệm thu: vòng Hub → Crypt → clear/lưu → Hub → mở lại ứng dụng giữ tiến độ; save v1 tải được; các mùa luôn mở; marker đúng vị trí và trạng thái.
