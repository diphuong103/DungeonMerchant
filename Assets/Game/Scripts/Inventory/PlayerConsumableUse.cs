using System;
using UnityEngine;
using DungeonMerchant.Player;

public sealed class PlayerConsumableUse : MonoBehaviour
{
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private DungeonMerchant.Player.PlayerHealth health;
    private PlayerStats stats;
    private readonly System.Collections.Generic.Dictionary<ItemEffectType, float> effectCooldownUntil = new System.Collections.Generic.Dictionary<ItemEffectType, float>();

    public event Action<ItemData> ItemUsed;
    public PlayerInventory Inventory => inventory;
    public int MaxMana => stats != null ? stats.MaxMana : 0;
    public int CurrentMana => stats != null ? stats.CurrentMana : 0;

    private void Awake()
    {
        if (inventory == null) inventory = GetComponent<PlayerInventory>();
        if (health == null) health = GetComponent<PlayerHealth>();
        stats = GetComponent<PlayerStats>();
        if (stats == null) stats = gameObject.AddComponent<PlayerStats>();
        stats.Initialize();
    }

    public bool UseItem(string itemId)
    {
        if (inventory == null || inventory.Database == null || string.IsNullOrWhiteSpace(itemId))
            return false;

        ItemData item = inventory.Database.Get(itemId);
        if (item == null || !item.IsConsumable || inventory.CountOf(itemId) <= 0)
            return false;
        if (stats == null || item.RequiredLevel > stats.Level)
            return false;
        if (item.Cooldown > 0f && effectCooldownUntil.TryGetValue(item.EffectType, out float readyAt) && Time.time < readyAt)
            return false;

        bool applied = ApplyEffect(item);
        if (!applied)
            return false;

        // Level 2 monster drops are upgraded into a short combat tonic as well as healing.
        if (item.ItemId == "I127" && stats != null)
            stats.AddTimedBuff(ItemEffectType.IncreaseAttack, 3f, 20f);

        if (!inventory.RemoveItem(itemId, 1))
            return false;

        if (item.Cooldown > 0f)
            effectCooldownUntil[item.EffectType] = Time.time + item.Cooldown;

        DungeonMerchant.Core.AudioService.Cue("potion");
        ItemUsed?.Invoke(item);
        PlayerQuestLog quests = GetComponent<PlayerQuestLog>();
        if (quests != null)
            quests.NotifyEvent("consumable:use");
        return true;
    }

    public bool RestoreMana(int amount)
    {
        return stats != null && stats.RestoreMana(amount);
    }

    private bool ApplyEffect(ItemData item)
    {
        int value = Mathf.Max(1, Mathf.RoundToInt(item.EffectValue));
        switch (item.EffectType)
        {
            case ItemEffectType.HealHP:
                return health != null && health.RestoreHealth(value);
            case ItemEffectType.RestoreMana:
                return RestoreMana(value);
            case ItemEffectType.IncreaseAttack:
            case ItemEffectType.IncreaseDefense:
            case ItemEffectType.IncreaseMoveSpeed:
            case ItemEffectType.IncreaseCritRate:
                return stats != null && stats.AddTimedBuff(item.EffectType, item.EffectValue > 0f ? item.EffectValue : value, item.EffectDuration > 0f ? item.EffectDuration : 30f);
            case ItemEffectType.Teleport:
                return Cainos.PixelArtTopDown_Basic.WorldMapProgress.ReturnToVillage();
            default:
                return false;
        }
    }
}
