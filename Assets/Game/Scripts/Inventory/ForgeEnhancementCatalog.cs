using System;
using UnityEngine;

public readonly struct ForgeEnhancementCost
{
    public readonly string MaterialItemId;
    public readonly int MaterialQuantity;
    public readonly int GoldCost;

    // Mô tả: Chi phí cường hóa một cấp: id nguyên liệu, số lượng nguyên liệu và vàng.
    public ForgeEnhancementCost(string materialItemId, int materialQuantity, int goldCost)
    {
        MaterialItemId = materialItemId;
        MaterialQuantity = materialQuantity;
        GoldCost = goldCost;
    }
}

public readonly struct ForgeRepairPreview
{
    public readonly int CurrentDurability;
    public readonly int CurrentMaxDurability;
    public readonly int BaseMaxDurability;
    public readonly int MaxDurabilityLoss;
    public readonly int NewMaxDurability;
    public readonly int GoldCost;
    public readonly bool AtMinimumCap;

    // Mô tả: Thông tin xem trước khi sửa: độ bền hiện tại/tối đa, độ bền gốc, độ bền tối đa bị mất,
    //   độ bền tối đa mới, giá vàng và đã chạm mức tối thiểu chưa.
    public ForgeRepairPreview(int cur, int curMax, int baseMax, int loss, int newMax, int goldCost, bool atMin)
    {
        CurrentDurability = cur;
        CurrentMaxDurability = curMax;
        BaseMaxDurability = baseMax;
        MaxDurabilityLoss = loss;
        NewMaxDurability = newMax;
        GoldCost = goldCost;
        AtMinimumCap = atMin;
    }
}

public static class ForgeEnhancementCatalog
{
    public const int MaxEnhancementLevel = 5;

    // Bonus multipliers per enhancement level (+0 .. +5)
    private static readonly float[] StatBonusRatios = { 0f, 0.12f, 0.25f, 0.40f, 0.60f, 0.85f };

    // Mô tả: Chỉ số sau cường hóa: cộng thêm 12/25/40/60/85% chỉ số gốc theo cấp +1..+5 (ít nhất +cấp).
    public static int GetEnhancedIntStat(int baseValue, int enhancementLevel)
    {
        if (baseValue <= 0 || enhancementLevel <= 0)
            return baseValue;

        int clamped = Mathf.Clamp(enhancementLevel, 0, MaxEnhancementLevel);
        int bonus = Mathf.Max(clamped, Mathf.RoundToInt(baseValue * StatBonusRatios[clamped]));
        return baseValue + bonus;
    }

    // Mô tả: Lượng chỉ số được cộng thêm nhờ cường hóa (sau trừ trước).
    public static int GetEnhancementIntDelta(int baseValue, int enhancementLevel)
    {
        return GetEnhancedIntStat(baseValue, enhancementLevel) - baseValue;
    }

    // Mô tả: Chi phí lên cấp kế tiếp: nguyên liệu theo độ hiếm/loại, số lượng = 1 + cấp mới,
    //   vàng = (20 + trọng số độ hiếm × 15) × cấp mới.
    public static ForgeEnhancementCost GetEnhancementCost(ItemData item, int currentLevel)
    {
        int nextLevel = Mathf.Clamp(currentLevel + 1, 1, MaxEnhancementLevel);
        string materialId = ResolveEnhancementMaterialId(item, nextLevel);
        int rarityWeight = GetRarityWeight(item != null ? item.Rarity : ItemRarity.Common);
        int materialQty = 1 + nextLevel;
        int goldCost = (20 + rarityWeight * 15) * nextLevel;
        return new ForgeEnhancementCost(materialId, materialQty, goldCost);
    }

    // Mô tả: Chọn nguyên liệu cường hóa theo độ hiếm, loại (giáp/mũ hay vũ khí) và cấp (từ +4 dùng nguyên liệu cao hơn).
    private static string ResolveEnhancementMaterialId(ItemData item, int nextLevel)
    {
        if (item == null) return "I101";

        // Armor & Helmet favor cloth/bronze at lower levels; Weapons/Accessories favor wood/stone/iron/soulstone
        bool isClothOrArmor = item.Category == ItemCategory.Armor || item.Category == ItemCategory.Helmet;
        switch (item.Rarity)
        {
            case ItemRarity.Common:
                return nextLevel >= 4 ? (isClothOrArmor ? "I103" : "I102") : (isClothOrArmor ? "I105" : "I101");
            case ItemRarity.Uncommon:
                return nextLevel >= 4 ? "I104" : (isClothOrArmor ? "I103" : "I102");
            case ItemRarity.Rare:
                return nextLevel >= 4 ? "I106" : "I104";
            default:
                return "I106";
        }
    }

