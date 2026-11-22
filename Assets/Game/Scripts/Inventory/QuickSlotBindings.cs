using System;

/// <summary>Fixed quick-slot item IDs; clearing inventory stacks never shifts other slots.</summary>
public sealed class QuickSlotBindings
{
    public const int Capacity = 4;
    private readonly string[] itemIds = new string[Capacity];

    public string Get(int index) => index >= 0 && index < Capacity ? itemIds[index] : null;

    public bool Assign(int index, string itemId)
    {
        if (index < 0 || index >= Capacity || string.IsNullOrEmpty(itemId)) return false;
        for (int i = 0; i < Capacity; i++)
            if (i != index && itemIds[i] == itemId) itemIds[i] = null;
        itemIds[index] = itemId;
        return true;
    }

    public bool Clear(int index)
    {
        if (index < 0 || index >= Capacity || string.IsNullOrEmpty(itemIds[index])) return false;
        itemIds[index] = null;
        return true;
    }

    public bool ClearItem(string itemId)
    {
        if (string.IsNullOrEmpty(itemId)) return false;
        bool changed = false;
        for (int i = 0; i < Capacity; i++)
            if (itemIds[i] == itemId) { itemIds[i] = null; changed = true; }
        return changed;
    }

    public bool Contains(string itemId) => !string.IsNullOrEmpty(itemId) && Array.IndexOf(itemIds, itemId) >= 0;
}
