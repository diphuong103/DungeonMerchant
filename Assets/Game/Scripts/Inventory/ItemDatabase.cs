using System.Collections.Generic;
using UnityEngine;

// [BC-DATA] Kho tra cứu vật phẩm theo id (Dictionary) - ScriptableObject chứa danh sách ItemData.
[CreateAssetMenu(fileName = "ItemDatabase", menuName = "Dungeon Merchant/Items/Item Database")]
public class ItemDatabase : ScriptableObject
{
    [SerializeField] private List<ItemData> items = new List<ItemData>();

    private Dictionary<string, ItemData> itemsById;

    public IReadOnlyList<ItemData> Items => items;
    public int Count => items.Count;

    private void OnEnable()
    {
        BuildLookup();
    }

    private void OnValidate()
    {
        BuildLookup();
    }

public bool TryGet(string itemId, out ItemData item)
    {
        BuildLookup();
        item = null;
        return !string.IsNullOrWhiteSpace(itemId) &&
               itemsById.TryGetValue(itemId.Trim(), out item);
    }

    public ItemData Get(string itemId)
    {
        return TryGet(itemId, out ItemData item) ? item : null;
    }

    public void RebuildLookup()
    {
        BuildLookup();
    }

    private void BuildLookup()
    {
        if (itemsById == null)
        {
            itemsById = new Dictionary<string, ItemData>();
        }
        else
        {
            itemsById.Clear();
        }

        foreach (ItemData item in items)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.ItemId))
            {
                continue;
            }

            string key = item.ItemId.Trim();
            if (itemsById.ContainsKey(key))
            {
                Debug.LogError($"Duplicate item ID '{key}' in database '{name}'.", this);
                continue;
            }

            itemsById.Add(key, item);
        }
    }
}