    // Mô tả: Trọng số độ hiếm dùng tính giá: Thường 1, Khá 2, Hiếm 4, Sử thi 6, Huyền thoại 9, Thần thoại 12.
    private static int GetRarityWeight(ItemRarity rarity)
    {
        switch (rarity)
        {
            case ItemRarity.Common: return 1;
            case ItemRarity.Uncommon: return 2;
            case ItemRarity.Rare: return 4;
            case ItemRarity.Epic: return 6;
            case ItemRarity.Legendary: return 9;
            case ItemRarity.Mythic: return 12;
            default: return 1;
        }
    }

    // Mô tả: Kiểm tra cường hóa được không: là trang bị, chưa đạt +5, đủ nguyên liệu và vàng; trả lý do tiếng Việt.
    public static bool CanEnhance(ItemData item, int currentLevel, PlayerInventory inventory, out string reason)
    {
        reason = string.Empty;
        if (item == null || !item.IsEquipment)
        {
            reason = "Vật phẩm này không thể cường hóa.";
            return false;
        }
        if (currentLevel >= MaxEnhancementLevel)
        {
            reason = $"Trang bị đã đạt cấp tối đa (+{MaxEnhancementLevel}).";
            return false;
        }
        if (inventory == null || inventory.Database == null)
        {
            reason = "Không tìm thấy túi đồ.";
            return false;
        }

        ForgeEnhancementCost cost = GetEnhancementCost(item, currentLevel);
        int ownedMat = inventory.CountOf(cost.MaterialItemId);
        if (ownedMat < cost.MaterialQuantity)
        {
            ItemData mat = inventory.Database.Get(cost.MaterialItemId);
            string matName = mat != null ? mat.ItemName : cost.MaterialItemId;
            reason = $"Thiếu {matName} ({ownedMat} / {cost.MaterialQuantity}).";
            return false;
        }
        if (inventory.Gold < cost.GoldCost)
        {
            reason = $"Thiếu Vàng ({inventory.Gold:N0} / {cost.GoldCost:N0}).";
            return false;
        }

        return true;
    }

    // [TÌM] cường hóa trang bị
    // [TIM] cuong hoa trang bi
    // [BC-CRAFT] Cường hóa trang bị: tốn vàng/nguyên liệu, tăng cấp cường hóa (có giới hạn tối đa).
    // Mô tả: Cường hóa trang bị tại lò rèn: trừ vàng, trừ nguyên liệu (lỗi thì hoàn vàng), tăng cấp cường hóa,
    //   hồi phục đầy độ bền tối đa và báo nhiệm vụ 'enhance:any'.
    public static bool TryEnhance(ItemData item, PlayerInventory inventory, PlayerEquipment equipment, PlayerQuestLog quests, out string message)
    {
        if (equipment == null)
        {
            message = "Không tìm thấy hệ thống trang bị.";
            return false;
        }

        int currentLevel = equipment.GetEnhancementLevel(item);
        if (!CanEnhance(item, currentLevel, inventory, out message))
            return false;

        ForgeEnhancementCost cost = GetEnhancementCost(item, currentLevel);
        if (cost.GoldCost > 0 && !inventory.TrySpendGold(cost.GoldCost))
        {
            message = "Không thể trừ Vàng.";
            return false;
        }

        if (cost.MaterialQuantity > 0 && !inventory.RemoveItem(cost.MaterialItemId, cost.MaterialQuantity))
        {
            if (cost.GoldCost > 0) inventory.AddGold(cost.GoldCost);
            message = "Không thể trừ nguyên liệu.";
            return false;
        }

        int nextLevel = currentLevel + 1;
        equipment.SetEnhancementLevel(item, nextLevel);
        if (item.Durability > 0)
            equipment.RestoreFullMaxDurability(item);

        if (quests != null)
            quests.NotifyEvent("enhance:any");

        message = item.Durability > 0
            ? $"Cường hóa thành công: {item.ItemName} +{nextLevel}! (Hồi phục độ bền tối đa {item.Durability}/{item.Durability})"
            : $"Cường hóa thành công: {item.ItemName} +{nextLevel}!";
        return true;
    }

    // Mô tả: Độ bền tối đa thấp nhất sau nhiều lần sửa: 25% độ bền gốc (ít nhất 10).
    public static int GetMinEffectiveMaxDurability(ItemData item)
    {
        if (item == null || item.Durability <= 0) return 0;
        int floor = Mathf.RoundToInt(item.Durability * 0.25f);
        return Mathf.Clamp(Mathf.Max(10, floor), 1, item.Durability);
    }

    // Mô tả: Tỉ lệ độ bền tối đa có thể mất mỗi lần sửa theo độ hiếm (Thường 12.5% → cao cấp 4%).
    private static float GetRepairMaxLossRate(ItemRarity rarity)
    {
        switch (rarity)
        {
            case ItemRarity.Common: return 0.125f;
            case ItemRarity.Uncommon: return 0.10f;
            case ItemRarity.Rare: return 0.08f;
            case ItemRarity.Epic: return 0.06f;
            default: return 0.04f;
        }
    }

