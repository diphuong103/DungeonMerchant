using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonMerchant.UI
{
    // [TÌM] gợi ý lần đầu
    // [TIM] goi y lan dau
    // [BC-GUIDE][BC-SAVE] Gợi ý lần đầu: id các gợi ý đã xem được lưu trong save (seenHints).
    /// <summary>
    /// Remembers which first-time hints the current profile has seen. Gameplay code calls
    /// <see cref="Show"/> at the moment something is used for the first time; the hint card is
    /// drawn by <see cref="GameGuideService"/>. The seen set is stored in the player save.
    /// </summary>
    public static class FirstTimeHints
    {
        private static readonly HashSet<string> seen = new HashSet<string>();

        /// <summary>Raised when a hint is marked as seen, so the save can be written.</summary>
        public static event Action Changed;

        // Mô tả: Unity tự gọi khi bắt đầu chạy game: xóa danh sách gợi ý đã xem và người nghe sự kiện của lần chạy trước.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            seen.Clear();
            Changed = null;
        }

        // Mô tả: Kiểm tra gợi ý có id này đã được xem trong save hiện tại chưa.
        public static bool HasSeen(string id) => seen.Contains(id);

        // Mô tả: Hiện thẻ gợi ý lần đầu theo id (vd "crypt-seal", "level-up") - mỗi save chỉ hiện 1 lần.
        //   Bỏ qua nếu id rỗng, đã xem, không ở Play Mode hoặc id không có nội dung trong GameGuide.asset.
        //   Đánh dấu đã xem, báo Changed để save ghi lại, rồi đưa thẻ vào hàng đợi của GameGuideService.
        /// <summary>Shows the hint once per profile. Ids without guide text are ignored and stay unseen.</summary>
        public static void Show(string id)
        {
            if (string.IsNullOrEmpty(id) || seen.Contains(id) || !Application.isPlaying) return;
            GameGuideContent content = GameGuideContent.Load();
            GameGuideContent.Hint hint = content != null ? content.FindHint(id) : null;
            if (hint == null) return;
            seen.Add(id);
            Changed?.Invoke();
            GameGuideService.EnsureInstance().QueueHint(hint);
        }

        // Mô tả: Trả về bản sao danh sách id gợi ý đã xem để ghi vào file save (trường seenHints).
        public static List<string> Capture() => new List<string>(seen);

        // Mô tả: Nạp danh sách gợi ý đã xem khi tải save; null (save mới hoặc save cũ chưa có tính năng gợi ý) nghĩa là chưa xem gợi ý nào.
        /// <summary>Loads the seen set of a profile; null (new profile or a save from before hints) means none.</summary>
        public static void Restore(IEnumerable<string> ids)
        {
            seen.Clear();
            if (ids == null) return;
            foreach (string id in ids)
                if (!string.IsNullOrWhiteSpace(id)) seen.Add(id);
        }
    }
}
