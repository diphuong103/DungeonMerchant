using System;
using UnityEngine;

public sealed class PlayerEquipment : MonoBehaviour
{
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private ItemData[] equippedItems = new ItemData[5];

    public event Action Changed;
    public PlayerInventory Inventory => inventory;
    public void RestoreEquipment(ItemData[] items)
    {
        equippedItems = (ItemData[])items.Clone();
        Changed?.Invoke();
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

        var stats = GetComponent<DungeonMerchant.Player.PlayerStats>();
        if (stats != null && item.RequiredLevel > stats.Level)
            return false;

        if (inventory.CountOf(itemId) <= 0)
            return false;

        int index = SlotToIndex(item.EquipmentSlot);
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
        foreach (ItemData item in equippedItems)
            if (item != null) value += selector(item);
        return value;
    }

    private float SumFloat(Func<ItemData, float> selector)
    {
        float value = 0f;
        if (equippedItems == null) return value;
        foreach (ItemData item in equippedItems)
            if (item != null) value += selector(item);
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
