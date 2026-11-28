using System;
using UnityEngine;

public sealed class PlayerEquipment : MonoBehaviour
{
    private const string DurabilityKeyPrefix = "DungeonMerchant.Durability.";
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private ItemData[] equippedItems = new ItemData[5];
    private readonly System.Collections.Generic.Dictionary<string, int> durabilityMap = new System.Collections.Generic.Dictionary<string, int>();

    public event Action Changed;
    public PlayerInventory Inventory => inventory;

    public int GetMaxDurability(ItemData item) => item != null && item.Durability > 0 ? item.Durability : 0;

    public int GetDurability(ItemData item)
    {
        if (item == null || item.Durability <= 0) return 0;
        if (durabilityMap.TryGetValue(item.ItemId, out int val))
            return Mathf.Clamp(val, 0, item.Durability);
        int saved = PlayerPrefs.GetInt(DurabilityKeyPrefix + item.ItemId, item.Durability);
        saved = Mathf.Clamp(saved, 0, item.Durability);
        durabilityMap[item.ItemId] = saved;
        return saved;
    }

    public bool IsWeaponBroken(ItemData item)
    {
        return item != null && item.Category == ItemCategory.Weapon && item.Durability > 0 && GetDurability(item) <= 0;
    }

    public bool ConsumeWeaponDurability(ItemData item, int amount = 1)
    {
        if (item == null || item.Durability <= 0 || amount <= 0) return true;
        int cur = GetDurability(item);
        if (cur <= 0) return false;
        int next = Mathf.Max(0, cur - amount);
        durabilityMap[item.ItemId] = next;
        PlayerPrefs.SetInt(DurabilityKeyPrefix + item.ItemId, next);
        if (next == 0 || next % 10 == 0)
            Changed?.Invoke();
        return true;
    }

    public void RepairAllEquippedWeapons()
    {
        if (equippedItems == null) return;
        bool repaired = false;
        for (int i = 0; i < equippedItems.Length; i++)
        {
            ItemData item = equippedItems[i];
            if (item == null || item.Durability <= 0) continue;
            if (GetDurability(item) < item.Durability)
            {
                durabilityMap[item.ItemId] = item.Durability;
                PlayerPrefs.SetInt(DurabilityKeyPrefix + item.ItemId, item.Durability);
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

    public int AttackBonus => SumInt(item => item.AttackBonus);
    public int MagicPowerBonus => SumInt(item => item.MagicPowerBonus);
    public int HPBonus => SumInt(item => item.HPBonus);
    public int ManaBonus => SumInt(item => item.ManaBonus);
    public int DefenseBonus => SumInt(item => item.DefenseBonus);
    public int MagicDefenseBonus => SumInt(item => item.MagicDefenseBonus);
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
