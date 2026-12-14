# NPC, hướng dẫn và nhiệm vụ

| Hiện có bị ảnh hưởng | Thành phần mới dự kiến | Luồng dữ liệu |
|---|---|---|
| SteleInteractable, SteleInteractionController | SpiritStoneDialogue, asset dialogue | Tương tác → điều kiện sự kiện → hội thoại |
| PlayerQuestLog, QuestDefinitions, save v1 | Quest chế tạo từng mùa, trường guide đã xem | Sự kiện inventory/craft → quest hiện tại → claim → save |
| Bia Tưởng Niệm, PlayerStats/Health | MemorialAura, buff HUD | Ở gần đủ thời gian → hồi → buff EXP khi hạ quái |

Task theo phụ thuộc: Input → tuyến Xuân độc lập → dialogue Xuân → guide có hàng đợi/lưu mốc → aura → playtest toàn vòng Xuân → nhân rộng.

Giữ ID quest hiện tại và một hệ nhiệm vụ duy nhất. Bốn bounty hiện còn phụ thuộc khám phá cả bốn mùa; cần tách ở giai đoạn 2.

Aura mặc định: bán kính 4, chờ 2 giây; hồi 5% HP/Mana tối đa mỗi giây; khi đầy cho +10% EXP hạ quái trong 120 giây, chỉ làm mới thời gian. Không tăng EXP quest; chết/đóng game mất buff. Mô tả sửa đồ phải khớp hành vi dịch vụ thực tế.

Nghiệm thu: không trùng hướng dẫn, không cộng thưởng từ lớp UI; save v1 thiếu trường mới tải được; nhận thưởng một lần; đứng gần bia không phát cue mỗi frame; các mùa đi theo thứ tự tùy ý.
