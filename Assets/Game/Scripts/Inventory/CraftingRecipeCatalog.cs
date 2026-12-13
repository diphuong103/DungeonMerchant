using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class CraftingIngredient
{
    public string itemId;
    public int quantity;
}

[Serializable]
public sealed class CraftingRecipe
{
    public int requiredLevel = 1;
    public string requiredDungeonClear;
    public string outputItemId;
    public int outputQuantity = 1;
    public int goldCost;
    public CraftingIngredient[] ingredients = Array.Empty<CraftingIngredient>();
}

[Serializable]
public sealed class CraftingRecipeTable
{
    public CraftingRecipe[] recipes = Array.Empty<CraftingRecipe>();
}

public static class CraftingRecipeCatalog
{
    public const string GoldItemId = "I017";
    public static bool IsUnlocked(CraftingRecipe recipe, PlayerInventory inventory, out string reason)
    {
        reason = string.Empty;
        if (recipe == null || inventory == null || inventory.Database == null)
        {
            reason = "Không tìm thấy công thức hoặc túi đồ.";
            return false;
        }
        var output = inventory.Database.Get(recipe.outputItemId);
        int required = Mathf.Max(1, recipe.requiredLevel, output != null ? output.RequiredLevel : 1);
        var stats = inventory.GetComponent<DungeonMerchant.Player.PlayerStats>();
        if ((stats != null ? stats.Level : 1) < required)
        {
            reason = $"Công thức mở khóa ở Cấp {required}.";
            return false;
        }
        if (!string.IsNullOrEmpty(recipe.requiredDungeonClear) &&
            !Cainos.PixelArtTopDown_Basic.WorldMapProgress.IsCleared(recipe.requiredDungeonClear))
        {
            reason = "Cần hoàn thành hầm ngục: " + recipe.requiredDungeonClear;
            return false;
        }
        return true;
    }
    private static CraftingRecipe[] cachedRecipes;

    public static IReadOnlyList<CraftingRecipe> Recipes
    {
        get
        {
            if (cachedRecipes == null)
                Load();
            return cachedRecipes;
        }
    }

    private static void Load()
    {
        TextAsset asset = Resources.Load<TextAsset>("CraftingRecipes");
        CraftingRecipeTable table = asset != null ? JsonUtility.FromJson<CraftingRecipeTable>(asset.text) : null;
        cachedRecipes = table != null && table.recipes != null ? table.recipes : Array.Empty<CraftingRecipe>();
    }

    public static int GetMaxCraftable(CraftingRecipe recipe, PlayerInventory inventory)
    {
        if (!IsUnlocked(recipe, inventory, out _)) return 0;
        if (recipe == null || inventory == null || inventory.Database == null)
            return 0;

        ItemData output = inventory.Database.Get(recipe.outputItemId);
        if (output == null)
            return 0;

        int maxTimes = output.IsEquipment ? 10 : 99;
        if (recipe.goldCost > 0)
            maxTimes = Mathf.Min(maxTimes, inventory.Gold / recipe.goldCost);

        if (recipe.ingredients != null)
        {
            for (int i = 0; i < recipe.ingredients.Length; i++)
            {
                CraftingIngredient ing = recipe.ingredients[i];
                if (ing == null || string.IsNullOrEmpty(ing.itemId) || ing.quantity <= 0)
                    continue;
                int owned = inventory.CountOf(ing.itemId);
                maxTimes = Mathf.Min(maxTimes, owned / ing.quantity);
            }
        }

        return Mathf.Max(0, maxTimes);
    }

    public static bool CanCraft(CraftingRecipe recipe, PlayerInventory inventory, out string reason)
        => CanCraft(recipe, inventory, 1, out reason);

