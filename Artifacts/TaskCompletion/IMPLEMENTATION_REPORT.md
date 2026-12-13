# Báo cáo triển khai Tasks_Not_Done — 13/12/2026

Đã triển khai vòng gameplay Hub và bốn mùa. Bảy tài liệu nguồn có phần cập nhật ở đầu; nội dung thiết kế cũ bên dưới được giữ làm tham chiếu. Chưa đánh dấu hoàn tất các mục nghiệm thu bằng người chơi, sản xuất mỹ thuật cuối và dungeon tiếp theo chưa có thiết kế cụ thể.

## Nội dung đã triển khai

- Rèn: 28 công thức, kiểm tra cấp ngay trong giao dịch, công thức khóa không trừ tài nguyên. Sáu phụ kiện I136–I141 mở ở cấp 6/12/18/20/24/28 và sử dụng nguyên liệu mùa. Giáp/mũ hỏng không cộng chỉ số, có thể sửa để phục hồi; giữ luật vũ khí hủy khi hỏng.
- Kỹ năng: nhân vật mới mở bốn phép khởi đầu; học bốn phép nâng cao và sáu võ kỹ bằng giao dịch. Hai chiêu chuột phải vẫn là weaponDefault. Save cũ giữ kỹ năng đã học. Kéo kỹ năng đã học vào HUD Q/E/R/T, áp dụng quy tắc hoán đổi hiện có.
- Phản hồi: cue âm thanh riêng theo ID tại release; rèn/học/nâng cấp thành công có âm thanh và flash. Đây là âm thanh tổng hợp, chưa phải bản mỹ thuật cuối.
- Nhiệm vụ: 21 mục, gồm clear/hunt Crypt, khám phá bốn mùa, giao dược liệu và bốn bounty săn quái/tinh anh theo vùng. Khám phá trước khi nhận nhiệm vụ vẫn được ghi nhận.
- Ngoài trời: 8 profile quái thường và 4 elite tại 12 camp; melee/charge/projectile/area có báo đòn; pool tối đa 28 actor, ngân sách hoạt động 12 thường + 1 elite. Khoảng kích hoạt 48m, ngừng 65m; spawn ngoài camera và cách người chơi tối thiểu 16m; leash 26m. Hồi quái thường 75 giây, elite 300 giây; cooldown giữ qua tải scene trong cùng phiên.
- Loot/kinh tế: 8 nguyên liệu I142–I149, 8 đổi chác, 6 công thức phụ kiện và nguồn Excel Items/Recipes/RecipeIngredients được đồng bộ bằng Tools/sync_seasonal_economy.py. Loot chỉ nhận một lần, túi đầy giữ loot/node; vật phẩm nằm đất hết hạn sau 120 giây và không lưu qua scene.
- An toàn/lưu game: Hub chặn damage và knockback; quái trở về khi người chơi vào Hub. Chết ngoài trời lưu inventory và hồi sinh ở Hub. Khám phá lưu qua trường tùy chọn discoveredRegions, tương thích save v1 cũ. Menu chặn điều khiển cũng tạm ngừng AI/đạn và thời hạn loot.
- Cảnh quan: 69 prefab; 177 placement gồm 32 công trình và 145 cây/cụm thực vật. Bốn prefab cầu không đặt để giữ cầu Tilemap. 360 prop chồng được ẩn với dữ liệu phục hồi/Undo. Validator điều chỉnh 92 vị trí, tránh đường/nước/vách/Hub/portal.
- Bản đồ: ảnh 2048×2048 bake từ scene thật, loại player khỏi ảnh; bounds X [-101,99], Y [-97,103]. Minimap 256px góc trái, phím N mở bản đồ 768px; marker người chơi/bia/portal/camp, tô vàng vùng bounty đang theo dõi. Camp chỉ hiện sau khám phá vùng.
- Scene Gameplay: bật lại UI root và EventSystem; bảo đảm Main Camera có AudioListener.

## Kiểm chứng

