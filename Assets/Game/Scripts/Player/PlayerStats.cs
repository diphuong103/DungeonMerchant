using System;
using UnityEngine;

namespace DungeonMerchant.Player
{
    [Serializable]
    public sealed class PlayerProgressionRow
    {
        public int Level, RequiredEXP, TotalEXP, MaxHP, MaxMana, Attack, MagicPower, Defense, MagicDefense;
        public float CritRate, CritDamage, AttackSpeed, MoveSpeed;
        public int SkillPoints, MaxStamina;
    }

    [Serializable]
    public sealed class PlayerProgressionTable
    {
        public PlayerProgressionRow[] levels;
    }

    /// <summary>Runtime player attributes and progression. Values are sourced from PlayerProgression.json.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerStats : MonoBehaviour
    {
        private const string ExperienceKey = "DungeonMerchant.Player.TotalExperience.v1";
        private const string SpentSkillPointsKey = "DungeonMerchant.Player.SpentSkillPoints.v1";
        private static PlayerProgressionRow[] progression;

        private sealed class TimedBuff
        {
            public ItemEffectType EffectType;
            public float Value;
            public float ExpiresAt;
        }

        private readonly System.Collections.Generic.List<TimedBuff> activeBuffs = new System.Collections.Generic.List<TimedBuff>();
        private PlayerEquipment equipment;
        private int levelIndex;
        private int totalExperience;
        private int spentSkillPoints;
        private int currentHealth;
        private int currentMana;
        private float currentStamina;
        private float staminaRegenBlockedUntil;
        private bool initialized;

        public event Action Changed;
        public event Action<int, int> HealthChanged;
        public event Action<int, int> ManaChanged;
        public event Action<float, float> StaminaChanged;
        public event Action<int> LevelChanged;
        public event Action<int> ExperienceGained;

        public int Level => Row.Level;
        public int MaxLevel => progression != null ? progression.Length : 1;
        public int TotalExperience => totalExperience;
        public int SpentSkillPoints => spentSkillPoints;
        public int ExperienceInLevel => totalExperience - Row.TotalEXP;
        public int ExperienceToNextLevel => Row.RequiredEXP;
        public int SkillPoints => Mathf.Max(0, EarnedSkillPoints - spentSkillPoints);
        public int MaxHealth => Mathf.Max(1, Row.MaxHP + (equipment != null ? equipment.HPBonus : 0));
        public int MaxMana => Mathf.Max(0, Row.MaxMana + (equipment != null ? equipment.ManaBonus : 0));
        public int CurrentHealth => currentHealth;
        public int CurrentMana => currentMana;
        public float CurrentStamina => currentStamina;
        public int Attack => Mathf.Max(0, Row.Attack + (equipment != null ? equipment.AttackBonus : 0) + Mathf.RoundToInt(GetBuffSum(ItemEffectType.IncreaseAttack)));
        public int MagicPower => Mathf.Max(0, Row.MagicPower + (equipment != null ? equipment.MagicPowerBonus : 0));
        public int Defense => Mathf.Max(0, Row.Defense + (equipment != null ? equipment.DefenseBonus : 0) + Mathf.RoundToInt(GetBuffSum(ItemEffectType.IncreaseDefense)));
        public int MagicDefense => Mathf.Max(0, Row.MagicDefense + (equipment != null ? equipment.MagicDefenseBonus : 0));
        public float CritRate => Mathf.Clamp01(Row.CritRate + (equipment != null ? equipment.CritRateBonus : 0) + GetBuffSum(ItemEffectType.IncreaseCritRate));
        public float CritDamage => Mathf.Max(1f, Row.CritDamage + (equipment != null ? equipment.CritDamageBonus : 0));
        public float AttackSpeed => Mathf.Max(0.01f, Row.AttackSpeed + (equipment != null ? equipment.AttackSpeedBonus : 0));
        public float BaseMoveSpeed => Row.MoveSpeed;
        public float MoveSpeed => Mathf.Max(0f, Row.MoveSpeed + (equipment != null ? equipment.MoveSpeedBonus : 0) + GetBuffSum(ItemEffectType.IncreaseMoveSpeed));
        public float CooldownRate => equipment != null ? equipment.CooldownRateBonus : 0f;
        public float Luck => equipment != null ? equipment.LuckBonus : 0f;
        public int MaxStamina => Row.MaxStamina;
        public float EffectiveMaxStamina => MaxStamina > 0 ? MaxStamina : 100f;

        private PlayerProgressionRow Row
        {
            get
            {
                if (progression == null || progression.Length == 0)
                    LoadProgression();
                return progression[Mathf.Clamp(levelIndex, 0, progression.Length - 1)];
            }
        }
        private int EarnedSkillPoints
        {
            get
            {
                int points = 0;
                for (int i = 0; i <= levelIndex; i++) points += progression[i].SkillPoints;
                return points;
            }
        }

        private void Awake() => Initialize();

        public void Initialize()
        {
            if (initialized) return;
            LoadProgression();
            PlayerInventory inventory = GetComponent<PlayerInventory>();
            if (inventory == null) inventory = gameObject.AddComponent<PlayerInventory>();
            inventory.Initialize();
            equipment = GetComponent<PlayerEquipment>();
            if (equipment == null) equipment = gameObject.AddComponent<PlayerEquipment>();
            totalExperience = Mathf.Clamp(PlayerPrefs.GetInt(ExperienceKey, 0), 0, progression[progression.Length - 1].TotalEXP);
            while (levelIndex + 1 < progression.Length && totalExperience >= progression[levelIndex + 1].TotalEXP)
                levelIndex++;
            spentSkillPoints = Mathf.Clamp(PlayerPrefs.GetInt(SpentSkillPointsKey, 0), 0, EarnedSkillPoints);
            currentHealth = MaxHealth;
            currentMana = MaxMana;
            currentStamina = MaxStamina > 0 ? MaxStamina : 100f;
            initialized = true;
        }

        public bool CanRestoreProgress(int experience, int spent)
        {
            if (experience < 0 || experience > progression[progression.Length - 1].TotalEXP || spent < 0) return false;
            int earned = 0;
            foreach (PlayerProgressionRow row in progression)
            {
                if (row.TotalEXP > experience) break;
                earned += row.SkillPoints;
            }
            return spent <= earned;
        }

        public void RestoreSavedState(int experience, int spent, int health, int mana)
        {
            totalExperience = experience;
            spentSkillPoints = spent;
            levelIndex = 0;
            while (levelIndex + 1 < progression.Length && experience >= progression[levelIndex + 1].TotalEXP)
                levelIndex++;
            // A defeated character respawns at full health on the next scene/load.
            currentHealth = health <= 0 ? MaxHealth : Mathf.Min(health, MaxHealth);
            currentMana = health <= 0 ? MaxMana : Mathf.Min(mana, MaxMana);
            PublishChanges();
        }

        private void OnEnable()
        {
            Initialize();
            if (equipment != null) equipment.Changed += OnEquipmentChanged;
        }

        private void OnDisable()
        {
            if (equipment != null) equipment.Changed -= OnEquipmentChanged;
        }

        private const float StaminaRegenPerSecond = 12f;

        private void Update()
        {
            float maxStam = EffectiveMaxStamina;
            if (currentStamina < maxStam && currentHealth > 0 && Time.time >= staminaRegenBlockedUntil)
            {
                float prev = currentStamina;
                currentStamina = Mathf.Min(maxStam, currentStamina + StaminaRegenPerSecond * Time.deltaTime);
                if (!Mathf.Approximately(prev, currentStamina))
                    StaminaChanged?.Invoke(currentStamina, maxStam);
            }

            if (activeBuffs.Count == 0) return;
            bool removed = false;
            float now = Time.time;
            for (int i = activeBuffs.Count - 1; i >= 0; i--)
            {
                if (now >= activeBuffs[i].ExpiresAt)
                {
                    activeBuffs.RemoveAt(i);
                    removed = true;
                }
            }
            if (removed) Changed?.Invoke();
        }

        public bool HasStamina(float amount)
        {
            if (amount <= 0f) return true;
            return currentHealth > 0 && currentStamina >= amount;
        }

        public bool TrySpendStamina(float amount, float regenPauseSeconds = 0.45f)
        {
            if (amount <= 0f) return true;
            if (currentHealth <= 0 || currentStamina < amount) return false;
            currentStamina = Mathf.Max(0f, currentStamina - amount);
            if (regenPauseSeconds > 0f)
                staminaRegenBlockedUntil = Mathf.Max(staminaRegenBlockedUntil, Time.time + regenPauseSeconds);
            StaminaChanged?.Invoke(currentStamina, EffectiveMaxStamina);
            return true;
        }

        public void RestoreFullStamina()
        {
            currentStamina = EffectiveMaxStamina;
            staminaRegenBlockedUntil = 0f;
            StaminaChanged?.Invoke(currentStamina, EffectiveMaxStamina);
        }

        public bool AddTimedBuff(ItemEffectType effectType, float value, float durationSeconds)
        {
            if (value <= 0f) return false;
            float duration = durationSeconds > 0f ? durationSeconds : 15f;
            float normalizedValue = value;
            if (effectType == ItemEffectType.IncreaseCritRate && value > 1f)
                normalizedValue = value * 0.01f;
            else if (effectType == ItemEffectType.IncreaseMoveSpeed)
                normalizedValue = Mathf.Clamp(value > 5f ? value * 0.03f : value, 0.2f, 1.8f);
            for (int i = 0; i < activeBuffs.Count; i++)
            {
                if (activeBuffs[i].EffectType == effectType)
                {
                    activeBuffs[i].Value = Mathf.Max(activeBuffs[i].Value, normalizedValue);
                    activeBuffs[i].ExpiresAt = Time.time + duration;
                    Changed?.Invoke();
                    return true;
                }
            }
            activeBuffs.Add(new TimedBuff { EffectType = effectType, Value = normalizedValue, ExpiresAt = Time.time + duration });
            Changed?.Invoke();
            return true;
        }

        private float GetBuffSum(ItemEffectType effectType)
        {
            if (activeBuffs == null) return 0f;
            float sum = 0f;
            for (int i = 0; i < activeBuffs.Count; i++)
                if (activeBuffs[i].EffectType == effectType) sum += activeBuffs[i].Value;
            return sum;
        }

        public bool AddExperience(int amount)
        {
            if (amount <= 0 || levelIndex >= progression.Length - 1) return false;
            int previousLevel = Level;
            int previousExperience = totalExperience;
            long next = (long)totalExperience + amount;
            totalExperience = (int)Math.Min(next, progression[progression.Length - 1].TotalEXP);
            while (levelIndex + 1 < progression.Length && totalExperience >= progression[levelIndex + 1].TotalEXP)
                levelIndex++;
            PlayerPrefs.SetInt(ExperienceKey, totalExperience);
            PlayerPrefs.Save();
            ExperienceGained?.Invoke(totalExperience - previousExperience);
            if (Level != previousLevel) LevelChanged?.Invoke(Level);
            PublishChanges();
            return true;
        }

        public bool TrySpendSkillPoint()
        {
            if (SkillPoints <= 0) return false;
            spentSkillPoints++;
            PlayerPrefs.SetInt(SpentSkillPointsKey, spentSkillPoints);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return true;
        }

        public bool RestoreHealth(int amount)
        {
            if (amount <= 0 || currentHealth <= 0 || currentHealth >= MaxHealth) return false;
            currentHealth = (int)Math.Min((long)currentHealth + amount, MaxHealth);
            HealthChanged?.Invoke(currentHealth, MaxHealth);
            Changed?.Invoke();
            return true;
        }

        public bool RestoreMana(int amount)
        {
            if (amount <= 0 || currentHealth <= 0 || currentMana >= MaxMana) return false;
            currentMana = (int)Math.Min((long)currentMana + amount, MaxMana);
            ManaChanged?.Invoke(currentMana, MaxMana);
            Changed?.Invoke();
            return true;
        }

        public bool TrySpendMana(int amount)
        {
            if (amount <= 0 || currentHealth <= 0 || currentMana < amount) return false;
            currentMana -= amount;
            ManaChanged?.Invoke(currentMana, MaxMana);
            Changed?.Invoke();
            return true;
        }

        public void ApplyPhysicalDamage(int amount)
        {
            if (amount <= 0 || currentHealth <= 0) return;
            int mitigated = Mathf.Max(1, Mathf.RoundToInt(amount * 100f / (100f + Defense)));
            currentHealth = Mathf.Max(0, currentHealth - mitigated);
            HealthChanged?.Invoke(currentHealth, MaxHealth);
            Changed?.Invoke();
        }

        private void OnEquipmentChanged()
        {
            currentHealth = Mathf.Min(currentHealth, MaxHealth);
            currentMana = Mathf.Min(currentMana, MaxMana);
            PublishChanges();
        }

        private void PublishChanges()
        {
            HealthChanged?.Invoke(currentHealth, MaxHealth);
            ManaChanged?.Invoke(currentMana, MaxMana);
            Changed?.Invoke();
        }

        private static void LoadProgression()
        {
            if (progression != null) return;
            TextAsset data = Resources.Load<TextAsset>("PlayerProgression");
            PlayerProgressionTable table = data != null ? JsonUtility.FromJson<PlayerProgressionTable>(data.text) : null;
            if (table == null || table.levels == null || table.levels.Length == 0)
            {
                Debug.LogError("PlayerProgression resource missing or invalid; using level 1 fallback.");
                progression = new[] { new PlayerProgressionRow { Level = 1, MaxHP = 100, MaxMana = 50,
                    Attack = 10, MagicPower = 5, Defense = 3, MagicDefense = 2,
                    CritRate = 0.05f, CritDamage = 1.5f, AttackSpeed = 1f, MoveSpeed = 4.5f, MaxStamina = 100 } };
                return;
            }
            progression = table.levels;
        }
    }
}
