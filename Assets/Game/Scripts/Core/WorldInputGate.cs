using System.Collections.Generic;
using UnityEngine;

namespace DungeonMerchant.Core
{
    /// <summary>Something (usually a menu) that can stop world input: movement, attacks, interaction.</summary>
    public interface IWorldInputBlocker
    {
        bool BlocksWorldInput { get; }
    }

    // [TÌM] chặn input khi mở giao diện
    // [TIM] chan input khi mo giao dien
    // [BC-INPUT][BC-UI] Khi một bảng UI đang mở (túi đồ, popup, sổ tay...) thì chặn input gameplay: nhân vật đứng yên, không đánh.
    /// <summary>
    /// Single question gameplay asks before reading world input, so gameplay code does not depend
    /// on which UI is open. UI systems register themselves while they are enabled.
    /// </summary>
    public static class WorldInputGate
    {
        private static readonly List<IWorldInputBlocker> blockers = new List<IWorldInputBlocker>();

        // Mô tả: Unity tự gọi khi bắt đầu chạy game: xóa danh sách bảng UI đang chặn input từ lần chạy trước.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => blockers.Clear();

        public static bool Blocked
        {
            get
            {
                for (int i = blockers.Count - 1; i >= 0; i--)
                {
                    IWorldInputBlocker blocker = blockers[i];
                    if (blocker == null || (blocker is Object unityObject && unityObject == null))
                    {
                        blockers.RemoveAt(i);
                        continue;
                    }
                    if (blocker.BlocksWorldInput) return true;
                }
                return false;
            }
        }

        // Mô tả: Một bảng UI (túi đồ, popup, sổ tay...) đăng ký khi được bật; từ lúc đó nếu bảng báo BlocksWorldInput = true thì gameplay ngừng nhận input.
        public static void Register(IWorldInputBlocker blocker)
        {
            if (blocker != null && !blockers.Contains(blocker)) blockers.Add(blocker);
        }

        // Mô tả: Bảng UI hủy đăng ký khi bị tắt, trả lại quyền điều khiển cho gameplay.
        public static void Unregister(IWorldInputBlocker blocker) => blockers.Remove(blocker);
    }
}
