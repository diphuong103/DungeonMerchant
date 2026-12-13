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

public sealed class PlayerEquipment : MonoBehaviour
{
    private const string DurabilityKeyPrefix = "DungeonMerchant.Durability.";
    private const string MaxDurabilityKeyPrefix = "DungeonMerchant.MaxDurability.";
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private ItemData[] equippedItems = new ItemData[5];
    private readonly Dictionary<string, int> durabilityMap = new Dictionary<string, int>();
    private readonly Dictionary<string, int> maxDurabilityMap = new Dictionary<string, int>();
    private readonly Dictionary<string, int> enhancementMap = new Dictionary<string, int>();

    public event Action Changed;
    public event Action<ItemData> ItemDestroyed;
    public PlayerInventory Inventory => inventory;

    public int GetEnhancementLevel(ItemData item) => item != null ? GetEnhancementLevel(item.ItemId) : 0;

    public int GetEnhancementLevel(string itemId)
    {
        if (string.IsNullOrEmpty(itemId)) return 0;
        return enhancementMap.TryGetValue(itemId, out int lvl)
            ? Mathf.Clamp(lvl, 0, ForgeEnhancementCatalog.MaxEnhancementLevel)
            : 0;
    }

    public void SetEnhancementLevel(ItemData item, int level)
    {
        if (item == null || string.IsNullOrEmpty(item.ItemId)) return;
        int clamped = Mathf.Clamp(level, 0, ForgeEnhancementCatalog.MaxEnhancementLevel);
        if (clamped <= 0) enhancementMap.Remove(item.ItemId);
        else enhancementMap[item.ItemId] = clamped;
        Changed?.Invoke();
    }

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

    public bool IsEquipped(ItemData item)
    {
        if (item == null || equippedItems == null) return false;
        for (int i = 0; i < equippedItems.Length; i++)
            if (equippedItems[i] == item) return true;
        return false;
    }

    public bool RepairItem(ItemData item)
    {
        if (item == null || item.Durability <= 0) return false;
        return RepairItem(item, GetMaxDurability(item));
    }

    public bool RepairItem(ItemData item, int newMaxDurability)
    {
        if (item == null || item.Durability <= 0) return false;
        int minFloor = ForgeEnhancementCatalog.GetMinEffectiveMaxDurability(item);
        int clampedMax = Mathf.Clamp(newMaxDurability, minFloor, item.Durability);
        if (GetDurability(item) >= GetMaxDurability(item) && clampedMax == GetMaxDurability(item))
            return false;

        maxDurabilityMap[item.ItemId] = clampedMax;
        durabilityMap[item.ItemId] = clampedMax;
        PlayerPrefs.SetInt(MaxDurabilityKeyPrefix + item.ItemId, clampedMax);
        PlayerPrefs.SetInt(DurabilityKeyPrefix + item.ItemId, clampedMax);
        PlayerPrefs.Save();
        Changed?.Invoke();
        return true;
    }

