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

    public static bool CanExchange(TradeExchangeOffer offer, PlayerInventory inventory, out string reason)
    {
        reason = string.Empty;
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

        int owned = inventory.CountOf(offer.inputItemId);
        if (owned < offer.inputQuantity)
        {
            reason = $"Thiếu {input.ItemName} ({owned} / {offer.inputQuantity}).";
            return false;
        }

        return true;
    }

    public static bool TryExchange(TradeExchangeOffer offer, PlayerInventory inventory, out string message)
    {
        if (!CanExchange(offer, inventory, out message))
            return false;

        ItemData input = inventory.Database.Get(offer.inputItemId);
        ItemData output = inventory.Database.Get(offer.outputItemId);

        if (!inventory.RemoveItem(offer.inputItemId, offer.inputQuantity))
        {
            message = "Không thể trừ vật phẩm trao đổi.";
            return false;
        }

        bool added = offer.outputItemId == PlayerInventory.GoldItemId
            ? inventory.AddGold(offer.outputQuantity)
            : inventory.AddItem(output, offer.outputQuantity);

        if (!added)
        {
            inventory.AddItem(input, offer.inputQuantity);
            message = "Túi đồ đã đầy, không thể nhận vật phẩm.";
            return false;
        }

        message = $"Đã trao đổi: -{offer.inputQuantity}× {input.ItemName} → +{offer.outputQuantity}× {output.ItemName}!";
        return true;
    }
}
