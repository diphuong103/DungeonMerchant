using System;
using UnityEngine;
using DungeonMerchant.Player;

public sealed class PlayerConsumableUse : MonoBehaviour
{
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private DungeonMerchant.Player.PlayerHealth health;
    private PlayerStats stats;
    private readonly System.Collections.Generic.Dictionary<ItemEffectType, float> effectCooldownUntil = new System.Collections.Generic.Dictionary<ItemEffectType, float>();

    public event Action<ItemData> ItemUsed;
    public PlayerInventory Inventory => inventory;
    public int MaxMana => stats != null ? stats.MaxMana : 0;
    public int CurrentMana => stats != null ? stats.CurrentMana : 0;

    // Mô tả: Lấy túi đồ, PlayerHealth và PlayerStats trên nhân vật (thiếu PlayerStats thì tự thêm) rồi khởi tạo chỉ số.
    private void Awake()
    {
        if (inventory == null) inventory = GetComponent<PlayerInventory>();
        if (health == null) health = GetComponent<PlayerHealth>();
        stats = GetComponent<PlayerStats>();
        if (stats == null) stats = gameObject.AddComponent<PlayerStats>();
        stats.Initialize();
    }

    // [TÌM] dùng thuốc hồi máu | dùng vật phẩm
    // [TIM] dung thuoc hoi mau | dung vat pham
    // [BC-INVENTORY] Dùng vật phẩm tiêu hao (bình máu/mana, buff) từ túi đồ hoặc ô dùng nhanh 1-4.
    // Mô tả: Dùng một vật phẩm tiêu hao theo id (từ túi đồ hoặc ô dùng nhanh 1-4).
    //   Kiểm tra: vật phẩm tồn tại, là đồ tiêu hao, còn trong túi, đủ cấp, hết thời gian hồi của loại hiệu ứng đó.
    //   Áp dụng hiệu ứng -> trừ 1 vật phẩm -> đặt hồi chiêu -> phát âm thanh, gợi ý lần đầu, sự kiện ItemUsed, báo nhiệm vụ "consumable:use".
    //   Bình máu I127 cho thêm +3 tấn công trong 20 giây. Trả về true nếu dùng thành công.
    public bool UseItem(string itemId)
    {
        if (inventory == null || inventory.Database == null || string.IsNullOrWhiteSpace(itemId))
            return false;

        ItemData item = inventory.Database.Get(itemId);
        if (item == null || !item.IsConsumable || inventory.CountOf(itemId) <= 0)
            return false;
        if (stats == null || item.RequiredLevel > stats.Level)
            return false;
        if (item.Cooldown > 0f && effectCooldownUntil.TryGetValue(item.EffectType, out float readyAt) && Time.time < readyAt)
            return false;

        bool applied = ApplyEffect(item);
        if (!applied)
            return false;

        // Level 2 monster drops are upgraded into a short combat tonic as well as healing.
        if (item.ItemId == "I127" && stats != null)
            stats.AddTimedBuff(ItemEffectType.IncreaseAttack, 3f, 20f);

        if (!inventory.RemoveItem(itemId, 1))
            return false;

        if (item.Cooldown > 0f)
            effectCooldownUntil[item.EffectType] = Time.time + item.Cooldown;

        DungeonMerchant.Core.AudioService.Cue("potion");
        DungeonMerchant.UI.FirstTimeHints.Show("consumable");
        ItemUsed?.Invoke(item);
        PlayerQuestLog quests = GetComponent<PlayerQuestLog>();
        if (quests != null)
            quests.NotifyEvent("consumable:use");
        return true;
    }

    // [TÌM] thời gian hồi bình vật phẩm | hồi chiêu vật phẩm
    // [TIM] thoi gian hoi binh vat pham | hoi chieu vat pham
    // Mô tả: Số giây còn lại trước khi dùng lại được vật phẩm (hồi chiêu dùng chung theo loại hiệu ứng). 0 = sẵn sàng.
    public float GetCooldownRemaining(ItemData item)
    {
        if (item == null || item.Cooldown <= 0f) return 0f;
        return effectCooldownUntil.TryGetValue(item.EffectType, out float readyAt) ? Mathf.Max(0f, readyAt - Time.time) : 0f;
    }

    // Mô tả: Lý do ngắn (in hoa) khi vật phẩm không dùng được lúc này: đang hồi, máu/năng lượng đã đầy, chưa đủ cấp; null nếu dùng được.
    public string GetBlockReason(string itemId)
    {
        ItemData item = inventory != null && inventory.Database != null ? inventory.Database.Get(itemId) : null;
        if (item == null || !item.IsConsumable) return "KHÔNG THỂ DÙNG";
        if (inventory.CountOf(itemId) <= 0) return "HẾT VẬT PHẨM";
        if (stats != null && item.RequiredLevel > stats.Level) return "CẦN CẤP " + item.RequiredLevel;
        float wait = GetCooldownRemaining(item);
        if (wait > 0f) return "ĐANG HỒI " + Mathf.CeilToInt(wait) + "s";
        if (item.EffectType == ItemEffectType.HealHP && health != null && health.CurrentHealth >= health.MaxHealth) return "MÁU ĐÃ ĐẦY";
        if (item.EffectType == ItemEffectType.RestoreMana && stats != null && stats.CurrentMana >= stats.MaxMana) return "NĂNG LƯỢNG ĐÃ ĐẦY";
        return null;
    }

    // Mô tả: Hồi 'amount' mana qua PlayerStats; trả về false nếu mana đã đầy.
    public bool RestoreMana(int amount)
    {
        return stats != null && stats.RestoreMana(amount);
    }

    // Mô tả: Áp dụng hiệu ứng theo loại vật phẩm: hồi máu, hồi mana, buff tạm thời (tấn công, phòng thủ, tốc độ, chí mạng; mặc định 30 giây),
    //   giải độc, bất tử tạm thời hoặc dịch chuyển về làng. Trả về false nếu không có tác dụng (vd máu đã đầy) để không mất vật phẩm.
    private bool ApplyEffect(ItemData item)
    {
        int value = Mathf.Max(1, Mathf.RoundToInt(item.EffectValue));
        switch (item.EffectType)
        {
            case ItemEffectType.HealHP:
                return health != null && health.RestoreHealth(value);
            case ItemEffectType.RestoreMana:
                return RestoreMana(value);
            case ItemEffectType.IncreaseAttack:
            case ItemEffectType.IncreaseDefense:
            case ItemEffectType.IncreaseMoveSpeed:
            case ItemEffectType.IncreaseCritRate:
                return stats != null && stats.AddTimedBuff(item.EffectType, item.EffectValue > 0f ? item.EffectValue : value, item.EffectDuration > 0f ? item.EffectDuration : 30f);
            case ItemEffectType.CleanseDebuff:
                // Removes current poison and wards against new poison for the item's duration (I043: 15 s).
                if (health == null || health.IsDead) return false;
                health.CleansePoison(item.EffectDuration > 0f ? item.EffectDuration : 10f);
                return true;
            case ItemEffectType.TemporaryInvincibility:
                if (health == null || health.IsDead) return false;
                health.GrantInvulnerability(item.EffectDuration > 0f ? item.EffectDuration : Mathf.Max(1f, item.EffectValue));
                return true;
            case ItemEffectType.Teleport:
                return Cainos.PixelArtTopDown_Basic.WorldMapProgress.ReturnToVillage();
            default:
                return false;
        }
    }
}