    public void RestoreFullMaxDurability(ItemData item)
    {
        if (item == null || item.Durability <= 0) return;
        maxDurabilityMap[item.ItemId] = item.Durability;
        durabilityMap[item.ItemId] = item.Durability;
        PlayerPrefs.SetInt(MaxDurabilityKeyPrefix + item.ItemId, item.Durability);
        PlayerPrefs.SetInt(DurabilityKeyPrefix + item.ItemId, item.Durability);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    public List<SavedItemDurability> CaptureDurabilities()
    {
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

    public void RestoreDurabilities(List<SavedItemDurability> saved)
    {
        if (saved == null) return;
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
            PlayerPrefs.SetInt(MaxDurabilityKeyPrefix + item.ItemId, max);
            PlayerPrefs.SetInt(DurabilityKeyPrefix + item.ItemId, cur);
        }
        Changed?.Invoke();
    }

    public int GetBaseMaxDurability(ItemData item) => item != null && item.Durability > 0 ? item.Durability : 0;

    public int GetMaxDurability(ItemData item)
    {
        if (item == null || item.Durability <= 0) return 0;
        int minFloor = ForgeEnhancementCatalog.GetMinEffectiveMaxDurability(item);
        if (maxDurabilityMap.TryGetValue(item.ItemId, out int val))
            return Mathf.Clamp(val, minFloor, item.Durability);
        int saved = PlayerPrefs.GetInt(MaxDurabilityKeyPrefix + item.ItemId, item.Durability);
        saved = Mathf.Clamp(saved, minFloor, item.Durability);
        maxDurabilityMap[item.ItemId] = saved;
        return saved;
    }

    public int GetDurability(ItemData item)
    {
        if (item == null || item.Durability <= 0) return 0;
        int max = GetMaxDurability(item);
        if (durabilityMap.TryGetValue(item.ItemId, out int val))
            return Mathf.Clamp(val, 0, max);
        int saved = PlayerPrefs.GetInt(DurabilityKeyPrefix + item.ItemId, max);
        saved = Mathf.Clamp(saved, 0, max);
        durabilityMap[item.ItemId] = saved;
        return saved;
    }

    public bool IsWeaponBroken(ItemData item)
    {
        return item != null && item.Category == ItemCategory.Weapon && item.Durability > 0 && GetDurability(item) <= 0;
    }

    public bool ConsumeWeaponDurability(ItemData item, int amount = 1)
    {
        return ConsumeItemDurability(item, amount);
    }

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
        PlayerPrefs.SetInt(DurabilityKeyPrefix + item.ItemId, next);
        if (next == 0 || next % 10 == 0)
            Changed?.Invoke();
        return true;
    }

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
        PlayerPrefs.DeleteKey(DurabilityKeyPrefix + item.ItemId);
        PlayerPrefs.DeleteKey(MaxDurabilityKeyPrefix + item.ItemId);
        PlayerPrefs.Save();

        if (notify)
        {
            ItemDestroyed?.Invoke(item);
            Changed?.Invoke();
        }
    }

    public void ConsumeArmorDurability(int amount = 1)
    {
        if (amount <= 0 || equippedItems == null) return;
        ItemData armor = GetEquipped(EquipmentSlot.Armor);
        ItemData helmet = GetEquipped(EquipmentSlot.Helmet);
        if (armor != null && armor.Durability > 0) ConsumeItemDurability(armor, amount);
        if (helmet != null && helmet.Durability > 0) ConsumeItemDurability(helmet, amount);
    }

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
                PlayerPrefs.SetInt(DurabilityKeyPrefix + item.ItemId, max);
                repaired = true;
            }
        }
        if (repaired)
        {
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
    public void RestoreEquipment(ItemData[] items)
    {
        equippedItems = (ItemData[])items.Clone();
        Changed?.Invoke();
    }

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
    public ItemData GetEquipped(EquipmentSlot slot)
    {
        int index = SlotToIndex(slot);
        return index >= 0 && index < equippedItems.Length ? equippedItems[index] : null;
    }

    public int AttackBonus => SumInt(item => ForgeEnhancementCatalog.GetEnhancedIntStat(item.AttackBonus, GetEnhancementLevel(item)));
    public int MagicPowerBonus => SumInt(item => ForgeEnhancementCatalog.GetEnhancedIntStat(item.MagicPowerBonus, GetEnhancementLevel(item)));
    public int HPBonus => SumInt(item => ForgeEnhancementCatalog.GetEnhancedIntStat(item.HPBonus, GetEnhancementLevel(item)));
    public int ManaBonus => SumInt(item => ForgeEnhancementCatalog.GetEnhancedIntStat(item.ManaBonus, GetEnhancementLevel(item)));
    public int DefenseBonus => SumInt(item => ForgeEnhancementCatalog.GetEnhancedIntStat(item.DefenseBonus, GetEnhancementLevel(item)));
    public int MagicDefenseBonus => SumInt(item => ForgeEnhancementCatalog.GetEnhancedIntStat(item.MagicDefenseBonus, GetEnhancementLevel(item)));
    public float CritRateBonus => SumFloat(item => item.CritRateBonus);
    public float CritDamageBonus => SumFloat(item => item.CritDamageBonus);
    public float AttackSpeedBonus => SumFloat(item => item.AttackSpeedBonus);
    public float MoveSpeedBonus => SumFloat(item => item.MoveSpeedBonus);
    public float CooldownRateBonus => SumFloat(item => item.CooldownRateBonus);
    public float LuckBonus => SumFloat(item => item.LuckBonus);

    private void Awake()
    {
        if (inventory == null)
            inventory = GetComponent<PlayerInventory>();
        if (equippedItems == null || equippedItems.Length != 5)
            equippedItems = new ItemData[5];
    }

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
