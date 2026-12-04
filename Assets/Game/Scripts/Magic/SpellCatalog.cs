using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class SpellDefinition
{
    public string id;
    public string category = "Magic"; // "Magic" (Bia Phù Thủy) | "Physical" (Bia Chiến Lược)
    public string weaponRequirement = "None"; // "None" | "Sword" | "Bow"
    public int minWeaponRarity; // 0: Linh Mộc+, 1: Huyền Thạch+, 2: Hắc Thiết+, 3: Hồn Tinh
    public string damageScaling = "Hybrid"; // "Hybrid" | "Physical" | "Magic"
    public string name;
    public string shortName;
    public string description;
    public string castType;
    public string accentHex;
    public bool unlockedByDefault;
    public bool weaponDefault; // Innate right-click action; excluded from learning and Q/E/R/T.
    public int requiredLevel = 1;
    public int maxLevel = 5;
    public int manaCost = 15;
    public float staminaCost = 25f;
    public float cooldown = 3f;
    public float baseMultiplier = 1.2f;
    public float multiplierPerLevel = 0.25f;
    public float projectileSpeed = 10f;
    public int projectileCount = 1;
    public int baseMaxHits = 1;
    public float areaRadius;
    public float knockback = 2f;
    public int healBase;
    public float healMagicRatio;
    public float buffValue;
    public float buffDuration;
    public int learnGold;
    public int upgradeGoldBase = 50;
    public int upgradeGoldStep = 40;
    public string material1Id;
    public int material1BaseQty = 1;
    public string material2Id;
    public int material2BaseQty = 1;

    public bool IsPhysical => string.Equals(category, "Physical", StringComparison.OrdinalIgnoreCase);
    public bool IsWeaponDefault => weaponDefault;
    public bool RequiresSword => string.Equals(weaponRequirement, "Sword", StringComparison.OrdinalIgnoreCase);
    public bool RequiresBow => string.Equals(weaponRequirement, "Bow", StringComparison.OrdinalIgnoreCase);

    public Color GetAccentColor()
    {
        if (!string.IsNullOrEmpty(accentHex) && ColorUtility.TryParseHtmlString(accentHex, out Color parsed))
            return parsed;
        return new Color(0.55f, 0.85f, 1f, 1f);
    }

    public int GetEffectiveMaxLevel() => Mathf.Max(1, maxLevel);
}

[Serializable]
public sealed class SpellDefinitionTable
{
    public SpellDefinition[] spells = Array.Empty<SpellDefinition>();
}

public readonly struct SpellActionCost
{
    public readonly bool IsLearn;
    public readonly int TargetLevel;
    public readonly int RequiredPlayerLevel;
    public readonly int GoldCost;
    public readonly string Material1Id;
    public readonly int Material1Qty;
    public readonly string Material2Id;
    public readonly int Material2Qty;

    public SpellActionCost(
        bool isLearn,
        int targetLevel,
        int requiredPlayerLevel,
        int goldCost,
        string material1Id,
        int material1Qty,
        string material2Id,
        int material2Qty)
    {
        IsLearn = isLearn;
        TargetLevel = targetLevel;
        RequiredPlayerLevel = requiredPlayerLevel;
        GoldCost = goldCost;
        Material1Id = material1Id;
        Material1Qty = material1Qty;
        Material2Id = material2Id;
        Material2Qty = material2Qty;
    }
}

