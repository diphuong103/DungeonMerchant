#if UNITY_EDITOR
using System.Collections.Generic;
using DungeonMerchant.Combat;
using UnityEngine;

namespace DungeonMerchant.Player
{
    // Editor-only damage receiver: no rewards, saves or AI side effects.
    public sealed class SkillVfxValidationTarget : MonoBehaviour, IDamageable
    {
        public readonly List<float> hitTimes = new List<float>();
        public readonly List<int> hitAmounts = new List<int>();
        public void TakeDamage(int amount, Vector2 direction, float knockback = 0f)
        { hitTimes.Add(Time.time); hitAmounts.Add(amount); }
    }
}
#endif
