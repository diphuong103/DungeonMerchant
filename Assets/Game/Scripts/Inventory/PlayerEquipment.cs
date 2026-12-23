using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class SavedItemEnhancement
{
    public string itemId;
    public int level;
}

[Serializable]
public sealed class SavedItemDurability
{
    public string itemId;
    public int current;
    public int max;
}

// [TÌM] trang bị nhân vật
// [TIM] trang bi nhan vat
// [BC-INVENTORY] Trang bị 5 ô (2 vũ khí, giáp...), độ bền vũ khí, cường hóa; chỉ số trang bị được cộng vào PlayerStats.
public sealed class PlayerEquipment : MonoBehaviour
{
    // Durability is persisted only in the player save file (CaptureDurabilities /
    // RestoreDurabilities); legacy PlayerPrefs keys are migrated by LegacySaveMigration.
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private ItemData[] equippedItems = new ItemData[5];
    private readonly Dictionary<string, int> durabilityMap = new Dictionary<string, int>();
    private readonly Dictionary<string, int> maxDurabilityMap = new Dictionary<string, int>();
    private readonly Dictionary<string, int> enhancementMap = new Dictionary<string, int>();

    public event Action Changed;
    public event Action<ItemData> ItemDestroyed;
    /// <summary>Raised on every durability change, including silent per-hit wear.</summary>
    public event Action DurabilityChanged;
    // Mô tả: Túi đồ của người chơi (để lấy ItemDatabase và trả đồ khi tháo).
    public PlayerInventory Inventory => inventory;

    // Mô tả: Cấp cường hóa (+0..+5) của trang bị (theo ItemData).
    public int GetEnhancementLevel(ItemData item) => item != null ? GetEnhancementLevel(item.ItemId) : 0;

    // Mô tả: Cấp cường hóa (+0..+5) của trang bị theo id.
    public int GetEnhancementLevel(string itemId)
    {
        if (string.IsNullOrEmpty(itemId)) return 0;
        return enhancementMap.TryGetValue(itemId, out int lvl)
            ? Mathf.Clamp(lvl, 0, ForgeEnhancementCatalog.MaxEnhancementLevel)
            : 0;
    }

    // Mô tả: Đặt cấp cường hóa cho trang bị (0 thì xóa khỏi bảng) và báo Changed.
    public void SetEnhancementLevel(ItemData item, int level)
    {
        if (item == null || string.IsNullOrEmpty(item.ItemId)) return;
        int clamped = Mathf.Clamp(level, 0, ForgeEnhancementCatalog.MaxEnhancementLevel);
        if (clamped <= 0) enhancementMap.Remove(item.ItemId);
        else enhancementMap[item.ItemId] = clamped;
        Changed?.Invoke();
    }

    // Mô tả: Trả danh sách cấp cường hóa của các trang bị để ghi vào file save.
    public List<SavedItemEnhancement> CaptureEnhancements()
    {
        var list = new List<SavedItemEnhancement>();
        foreach (var kv in enhancementMap)
        {
            if (!string.IsNullOrEmpty(kv.Key) && kv.Value > 0)
                list.Add(new SavedItemEnhancement { itemId = kv.Key, level = Mathf.Clamp(kv.Value, 1, ForgeEnhancementCatalog.MaxEnhancementLevel) });
        }
        return list;
    }

    // Mô tả: Nạp lại cấp cường hóa từ file save (kẹp 1..5).
    public void RestoreEnhancements(List<SavedItemEnhancement> saved)
    {
        enhancementMap.Clear();
        if (saved != null)
        {
            for (int i = 0; i < saved.Count; i++)
            {
                SavedItemEnhancement entry = saved[i];
                if (entry == null || string.IsNullOrEmpty(entry.itemId) || entry.level <= 0) continue;
                enhancementMap[entry.itemId] = Mathf.Clamp(entry.level, 1, ForgeEnhancementCatalog.MaxEnhancementLevel);
            }
        }
        Changed?.Invoke();
    }

    // Mô tả: Trang bị này có đang được mặc ở ô nào không.
    public bool IsEquipped(ItemData item)
    {
        if (item == null || equippedItems == null) return false;
        for (int i = 0; i < equippedItems.Length; i++)
            if (equippedItems[i] == item) return true;
        return false;
    }

    // Mô tả: Sửa đầy độ bền theo độ bền tối đa hiện tại.
    public bool RepairItem(ItemData item)
    {
        if (item == null || item.Durability <= 0) return false;
        return RepairItem(item, GetMaxDurability(item));
    }

