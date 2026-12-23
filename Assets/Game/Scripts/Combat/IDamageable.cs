using UnityEngine;

namespace DungeonMerchant.Combat
{
    // [TÌM] interface nhận sát thương | đa hình
    // [TIM] interface nhan sat thuong | da hinh
    // [BC-COMBAT][BC-OOP] Interface nhận sát thương. Player, quái, boss, mục tiêu test đều cài TakeDamage -> vũ khí/kỹ năng chỉ cần tìm IDamageable (đa hình), không cần biết đối tượng cụ thể.
    public interface IDamageable
    {
        // Mô tả: Hàm mà mọi đối tượng nhận đòn phải cài đặt.
        //   amount: lượng sát thương gốc; hitDirection: hướng đòn đánh (để đẩy lùi); knockback: lực đẩy lùi, mặc định 0.
        void TakeDamage(int amount, Vector2 hitDirection, float knockback = 0f);
    }
}
