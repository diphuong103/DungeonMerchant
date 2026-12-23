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
    // Mô tả: Kiểm tra công thức đã mở chưa: cấp người chơi đủ (max của cấp công thức và cấp vật phẩm đích)
    //   và đã hoàn thành hầm ngục yêu cầu (nếu có). Trả lý do tiếng Việt khi bị khóa.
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

    // Mô tả: Danh sách công thức chế tạo (lazy load: lần đầu truy cập mới đọc file JSON).
    public static IReadOnlyList<CraftingRecipe> Recipes
    {
        get
        {
            if (cachedRecipes == null)
                Load();
            return cachedRecipes;
        }
    }

    // [BC-DATA][BC-CRAFT] Công thức chế tạo đọc từ Resources/CraftingRecipes.json bằng JsonUtility.
    // Mô tả: Đọc Resources/CraftingRecipes.json bằng JsonUtility; thiếu file thì dùng mảng rỗng.
    private static void Load()
    {
        TextAsset asset = Resources.Load<TextAsset>("CraftingRecipes");
        CraftingRecipeTable table = asset != null ? JsonUtility.FromJson<CraftingRecipeTable>(asset.text) : null;
        cachedRecipes = table != null && table.recipes != null ? table.recipes : Array.Empty<CraftingRecipe>();
    }

    // Mô tả: Số lần tối đa chế tạo được: giới hạn 10 với trang bị / 99 với vật phẩm khác,
    //   đồng thời bị giới hạn bởi vàng và số nguyên liệu đang có. Công thức bị khóa → 0.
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

    // Mô tả: Kiểm tra chế tạo được 1 lần không (gọi overload có số lần).
    public static bool CanCraft(CraftingRecipe recipe, PlayerInventory inventory, out string reason)
        => CanCraft(recipe, inventory, 1, out reason);

    // Mô tả: Kiểm tra chế tạo được 'times' lần không: túi đồ/công thức hợp lệ, vật phẩm đích tồn tại, đã mở khóa,
    //   đủ vàng và đủ từng nguyên liệu. Trả lý do (vd 'Thiếu Gỗ (2 / 5)').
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

    // Mô tả: Chế tạo 1 lần (gọi overload có số lần).
    public static bool TryCraft(CraftingRecipe recipe, PlayerInventory inventory, PlayerQuestLog quests, out string message)
        => TryCraft(recipe, inventory, quests, 1, out message);

    // [TÌM] chế tạo vật phẩm
    // [TIM] che tao vat pham
    // [BC-CRAFT] Chế tạo: kiểm tra đủ nguyên liệu + vàng -> trừ nguyên liệu -> thêm vật phẩm (Bia Lò Rèn).
    // Mô tả: Thực hiện chế tạo 'times' lần: trừ vàng, trừ từng nguyên liệu, thêm vật phẩm thành phẩm vào túi.
    //   Nếu bước nào thất bại (túi đầy...) thì hoàn lại vàng và nguyên liệu đã trừ (Rollback).
    //   Thành công thì báo sự kiện nhiệm vụ craft:any / craft:<id> / craft:consumable|weapon|armor.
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

    // Mô tả: Hoàn tác chế tạo dở dang: trả lại vàng và các nguyên liệu đã trừ.
    private static void Rollback(PlayerInventory inventory, int goldCost, List<CraftingIngredient> removed)
    {
        if (goldCost > 0)
            inventory.AddGold(goldCost);
        for (int i = 0; i < removed.Count; i++)
            inventory.AddItem(removed[i].itemId, removed[i].quantity);
    }
}
