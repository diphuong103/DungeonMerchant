using System.Collections.Generic;
using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.Player;
using UnityEngine;

/// <summary>
/// Before save v2, progression was split between the JSON save and PlayerPrefs
/// (experience, skill points, stat allocations, per-item durability, world map).
/// This class reads those keys once for a profile without a JSON save and deletes
/// them after the first successful v2 save, so the JSON file is the only source of truth.
/// </summary>
public static class LegacySaveMigration
{
    internal const string ExperienceKey = "DungeonMerchant.Player.TotalExperience.v1";
    internal const string SpentSkillPointsKey = "DungeonMerchant.Player.SpentSkillPoints.v1";
    internal const string StatAllocationsKey = "DungeonMerchant.Player.StatAllocations.v1";
    internal const string DurabilityKeyPrefix = "DungeonMerchant.Durability.";
    internal const string MaxDurabilityKeyPrefix = "DungeonMerchant.MaxDurability.";

    /// <summary>Applies legacy progression to a brand-new profile. Returns true if any key existed.</summary>
    public static bool ApplyToNewProfile(PlayerStats stats, PlayerEquipment equipment, ItemDatabase database)
    {
        bool found = false;
        if (stats != null && (PlayerPrefs.HasKey(ExperienceKey) || PlayerPrefs.HasKey(SpentSkillPointsKey)))
        {
            int experience = Mathf.Max(0, PlayerPrefs.GetInt(ExperienceKey, 0));
            int spent = Mathf.Max(0, PlayerPrefs.GetInt(SpentSkillPointsKey, 0));
            if (stats.CanRestoreProgress(experience, spent))
            {
                // 0 HP => full health and mana, measured after the allocations raise the maximums.
                stats.RestoreSavedState(experience, spent, 0, 0, ParseAllocations(PlayerPrefs.GetString(StatAllocationsKey, string.Empty)));
                found = true;
            }
            else
            {
                Debug.LogWarning($"Legacy progression ignored: EXP {experience} / spent {spent} is inconsistent.");
            }
        }

        if (equipment != null && database != null)
        {
            List<SavedItemDurability> durabilities = CollectDurabilities(database, null);
            if (durabilities.Count > 0)
            {
                equipment.RestoreDurabilities(durabilities);
                found = true;
            }
        }
        return found;
    }

    /// <summary>
    /// Legacy per-item durability. A v1 JSON save only captured items touched during its
    /// session, so durability of other items still lived in PlayerPrefs.
    /// </summary>
    public static List<SavedItemDurability> CollectDurabilities(ItemDatabase database, ICollection<string> excludeIds)
    {
        var durabilities = new List<SavedItemDurability>();
        if (database == null) return durabilities;
        foreach (ItemData item in database.Items)
        {
            if (item == null || item.Durability <= 0) continue;
            if (excludeIds != null && excludeIds.Contains(item.ItemId)) continue;
            string current = DurabilityKeyPrefix + item.ItemId;
            string max = MaxDurabilityKeyPrefix + item.ItemId;
            if (!PlayerPrefs.HasKey(current) && !PlayerPrefs.HasKey(max)) continue;
            durabilities.Add(new SavedItemDurability
            {
                itemId = item.ItemId,
                max = PlayerPrefs.GetInt(max, item.Durability),
                current = PlayerPrefs.GetInt(current, item.Durability)
            });
        }
        return durabilities;
    }

    /// <summary>Removes every legacy progression key (character and world map).</summary>
    public static void DeleteKeys(ItemDatabase database)
    {
        PlayerPrefs.DeleteKey(ExperienceKey);
        PlayerPrefs.DeleteKey(SpentSkillPointsKey);
        PlayerPrefs.DeleteKey(StatAllocationsKey);
        if (database != null)
        {
            foreach (ItemData item in database.Items)
            {
                if (item == null) continue;
                PlayerPrefs.DeleteKey(DurabilityKeyPrefix + item.ItemId);
                PlayerPrefs.DeleteKey(MaxDurabilityKeyPrefix + item.ItemId);
            }
        }
        WorldMapProgress.DeleteLegacyKeys();
        PlayerPrefs.Save();
    }

    private static int[] ParseAllocations(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return null;
        string[] parts = raw.Split(',');
        var values = new int[parts.Length];
        for (int i = 0; i < parts.Length; i++)
            values[i] = int.TryParse(parts[i], out int value) ? Mathf.Max(0, value) : 0;
        return values;
    }
}
