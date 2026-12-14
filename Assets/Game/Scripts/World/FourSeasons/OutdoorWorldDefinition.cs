using System;
using UnityEngine;
using DungeonMerchant.Enemies;

namespace FourSeasonsWorld
{
    public enum OutdoorAttack { Melee, Charge, Projectile, Area }

    /// <summary>Single probabilistic ground drop entry for an outdoor enemy.</summary>
    [Serializable] public sealed class OutdoorLootDrop
    {
        public string itemId;
        [Range(0f, 1f)] public float chance = 1f;
        [Min(1)] public int minQuantity = 1;
        [Min(1)] public int maxQuantity = 1;
    }

    [Serializable] public sealed class OutdoorEnemyDefinition
    {
        public string id, displayName, region, materialId;
        public EnemyBrain prefab;
        public OutdoorAttack attack;
        public bool elite;
        public int health=35,damage=7,experience=6,gold=4,lootQuantity=1;
        public OutdoorLootDrop[] lootTable = Array.Empty<OutdoorLootDrop>();
        public float speed=1.8f,range=1.3f,cooldown=2.4f,windup=.7f;
        public Color color=Color.white;
    }
    [Serializable] public sealed class OutdoorCampDefinition
    {
        public string id,region;
        public Vector2 center;
        public int[] enemies;
        public float respawnSeconds=75;
    }
    [CreateAssetMenu(menuName="Dungeon Merchant/Outdoor World")]
    public sealed class OutdoorWorldDefinition : ScriptableObject
    {
        public Vector2 min=new Vector2(-101,-97),size=new Vector2(200,200);
        public OutdoorEnemyDefinition[] enemies=Array.Empty<OutdoorEnemyDefinition>();
        public OutdoorCampDefinition[] camps=Array.Empty<OutdoorCampDefinition>();
        public int regularBudget=12,eliteBudget=1;
        public float activateDistance=48,despawnDistance=65,minimumSpawnDistance=16,leashDistance=26;
        [Min(5f)] public float lootDisplaySeconds = 120f;
        public bool Contains(Vector2 point) => new Rect(min,size).Contains(point);
    }
}
