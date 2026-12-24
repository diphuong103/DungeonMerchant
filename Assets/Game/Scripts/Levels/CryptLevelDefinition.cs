using System;
using UnityEngine;
using DungeonMerchant.Enemies;

namespace DungeonMerchant.Levels
{
    public enum CryptEnemyTier { Regular, Elite, MiniBoss, FinalBoss }

    [Serializable]
    public sealed class CryptEnemyDefinition
    {
        public string id, displayName;
        public CryptEnemyTier tier;
        public EnemyBrain prefab;
        public int health, damage, experience, gold;
        public float speed, cooldown, radius = 0.4f;
        public bool ranged;
        public Color tint = Color.magenta;
    }

    [Serializable] public sealed class CryptSpawn
    {
        public string enemyId;
        public Vector2Int cell;
    }

    [Serializable] public sealed class CryptWave
    {
        public CryptSpawn[] enemies;
        public float delay = 2f;
    }

    [Serializable] public sealed class CryptZone
    {
        public string displayName, sealName, rewardItem;
        // [TÌM] icon ấn triệu hồi boss | [TIM] icon an trieu hoi boss
        public Sprite sealIcon;
        public Vector2Int triggerCell, sealCell;
        public Vector2 triggerSize;
        public Vector2Int[] markers, floorCells;
        public CryptWave[] waves;
    }

    [Serializable] public sealed class CryptGateDefinition
    {
        public string id;
        public Vector2 center, size;
        public int opensAfterZone;
        public int sideA, sideB;
    }

    // [TÌM] cấu hình màn 1 | chỉ số quái màn 1
    // [TIM] cau hinh man 1 | chi so quai man 1
    // [BC-DATA][BC-LEVEL] Cấu hình màn Hầm mộ (khu vực, đợt quái, cổng, vị trí) bằng ScriptableObject.
    [CreateAssetMenu(menuName = "Dungeon Merchant/Levels/Crypt Level", fileName = "Level01Definition")]
    public sealed class CryptLevelDefinition : ScriptableObject
    {
        public CryptEnemyDefinition[] enemies;
        public CryptZone[] zones;
        public CryptGateDefinition[] gates;
        public Sprite brazierSprite, pillarSprite, chestSprite;
        // Ground sprite of 'Hạt Sáng' (dropped by the Final Boss's servants).
        public Sprite lightShardSprite;
        // Mô tả: Icon của Ấn thứ 'index' (null nếu chưa gán).
        public Sprite SealIcon(int index) => zones != null && index >= 0 && index < zones.Length ? zones[index].sealIcon : null;
        public Vector2Int ritualCell = new Vector2Int(48, -12);
        public Vector2Int bossCell = new Vector2Int(48, -12);
        public Vector2Int chestCell = new Vector2Int(29, -23);
        public Vector2Int[] restCells = { new Vector2Int(19, -18), new Vector2Int(37, -9) };
        public Vector2Int[] beamCells = { new Vector2Int(45, -10), new Vector2Int(46, -15) };
        public Vector2Int[] bossPillarCells = { new Vector2Int(46, -10), new Vector2Int(48, -14) };

        [Header("Scaling by player level (level 1 = base values)")]
        [Tooltip("Extra health per player level above 1 for Mini-Bosses and the Final Boss (0.12 = +12% per level).")]
        [Min(0f)] public float bossHealthPerLevel = 0.12f;
        [Tooltip("Extra health per player level above 1 for Elites.")]
        [Min(0f)] public float eliteHealthPerLevel = 0.05f;
        [Tooltip("Base damage multiplier for every enemy in this level.")]
        [Min(0f)] public float enemyDamageMultiplier = 1.5f;
        [Tooltip("Extra damage per player level above 1 for every enemy (0.06 = +6% per level).")]
        [UnityEngine.Serialization.FormerlySerializedAs("bossDamagePerLevel")]
        [Min(0f)] public float damagePerLevel = 0.06f;

        [Header("Final boss summons")]
        [Tooltip("Seconds between the Final Boss's summons once phase two has begun.")]
        [Min(4f)] public float bossSummonInterval = 16f;
        [Tooltip("Most summoned minions alive at once.")]
        [Min(1)] public int bossSummonCap = 4;
        public string[] bossSummonIds = { "crypt_acolyte", "bone_rat", "bat_mage" };

        // Mô tả: Tìm định nghĩa quái theo id (vd "bone_rat") trong danh sách của màn 1.
        public CryptEnemyDefinition Enemy(string id) => Array.Find(enemies, e => e.id == id);

        // Mô tả: Hệ số máu của quái theo cấp người chơi: boss/miniboss +12% mỗi cấp trên 1, tinh anh +5%, quái thường giữ nguyên.
        //   Giúp người chơi cấp cao vẫn gặp trận đấu có thử thách.
        public float HealthScale(CryptEnemyTier tier, int playerLevel)
        {
            int extra = Mathf.Max(0, playerLevel - 1);
            if (tier >= CryptEnemyTier.MiniBoss) return 1f + bossHealthPerLevel * extra;
            return tier == CryptEnemyTier.Elite ? 1f + eliteHealthPerLevel * extra : 1f;
        }
        // Mô tả: Hệ số sát thương của quái: enemyDamageMultiplier (1.5) x (1 + 6% mỗi cấp người chơi trên 1). Áp dụng cho mọi bậc quái.
        public float DamageScale(CryptEnemyTier tier, int playerLevel)
            => enemyDamageMultiplier * (1f + damagePerLevel * Mathf.Max(0, playerLevel - 1));
    }
}
