using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class InventoryStack
{
    [SerializeField] private ItemData item;
    [Min(1)]
    [SerializeField] private int quantity = 1;

    // Mô tả: Dữ liệu vật phẩm của ô chồng (stack).
    public ItemData Item => item;
    // Mô tả: Số lượng vật phẩm trong ô chồng.
    public int Quantity => quantity;

    // Mô tả: Tạo một ô chồng vật phẩm với số lượng ban đầu.
    public InventoryStack(ItemData item, int quantity)
    {
        this.item = item;
        this.quantity = quantity;
    }

    // Mô tả: Cộng thêm vào ô chồng tới giới hạn MaxStack; trả về phần còn thừa chưa cộng được.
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

    // Mô tả: Bớt số lượng khỏi ô chồng; trả false nếu không đủ.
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

// [TÌM] túi đồ
// [TIM] tui do
// [BC-INVENTORY] Túi đồ: danh sách ô (stack) + vàng, giới hạn sức chứa; event Changed để UI túi đồ vẽ lại.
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
    // Mô tả: Cơ sở dữ liệu vật phẩm (ItemDatabase) dùng để tra id.
    public ItemDatabase Database => database;
    // Mô tả: Số ô túi đồ tối đa.
    public int Capacity => capacity;
    // Mô tả: Danh sách các ô chồng vật phẩm (chỉ đọc).
    public IReadOnlyList<InventoryStack> Stacks => stacks;
    // Mô tả: Số vàng hiện có (vàng là vật phẩm I017 trong túi).
    public int Gold => CountOf(GoldItemId);
    // Mô tả: Số ô túi đã dùng, không tính vàng, vật phẩm nhiệm vụ và chìa khóa.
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

    // Mô tả: Vật phẩm có chiếm ô túi không: tiền tệ, vật phẩm nhiệm vụ và chìa khóa thì không.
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

    // Mô tả: Cộng vàng: dồn vào các ô vàng có sẵn rồi tạo ô mới nếu cần (vàng không chiếm ô túi).
    //   Chặn tràn int; báo sự kiện Changed để UI cập nhật.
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

    // Mô tả: Tiêu vàng: không đủ thì trả false, đủ thì trừ khỏi túi.
    public bool TrySpendGold(int amount)
    {
        if (amount <= 0) return true;
        if (Gold < amount) return false;
        return RemoveItem(GoldItemId, amount);
    }

    // Mô tả: Nâng sức chứa túi lên ít nhất 'minimum' ô (dùng khi nạp save có nhiều đồ hơn sức chứa).
    public void EnsureCapacity(int minimum)
    {
        if (minimum <= capacity) return;
        capacity = minimum;
        Changed?.Invoke();
    }

    // Mô tả: Khởi tạo túi đồ khi component được tạo.
    private void Awake() => Initialize();

    // Mô tả: Khởi tạo một lần: lấy ItemDatabase từ PlayerSaveSettings nếu chưa gán; túi trống thì cấp đồ khởi đầu.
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

    // Mô tả: Thay toàn bộ túi đồ bằng danh sách đọc từ file save và báo Changed.
    public void RestoreStacks(List<InventoryStack> savedStacks)
    {
        stacks = new List<InventoryStack>(savedStacks);
        Changed?.Invoke();
    }

    // Mô tả: Lấy ô chồng theo chỉ số (ngoài phạm vi thì trả null).
    public InventoryStack GetSlot(int index)
    {
        return index >= 0 && index < stacks.Count ? stacks[index] : null;
    }

    // Mô tả: Thêm vật phẩm theo id (tra trong ItemDatabase rồi gọi overload ItemData).
    public bool AddItem(string itemId, int amount = 1)
    {
        if (database == null || amount <= 0 || !database.TryGet(itemId, out ItemData item))
        {
            return false;
        }

        return AddItem(item, amount);
    }

    // [TÌM] thêm vật phẩm vào túi | nhặt vật phẩm
    // [TIM] them vat pham vao tui | nhat vat pham
    // [BC-INVENTORY] Thêm vật phẩm: cộng dồn vào ô cũ (tới maxStack) rồi mới mở ô mới; túi đầy -> trả false.
    // Mô tả: Thêm vật phẩm vào túi: kiểm tra trước đủ chỗ cho toàn bộ số lượng (không thêm dở dang),
    //   dồn vào ô cùng loại trước rồi mở ô mới. Vật phẩm không chiếm ô (vàng, nhiệm vụ) luôn thêm được.
    //   Thành công thì báo Changed.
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

    // Mô tả: Bớt vật phẩm theo id (tra ItemDatabase rồi gọi overload ItemData).
    public bool RemoveItem(string itemId, int amount = 1)
    {
        if (database == null || amount <= 0 || !database.TryGet(itemId, out ItemData item))
        {
            return false;
        }

        return RemoveItem(item, amount);
    }

    // Mô tả: Bớt vật phẩm: kiểm tra đủ tổng số lượng, trừ từ các ô cuối về đầu, ô hết thì xóa; báo Changed.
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

    // Mô tả: Đếm tổng số lượng của một vật phẩm (theo id) trong toàn bộ túi.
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

    // Mô tả: Cấp đồ khởi đầu cho nhân vật mới: các vật phẩm trong startingItemIds và vàng khởi đầu.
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

    // Mô tả: Trong Inspector: giữ sức chứa ít nhất 1 và không nhỏ hơn số ô đang dùng.
    private void OnValidate()
    {
        // Inspector validation must never discard authored items (currency uses no item slot).
        capacity = Mathf.Max(1, Mathf.Max(capacity, UsedItemSlots));
    }
}