    // Mô tả: Sửa trang bị với độ bền tối đa mới (không thấp hơn mức tối thiểu, không vượt độ bền gốc);
    //   độ bền hiện tại = độ bền tối đa mới. Đã đầy và không đổi thì trả false.
    public bool RepairItem(ItemData item, int newMaxDurability)
    {
        if (item == null || item.Durability <= 0) return false;
        int minFloor = ForgeEnhancementCatalog.GetMinEffectiveMaxDurability(item);
        int clampedMax = Mathf.Clamp(newMaxDurability, minFloor, item.Durability);
        if (GetDurability(item) >= GetMaxDurability(item) && clampedMax == GetMaxDurability(item))
            return false;

        maxDurabilityMap[item.ItemId] = clampedMax;
        durabilityMap[item.ItemId] = clampedMax;
        DurabilityChanged?.Invoke();
        Changed?.Invoke();
        return true;
    }

    // Mô tả: Hồi phục độ bền tối đa về độ bền gốc và sửa đầy (dùng sau khi cường hóa).
    public void RestoreFullMaxDurability(ItemData item)
    {
        if (item == null || item.Durability <= 0) return;
        maxDurabilityMap[item.ItemId] = item.Durability;
        durabilityMap[item.ItemId] = item.Durability;
        DurabilityChanged?.Invoke();
        Changed?.Invoke();
    }

    // Mô tả: Trả danh sách độ bền hiện tại/tối đa của các trang bị có độ bền để ghi vào file save.
    public List<SavedItemDurability> CaptureDurabilities()
    {
        EnsureInventory();
        var list = new List<SavedItemDurability>();
        var ids = new HashSet<string>(durabilityMap.Keys);
        foreach (string id in maxDurabilityMap.Keys) ids.Add(id);
        foreach (string id in ids)
        {
            if (string.IsNullOrEmpty(id)) continue;
            ItemData item = inventory != null && inventory.Database != null ? inventory.Database.Get(id) : null;
            if (item == null || item.Durability <= 0) continue;
            list.Add(new SavedItemDurability
            {
                itemId = id,
                current = GetDurability(item),
                max = GetMaxDurability(item)
            });
        }
        return list;
    }

    // Mô tả: Nạp lại độ bền từ file save; vũ khí đã về 0 thì bị hủy luôn (không thông báo).
    public void RestoreDurabilities(List<SavedItemDurability> saved)
    {
        if (saved == null) return;
        // The save agent is added at runtime by PlayerHealth.Awake and loads before this
        // component's Awake; without the inventory every saved durability was dropped.
        EnsureInventory();
        for (int i = 0; i < saved.Count; i++)
        {
            SavedItemDurability entry = saved[i];
            if (entry == null || string.IsNullOrEmpty(entry.itemId)) continue;
            ItemData item = inventory != null && inventory.Database != null ? inventory.Database.Get(entry.itemId) : null;
            if (item == null || item.Durability <= 0) continue;
            int minFloor = ForgeEnhancementCatalog.GetMinEffectiveMaxDurability(item);
            int max = entry.max > 0 ? Mathf.Clamp(entry.max, minFloor, item.Durability) : item.Durability;
            int cur = Mathf.Clamp(entry.current, 0, max);
            if (item.Category == ItemCategory.Weapon && cur <= 0)
            {
                DestroyBrokenWeapon(item, notify: false);
                continue;
            }
            maxDurabilityMap[item.ItemId] = max;
            durabilityMap[item.ItemId] = cur;
        }
        Changed?.Invoke();
    }

    // Mô tả: Độ bền gốc của trang bị (0 nếu trang bị không có độ bền).
    public int GetBaseMaxDurability(ItemData item) => item != null && item.Durability > 0 ? item.Durability : 0;

    // Mô tả: Độ bền tối đa hiện tại (giảm dần qua các lần sửa, không thấp hơn mức tối thiểu).
    public int GetMaxDurability(ItemData item)
    {
        if (item == null || item.Durability <= 0) return 0;
        int minFloor = ForgeEnhancementCatalog.GetMinEffectiveMaxDurability(item);
        if (maxDurabilityMap.TryGetValue(item.ItemId, out int val))
            return Mathf.Clamp(val, minFloor, item.Durability);
        // Never worn or repaired: a fresh item is at its full base durability.
        return item.Durability;
    }

    // Mô tả: Độ bền hiện tại của trang bị (chưa ghi nhận thì coi như đầy).
    public int GetDurability(ItemData item)
    {
        if (item == null || item.Durability <= 0) return 0;
        int max = GetMaxDurability(item);
        if (durabilityMap.TryGetValue(item.ItemId, out int val))
            return Mathf.Clamp(val, 0, max);
        return max;
    }

