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

    public static IReadOnlyList<TradeExchangeOffer> Offers
    {
        get
        {
            if (cached == null)
                Load();
            return cached;
        }
    }

    private static void Load()
    {
        TextAsset asset = Resources.Load<TextAsset>("TradeExchanges");
        TradeExchangeTable table = asset != null ? JsonUtility.FromJson<TradeExchangeTable>(asset.text) : null;
        cached = table != null && table.exchanges != null ? table.exchanges : Array.Empty<TradeExchangeOffer>();
    }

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