    // Mô tả: Tính trước kết quả sửa: độ bền tối đa giảm theo nửa lượng hao hụt (giới hạn theo độ hiếm),
    //   cường hóa mỗi cấp giảm 10% lượng mất, không thấp hơn mức tối thiểu; giá vàng theo điểm cần sửa và độ hiếm.
    public static ForgeRepairPreview GetRepairPreview(ItemData item, PlayerEquipment equipment)
    {
        if (item == null || item.Durability <= 0 || equipment == null)
            return default;

        int baseMax = item.Durability;
        int curMax = equipment.GetMaxDurability(item);
        int cur = equipment.GetDurability(item);
        int minFloor = GetMinEffectiveMaxDurability(item);
        int missing = Mathf.Max(0, curMax - cur);
        if (missing <= 0)
            return new ForgeRepairPreview(cur, curMax, baseMax, 0, curMax, 0, curMax <= minFloor);

        int capLoss = Mathf.Max(1, Mathf.RoundToInt(baseMax * GetRepairMaxLossRate(item.Rarity)));
        int scaledLoss = Mathf.Clamp(Mathf.RoundToInt(missing * 0.5f), 1, capLoss);
        int enhanceLvl = equipment.GetEnhancementLevel(item);
        float enhanceFactor = Mathf.Clamp01(1f - enhanceLvl * 0.10f);
        int rawLoss = Mathf.Max(1, Mathf.RoundToInt(scaledLoss * enhanceFactor));

        int newMax = Mathf.Max(minFloor, curMax - rawLoss);
        int actualLoss = Mathf.Max(0, curMax - newMax);
        float perPointRate = 0.35f + GetRarityWeight(item.Rarity) * 0.15f;
        int goldCost = Mathf.Max(5, Mathf.CeilToInt(missing * perPointRate));

        return new ForgeRepairPreview(cur, curMax, baseMax, actualLoss, newMax, goldCost, newMax <= minFloor);
    }

    // Mô tả: Giá vàng sửa theo độ bền gốc (cách tính cũ): số điểm thiếu × (0.35 + trọng số hiếm × 0.15), ít nhất 5.
    public static int GetRepairCost(ItemData item, int currentDurability)
    {
        if (item == null || item.Durability <= 0)
            return 0;

        int missing = Mathf.Max(0, item.Durability - Mathf.Clamp(currentDurability, 0, item.Durability));
        if (missing <= 0)
            return 0;

        float perPointRate = 0.35f + GetRarityWeight(item.Rarity) * 0.15f;
        return Mathf.Max(5, Mathf.CeilToInt(missing * perPointRate));
    }

    // Mô tả: Kiểm tra sửa được không: trang bị có độ bền, vũ khí chưa về 0, chưa đầy và đủ vàng; trả giá và lý do.
    public static bool CanRepair(ItemData item, PlayerEquipment equipment, PlayerInventory inventory, out int goldCost, out string reason)
    {
        goldCost = 0;
        reason = string.Empty;
        if (item == null || item.Durability <= 0 || equipment == null || inventory == null)
        {
            reason = "Trang bị này không cần sửa chữa.";
            return false;
        }

        ForgeRepairPreview preview = GetRepairPreview(item, equipment);
        if (preview.CurrentDurability < 1 && item.Category == ItemCategory.Weapon)
        {
            reason = "Trang bị đã hết độ bền (0) — không thể sửa chữa.";
            return false;
        }
        if (preview.CurrentDurability >= preview.CurrentMaxDurability)
        {
            reason = "Độ bền đã đầy — không cần sửa.";
            return false;
        }

        goldCost = preview.GoldCost;
        if (inventory.Gold < goldCost)
        {
            reason = $"Thiếu Vàng để sửa ({inventory.Gold:N0} / {goldCost:N0}).";
            return false;
        }

        return true;
    }

    // [TÌM] sửa vũ khí
    // [TIM] sua vu khi
    // Mô tả: Sửa trang bị: trừ vàng, hồi đầy độ bền nhưng giảm độ bền tối đa theo bản xem trước,
    //   báo nhiệm vụ 'repair:any' và trả thông báo kết quả.
    public static bool TryRepair(ItemData item, PlayerInventory inventory, PlayerEquipment equipment, out string message, PlayerQuestLog quests = null)
    {
        if (!CanRepair(item, equipment, inventory, out int goldCost, out message))
            return false;

        ForgeRepairPreview preview = GetRepairPreview(item, equipment);
        if (goldCost > 0 && !inventory.TrySpendGold(goldCost))
        {
            message = "Không thể trừ Vàng.";
            return false;
        }

        equipment.RepairItem(item, preview.NewMaxDurability);
        if (quests != null)
            quests.NotifyEvent("repair:any");
        string lossText = preview.MaxDurabilityLoss > 0 ? $" (giảm {preview.MaxDurabilityLoss} độ bền tối đa)" : "";
        message = $"Đã sửa {item.ItemName} thành {preview.NewMaxDurability}/{preview.NewMaxDurability}{lossText} (-{goldCost:N0} Vàng)!";
        return true;
    }
}