    public static bool CanCraft(CraftingRecipe recipe, PlayerInventory inventory, int times, out string reason)
    {
        reason = string.Empty;
        times = Mathf.Max(1, times);
        if (recipe == null || inventory == null || inventory.Database == null)
        {
            reason = "Không tìm thấy túi đồ hoặc công thức.";
            return false;
        }

        ItemData output = inventory.Database.Get(recipe.outputItemId);
        if (output == null)
        {
            reason = "Vật phẩm đích không tồn tại.";
            return false;
        }

        if (!IsUnlocked(recipe, inventory, out reason)) return false;

        int totalGold = recipe.goldCost * times;
        if (totalGold > 0 && inventory.Gold < totalGold)
        {
            reason = $"Thiếu Vàng ({inventory.Gold:N0} / {totalGold:N0}).";
            return false;
        }

        if (recipe.ingredients != null)
        {
            for (int i = 0; i < recipe.ingredients.Length; i++)
            {
                CraftingIngredient ing = recipe.ingredients[i];
                if (ing == null || string.IsNullOrEmpty(ing.itemId) || ing.quantity <= 0)
                    continue;
                int required = ing.quantity * times;
                int owned = inventory.CountOf(ing.itemId);
                if (owned < required)
                {
                    ItemData mat = inventory.Database.Get(ing.itemId);
                    string matName = mat != null ? mat.ItemName : ing.itemId;
                    reason = $"Thiếu {matName} ({owned} / {required}).";
                    return false;
                }
            }
        }

        return true;
    }

    public static bool TryCraft(CraftingRecipe recipe, PlayerInventory inventory, PlayerQuestLog quests, out string message)
        => TryCraft(recipe, inventory, quests, 1, out message);

    public static bool TryCraft(CraftingRecipe recipe, PlayerInventory inventory, PlayerQuestLog quests, int times, out string message)
    {
        times = Mathf.Max(1, times);
        if (!CanCraft(recipe, inventory, times, out message))
            return false;

        ItemData output = inventory.Database.Get(recipe.outputItemId);
        int qty = Mathf.Max(1, recipe.outputQuantity) * times;
        int totalGold = recipe.goldCost * times;

        if (totalGold > 0 && !inventory.TrySpendGold(totalGold))
        {
            message = "Không thể trừ Vàng.";
            return false;
        }

        List<CraftingIngredient> removed = new List<CraftingIngredient>();
        if (recipe.ingredients != null)
        {
            for (int i = 0; i < recipe.ingredients.Length; i++)
            {
                CraftingIngredient ing = recipe.ingredients[i];
                if (ing == null || string.IsNullOrEmpty(ing.itemId) || ing.quantity <= 0)
                    continue;
                int required = ing.quantity * times;
                if (!inventory.RemoveItem(ing.itemId, required))
                {
                    Rollback(inventory, totalGold, removed);
                    message = "Không thể trừ nguyên liệu.";
                    return false;
                }
                removed.Add(new CraftingIngredient { itemId = ing.itemId, quantity = required });
            }
        }

        if (!inventory.AddItem(output, qty))
        {
            Rollback(inventory, totalGold, removed);
            message = "Túi đồ đã đầy, không thể nhận vật phẩm chế tạo.";
            return false;
        }

        if (quests != null)
        {
            quests.NotifyEvent("craft:any", times);
            if (output != null)
            {
                quests.NotifyEvent("craft:" + output.ItemId, times);
                if (output.IsConsumable)
                    quests.NotifyEvent("craft:consumable", times);
                else if (output.Category == ItemCategory.Weapon)
                    quests.NotifyEvent("craft:weapon", times);
                else if (output.Category == ItemCategory.Armor || output.Category == ItemCategory.Helmet)
                    quests.NotifyEvent("craft:armor", times);
            }
        }

        message = qty > 1
            ? $"Đã chế tạo thành công: {output.ItemName} ×{qty}!"
            : $"Đã chế tạo thành công: {output.ItemName}!";
        return true;
    }

    private static void Rollback(PlayerInventory inventory, int goldCost, List<CraftingIngredient> removed)
    {
        if (goldCost > 0)
            inventory.AddGold(goldCost);
        for (int i = 0; i < removed.Count; i++)
            inventory.AddItem(removed[i].itemId, removed[i].quantity);
    }
}
