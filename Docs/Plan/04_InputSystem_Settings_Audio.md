# Input, Settings và Audio

| Hiện có bị ảnh hưởng | Thành phần mới | Luồng dữ liệu |
|---|---|---|
| Controller, tương tác, quickbar, skillbar, menu, targeting, minimap | GameInputService và asset GameInput | Gameplay/UI actions → đọc service theo ngữ cảnh → tác vụ |
| Save nhân vật | File `input-bindings.v1.json` riêng ở persistentDataPath | Runtime clone → override JSON → ghi tạm/thay file → báo thay đổi |
| Panel Settings, SkillEffectsSettings, CryptSound | GameSettingsService, prefab GameSettings, AudioService, Mixer/catalog | Settings → service → mixer/display; scene/vùng → nhạc crossfade |

Đã viết backend: WASD/mũi tên, chuột trái/phải, F, Q/E/R/T, 1–4, Ctrl/Shift/Space, X/con lăn, B/Tab/N, P/Escape. Giữ Escape làm hủy dự phòng. Rebind chỉ nhận nút keyboard/mouse, từ chối trùng trong ngữ cảnh đồng thời và dành Escape cho UI; đổi từng phần composite; reset action/toàn bộ; rollback khi ghi thất bại. Đợi thả nút vừa gán trước khi nhận input lại. Nhãn tương tác/minimap/skill/tooltip đã nối binding; cần rà soát nhãn tĩnh còn lại.

Prefab `Assets/Game/Prefabs/UI/GameSettings.prefab` đã dựng và gắn vào cả hai scene build. Có ba tab, 30 dòng binding, overlay chặn click xuyên, hủy khi đóng, reset từng action/tất cả. UI assignment và ground targeting đọc cùng binding skill/attack; thao tác UI vẫn đọc khi gameplay bị chặn. Các map được bật cùng nhau và service kiểm tra ngữ cảnh. EventSystem của hai scene dùng InputSystemUIInputModule, đã bỏ module legacy. Raw keyboard chỉ còn trong service để tránh phím tắt hệ điều hành; touch world map vẫn dùng API cũ.

Task theo phụ thuộc:

1. Đã chạy Edit Mode validation cho duplicate/cancel/reset/persistence/rollback/file hỏng/reference prefab.
2. Đã chạy 23 kiểm tra Play Mode bằng scene fixture và thư mục riêng.
3. Đã chạy smoke test khởi động trực tiếp từ Hub và trực tiếp từ Crypt; cả hai kiểm tra Hub → Crypt → Hub, giữ âm lượng/binding/service và không trùng AudioListener.
4. Mixer chia Master/Music/SFX/UI; 7 BGM đã nối. Crossfade 1,5 giây, debounce vùng 0,6 giây; pool 12 cue sources và hai music sources. CryptSound không còn tạo ambience/source riêng; vẫn giữ cue tổng hợp làm fallback cho tới khi có SFX clip.
5. Còn nghiệm thu restart process Windows và thao tác người thật ở giai đoạn QA; SFX catalog có các slot trống có chủ đích để gán clip thật.

Compiler Unity kiểm tra runtime sources đạt, 3 cảnh báo Physics2D obsolete có sẵn. Console sau các lượt Play Mode có 0 lỗi. Profile kiểm thử ở `Temp/`; smoke test sao lưu/khôi phục PlayerPrefs và kiểm tra đường dẫn save nhân vật riêng. Đã xác nhận xóa cờ test và trả Editor về Gameplay sau kiểm thử.

GameSettingsService lưu `game-settings.v1.json`; binding ở file riêng. Preview độ phân giải chỉ lưu khi xác nhận, quá 15 giây thực tự hoàn tác kể cả pause; đóng Settings cũng hoàn tác. Mức hiệu ứng giảm cường độ ánh sáng VFX (không thay hitbox/báo đòn); tùy chọn rung nối hệ camera hiện tại.

Nghiệm thu: đổi mọi phím/từng hướng di chuyển; thử trùng/hủy/reset/file lỗi/ghi lỗi; không hành động sau popup; giữ thiết lập qua scene và nhân vật mới; không trùng AudioSource/AudioListener.