    // Mô tả: Vũ khí đã hết độ bền (0) chưa.
    public bool IsWeaponBroken(ItemData item)
    {
        return item != null && item.Category == ItemCategory.Weapon && item.Durability > 0 && GetDurability(item) <= 0;
    }

    // [TÌM] độ bền vũ khí | trừ độ bền
    // [TIM] do ben vu khi | tru do ben
    // Mô tả: Trừ độ bền vũ khí khi đánh (gọi ConsumeItemDurability).
    public bool ConsumeWeaponDurability(ItemData item, int amount = 1)
    {
        return ConsumeItemDurability(item, amount);
    }

    // Mô tả: Trừ độ bền trang bị: vũ khí về 0 thì bị phá hủy và báo ItemDestroyed.
    //   Báo DurabilityChanged mỗi lần trừ, Changed khi chạm mốc chia hết cho 10 (giảm tải UI).
    public bool ConsumeItemDurability(ItemData item, int amount = 1)
    {
        if (item == null || item.Durability <= 0 || amount <= 0) return true;
        int cur = GetDurability(item);
        if (cur <= 0)
        {
            if (item.Category == ItemCategory.Weapon)
                DestroyBrokenWeapon(item, notify: true);
            return false;
        }
        int next = Mathf.Max(0, cur - amount);
        if (next <= 0 && item.Category == ItemCategory.Weapon)
        {
            DestroyBrokenWeapon(item, notify: true);
            return true;
        }
        durabilityMap[item.ItemId] = next;
        DurabilityChanged?.Invoke();
        if (next == 0 || next % 10 == 0)
            Changed?.Invoke();
        return true;
    }

    // Mô tả: Hủy vũ khí hỏng: gỡ khỏi ô trang bị (hoặc xóa khỏi túi), xóa dữ liệu độ bền và cường hóa,
    //   nếu notify thì báo sự kiện ItemDestroyed để hiện thông báo.
    private void DestroyBrokenWeapon(ItemData item, bool notify)
    {
        if (item == null) return;
        bool removedFromEquipped = false;
        if (equippedItems != null)
        {
            for (int i = 0; i < equippedItems.Length; i++)
            {
                if (equippedItems[i] == item)
                {
                    equippedItems[i] = null;
                    removedFromEquipped = true;
                    break;
                }
            }
        }
        if (!removedFromEquipped && inventory != null)
            inventory.RemoveItem(item, 1);

        // Reset stored durability/enhancement for this itemId so a newly crafted/bought copy starts fresh
        durabilityMap.Remove(item.ItemId);
        maxDurabilityMap.Remove(item.ItemId);
        enhancementMap.Remove(item.ItemId);
        DurabilityChanged?.Invoke();

        if (notify)
        {
            ItemDestroyed?.Invoke(item);
            Changed?.Invoke();
        }
    }

    // Mô tả: Trừ độ bền áo giáp và mũ đang mặc khi người chơi bị đánh.
    public void ConsumeArmorDurability(int amount = 1)
    {
        if (amount <= 0 || equippedItems == null) return;
        ItemData armor = GetEquipped(EquipmentSlot.Armor);
        ItemData helmet = GetEquipped(EquipmentSlot.Helmet);
        if (armor != null && armor.Durability > 0) ConsumeItemDurability(armor, amount);
        if (helmet != null && helmet.Durability > 0) ConsumeItemDurability(helmet, amount);
    }

    // Mô tả: Sửa đầy độ bền mọi trang bị đang mặc (bỏ qua đồ đã về 0); dùng khi về sảnh/điểm hồi sinh.
    public void RepairAllEquippedWeapons()
    {
        if (equippedItems == null) return;
        bool repaired = false;
        for (int i = 0; i < equippedItems.Length; i++)
        {
            ItemData item = equippedItems[i];
            if (item == null || item.Durability <= 0) continue;
            int cur = GetDurability(item);
            int max = GetMaxDurability(item);
            if (cur >= 1 && cur < max)
            {
                durabilityMap[item.ItemId] = max;
                repaired = true;
            }
        }
        if (repaired)
        {
            DurabilityChanged?.Invoke();
            Changed?.Invoke();
        }
    }
    // Mô tả: Nạp lại 5 ô trang bị từ file save.
    public void RestoreEquipment(ItemData[] items)
    {
        equippedItems = (ItemData[])items.Clone();
        Changed?.Invoke();
    }

