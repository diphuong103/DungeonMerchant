using System;
using System.Collections.Generic;
using DungeonMerchant.Player;
using UnityEngine;

[Serializable]
public sealed class SavedSpellProgress
{
    public string spellId;
    public int level;
}

/// <summary>Stores the player's learned spells, spell levels (1..5), and the 4 equipped HUD skill slots (Q/E/R/T).</summary>
[DisallowMultipleComponent]
public sealed class PlayerSpellbook : MonoBehaviour
{
    public static readonly string[] DefaultSlotIds = { "fireball", "ice_shard", "arcane_barrier", "shockwave" };

    private readonly Dictionary<string, int> spellLevels = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    private readonly string[] equippedSlots = new string[SpellCatalog.SkillBarSlotCount];
    private bool initialized;

    public event Action Changed;

    private void Awake()
    {
        Initialize();
    }

    public void Initialize()
    {
        if (initialized) return;
        initialized = true;
        ApplyDefaults();
    }

    private void ApplyDefaults()
    {
        spellLevels.Clear();
        IReadOnlyList<SpellDefinition> all = SpellCatalog.Spells;
        for (int i = 0; i < all.Count; i++)
        {
            SpellDefinition def = all[i];
            if (def != null && def.unlockedByDefault && !string.IsNullOrEmpty(def.id))
                spellLevels[def.id] = 1;
        }

        for (int i = 0; i < equippedSlots.Length; i++)
        {
            string fallback = i < DefaultSlotIds.Length ? DefaultSlotIds[i] : null;
            equippedSlots[i] = (!string.IsNullOrEmpty(fallback) && IsLearned(fallback)) ? fallback : null;
        }
    }

    public int GetSpellLevel(string spellId)
    {
        Initialize();
        if (string.IsNullOrEmpty(spellId)) return 0;
        return spellLevels.TryGetValue(spellId, out int lv) ? lv : 0;
    }

    public bool IsLearned(string spellId) => GetSpellLevel(spellId) > 0;

    public string GetEquippedSpellId(int slotIndex)
    {
        Initialize();
        if (slotIndex < 0 || slotIndex >= equippedSlots.Length) return null;
        string id = equippedSlots[slotIndex];
        // Also handles an old slot surviving a script reload in Play mode.
        return SpellCatalog.Get(id)?.IsWeaponDefault == true ? null : id;
    }

    public SpellDefinition GetEquippedSpell(int slotIndex)
    {
        return SpellCatalog.Get(GetEquippedSpellId(slotIndex));
    }

    public int FindEquippedSlot(string spellId)
    {
        Initialize();
        if (string.IsNullOrEmpty(spellId)) return -1;
        for (int i = 0; i < equippedSlots.Length; i++)
        {
            if (SpellCatalog.Get(equippedSlots[i])?.IsWeaponDefault == true) equippedSlots[i] = null;
            if (string.Equals(equippedSlots[i], spellId, StringComparison.OrdinalIgnoreCase))
                return i;
        }
        return -1;
    }

    public bool EquipSpell(int slotIndex, string spellId)
    {
        Initialize();
        if (slotIndex < 0 || slotIndex >= equippedSlots.Length) return false;
        SpellDefinition def = SpellCatalog.Get(spellId);
        if (def == null || def.IsWeaponDefault || !IsLearned(def.id)) return false;

        int existingSlot = FindEquippedSlot(def.id);
        if (existingSlot == slotIndex) return true;

        // Swap if the spell is already in another slot so no duplicate slot exists.
        if (existingSlot >= 0)
            equippedSlots[existingSlot] = equippedSlots[slotIndex];

        equippedSlots[slotIndex] = def.id;
        Changed?.Invoke();
        return true;
    }

    public bool CanLearnOrUpgrade(string spellId, PlayerInventory inventory, PlayerStats stats, out string reason)
    {
        Initialize();
        reason = string.Empty;
        SpellDefinition def = SpellCatalog.Get(spellId);
        if (def == null)
        {
            reason = "Không tìm thấy phép thuật này.";
            return false;
        }

        if (def.IsWeaponDefault)
        {
            reason = "Chiêu mặc định của vũ khí: dùng chuột phải, không cần học hoặc trang bị ô chiêu.";
            return false;
        }

        int currentLevel = GetSpellLevel(def.id);
        int maxLevel = def.GetEffectiveMaxLevel();
        if (currentLevel >= maxLevel)
        {
            reason = $"{def.name} đã đạt cấp tối đa (Cấp {maxLevel}).";
            return false;
        }

        if (inventory == null || inventory.Database == null)
        {
            reason = "Không tìm thấy túi đồ.";
            return false;
        }

        SpellActionCost cost = SpellCatalog.GetLearnOrUpgradeCost(def, currentLevel);
        int playerLevel = stats != null ? stats.Level : 1;
        if (playerLevel < cost.RequiredPlayerLevel)
        {
            reason = $"Cần nhân vật đạt Cấp {cost.RequiredPlayerLevel} (hiện tại: Cấp {playerLevel}).";
            return false;
        }

        if (!string.IsNullOrEmpty(cost.Material1Id) && cost.Material1Qty > 0)
        {
            int owned1 = inventory.CountOf(cost.Material1Id);
            if (owned1 < cost.Material1Qty)
            {
                ItemData mat1 = inventory.Database.Get(cost.Material1Id);
                string matName = mat1 != null ? mat1.ItemName : cost.Material1Id;
                reason = $"Thiếu {matName} ({owned1} / {cost.Material1Qty}).";
                return false;
            }
        }

        if (!string.IsNullOrEmpty(cost.Material2Id) && cost.Material2Qty > 0)
        {
            int owned2 = inventory.CountOf(cost.Material2Id);
            if (owned2 < cost.Material2Qty)
            {
                ItemData mat2 = inventory.Database.Get(cost.Material2Id);
                string matName = mat2 != null ? mat2.ItemName : cost.Material2Id;
                reason = $"Thiếu {matName} ({owned2} / {cost.Material2Qty}).";
                return false;
            }
        }

        if (cost.GoldCost > 0 && inventory.Gold < cost.GoldCost)
        {
            reason = $"Thiếu Vàng ({inventory.Gold:N0} / {cost.GoldCost:N0}).";
            return false;
        }

        return true;
    }

