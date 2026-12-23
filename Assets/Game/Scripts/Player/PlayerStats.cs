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

    // [TÌM] chỉ số nhân vật
    // [TIM] chi so nhan vat
    // [BC-STATS] Chỉ số nhân vật: cấp, EXP, Máu, Mana, Thể lực, 7 nhánh tiềm năng; phát C# event khi thay đổi để UI tự cập nhật.
    /// <summary>Runtime player attributes and progression. Values are sourced from PlayerProgression.json.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerStats : MonoBehaviour
    {
        // Progression is persisted only in the player save file (PlayerSaveAgent);
        // legacy keys are migrated once by LegacySaveMigration.
        public const int StatAxisCount = 7;
        public const int MaxRadarDisplayPoints = 20;
        public const int StatResetGoldCost = 50;

        // Saved allocations are index-based: only ever APPEND new axes, never reorder.
        // 0: Tấn Công | 1: Chí Mạng | 2: Nhanh Nhẹn | 3: Sinh Lực | 4: Phòng Thủ | 5: Tinh Thần | 6: Thể Lực
        public const int AxisStamina = 6;
        public const int StaminaPerPoint = 10;
        public const float StaminaRegenPerPoint = 0.6f;
        private const float BaseStaminaRegenPerSecond = 12f;

        public static readonly string[] StatAxisNames =
        {
            "TẤN CÔNG",
            "CHÍ MẠNG",
            "NHANH NHẸN",
            "SINH LỰC",
            "PHÒNG THỦ",
            "TINH THẦN",
            "THỂ LỰC"
        };

        public static readonly string[] StatAxisBonusDescriptions =
        {
            "+2 Tấn Công / điểm.\nTăng sát thương đòn đánh thường và chiêu vật lý.",
            "+1.5% tỉ lệ Chí Mạng, +5% sát thương Chí Mạng / điểm.",
            "+4% Tốc Đánh, +0.08 Tốc Chạy / điểm.",
            "+18 Máu tối đa / điểm.",
            "+2 Giáp / điểm.\nGiáp giảm sát thương nhận vào theo công thức 100 / (100 + Giáp).",
            "+2 Phép Thuật, +10 Năng Lượng (MP) / điểm.\nPhép Thuật tăng sát thương chiêu phép, lượng máu hồi của chiêu và sát thương sóng chém.\nNăng Lượng dùng để tung chiêu và bắn cung.",
            "+10 Thể Lực tối đa, +0.6 hồi Thể Lực/giây / điểm.\nThể Lực dùng để chạy nhanh, lăn né, nhảy và tung chiêu vật lý."
        };

        private static PlayerProgressionRow[] progression;

        private sealed class TimedBuff
        {
            public ItemEffectType EffectType;
            public float Value;
            public float ExpiresAt;
        }

        private readonly System.Collections.Generic.List<TimedBuff> activeBuffs = new System.Collections.Generic.List<TimedBuff>();
        // Not readonly: an in-Editor recompile during Play keeps spentSkillPoints but would reset a readonly
        // array, silently losing the allocated points on the next save.
        private int[] statAllocations = new int[StatAxisCount];
        private PlayerEquipment equipment;
        private int levelIndex;
        private int totalExperience;
        private int spentSkillPoints;
        private int currentHealth;
        private int currentMana;
        private float currentStamina;
        private float staminaRegenBlockedUntil;
        private bool initialized;

        // [TÌM] sự kiện c# event | observer
        // [TIM] su kien c# event | observer
        // [BC-EVENT] C# event: HUD, hiệu ứng lên cấp, save... đăng ký (+=) để nhận thông báo -> gameplay không phụ thuộc UI.
        public event Action Changed;
        public event Action<int, int> HealthChanged;
        public event Action<int, int> ManaChanged;
        public event Action<float, float> StaminaChanged;
        public event Action<int> LevelChanged;
        public event Action<int> ExperienceGained;

        // Mô tả: Cấp hiện tại của nhân vật.
        public int Level => Row.Level;
        public int MaxLevel => progression != null ? progression.Length : 1;
        public int TotalExperience => totalExperience;
        public int SpentSkillPoints => spentSkillPoints;
        public int ExperienceInLevel => totalExperience - Row.TotalEXP;
        public int ExperienceToNextLevel => Row.RequiredEXP;
        // Mô tả: Điểm kỹ năng còn chưa dùng = tổng điểm nhận được theo cấp - đã tiêu.
        public int SkillPoints => Mathf.Max(0, EarnedSkillPoints - spentSkillPoints);
        // Mô tả: Máu tối đa = máu theo cấp + 18 × điểm Sinh lực + máu từ trang bị.
        public int MaxHealth => Mathf.Max(1, Row.MaxHP + statAllocations[3] * 18 + (equipment != null ? equipment.HPBonus : 0));
        // Mô tả: Năng lượng tối đa = mana theo cấp + 10 × điểm Tinh thần + mana từ trang bị.
        public int MaxMana => Mathf.Max(0, Row.MaxMana + statAllocations[5] * 10 + (equipment != null ? equipment.ManaBonus : 0));
        public int CurrentHealth => currentHealth;
        public int CurrentMana => currentMana;
        public float CurrentStamina => currentStamina;
        // Mô tả: Tấn công = công theo cấp + 2 × điểm Tấn công + trang bị + buff tăng công.
        public int Attack => Mathf.Max(0, Row.Attack + statAllocations[0] * 2 + (equipment != null ? equipment.AttackBonus : 0) + Mathf.RoundToInt(GetBuffSum(ItemEffectType.IncreaseAttack)));
        // Mô tả: Phép thuật = phép theo cấp + 2 × điểm Tinh thần + trang bị.
        public int MagicPower => Mathf.Max(0, Row.MagicPower + statAllocations[5] * 2 + (equipment != null ? equipment.MagicPowerBonus : 0));
        // Mô tả: Giáp = giáp theo cấp + 2 × điểm Phòng thủ + trang bị + buff tăng thủ.
        public int Defense => Mathf.Max(0, Row.Defense + statAllocations[4] * 2 + (equipment != null ? equipment.DefenseBonus : 0) + Mathf.RoundToInt(GetBuffSum(ItemEffectType.IncreaseDefense)));
        public int MagicDefense => Mathf.Max(0, Row.MagicDefense + statAllocations[4] * 1 + (equipment != null ? equipment.MagicDefenseBonus : 0));
        // Mô tả: Tỉ lệ chí mạng (0..1) = theo cấp + 1.5% × điểm Chí mạng + trang bị + buff.
        public float CritRate => Mathf.Clamp01(Row.CritRate + statAllocations[1] * 0.015f + (equipment != null ? equipment.CritRateBonus : 0) + GetBuffSum(ItemEffectType.IncreaseCritRate));
        // Mô tả: Hệ số sát thương chí mạng (≥ 1) = theo cấp + 5% × điểm Chí mạng + trang bị.
        public float CritDamage => Mathf.Max(1f, Row.CritDamage + statAllocations[1] * 0.05f + (equipment != null ? equipment.CritDamageBonus : 0));
        // Mô tả: Tốc đánh = theo cấp + 4% × điểm Nhanh nhẹn + trang bị.
        public float AttackSpeed => Mathf.Max(0.01f, Row.AttackSpeed + statAllocations[2] * 0.04f + (equipment != null ? equipment.AttackSpeedBonus : 0));
        public float BaseMoveSpeed => Row.MoveSpeed;
        // Mô tả: Tốc chạy = theo cấp + 0.08 × điểm Nhanh nhẹn + trang bị + buff tốc chạy.
        public float MoveSpeed => Mathf.Max(0f, Row.MoveSpeed + statAllocations[2] * 0.08f + (equipment != null ? equipment.MoveSpeedBonus : 0) + GetBuffSum(ItemEffectType.IncreaseMoveSpeed));
        public float CooldownRate => equipment != null ? equipment.CooldownRateBonus : 0f;
        public float Luck => equipment != null ? equipment.LuckBonus : 0f;
        // Mô tả: Thể lực tối đa = thể lực theo cấp + 10 × điểm Thể lực.
        public int MaxStamina => Row.MaxStamina + statAllocations[AxisStamina] * StaminaPerPoint;
        // Mô tả: Hồi thể lực mỗi giây = 12 + 0.6 × điểm Thể lực.
        public float StaminaRegenPerSecond => BaseStaminaRegenPerSecond + statAllocations[AxisStamina] * StaminaRegenPerPoint;
        public float EffectiveMaxStamina => MaxStamina > 0 ? MaxStamina : 100f;

        // Mô tả: Dòng dữ liệu cấp hiện tại trong bảng PlayerProgression (nạp lần đầu nếu cần).
        private PlayerProgressionRow Row
        {
            get
            {
                if (progression == null || progression.Length == 0)
                    LoadProgression();
                return progression[Mathf.Clamp(levelIndex, 0, progression.Length - 1)];
            }
        }
        // Mô tả: Tổng điểm kỹ năng nhận được từ cấp 1 tới cấp hiện tại.
        private int EarnedSkillPoints
        {
            get
            {
                int points = 0;
                for (int i = 0; i <= levelIndex; i++) points += progression[i].SkillPoints;
                return points;
            }
        }

        // Mô tả: Khởi tạo chỉ số khi component được tạo.
        private void Awake() => Initialize();

        // Mô tả: Khởi tạo một lần: nạp bảng cấp, đảm bảo có PlayerInventory và PlayerEquipment,
        //   đưa nhân vật về cấp 1, đầy máu/mana/thể lực.
        public void Initialize()
        {
            if (initialized) return;
            LoadProgression();
            PlayerInventory inventory = GetComponent<PlayerInventory>();
            if (inventory == null) inventory = gameObject.AddComponent<PlayerInventory>();
            inventory.Initialize();
            equipment = GetComponent<PlayerEquipment>();
            if (equipment == null) equipment = gameObject.AddComponent<PlayerEquipment>();
            // A fresh character; PlayerSaveAgent restores saved progression right after.
            totalExperience = 0;
            levelIndex = 0;
            spentSkillPoints = 0;
            Array.Clear(statAllocations, 0, StatAxisCount);
            currentHealth = MaxHealth;
            currentMana = MaxMana;
            currentStamina = MaxStamina > 0 ? MaxStamina : 100f;
            initialized = true;
        }

        // Mô tả: Số điểm đã cộng vào một trục chỉ số (0..6).
        public int GetAllocatedPoints(int axisIndex)
        {
            if (axisIndex < 0 || axisIndex >= StatAxisCount) return 0;
            return statAllocations[axisIndex];
        }

        // Mô tả: Tổng điểm đã cộng vào tất cả các trục chỉ số.
        public int GetTotalAllocatedPoints()
        {
            int sum = 0;
            for (int i = 0; i < StatAxisCount; i++) sum += statAllocations[i];
            return sum;
        }

        // Mô tả: Sao chép mảng điểm chỉ số để ghi vào file save.
        public int[] CaptureStatAllocations()
        {
            var copy = new int[StatAxisCount];
            Array.Copy(statAllocations, copy, StatAxisCount);
            return copy;
        }

        // Mô tả: Nạp lại điểm chỉ số từ file save, kẹp máu/mana theo giới hạn mới và báo thay đổi.
        public void RestoreStatAllocations(int[] saved)
        {
            FillAllocations(saved);
            currentHealth = Mathf.Min(currentHealth, MaxHealth);
            currentMana = Mathf.Min(currentMana, MaxMana);
            PublishChanges();
        }

        // Mô tả: Ghi mảng điểm chỉ số, không cho tổng vượt quá số điểm đã tiêu (chống save bị sửa).
        // Saved points, capped by the points actually spent.
        private void FillAllocations(int[] saved)
        {
            Array.Clear(statAllocations, 0, StatAxisCount);
            if (saved != null)
            {
                int count = Mathf.Min(saved.Length, StatAxisCount);
                int runningTotal = 0;
                for (int i = 0; i < count; i++)
                {
                    int val = Mathf.Max(0, saved[i]);
                    if (runningTotal + val > spentSkillPoints)
                        val = Mathf.Max(0, spentSkillPoints - runningTotal);
                    statAllocations[i] = val;
                    runningTotal += val;
                }
            }
        }

        // Mô tả: Xác nhận cộng điểm chỉ số trên biểu đồ radar: chỉ cho cộng (không trừ), tổng phải ≤ điểm còn lại.
        //   Máu/mana/thể lực hiện tại tăng theo phần tối đa vừa tăng. Trả thông báo tiếng Việt.
        public bool TryCommitStatAllocations(int[] deltaPoints, out string message)
        {
            message = string.Empty;
            if (deltaPoints == null || deltaPoints.Length != StatAxisCount)
            {
                message = "Dữ liệu phân bổ không hợp lệ.";
                return false;
            }

            int totalDelta = 0;
            for (int i = 0; i < StatAxisCount; i++)
            {
                if (deltaPoints[i] < 0)
                {
                    message = "Không thể trừ điểm đã xác nhận. Hãy dùng Tẩy Điểm.";
                    return false;
                }
                totalDelta += deltaPoints[i];
            }

            if (totalDelta <= 0)
            {
                message = "Chưa có điểm mới nào được chọn.";
                return false;
            }

            if (totalDelta > SkillPoints)
            {
                message = $"Không đủ Điểm Kỹ Năng (cần {totalDelta}, hiện có {SkillPoints}).";
                return false;
            }

            int prevMaxHp = MaxHealth;
            int prevMaxMp = MaxMana;
            float prevMaxStamina = EffectiveMaxStamina;
            for (int i = 0; i < StatAxisCount; i++)
                statAllocations[i] += deltaPoints[i];

            spentSkillPoints += totalDelta;

            int hpGain = Mathf.Max(0, MaxHealth - prevMaxHp);
            int mpGain = Mathf.Max(0, MaxMana - prevMaxMp);
            float staminaGain = Mathf.Max(0f, EffectiveMaxStamina - prevMaxStamina);
            if (hpGain > 0 && currentHealth > 0)
                currentHealth = Mathf.Min(MaxHealth, currentHealth + hpGain);
            if (mpGain > 0)
                currentMana = Mathf.Min(MaxMana, currentMana + mpGain);
            if (staminaGain > 0f)
                currentStamina = Mathf.Min(EffectiveMaxStamina, currentStamina + staminaGain);

            PublishChanges();
            message = $"Đã phân bổ thành công +{totalDelta} điểm chỉ số!";
            return true;
        }

        // Mô tả: Tẩy điểm chỉ số: trừ vàng (nếu có phí), hoàn trả toàn bộ điểm đã cộng, kẹp máu/mana/thể lực.
        public bool TryResetStatAllocations(PlayerInventory inventory, int goldCost, out string message)
        {
            int allocated = GetTotalAllocatedPoints();
            if (allocated <= 0)
            {
                message = "Chưa có điểm chỉ số nào để tẩy.";
                return false;
            }

            if (goldCost > 0)
            {
                if (inventory == null || inventory.Gold < goldCost)
                {
                    int curGold = inventory != null ? inventory.Gold : 0;
                    message = $"Không đủ Vàng để tẩy điểm (cần {goldCost:N0}, hiện có {curGold:N0}).";
                    return false;
                }
                if (!inventory.TrySpendGold(goldCost))
                {
                    message = "Không thể trừ Vàng.";
                    return false;
                }
            }

            Array.Clear(statAllocations, 0, StatAxisCount);
            spentSkillPoints = Mathf.Max(0, spentSkillPoints - allocated);

            currentHealth = Mathf.Min(currentHealth, MaxHealth);
            currentMana = Mathf.Min(currentMana, MaxMana);
            currentStamina = Mathf.Min(currentStamina, EffectiveMaxStamina);
            PublishChanges();

            message = goldCost > 0
                ? $"Đã hoàn trả {allocated} điểm kỹ năng (-{goldCost:N0} Vàng)."
                : $"Đã hoàn trả {allocated} điểm kỹ năng.";
            return true;
        }

        // Mô tả: Kiểm tra EXP và số điểm đã tiêu trong file save có hợp lệ không (không vượt mức tối đa có thể nhận).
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

        // Mô tả: Nạp lại tiến độ từ file save (không kèm điểm chỉ số).
        /// <summary>Restores progression and resources; attribute allocations are left as they are.</summary>
        public void RestoreSavedState(int experience, int spent, int health, int mana)
            => RestoreSavedState(experience, spent, health, mana, null, false);

        // Mô tả: Nạp lại tiến độ từ file save kèm điểm chỉ số.
        /// <summary>
        /// Restores a saved character in one step. Attribute points raise Max HP and Max Mana, so they are
        /// applied before the saved HP/mana are clamped; otherwise every load would cut that bonus off.
        /// </summary>
        public void RestoreSavedState(int experience, int spent, int health, int mana, int[] allocations)
            => RestoreSavedState(experience, spent, health, mana, allocations, true);

        // Mô tả: Đặt EXP, tính lại cấp từ bảng, điểm đã tiêu, điểm chỉ số (nếu có),
        //   máu và mana (máu ≤ 0 thì hồi đầy). Báo mọi sự kiện thay đổi.
        private void RestoreSavedState(int experience, int spent, int health, int mana, int[] allocations, bool restoreAllocations)
        {
            totalExperience = experience;
            spentSkillPoints = spent;
            levelIndex = 0;
            while (levelIndex + 1 < progression.Length && experience >= progression[levelIndex + 1].TotalEXP)
                levelIndex++;
            if (restoreAllocations) FillAllocations(allocations);
            // A defeated character respawns at full health on the next scene/load.
            currentHealth = health <= 0 ? MaxHealth : Mathf.Min(health, MaxHealth);
            currentMana = health <= 0 ? MaxMana : Mathf.Min(mana, MaxMana);
            PublishChanges();
        }

        // Mô tả: Khởi tạo và đăng ký sự kiện đổi trang bị để tính lại chỉ số.
        private void OnEnable()
        {
            Initialize();
            if (equipment != null) equipment.Changed += OnEquipmentChanged;
        }

        // Mô tả: Hủy đăng ký sự kiện đổi trang bị.
        private void OnDisable()
        {
            if (equipment != null) equipment.Changed -= OnEquipmentChanged;
        }

        // Mô tả: Hồi thể lực theo thời gian (khi còn sống và hết thời gian chờ sau khi tiêu);
        //   xóa các buff đã hết hạn và báo Changed.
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

        // Mô tả: Có đủ thể lực để thực hiện hành động không.
        public bool HasStamina(float amount)
        {
            if (amount <= 0f) return true;
            return currentHealth > 0 && currentStamina >= amount;
        }

        // [TÌM] trừ thể lực
        // [TIM] tru the luc
        // [BC-STATS] Trừ Thể lực (chạy nhanh, lướt né, chiêu vũ khí) và tạm dừng hồi thể lực một chút.
        // Mô tả: Tiêu thể lực (chạy nhanh, lăn né, nhảy, kỹ năng vật lý) và tạm dừng hồi thể lực một lúc.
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

        // Mô tả: Hồi một lượng thể lực (vd ân phước ở bia), không vượt tối đa; đã chết hoặc đầy thì không hồi.
        public bool RestoreStamina(float amount)
        {
            float max = EffectiveMaxStamina;
            if (amount <= 0f || currentHealth <= 0 || currentStamina >= max) return false;
            currentStamina = Mathf.Min(max, currentStamina + amount);
            StaminaChanged?.Invoke(currentStamina, max);
            return true;
        }

        // Mô tả: Hồi đầy thể lực ngay.
        public void RestoreFullStamina()
        {
            currentStamina = EffectiveMaxStamina;
            staminaRegenBlockedUntil = 0f;
            StaminaChanged?.Invoke(currentStamina, EffectiveMaxStamina);
        }

        // Mô tả: Thời gian còn lại (giây) của buff theo loại.
        public float GetTimedBuffRemaining(ItemEffectType type)
        {
            float remaining = 0f;
            foreach (var buff in activeBuffs)
                if (buff.EffectType == type) remaining = Mathf.Max(remaining, buff.ExpiresAt - Time.time);
            return Mathf.Max(0f, remaining);
        }

        // Mô tả: Thêm buff có thời hạn (thuốc, kỹ năng): chuẩn hóa giá trị chí mạng/tốc chạy;
        //   buff cùng loại thì lấy giá trị lớn hơn và làm mới thời gian.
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

        // Mô tả: Tổng giá trị các buff đang có của một loại.
        private float GetBuffSum(ItemEffectType effectType)
        {
            if (activeBuffs == null) return 0f;
            float sum = 0f;
            for (int i = 0; i < activeBuffs.Count; i++)
                if (activeBuffs[i].EffectType == effectType) sum += activeBuffs[i].Value;
            return sum;
        }

        // [TÌM] lên cấp | cộng kinh nghiệm
        // [TIM] len cap | cong kinh nghiem
        // [BC-STATS] Cộng EXP -> lên cấp theo bảng Resources/PlayerProgression.json (30 cấp), bắn event LevelChanged.
        // Mô tả: Cộng EXP (khi giết quái, xong nhiệm vụ): tăng cấp khi đủ EXP theo bảng,
        //   báo ExperienceGained, LevelChanged (hiệu ứng lên cấp) và cập nhật chỉ số.
        public bool AddExperience(int amount)
        {
            if (amount <= 0 || levelIndex >= progression.Length - 1) return false;
            int previousLevel = Level;
            int previousExperience = totalExperience;
            long next = (long)totalExperience + amount;
            totalExperience = (int)Math.Min(next, progression[progression.Length - 1].TotalEXP);
            while (levelIndex + 1 < progression.Length && totalExperience >= progression[levelIndex + 1].TotalEXP)
                levelIndex++;
            ExperienceGained?.Invoke(totalExperience - previousExperience);
            if (Level != previousLevel) LevelChanged?.Invoke(Level);
            PublishChanges();
            return true;
        }

        // [TÌM] cộng điểm tiềm năng
        // [TIM] cong diem tiem nang
        // Mô tả: Tiêu 1 điểm kỹ năng.
        public bool TrySpendSkillPoint()
        {
            if (SkillPoints <= 0) return false;
            spentSkillPoints++;
            Changed?.Invoke();
            return true;
        }

        // Mô tả: Hồi máu (thuốc, kỹ năng, bàn thờ), không vượt máu tối đa; đã chết hoặc đầy máu thì không hồi.
        public bool RestoreHealth(int amount)
        {
            if (amount <= 0 || currentHealth <= 0 || currentHealth >= MaxHealth) return false;
            currentHealth = (int)Math.Min((long)currentHealth + amount, MaxHealth);
            HealthChanged?.Invoke(currentHealth, MaxHealth);
            Changed?.Invoke();
            return true;
        }

        // Mô tả: Hồi sinh tại điểm kiểm tra: đầy máu, mana, thể lực và xóa buff.
        /// <summary>Revives the player at a checkpoint without changing saved progression or inventory.</summary>
        public void ReviveAtCheckpoint()
        {
            currentHealth = MaxHealth;
            currentMana = MaxMana;
            currentStamina = EffectiveMaxStamina;
            activeBuffs.Clear();
            PublishChanges();
        }

        // Mô tả: Hồi năng lượng (mana), không vượt tối đa.
        public bool RestoreMana(int amount)
        {
            if (amount <= 0 || currentHealth <= 0 || currentMana >= MaxMana) return false;
            currentMana = (int)Math.Min((long)currentMana + amount, MaxMana);
            ManaChanged?.Invoke(currentMana, MaxMana);
            Changed?.Invoke();
            return true;
        }

        // [TÌM] trừ mana
        // [TIM] tru mana
        // Mô tả: Tiêu mana để tung phép; không đủ thì trả false.
        public bool TrySpendMana(int amount)
        {
            if (amount <= 0 || currentHealth <= 0 || currentMana < amount) return false;
            currentMana -= amount;
            ManaChanged?.Invoke(currentMana, MaxMana);
            Changed?.Invoke();
            return true;
        }

        // Mô tả: Trừ máu do sát thương vật lý sau khi giảm theo Giáp (DamageMath.Mitigate).
        public void ApplyPhysicalDamage(int amount)
        {
            if (amount <= 0 || currentHealth <= 0) return;
            int mitigated = DungeonMerchant.Combat.DamageMath.Mitigate(amount, Defense);
            currentHealth = Mathf.Max(0, currentHealth - mitigated);
            HealthChanged?.Invoke(currentHealth, MaxHealth);
            Changed?.Invoke();
        }

        // Mô tả: Khi đổi trang bị: kẹp máu/mana hiện tại theo giới hạn mới và báo thay đổi.
        private void OnEquipmentChanged()
        {
            currentHealth = Mathf.Min(currentHealth, MaxHealth);
            currentMana = Mathf.Min(currentMana, MaxMana);
            PublishChanges();
        }

        // Mô tả: Báo đồng loạt các sự kiện máu, mana, thể lực và Changed để UI cập nhật.
        private void PublishChanges()
        {
            currentStamina = Mathf.Clamp(currentStamina, 0f, EffectiveMaxStamina);
            HealthChanged?.Invoke(currentHealth, MaxHealth);
            ManaChanged?.Invoke(currentMana, MaxMana);
            StaminaChanged?.Invoke(currentStamina, EffectiveMaxStamina);
            Changed?.Invoke();
        }

        // Mô tả: Nạp bảng cấp độ Resources/PlayerProgression.json; thiếu hoặc lỗi thì dùng một cấp mặc định.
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
