using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class TradeExchangeOffer
{
    public string id;
    public string title;
    public string inputItemId;
    public int inputQuantity = 1;
    public int goldFee;
    public string outputItemId;
    public int outputQuantity = 1;
}

[Serializable]
public sealed class TradeExchangeTable
{
    public TradeExchangeOffer[] exchanges = Array.Empty<TradeExchangeOffer>();
}

public static class TradeExchangeCatalog
{
    private static TradeExchangeOffer[] cached;

    // Mô tả: Danh sách gói trao đổi (lazy load: lần đầu truy cập mới đọc file JSON).
    public static IReadOnlyList<TradeExchangeOffer> Offers
    {
        get
        {
            if (cached == null)
                Load();
            return cached;
        }
    }

    // Mô tả: Đọc Resources/TradeExchanges.json bằng JsonUtility; file thiếu hoặc lỗi thì dùng danh sách rỗng.
    private static void Load()
    {
        TextAsset asset = Resources.Load<TextAsset>("TradeExchanges");
        TradeExchangeTable table = asset != null ? JsonUtility.FromJson<TradeExchangeTable>(asset.text) : null;
        cached = table != null && table.exchanges != null ? table.exchanges : Array.Empty<TradeExchangeOffer>();
    }

    // Mô tả: Tính số lần tối đa có thể đổi một gói: min(số nguyên liệu / số cần mỗi lần, vàng / phí mỗi lần).
    public static int GetMaxExchangeCount(TradeExchangeOffer offer, PlayerInventory inventory)
    {
        if (offer == null || inventory == null || offer.inputQuantity <= 0)
            return 0;

        int byItem = inventory.CountOf(offer.inputItemId) / offer.inputQuantity;
        if (offer.goldFee > 0)
        {
            int byGold = inventory.Gold / offer.goldFee;
            return Mathf.Max(0, Mathf.Min(byItem, byGold));
        }

        return Mathf.Max(0, byItem);
    }

    // Mô tả: Kiểm tra đổi được 'times' lần không: gói và vật phẩm hợp lệ, đủ nguyên liệu, đủ vàng phí.
    //   Trả về false kèm lý do (tiếng Việt) để hiện cho người chơi.
    public static bool CanExchange(TradeExchangeOffer offer, PlayerInventory inventory, int times, out string reason)
    {
        reason = string.Empty;
        times = Mathf.Max(1, times);
        if (offer == null || inventory == null || inventory.Database == null)
        {
            reason = "Không tìm thấy túi đồ hoặc gói trao đổi.";
            return false;
        }

        ItemData input = inventory.Database.Get(offer.inputItemId);
        ItemData output = inventory.Database.Get(offer.outputItemId);
        if (input == null || output == null)
        {
            reason = "Vật phẩm trao đổi không hợp lệ.";
            return false;
        }

        int needInput = offer.inputQuantity * times;
        int owned = inventory.CountOf(offer.inputItemId);
        if (owned < needInput)
        {
            reason = $"Thiếu {input.ItemName} ({owned} / {needInput}).";
            return false;
        }

        int needGold = offer.goldFee * times;
        if (needGold > 0 && inventory.Gold < needGold)
        {
            reason = $"Thiếu Vàng phí giao dịch ({inventory.Gold:N0} / {needGold:N0}).";
            return false;
        }

        return true;
    }

    // [TÌM] trao đổi vật phẩm
    // [TIM] trao doi vat pham
    // [BC-CRAFT] Trao đổi nguyên liệu lấy vật phẩm (Bia Giao Thương); dữ liệu Resources/TradeExchanges.json.
    // Mô tả: Thực hiện trao đổi ở Bia Giao Thương: kiểm tra -> trừ vàng phí -> trừ nguyên liệu -> thêm vật phẩm nhận được (hoặc vàng).
    //   Bước nào thất bại thì hoàn lại những gì đã trừ (giống giao dịch: hoặc thành công hết, hoặc không mất gì).
    //   Trả về thông báo kết quả cho UI.
    public static bool TryExchange(TradeExchangeOffer offer, PlayerInventory inventory, int times, out string message)
    {
        times = Mathf.Max(1, times);
        if (!CanExchange(offer, inventory, times, out message))
            return false;

        ItemData input = inventory.Database.Get(offer.inputItemId);
        ItemData output = inventory.Database.Get(offer.outputItemId);
        int needInput = offer.inputQuantity * times;
        int needGold = offer.goldFee * times;
        int gainOutput = offer.outputQuantity * times;

        if (needGold > 0 && !inventory.TrySpendGold(needGold))
        {
            message = "Không thể trừ phí Vàng.";
            return false;
        }

        if (!inventory.RemoveItem(offer.inputItemId, needInput))
        {
            if (needGold > 0) inventory.AddGold(needGold);
            message = "Không thể trừ vật phẩm trao đổi.";
            return false;
        }

        bool added = offer.outputItemId == PlayerInventory.GoldItemId
            ? inventory.AddGold(gainOutput)
            : inventory.AddItem(output, gainOutput);

        if (!added)
        {
            inventory.AddItem(input, needInput);
            if (needGold > 0) inventory.AddGold(needGold);
            message = "Túi đồ đã đầy, không thể nhận vật phẩm.";
            return false;
        }

        message = $"Đã trao đổi: -{needInput}× {input.ItemName}" +
                  (needGold > 0 ? $" (-{needGold:N0} Vàng)" : "") +
                  $" → +{gainOutput}× {output.ItemName}!";
        return true;
    }
}
