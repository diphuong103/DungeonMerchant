using UnityEngine;

namespace DungeonMerchant.Combat
{
    /// <summary>One defense model for player and enemies: damage * 100 / (100 + defense), never below 1.</summary>
    public static class DamageMath
    {
        // [TÌM] công thức sát thương | giảm sát thương theo phòng thủ
        // [TIM] cong thuc sat thuong | giam sat thuong theo phong thu
        // [BC-COMBAT] Công thức giảm sát thương: dmg x 100 / (100 + phòng thủ), tối thiểu 1.
        // Mô tả: Tính sát thương thực nhận sau khi trừ phòng thủ.
        //   Công thức: amount x 100 / (100 + defense), làm tròn, tối thiểu 1. amount <= 0 thì trả 0 (không gây sát thương).
        //   Dùng chung cho người chơi và quái nên 1 điểm phòng thủ có giá trị như nhau ở mọi nơi.
        public static int Mitigate(int amount, int defense)
        {
            if (amount <= 0) return 0;
            return Mathf.Max(1, Mathf.RoundToInt(amount * 100f / (100f + Mathf.Max(0, defense))));
        }
    }
}
