using System.Collections.Generic;
using UnityEngine;
using DungeonMerchant.Player;

[DisallowMultipleComponent]
public sealed class DaCatPoisonEffect : MonoBehaviour
{
    [System.Serializable]
    private struct PoisonStack
    {
        public int damagePerTick;
        public float secondsLeft;
        public float secondsToNextTick;
    }

    [SerializeField, Min(1)] private int maxStacks = 3;
    private readonly List<PoisonStack> stacks = new List<PoisonStack>();
    private PlayerHealth health;

    private void Awake() => health = GetComponent<PlayerHealth>();

    public void Apply(int damagePerTick, float duration, int stackLimit)
    {
        if (damagePerTick <= 0 || duration <= 0f || health == null || health.IsPoisonWarded) return;
        maxStacks = Mathf.Max(1, stackLimit);
        if (stacks.Count >= maxStacks) return;
        stacks.Add(new PoisonStack { damagePerTick = damagePerTick, secondsLeft = duration, secondsToNextTick = 1f });
    }

    private void Update()
    {
        if (health == null || health.IsDead) { stacks.Clear(); return; }
        for (int i = stacks.Count - 1; i >= 0; i--)
        {
            PoisonStack stack = stacks[i];
            stack.secondsLeft -= Time.deltaTime;
            stack.secondsToNextTick -= Time.deltaTime;
            if (stack.secondsLeft <= 0f) { stacks.RemoveAt(i); continue; }
            if (stack.secondsToNextTick <= 0f)
            {
                health.TakePoisonDamage(stack.damagePerTick);
                stack.secondsToNextTick += 1f;
            }
            stacks[i] = stack;
        }
        if (stacks.Count == 0) Destroy(this);
    }
}
