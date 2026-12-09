# Mở rộng map gameplay – 4 vùng đất 4 mùa (bản nâng cấp)

## Cài đặt
1. Giải nén `FourSeasons.zip`, kéo thư mục **FourSeasons** vào `Assets/`.
2. Copy thư mục của gói này vào project:
   - `Editor/*.cs`            -> `Assets/Editor/FourSeasons/`
   - `Runtime/FSAnimatedTile.cs` -> `Assets/Scripts/FourSeasons/`   (**không** để trong thư mục Editor)
   - `Art/*.png`              -> `Assets/FourSeasonsWorld/Art/`
3. Mở scene **Gameplay**, lưu/commit scene, chọn **Tools > Four Seasons > Build World Map**, bấm **BUILD WORLD MAP**.

Chạy lại bao nhiêu lần cũng được (xoá `FourSeasons World` cũ rồi dựng lại). Nút **Remove** gỡ hoàn toàn.

## Nâng cấp trong bản này
- **Đường mòn mềm**: autotile 47 mảnh có viền bo tròn, bóng đổ, hạt bụi; nền cát (Xuân/Hạ), đất (Thu), tuyết nén (Đông). Vẽ phủ lên nền nên không còn khối vuông.
- **Chuyển mùa mượt**: ranh giới giữa các mùa theo từng mảng liền, không còn nhiễu muối tiêu.
- **Nước động**: sông, suối, hồ dùng 4 khung RiverBank f0..f3 (3 khung/giây, lệch pha theo vị trí để lăn tăn). Tool tự slice các sheet f1..f3 (32x32, 32 PPU, Point) nếu chưa được cắt.
- Giảm mảng lá vuông ở nền mùa Thu; đầu cầu nối thẳng với đường mòn; sửa collider biên map.

## Kết quả
- 200×200 ô (mỗi vùng ~100×100), quảng trường cũ giữ nguyên.
- Sông + nhánh suối + hồ + 4 cầu, đường mòn, 11 bãi trống, vách đá, cây/bụi/đá/hoa cỏ kèm bóng.
- Hierarchy: `FourSeasons World/Grid/{Ground, Paths, Cliffs, Bridges, Collision}` và `Props/<mùa>/<chunk>`.

## Lưu ý
- Thiếu `FSAnimatedTile.cs` hoặc thư mục `Art` thì tool vẫn chạy, nhưng nước đứng yên / đường mòn dùng bản phẳng (có cảnh báo trong Console).
- Tool lấy Sorting Layer + Material từ Player và tilemap cỏ có sẵn. Y-sort: Transparency Sort Axis = (0,1,0) (URP 2D: đặt trong 2D Renderer Data).
- Chưa làm: gió cho cỏ/cây (`WindAnimations/`), thác nước, bờ nước (shoreline), thời tiết theo vùng.
- Chưa chạy thử trong Unity (mới kiểm tra cú pháp C#, thuật toán bố cục và tên sprite). Nếu Console báo lỗi, gửi lại nội dung để mình chỉnh.