    public bool TryLearnOrUpgrade(string spellId, PlayerInventory inventory, PlayerStats stats, PlayerQuestLog quests, out string message)
    {
        if (!CanLearnOrUpgrade(spellId, inventory, stats, out message))
            return false;

        SpellDefinition def = SpellCatalog.Get(spellId);
        int currentLevel = GetSpellLevel(def.id);
        SpellActionCost cost = SpellCatalog.GetLearnOrUpgradeCost(def, currentLevel);

        bool spentGold = false;
        bool spentMat1 = false;
        bool spentMat2 = false;

        if (cost.GoldCost > 0)
        {
            if (!inventory.TrySpendGold(cost.GoldCost))
            {
                message = "Không thể trừ Vàng.";
                return false;
            }
            spentGold = true;
        }

        if (!string.IsNullOrEmpty(cost.Material1Id) && cost.Material1Qty > 0)
        {
            if (!inventory.RemoveItem(cost.Material1Id, cost.Material1Qty))
            {
                if (spentGold) inventory.AddGold(cost.GoldCost);
                message = "Không thể trừ nguyên liệu yêu cầu.";
                return false;
            }
            spentMat1 = true;
        }

        if (!string.IsNullOrEmpty(cost.Material2Id) && cost.Material2Qty > 0)
        {
            if (!inventory.RemoveItem(cost.Material2Id, cost.Material2Qty))
            {
                if (spentMat1)
                {
                    ItemData m1 = inventory.Database.Get(cost.Material1Id);
                    if (m1 != null) inventory.AddItem(m1, cost.Material1Qty);
                }
                if (spentGold) inventory.AddGold(cost.GoldCost);
                message = "Không thể trừ nguyên liệu yêu cầu.";
                return false;
            }
            spentMat2 = true;
        }

        // Unused warning guard
        _ = spentMat2;

        spellLevels[def.id] = cost.TargetLevel;

        // If learning a new spell and there's an empty skill slot, auto-equip it.
        if (cost.IsLearn && FindEquippedSlot(def.id) < 0)
        {
            for (int i = 0; i < equippedSlots.Length; i++)
            {
                if (string.IsNullOrEmpty(equippedSlots[i]))
                {
                    equippedSlots[i] = def.id;
                    break;
                }
            }
        }

        Changed?.Invoke();

        if (quests != null)
        {
            quests.NotifyEvent(cost.IsLearn ? "spell:learn" : "spell:upgrade");
            quests.NotifyEvent(def.IsPhysical ? "skill:physical_progress" : "spell:magic_progress");
            quests.NotifyEvent("growth:any");
        }

        message = cost.IsLearn
            ? $"Đã học phép {def.name} (Cấp 1)! Chọn ô Q/E/R/T bên dưới để trang bị."
            : $"Đã nâng cấp {def.name} lên Cấp {cost.TargetLevel}!";
        return true;
    }

    public List<SavedSpellProgress> CaptureSpells()
    {
        Initialize();
        var list = new List<SavedSpellProgress>(spellLevels.Count);
        foreach (var pair in spellLevels)
        {
            if (!string.IsNullOrEmpty(pair.Key) && pair.Value > 0)
                list.Add(new SavedSpellProgress { spellId = pair.Key, level = pair.Value });
        }
        return list;
    }

    public string[] CaptureEquippedSlots()
    {
        Initialize();
        var slots = new string[equippedSlots.Length];
        for (int i = 0; i < slots.Length; i++) slots[i] = GetEquippedSpellId(i);
        return slots;
    }

    public void Restore(List<SavedSpellProgress> savedSpells, string[] savedEquipped)
    {
        Initialize();
        ApplyDefaults();

        if (savedSpells != null)
        {
            for (int i = 0; i < savedSpells.Count; i++)
            {
                SavedSpellProgress entry = savedSpells[i];
                if (entry == null || string.IsNullOrEmpty(entry.spellId)) continue;
                SpellDefinition def = SpellCatalog.Get(entry.spellId);
                if (def == null) continue;
                int clamped = Mathf.Clamp(entry.level, 1, def.GetEffectiveMaxLevel());
                spellLevels[def.id] = clamped;
            }
        }

        if (savedEquipped != null && savedEquipped.Length == equippedSlots.Length)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < equippedSlots.Length; i++)
            {
                string id = savedEquipped[i];
                if (!string.IsNullOrEmpty(id) && SpellCatalog.Get(id)?.IsWeaponDefault == false && IsLearned(id) && seen.Add(id))
                    equippedSlots[i] = SpellCatalog.Get(id).id;
                else
                    equippedSlots[i] = null;
            }
        }

        Changed?.Invoke();
    }
}
