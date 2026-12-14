# Quái, loot và trang bị

| Hiện có bị ảnh hưởng | Thành phần mới dự kiến | Luồng dữ liệu |
|---|---|---|
| OutdoorWorld, camp/profile hiện có | LootTableDefinition và 20 profile quái | Profile → AI → chết một lần → EXP/vàng + roll từng mục loot |
| ItemDatabase, nguồn Excel, CraftingRecipeCatalog | Trang bị/công thức mùa qua cùng importer | Excel → asset → inventory/crafting → quest event |
| Art/DungeonMerchantSeasons | Animation/Animator/VFX đã import và nối profile | Manifest → slicer → clip/controller → prefab |

Audit gói đã cung cấp: 20 quái, 86 sheet, dữ liệu PPU/pivot/frame/FPS ghi trong `Artifacts/PlanAudit/source-audit.json`. Kích thước PNG và giới hạn frame được kiểm tra từ file thật. Chưa xác nhận hitbox hoặc khả năng đọc báo đòn trong gameplay.

**Tương thích save:** I142–I149 đã tồn tại trong catalog hiện tại, trong khi tên/nghĩa đề xuất của gói mới khác. Giữ ID và nghĩa cũ; dùng gói mới làm nguồn mỹ thuật. Nếu thêm nguyên liệu khác nghĩa, cấp ID mới trong nguồn Excel và ánh xạ drop qua cấu hình, không ghi đè tám ID này. Chưa nhập dữ liệu gói vào catalog đang phát hành.

Task theo phụ thuộc: gate nền tảng → chốt mapping/nguồn Excel → import mỹ thuật → loot cấu hình → hoàn thiện năm quái Xuân và tuyến chế tạo Xuân → playtest/lưu tải → nhân rộng ba mùa.

Nghiệm thu: reference item hợp lệ, mỗi drop có chance 0..1 và lượng dương; các mục độc lập không yêu cầu tổng chance bằng 1; quái chết/pickup không nhân thưởng; craft thất bại không trừ tài nguyên; kiểm tra kích thước, pivot, hitbox và special có báo đòn ít nhất 0,8 giây theo plan.