    // [TÌM] đổi vũ khí
    // [TIM] doi vu khi
    // Mô tả: Đổi vũ khí chính và vũ khí phụ cho nhau (phím đổi vũ khí).
    public bool SwapWeapons()
    {
        if (equippedItems == null || equippedItems.Length < 2)
            return false;
        if (equippedItems[0] == null && equippedItems[1] == null)
            return false;

        ItemData temp = equippedItems[0];
        equippedItems[0] = equippedItems[1];
        equippedItems[1] = temp;
        Changed?.Invoke();
        return true;
    }
    // Mô tả: Lấy trang bị đang mặc ở một ô (MainHand, OffHand, Armor, Helmet, Accessory).
    public ItemData GetEquipped(EquipmentSlot slot)
    {
        int index = SlotToIndex(slot);
        return index >= 0 && index < equippedItems.Length ? equippedItems[index] : null;
    }

    // Mô tả: Tổng Tấn công cộng thêm từ trang bị (đã tính cường hóa).
    public int AttackBonus => SumInt(item => ForgeEnhancementCatalog.GetEnhancedIntStat(item.AttackBonus, GetEnhancementLevel(item)));
    // Mô tả: Tổng Phép thuật cộng thêm từ trang bị (đã tính cường hóa).
    public int MagicPowerBonus => SumInt(item => ForgeEnhancementCatalog.GetEnhancedIntStat(item.MagicPowerBonus, GetEnhancementLevel(item)));
    // Mô tả: Tổng Máu tối đa cộng thêm từ trang bị (đã tính cường hóa).
    public int HPBonus => SumInt(item => ForgeEnhancementCatalog.GetEnhancedIntStat(item.HPBonus, GetEnhancementLevel(item)));
    // Mô tả: Tổng Năng lượng (mana) cộng thêm từ trang bị (đã tính cường hóa).
    public int ManaBonus => SumInt(item => ForgeEnhancementCatalog.GetEnhancedIntStat(item.ManaBonus, GetEnhancementLevel(item)));
    // Mô tả: Tổng Giáp cộng thêm từ trang bị (đã tính cường hóa).
    public int DefenseBonus => SumInt(item => ForgeEnhancementCatalog.GetEnhancedIntStat(item.DefenseBonus, GetEnhancementLevel(item)));
    // Mô tả: Tổng Kháng phép cộng thêm từ trang bị (đã tính cường hóa).
    public int MagicDefenseBonus => SumInt(item => ForgeEnhancementCatalog.GetEnhancedIntStat(item.MagicDefenseBonus, GetEnhancementLevel(item)));
    // Mô tả: Tổng tỉ lệ chí mạng cộng thêm từ trang bị.
    public float CritRateBonus => SumFloat(item => item.CritRateBonus);
    // Mô tả: Tổng sát thương chí mạng cộng thêm từ trang bị.
    public float CritDamageBonus => SumFloat(item => item.CritDamageBonus);
    // Mô tả: Tổng tốc đánh cộng thêm từ trang bị.
    public float AttackSpeedBonus => SumFloat(item => item.AttackSpeedBonus);
    // Mô tả: Tổng tốc chạy cộng thêm từ trang bị.
    public float MoveSpeedBonus => SumFloat(item => item.MoveSpeedBonus);
    // Mô tả: Tổng giảm hồi chiêu từ trang bị.
    public float CooldownRateBonus => SumFloat(item => item.CooldownRateBonus);
    // Mô tả: Tổng may mắn từ trang bị.
    public float LuckBonus => SumFloat(item => item.LuckBonus);

    // Mô tả: Lấy PlayerInventory nếu chưa có tham chiếu.
    private void EnsureInventory()
    {
        if (inventory == null)
            inventory = GetComponent<PlayerInventory>();
    }

    // Mô tả: Lấy túi đồ và đảm bảo có đủ 5 ô trang bị.
    private void Awake()
    {
        EnsureInventory();
        if (equippedItems == null || equippedItems.Length != 5)
            equippedItems = new ItemData[5];
    }

    // [TÌM] mặc trang bị
    // [TIM] mac trang bi
    // [BC-INVENTORY] Mặc trang bị lấy từ túi đồ.
    // Mô tả: Mặc trang bị theo id vào ô phù hợp; vũ khí thứ hai tự vào ô phụ nếu ô chính đã có và ô phụ trống.
    public bool TryEquip(string itemId)
    {
        if (inventory == null || string.IsNullOrWhiteSpace(itemId))
            return false;

        ItemData item = inventory.Database != null ? inventory.Database.Get(itemId) : null;
        if (item == null || !item.IsEquipment || item.EquipmentSlot == EquipmentSlot.None)
            return false;

        EquipmentSlot targetSlot = item.EquipmentSlot;
        // If equipping a weapon and Vũ khí 1 (MainHand) is occupied while Vũ khí 2 (OffHand) is empty, place in Vũ khí 2
        if (item.Category == ItemCategory.Weapon && targetSlot == EquipmentSlot.MainHand &&
            equippedItems != null && equippedItems.Length >= 2 &&
            equippedItems[0] != null && equippedItems[1] == null)
        {
            targetSlot = EquipmentSlot.OffHand;
        }

        return TryEquipToSlot(itemId, targetSlot);
    }

