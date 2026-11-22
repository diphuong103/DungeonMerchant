using System;
using UnityEngine;
using DungeonMerchant.Player;

public sealed class PlayerConsumableUse : MonoBehaviour
{
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private DungeonMerchant.Player.PlayerHealth health;
    private PlayerStats stats;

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

        bool applied = ApplyEffect(item);
        if (!applied)
            return false;

        if (!inventory.RemoveItem(itemId, 1))
            return false;

        ItemUsed?.Invoke(item);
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
                Debug.LogWarning($"Consumable effect {item.EffectType} is not yet connected to a timed buff system.", this);
                return false;
            default:
                return false;
        }
    }
}
