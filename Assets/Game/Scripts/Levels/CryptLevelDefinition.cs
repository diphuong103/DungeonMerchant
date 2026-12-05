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
        public float delay = 1.5f;
        public bool needsInteraction;
    }

    [Serializable] public sealed class CryptZone
    {
        public string displayName, sealName, rewardItem;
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

    [CreateAssetMenu(menuName = "Dungeon Merchant/Levels/Crypt Level", fileName = "Level01Definition")]
    public sealed class CryptLevelDefinition : ScriptableObject
    {
        public CryptEnemyDefinition[] enemies;
        public CryptZone[] zones;
        public CryptGateDefinition[] gates;
        public Sprite brazierSprite, pillarSprite, chestSprite;
        public Vector2Int secondCorridorTrigger = new Vector2Int(17, -15);
        public Vector2Int ritualCell = new Vector2Int(44, -12);
        public Vector2Int bossCell = new Vector2Int(48, -12);
        public Vector2Int chestCell = new Vector2Int(29, -23);
        public Vector2Int[] restCells = { new Vector2Int(19, -18), new Vector2Int(37, -9) };
        public Vector2Int[] beamCells = { new Vector2Int(45, -10), new Vector2Int(46, -15) };
        public Vector2Int[] bossPillarCells = { new Vector2Int(46, -10), new Vector2Int(48, -14) };
        public CryptEnemyDefinition Enemy(string id) => Array.Find(enemies, e => e.id == id);
    }
}
