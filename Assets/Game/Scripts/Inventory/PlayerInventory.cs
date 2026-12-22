using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class InventoryStack
{
    [SerializeField] private ItemData item;
    [Min(1)]
    [SerializeField] private int quantity = 1;

    public ItemData Item => item;
    public int Quantity => quantity;

    public InventoryStack(ItemData item, int quantity)
    {
        this.item = item;
        this.quantity = quantity;
    }

    public int Add(int amount)
    {
        if (item == null || amount <= 0)
        {
            return amount;
        }

        int space = Mathf.Max(0, item.MaxStack - quantity);
        int added = Mathf.Min(space, amount);
        quantity += added;
        return amount - added;
    }

    public bool Remove(int amount)
    {
        if (amount <= 0 || amount > quantity)
        {
            return false;
        }

        quantity -= amount;
        return true;
    }
}

public sealed class PlayerInventory : MonoBehaviour
{
    public const string GoldItemId = "I017";

    [SerializeField] private ItemDatabase database;
    [Min(1)]
    [SerializeField] private int capacity = 20;
    [SerializeField] private List<InventoryStack> stacks = new List<InventoryStack>();
    [SerializeField] private string[] startingItemIds = { "I111", "I127", "I130" };
    [SerializeField, Min(0)] private int startingGold = 150;
    private bool initialized;

    public event Action Changed;
    public ItemDatabase Database => database;
    public int Capacity => capacity;
    public IReadOnlyList<InventoryStack> Stacks => stacks;
    public int Gold => CountOf(GoldItemId);
    public int UsedItemSlots
    {
        get
        {
            int count = 0;
            for (int i = 0; i < stacks.Count; i++)
                if (stacks[i] != null && CountsTowardCapacity(stacks[i].Item))
                    count++;
            return count;
        }
    }

    /// <summary>
    /// Currency, quest and key items never occupy a bag slot, so a full bag can
    /// neither lose gold nor block story progression (seal keys, quest tokens).
    /// </summary>
    public static bool CountsTowardCapacity(ItemData item)
    {
        return item != null
            && item.Category != ItemCategory.Currency
            && item.Category != ItemCategory.QuestItem
            && item.Category != ItemCategory.KeyItem;
    }

    public bool AddGold(int amount)
    {
        if (amount <= 0 || database == null || !database.TryGet(GoldItemId, out ItemData goldItem))
            return false;

        // Currency is outside the bag limit. Preflight prevents silent truncation/overflow.
        if (goldItem.MaxStack < 1 || (long)Gold + amount > int.MaxValue) return false;
        int remaining = amount;
        foreach (InventoryStack stack in stacks)
            if (stack.Item == goldItem) remaining = stack.Add(remaining);
        while (remaining > 0)
        {
            int added = Mathf.Min(goldItem.MaxStack, remaining);
            stacks.Add(new InventoryStack(goldItem, added));
            remaining -= added;
        }
        Changed?.Invoke();
        return true;
    }

    public bool TrySpendGold(int amount)
    {
        if (amount <= 0) return true;
        if (Gold < amount) return false;
        return RemoveItem(GoldItemId, amount);
    }

    public void EnsureCapacity(int minimum)
    {
        if (minimum <= capacity) return;
        capacity = minimum;
        Changed?.Invoke();
    }

    private void Awake() => Initialize();

    public void Initialize()
    {
        if (initialized) return;
        initialized = true;
        if (database == null)
        {
            PlayerSaveSettings settings = Resources.Load<PlayerSaveSettings>("PlayerSaveSettings");
            if (settings != null) database = settings.ItemDatabase;
        }
        if (stacks.Count == 0)
        {
            SeedStartingItems();
        }
    }

    public void RestoreStacks(List<InventoryStack> savedStacks)
    {
        stacks = new List<InventoryStack>(savedStacks);
        Changed?.Invoke();
    }

    public InventoryStack GetSlot(int index)
    {
        return index >= 0 && index < stacks.Count ? stacks[index] : null;
    }

    public bool AddItem(string itemId, int amount = 1)
    {
        if (database == null || amount <= 0 || !database.TryGet(itemId, out ItemData item))
        {
            return false;
        }

        return AddItem(item, amount);
    }

    public bool AddItem(ItemData item, int amount = 1)
    {
        if (item == null || item.MaxStack < 1 || amount <= 0)
        {
            return false;
        }

        bool usesBagSlots = CountsTowardCapacity(item);
        if (usesBagSlots)
        {
            long available = (long)Mathf.Max(0, capacity - UsedItemSlots) * item.MaxStack;
            foreach (InventoryStack stack in stacks)
                if (stack.Item == item)
                    available += Mathf.Max(0, item.MaxStack - stack.Quantity);
            if (available < amount) return false;
        }

        int remaining = amount;
        foreach (InventoryStack stack in stacks)
        {
            if (stack.Item == item)
            {
                remaining = stack.Add(remaining);
                if (remaining == 0)
                {
                    Changed?.Invoke();
                    return true;
                }
            }
        }

        while (remaining > 0 && (!usesBagSlots || UsedItemSlots < capacity))
        {
            int stackAmount = Mathf.Min(item.MaxStack, remaining);
            stacks.Add(new InventoryStack(item, stackAmount));
            remaining -= stackAmount;
        }

        bool success = remaining == 0;
        if (success)
        {
            Changed?.Invoke();
        }
        return success;
    }

    public bool RemoveItem(string itemId, int amount = 1)
    {
        if (database == null || amount <= 0 || !database.TryGet(itemId, out ItemData item))
        {
            return false;
        }

        return RemoveItem(item, amount);
    }

    public bool RemoveItem(ItemData item, int amount = 1)
    {
        if (item == null || amount <= 0)
        {
            return false;
        }

        int available = 0;
        foreach (InventoryStack stack in stacks)
            if (stack.Item == item) available += stack.Quantity;
        if (available < amount) return false;

        int remaining = amount;
        for (int i = stacks.Count - 1; i >= 0 && remaining > 0; i--)
        {
            InventoryStack stack = stacks[i];
            if (stack.Item != item) continue;
            int removed = Mathf.Min(remaining, stack.Quantity);
            stack.Remove(removed);
            remaining -= removed;

            if (stack.Quantity == 0)
            {
                stacks.RemoveAt(i);
            }

        }
        Changed?.Invoke();
        return true;
    }

    public int CountOf(string itemId)
    {
        if (database == null || !database.TryGet(itemId, out ItemData item))
        {
            return 0;
        }

        int total = 0;
        foreach (InventoryStack stack in stacks)
        {
            if (stack.Item == item)
            {
                total += stack.Quantity;
            }
        }
        return total;
    }

    private void SeedStartingItems()
    {
        foreach (string itemId in startingItemIds)
        {
            AddItem(itemId, 1);
        }
        if (startingGold > 0 && Gold == 0)
        {
            AddGold(startingGold);
        }
    }

    private void OnValidate()
    {
        // Inspector validation must never discard authored items (currency uses no item slot).
        capacity = Mathf.Max(1, Mathf.Max(capacity, UsedItemSlots));
    }
}