- validation.json: 117 kiểm tra Editor đạt, gồm dữ liệu, giao dịch khóa, crafting, học/nâng cấp, giáp hỏng/sửa lại, serialize/restore, túi đầy và footprint.
- outdoor-playmode.json: 67 kiểm tra Play Mode đạt, gồm raycast kéo thả qua popup đến HUD, spawn/budget, loot một lần, túi đầy, respawn tái dùng actor, 8 đổi chác, save/reload và chết về Hub giữ nguyên liệu.
- outdoor-navigation.json: 34.270 ô nối từ Hub; cả 12 camp có 89–107 ô tiếp cận trong bán kính 6m trên collider scene thực.
- ../Level01Validation/combat-persistence.json: chạy lại đạt 403 kiểm tra, 0 thất bại trên 8 vũ khí và 16 kỹ năng; lỗi ghi save được test chủ động tạo để kiểm tra xử lý thất bại.
- Fixture Play Mode dùng save riêng Library/CryptValidation và phục hồi PlayerPrefs sau khi dừng. Không chạy thử bằng profile cá nhân.
- windows-build.json: build Windows thành công, 0 lỗi, 3 cảnh báo CS0618 cho các API Physics2D NonAlloc đã deprecated. Dung lượng 654.617.836 byte; executable Builds/TaskCompletion/DungeonMerchant.exe. Chưa chạy nghiệm thu điều khiển thật trên executable.
- Ảnh trước đây: seasonal-spring-detail.png, forge-playmode-1.png. hub-ui-playmode.png ghi lại bố cục trước khi dời minimap sang trái. hub-playmode-validation.json là kiểm tra giai đoạn 17 nhiệm vụ, được thay thế bởi các báo cáo hiện tại.
- Ảnh UI mới: hub-final-ui.png và outdoor-final-ui.png, chụp bằng ScreenCapture của Unity. Công cụ screenshot MCP phát lỗi PlayerLoop đệ quy tại ScreenshotUtility.cs:197; đã dùng ScreenCapture thay thế, không sửa package bên thứ ba.

## Các giới hạn còn lại

- Profile quái mùa tái sử dụng animation Crypt và tint vùng; icon nguyên liệu tái sử dụng icon hiện có. Chưa sản xuất 12 bộ nhân vật/animation mới, ambience riêng bốn mùa, nhạc và âm thanh mỹ thuật cuối.
- Chưa nghiệm thu sáu lượt kiếm/cung bằng điều khiển thật, nhịp 4–5 phút, đọc animation trong bóng tối, cân bằng tài nguyên/phút, chơi Windows rồi tắt/mở ứng dụng bằng người chơi.
- Chưa đo P95/bộ nhớ phiên 20–30 phút. Kiểm tra giới hạn actor không thay thế profiling.
- Pivot chung (0.5,0.1), chưa đo alpha từng sprite; cần nghiệm thu đi sau mái nhà, qua bốn cầu và Day/Dusk bằng lượt chơi thật.
- Dungeon tiếp theo chưa có thiết kế cụ thể. Salvage/checkpoint vẫn là đề xuất tùy chọn, chưa có quy tắc sản phẩm để triển khai.
- Marker nhiệm vụ hỗ trợ bounty mùa; chưa phải hệ marker động cho mọi loại mục tiêu.
- Map giữ kích thước scene 200×200 của kế hoạch placement, không thay sang đề xuất 512×512 trong báo cáo cũ. Validator placement dùng GenSettings mặc định và Tilemap Collision hiện có; thay seed/kích thước cần đồng bộ validator và bake lại minimap.

## Công cụ

- Tools/Four Seasons/Place Seasonal Illustrated Pack
- Tools/Four Seasons/Bake Scene Minimap
- Dungeon Merchant/Validation/Validate Pending Task Implementation
- Dungeon Merchant/Validation/Validate Outdoor Gameplay
- Dungeon Merchant/Validation/Validate Outdoor Routes

Không chuyển cả thư mục sang Tasks_Done vì còn các mục nghiệm thu và sản xuất nêu trên. Các chỉnh sửa có sẵn của người dùng được giữ lại.
