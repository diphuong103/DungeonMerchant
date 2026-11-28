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

    public static bool CanCraft(CraftingRecipe recipe, PlayerInventory inventory, out string reason)
    {
        reason = string.Empty;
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

        if (recipe.goldCost > 0 && inventory.CountOf(GoldItemId) < recipe.goldCost)
        {
            reason = $"Thiếu Vàng ({inventory.CountOf(GoldItemId)} / {recipe.goldCost}).";
            return false;
        }

        if (recipe.ingredients != null)
        {
            for (int i = 0; i < recipe.ingredients.Length; i++)
            {
                CraftingIngredient ing = recipe.ingredients[i];
                if (ing == null || string.IsNullOrEmpty(ing.itemId) || ing.quantity <= 0)
                    continue;
                int owned = inventory.CountOf(ing.itemId);
                if (owned < ing.quantity)
                {
                    ItemData mat = inventory.Database.Get(ing.itemId);
                    string matName = mat != null ? mat.ItemName : ing.itemId;
                    reason = $"Thiếu {matName} ({owned} / {ing.quantity}).";
                    return false;
                }
            }
        }

        return true;
    }

    public static bool TryCraft(CraftingRecipe recipe, PlayerInventory inventory, PlayerQuestLog quests, out string message)
    {
        if (!CanCraft(recipe, inventory, out message))
            return false;

        ItemData output = inventory.Database.Get(recipe.outputItemId);
        int qty = Mathf.Max(1, recipe.outputQuantity);

        if (recipe.goldCost > 0 && !inventory.RemoveItem(GoldItemId, recipe.goldCost))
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
                if (!inventory.RemoveItem(ing.itemId, ing.quantity))
                {
                    Rollback(inventory, recipe.goldCost, removed);
                    message = "Không thể trừ nguyên liệu.";
                    return false;
                }
                removed.Add(ing);
            }
        }

        if (!inventory.AddItem(output, qty))
        {
            Rollback(inventory, recipe.goldCost, removed);
            message = "Túi đồ đã đầy, không thể nhận vật phẩm chế tạo.";
            return false;
        }

        if (quests != null)
            quests.NotifyEvent("craft:any");

        message = $"Đã chế tạo thành công: {output.ItemName}!";
        return true;
    }

    private static void Rollback(PlayerInventory inventory, int goldCost, List<CraftingIngredient> removed)
    {
        if (goldCost > 0)
            inventory.AddItem(GoldItemId, goldCost);
        for (int i = 0; i < removed.Count; i++)
            inventory.AddItem(removed[i].itemId, removed[i].quantity);
    }
}
