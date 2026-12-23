using UnityEngine;

public enum ItemCategory
{
    Material,
    Weapon,
    Armor,
    Helmet,
    Accessory,
    Consumable,
    QuestItem,
    Currency,
    KeyItem
}

public enum ItemRarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary,
    Mythic
}

public enum EquipmentSlot
{
    None,
    MainHand,
    OffHand,
    Armor,
    Helmet,
    Accessory
}

public enum ItemEffectType
{
    None,
    HealHP,
    RestoreMana,
    IncreaseAttack,
    IncreaseDefense,
    IncreaseMoveSpeed,
    IncreaseCritRate,
    CleanseDebuff,
    TemporaryInvincibility,
    Teleport
}

// [TÌM] dữ liệu vật phẩm | scriptableobject vật phẩm
// [TIM] du lieu vat pham | scriptableobject vat pham
// [BC-DATA] Mỗi vật phẩm là một ScriptableObject (Assets/Game/Data/Items/Generated, 84 asset): dữ liệu tách khỏi code, sửa trong Inspector.
[CreateAssetMenu(fileName = "ItemData", menuName = "Dungeon Merchant/Items/Item Data")]
public class ItemData : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string itemId;
    [SerializeField] private string itemName;
    [TextArea(2, 4)]
    [SerializeField] private string description;
    [SerializeField] private Sprite icon;
    [SerializeField] private ItemCategory category;
    [SerializeField] private ItemRarity rarity;
    [SerializeField] private bool isLegacy;
    [SerializeField] private bool runtimeEnabled = true;

    [Header("Economy")]
    [Min(1)]
    [SerializeField] private int maxStack = 1;
    [Min(0)]
    [SerializeField] private int buyPrice;
    [Min(0)]
    [SerializeField] private int sellPrice;
    [Min(1)]
    [SerializeField] private int requiredLevel = 1;
    [Min(0f)]
    [SerializeField] private float weight;
    [SerializeField] private bool isTradable = true;
    [SerializeField] private bool isCraftable;

    [Header("Equipment")]
    [SerializeField] private EquipmentSlot equipmentSlot;
    [SerializeField] private int attackBonus;
    [SerializeField] private int magicPowerBonus;
    [SerializeField] private int hpBonus;
    [SerializeField] private int manaBonus;
    [SerializeField] private int defenseBonus;
    [SerializeField] private int magicDefenseBonus;
    [Range(0f, 1f)]
    [SerializeField] private float critRateBonus;
    [Min(0f)]
    [SerializeField] private float critDamageBonus;
    [Min(0f)]
    [SerializeField] private float attackSpeedBonus;
    [Min(0f)]
    [SerializeField] private float moveSpeedBonus;
    [Min(0f)]
    [SerializeField] private float cooldownRateBonus;
    [Range(0f, 1f)]
    [SerializeField] private float luckBonus;
    [Min(0)]
    [SerializeField] private int durability;

    [Header("Consumable")]
    [SerializeField] private ItemEffectType effectType;
    [Min(0f)]
    [SerializeField] private float effectValue;
    [Min(0f)]
    [SerializeField] private float effectDuration;
    [Min(0f)]
    [SerializeField] private float cooldown;
    [SerializeField] private string statusEffectId;
    [SerializeField] private bool removeEffectOnDeath;

    public string ItemId => itemId;
    public string ItemName => itemName;
    public string Description => description;
    public Sprite Icon => icon;
    public ItemCategory Category => category;
    public ItemRarity Rarity => rarity;
    public bool IsLegacy => isLegacy;
    public bool RuntimeEnabled => runtimeEnabled;
    public int MaxStack => maxStack;
    public int BuyPrice => buyPrice;
    public int SellPrice => sellPrice;
    public int RequiredLevel => requiredLevel;
    public float Weight => weight;
    public bool IsTradable => isTradable;
    public bool IsCraftable => isCraftable;
    public EquipmentSlot EquipmentSlot => equipmentSlot;
    public int AttackBonus => attackBonus;
    public int MagicPowerBonus => magicPowerBonus;
    public int HPBonus => hpBonus;
    public int ManaBonus => manaBonus;
    public int DefenseBonus => defenseBonus;
    public int MagicDefenseBonus => magicDefenseBonus;
    public float CritRateBonus => critRateBonus;
    public float CritDamageBonus => critDamageBonus;
    public float AttackSpeedBonus => attackSpeedBonus;
    public float MoveSpeedBonus => moveSpeedBonus;
    public float CooldownRateBonus => cooldownRateBonus;
    public float LuckBonus => luckBonus;
    public int Durability => durability;
    public ItemEffectType EffectType => effectType;
    public float EffectValue => effectValue;
    public float EffectDuration => effectDuration;
    public float Cooldown => cooldown;
    public string StatusEffectId => statusEffectId;
    public bool RemoveEffectOnDeath => removeEffectOnDeath;

    // Mô tả: Vật phẩm là trang bị (vũ khí, giáp, mũ, phụ kiện) - được mặc vào ô trang bị.
    public bool IsEquipment =>
        category == ItemCategory.Weapon ||
        category == ItemCategory.Armor ||
        category == ItemCategory.Helmet ||
        category == ItemCategory.Accessory;

    // Mô tả: Vật phẩm là đồ tiêu hao (thuốc, cuộn giấy...) - dùng được và bị trừ khi dùng.
    public bool IsConsumable => category == ItemCategory.Consumable;
}