    // Mô tả: Mặc trang bị vào ô chỉ định: kiểm tra đúng loại ô (vũ khí được vào ô chính hoặc phụ), đủ cấp,
    //   có trong túi; lấy khỏi túi, đồ cũ trả về túi (túi đầy thì hoàn tác). Báo Changed.
    public bool TryEquipToSlot(string itemId, EquipmentSlot targetSlot)
    {
        if (inventory == null || string.IsNullOrWhiteSpace(itemId))
            return false;

        ItemData item = inventory.Database != null ? inventory.Database.Get(itemId) : null;
        if (item == null || !item.IsEquipment || item.EquipmentSlot == EquipmentSlot.None)
            return false;

        bool validSlot = item.EquipmentSlot == targetSlot ||
            (item.Category == ItemCategory.Weapon && item.EquipmentSlot == EquipmentSlot.MainHand &&
             (targetSlot == EquipmentSlot.MainHand || targetSlot == EquipmentSlot.OffHand));
        if (!validSlot)
            return false;

        var stats = GetComponent<DungeonMerchant.Player.PlayerStats>();
        if (stats != null && item.RequiredLevel > stats.Level)
            return false;

        if (inventory.CountOf(itemId) <= 0)
            return false;

        int index = SlotToIndex(targetSlot);
        if (index < 0)
            return false;

        ItemData previous = equippedItems[index];
        if (!inventory.RemoveItem(itemId, 1))
            return false;

        if (previous != null && !inventory.AddItem(previous, 1))
        {
            inventory.AddItem(item, 1);
            return false;
        }

        equippedItems[index] = item;
        Changed?.Invoke();
        return true;
    }

    // Mô tả: Tháo trang bị ở ô về túi đồ (túi đầy thì không tháo được).
    public bool TryUnequip(EquipmentSlot slot)
    {
        int index = SlotToIndex(slot);
        if (index < 0)
            return false;

        ItemData item = equippedItems[index];
        if (item == null || inventory == null || !inventory.AddItem(item, 1))
            return false;

        equippedItems[index] = null;
        Changed?.Invoke();
        return true;
    }

    // Mô tả: Cộng một chỉ số nguyên trên các trang bị đang mặc; bỏ qua đồ hết độ bền và vũ khí ở ô phụ (chỉ dự bị).
    private int SumInt(Func<ItemData, int> selector)
    {
        int value = 0;
        if (equippedItems == null) return value;
        for (int i = 0; i < equippedItems.Length; i++)
        {
            ItemData item = equippedItems[i];
            if (item == null) continue;
            if (item.Durability > 0 && GetDurability(item) <= 0) continue;
            // Reserve weapon in slot 1 (Vũ khí 2) does not stack stats until swapped to slot 0
            if (i == 1 && item.Category == ItemCategory.Weapon) continue;
            value += selector(item);
        }
        return value;
    }

    // Mô tả: Cộng một chỉ số thực trên các trang bị đang mặc; bỏ qua đồ hết độ bền và vũ khí ở ô phụ.
    private float SumFloat(Func<ItemData, float> selector)
    {
        float value = 0f;
        if (equippedItems == null) return value;
        for (int i = 0; i < equippedItems.Length; i++)
        {
            ItemData item = equippedItems[i];
            if (item == null) continue;
            if (item.Durability > 0 && GetDurability(item) <= 0) continue;
            if (i == 1 && item.Category == ItemCategory.Weapon) continue;
            value += selector(item);
        }
        return value;
    }

    // Mô tả: Đổi ô trang bị sang chỉ số mảng: chính 0, phụ 1, áo 2, mũ 3, phụ kiện 4.
    private static int SlotToIndex(EquipmentSlot slot)
    {
        switch (slot)
        {
            case EquipmentSlot.MainHand: return 0;
            case EquipmentSlot.OffHand: return 1;
            case EquipmentSlot.Armor: return 2;
            case EquipmentSlot.Helmet: return 3;
            case EquipmentSlot.Accessory: return 4;
            default: return -1;
        }
    }
}