public static class SpellCatalog
{
    public const int SkillBarSlotCount = 4;
    private static SpellDefinition[] cached;
    private static SpellDefinition[] cachedMagic;
    private static SpellDefinition[] cachedPhysical;
    private static Dictionary<string, SpellDefinition> byId;
    private static readonly Dictionary<string, Sprite> iconCache = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);

    public static Sprite GetIcon(string spellId)
    {
        if (string.IsNullOrEmpty(spellId)) return null;
        if (iconCache.TryGetValue(spellId, out Sprite cachedIcon) && cachedIcon != null)
            return cachedIcon;
        Sprite loaded = Resources.Load<Sprite>("SpellIcons/" + spellId);
        if (loaded != null)
            iconCache[spellId] = loaded;
        return loaded;
    }

    public static IReadOnlyList<SpellDefinition> Spells
    {
        get
        {
            EnsureLoaded();
            return cached;
        }
    }

    public static IReadOnlyList<SpellDefinition> MagicSpells
    {
        get
        {
            EnsureLoaded();
            return cachedMagic;
        }
    }

    public static IReadOnlyList<SpellDefinition> PhysicalSpells
    {
        get
        {
            EnsureLoaded();
            return cachedPhysical;
        }
    }

    public static List<SpellDefinition> GetPhysicalSpells(string weaponFilter)
    {
        EnsureLoaded();
        var list = new List<SpellDefinition>(cachedPhysical.Length);
        bool all = string.IsNullOrEmpty(weaponFilter) || string.Equals(weaponFilter, "All", StringComparison.OrdinalIgnoreCase);
        for (int i = 0; i < cachedPhysical.Length; i++)
        {
            SpellDefinition def = cachedPhysical[i];
            if (def == null) continue;
            if (all || string.Equals(def.weaponRequirement, weaponFilter, StringComparison.OrdinalIgnoreCase))
                list.Add(def);
        }
        return list;
    }

    public static string GetWeaponRequirementLabel(SpellDefinition def)
    {
        if (def == null || string.IsNullOrEmpty(def.weaponRequirement) ||
            string.Equals(def.weaponRequirement, "None", StringComparison.OrdinalIgnoreCase))
            return "Mọi vũ khí";

        string weaponLabel = def.RequiresSword ? "Kiếm" : (def.RequiresBow ? "Cung" : def.weaponRequirement);
        if (def.IsWeaponDefault) return weaponLabel + " · Chuột phải";
        switch (def.minWeaponRarity)
        {
            case 0: return $"{weaponLabel} Bậc 1+ (Linh Mộc trở lên)";
            case 1: return $"{weaponLabel} Bậc 2+ (Huyền Thạch trở lên)";
            case 2: return $"{weaponLabel} Bậc 3+ (Hắc Thiết trở lên)";
            default: return $"Chỉ {weaponLabel} Bậc 4 ({weaponLabel} Hồn Tinh)";
        }
    }

    public static SpellDefinition Get(string spellId)
    {
        if (string.IsNullOrEmpty(spellId)) return null;
        EnsureLoaded();
        return byId.TryGetValue(spellId, out SpellDefinition def) ? def : null;
    }

    private static void EnsureLoaded()
    {
        if (cached != null) return;
        TextAsset asset = Resources.Load<TextAsset>("SpellDefinitions");
        SpellDefinitionTable table = asset != null ? JsonUtility.FromJson<SpellDefinitionTable>(asset.text) : null;
        cached = table != null && table.spells != null ? table.spells : Array.Empty<SpellDefinition>();
        byId = new Dictionary<string, SpellDefinition>(StringComparer.OrdinalIgnoreCase);
        var magicList = new List<SpellDefinition>();
        var physicalList = new List<SpellDefinition>();
        for (int i = 0; i < cached.Length; i++)
        {
            SpellDefinition def = cached[i];
            if (def == null || string.IsNullOrEmpty(def.id)) continue;
            byId[def.id] = def;
            if (def.IsWeaponDefault) continue; // Keep definitions for VFX and legacy save progress.
            if (def.IsPhysical) physicalList.Add(def);
            else magicList.Add(def);
        }
        cachedMagic = magicList.ToArray();
        cachedPhysical = physicalList.ToArray();
    }

    public static float GetDamageMultiplier(SpellDefinition def, int level)
    {
        if (def == null) return 1f;
        int lv = Mathf.Clamp(level, 1, def.GetEffectiveMaxLevel());
        return Mathf.Max(0f, def.baseMultiplier + def.multiplierPerLevel * (lv - 1));
    }

    public static int GetEstimatedDamage(SpellDefinition def, int level, int attack, int magicPower)
    {
        if (def == null || def.baseMultiplier <= 0f) return 0;
        int power;
        if (string.Equals(def.damageScaling, "Physical", StringComparison.OrdinalIgnoreCase))
            power = Mathf.Max(1, attack);
        else
            power = Mathf.Max(1, attack + magicPower);
        return Mathf.Max(1, Mathf.RoundToInt(power * GetDamageMultiplier(def, level)));
    }

    public static int GetProjectileCount(SpellDefinition def, int level)
    {
        if (def == null) return 0;
        int lv = Mathf.Clamp(level, 1, def.GetEffectiveMaxLevel());
        if (def.castType == "FanProjectile" || def.castType == "BowFanVolley")
            return lv >= 4 ? def.projectileCount + 2 : def.projectileCount;
        if (def.castType == "RadialNova" || def.castType == "BowArrowRain")
            return def.projectileCount + (lv - 1);
        return def.projectileCount;
    }

    public static int GetMaxHits(SpellDefinition def, int level)
    {
        if (def == null) return 1;
        int lv = Mathf.Clamp(level, 1, def.GetEffectiveMaxLevel());
        if (def.castType == "SingleProjectile")
            return lv >= 5 ? 3 : (lv >= 3 ? 2 : Mathf.Max(1, def.baseMaxHits));
        if (def.castType == "PiercingProjectile" || def.castType == "BowPiercingShot" || def.castType == "SwordWaveProjectile")
            return Mathf.Max(1, def.baseMaxHits) + (lv - 1) / 2;
        return Mathf.Max(1, def.baseMaxHits);
    }

    public static float GetAreaRadius(SpellDefinition def, int level)
    {
        if (def == null || def.areaRadius <= 0f) return 0f;
        int lv = Mathf.Clamp(level, 1, def.GetEffectiveMaxLevel());
        return def.areaRadius + 0.25f * (lv - 1);
    }

    public static int GetHealAmount(SpellDefinition def, int level, int magicPower)
    {
        if (def == null || (def.healBase <= 0 && def.healMagicRatio <= 0f)) return 0;
        int lv = Mathf.Clamp(level, 1, def.GetEffectiveMaxLevel());
        float scale = 1f + 0.25f * (lv - 1);
        return Mathf.RoundToInt((def.healBase + magicPower * def.healMagicRatio) * scale);
    }

    public static float GetBuffValue(SpellDefinition def, int level)
    {
        if (def == null || def.buffValue <= 0f) return 0f;
        int lv = Mathf.Clamp(level, 1, def.GetEffectiveMaxLevel());
        return def.buffValue + 4f * (lv - 1);
    }

    public static float GetBuffDuration(SpellDefinition def, int level)
    {
        if (def == null || def.buffDuration <= 0f) return 0f;
        int lv = Mathf.Clamp(level, 1, def.GetEffectiveMaxLevel());
        return def.buffDuration + 1.5f * (lv - 1);
    }

    public static int GetManaCost(SpellDefinition def) => DungeonMerchant.Player.SkillTestingSettings.NoResourceCosts ? 0 : def?.manaCost ?? 0;
    public static float GetStaminaCost(SpellDefinition def) => DungeonMerchant.Player.SkillTestingSettings.NoResourceCosts ? 0f : def?.staminaCost ?? 0f;

    public static float GetCooldown(SpellDefinition def, int level)
    {
        if (DungeonMerchant.Player.SkillTestingSettings.NoCooldowns) return 0f;
        if (def == null) return 1f;
        int lv = Mathf.Clamp(level, 1, def.GetEffectiveMaxLevel());
        // Slight cooldown reduction per level (5% per level above 1)
        return Mathf.Max(0.8f, def.cooldown * (1f - 0.05f * (lv - 1)));
    }

    public static bool IsGroundTargeted(SpellDefinition def) => def != null &&
        (def.castType == "SoulVortex" || def.castType == "BowArrowRain" || def.castType == "RadialNova");

    public static SpellActionCost GetLearnOrUpgradeCost(SpellDefinition def, int currentLevel)
    {
        if (def == null)
            return default;

        if (currentLevel <= 0)
        {
            return new SpellActionCost(
                isLearn: true,
                targetLevel: 1,
                requiredPlayerLevel: Mathf.Max(1, def.requiredLevel),
                goldCost: Mathf.Max(0, def.learnGold),
                material1Id: def.material1Id,
                material1Qty: Mathf.Max(0, def.material1BaseQty),
                material2Id: def.material2Id,
                material2Qty: Mathf.Max(0, def.material2BaseQty));
        }

        int nextLevel = Mathf.Clamp(currentLevel + 1, 2, def.GetEffectiveMaxLevel());
        int step = nextLevel - 1;
        int gold = Mathf.Max(0, def.upgradeGoldBase + def.upgradeGoldStep * (step - 1));
        int qty1 = string.IsNullOrEmpty(def.material1Id) ? 0 : Mathf.Max(1, def.material1BaseQty + (step - 1));
        int qty2 = string.IsNullOrEmpty(def.material2Id) ? 0 : Mathf.Max(1, def.material2BaseQty + (step - 1));
        int reqPlayerLevel = Mathf.Max(1, def.requiredLevel + (nextLevel - 1));

        return new SpellActionCost(
            isLearn: false,
            targetLevel: nextLevel,
            requiredPlayerLevel: reqPlayerLevel,
            goldCost: gold,
            material1Id: def.material1Id,
            material1Qty: qty1,
            material2Id: def.material2Id,
            material2Qty: qty2);
    }

    public static string BuildStatSummary(SpellDefinition def, int currentLevel, int attack, int magicPower)
    {
        if (def == null) return string.Empty;
        int displayLv = Mathf.Max(1, currentLevel);
        int maxLv = def.GetEffectiveMaxLevel();
        bool showNext = currentLevel > 0 && currentLevel < maxLv;
        int nextLv = Mathf.Min(maxLv, displayLv + 1);

        string line1;
        if (def.castType == "BarrierHeal")
        {
            int healNow = GetHealAmount(def, displayLv, magicPower);
            float defNow = GetBuffValue(def, displayLv);
            if (showNext)
            {
                int healNext = GetHealAmount(def, nextLv, magicPower);
                float defNext = GetBuffValue(def, nextLv);
                line1 = $"Hồi HP: {healNow} → {healNext}  |  Thủ: +{defNow:0} → +{defNext:0}";
            }
            else
            {
                line1 = $"Hồi HP: {healNow}  |  Phòng Thủ: +{defNow:0} ({GetBuffDuration(def, displayLv):0.#}s)";
            }
        }
        else if (def.castType == "WindBuff")
        {
            float atkNow = GetBuffValue(def, displayLv);
            float durNow = GetBuffDuration(def, displayLv);
            if (showNext)
            {
                float atkNext = GetBuffValue(def, nextLv);
                float durNext = GetBuffDuration(def, nextLv);
                line1 = $"Tấn công: +{atkNow:0} → +{atkNext:0}  |  Hiệu lực: {durNow:0.#}s → {durNext:0.#}s";
            }
            else
            {
                line1 = $"Tấn công +{atkNow:0}, Tốc chạy +1.0, Chí mạng +10% ({durNow:0.#}s)";
            }
        }
        else
        {
            int dmgNow = GetEstimatedDamage(def, displayLv, attack, magicPower);
            string extra = string.Empty;
            if (def.castType == "FanProjectile" || def.castType == "RadialNova" || def.castType == "BowFanVolley")
                extra = $" ({GetProjectileCount(def, displayLv)} tia)";
            else if (def.castType == "BowArrowRain")
                extra = $" ({GetProjectileCount(def, displayLv)} đợt mưa tên)";
            else if (def.castType == "SoulVortex" || (def.castType == "SwordWaveProjectile" && def.healBase > 0))
                extra = $" | Hồi {GetHealAmount(def, displayLv, magicPower)} HP";
            else if (GetMaxHits(def, displayLv) > 1)
                extra = $" (xuyên {GetMaxHits(def, displayLv)})";

            if (showNext)
            {
                int dmgNext = GetEstimatedDamage(def, nextLv, attack, magicPower);
                line1 = $"Sát thương: {dmgNow} → {dmgNext}{extra}";
            }
            else
            {
                line1 = $"Sát thương: {dmgNow}{extra}";
            }
        }

        float cdNow = GetCooldown(def, displayLv);
        string cdText = showNext ? $"{cdNow:0.#}s → {GetCooldown(def, nextLv):0.#}s" : $"{cdNow:0.#}s";
        string costLine = def.manaCost > 0
            ? $"Mana: {GetManaCost(def)}  |  Thể lực: {GetStaminaCost(def):0}  |  Hồi chiêu: {cdText}"
            : $"Thể lực: {GetStaminaCost(def):0}  |  Hồi chiêu: {cdText}";
        return $"{line1}\n{costLine}";
    }
}
