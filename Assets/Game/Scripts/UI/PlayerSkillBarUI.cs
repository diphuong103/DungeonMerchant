using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DungeonMerchant.UI
{
    /// <summary>Binds HUD - Skills slots to Q / E / R / T (avoiding W movement conflict) with real cast, mana, and cooldowns.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerSkillBarUI : MonoBehaviour
    {
        private static readonly string[] KeyLabels = { "Q", "E", "R", "T" };
        private static readonly string[] SkillNames = { "HỎA CẦU", "BĂNG TIỄN", "HỘ THÂN", "SÓNG CHẤN" };
        private static readonly int[] ManaCosts = { 15, 12, 20, 25 };
        private static readonly float[] StaminaCosts = { 30f, 28f, 35f, 40f };
        private static readonly float[] Cooldowns = { 3.0f, 2.5f, 8.0f, 6.0f };

        private readonly float[] readyAt = new float[4];
        private readonly TMP_Text[] keyTexts = new TMP_Text[4];
        private readonly TMP_Text[] nameTexts = new TMP_Text[4];
        private readonly Image[] slotBackgrounds = new Image[4];

        private TopDownCharacterController controller;
        private PlayerStats stats;
        private bool built;

        private void Awake()
        {
            ResolveReferences();
            Build();
        }

        private void OnEnable()
        {
            ResolveReferences();
            if (!built) Build();
        }

        private void ResolveReferences()
        {
            if (controller == null) controller = FindFirstObjectByType<TopDownCharacterController>();
            if (stats == null && controller != null) stats = controller.GetComponent<PlayerStats>();
        }

        private void Build()
        {
            Transform bar = transform.Find("HUD - Skills");
            if (bar == null)
                return;

            for (int i = 0; i < 4; i++)
            {
                Transform slot = bar.Find("Skill Slot " + (i + 1));
                if (slot == null) continue;

                slotBackgrounds[i] = slot.GetComponent<Image>();

                Transform keyTransform = slot.Find("Skill Key");
                if (keyTransform != null)
                {
                    keyTexts[i] = keyTransform.GetComponent<TMP_Text>();
                    if (keyTexts[i] != null)
                        keyTexts[i].text = KeyLabels[i];
                }

                Transform nameTransform = slot.Find("Skill Name");
                if (nameTransform != null)
                {
                    nameTexts[i] = nameTransform.GetComponent<TMP_Text>();
                    if (nameTexts[i] != null)
                        nameTexts[i].text = SkillNames[i];
                }

                Button btn = slot.GetComponent<Button>();
                if (btn == null) btn = slot.gameObject.AddComponent<Button>();
                btn.targetGraphic = slotBackgrounds[i];
                int index = i;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => TryCastSkill(index));
            }

            built = true;
        }

        private void Update()
        {
            UpdateCooldownVisuals();

            if (HubMenuHotkeys.WorldInputBlocked || controller == null || controller.IsDead)
                return;

            for (int i = 0; i < 4; i++)
            {
                if (SkillKeyPressed(i))
                    TryCastSkill(i);
            }
        }

        private void UpdateCooldownVisuals()
        {
            for (int i = 0; i < 4; i++)
            {
                float remaining = readyAt[i] - Time.time;
                if (keyTexts[i] != null)
                    keyTexts[i].text = remaining > 0.05f ? Mathf.CeilToInt(remaining).ToString() : KeyLabels[i];
                if (slotBackgrounds[i] != null)
                    slotBackgrounds[i].color = remaining > 0.05f ? new Color(0.55f, 0.55f, 0.65f, 0.85f) : Color.white;
            }
        }

        public void TryCastSkill(int index)
        {
            if (index < 0 || index >= 4 || HubMenuHotkeys.WorldInputBlocked)
                return;

            ResolveReferences();
            if (controller == null || stats == null || controller.IsBusy)
                return;

            if (Time.time < readyAt[index])
                return;

            if (stats.CurrentMana < ManaCosts[index] || !stats.HasStamina(StaminaCosts[index]))
                return;

            if (!stats.TrySpendMana(ManaCosts[index]))
                return;
            stats.TrySpendStamina(StaminaCosts[index], 0.65f);

            float cdReduction = Mathf.Clamp(stats.CooldownRate, 0f, 0.5f);
            readyAt[index] = Time.time + Cooldowns[index] * (1f - cdReduction);

            controller.PlayCastAnimation();
            Vector2 aim = controller.GetAimDirection();
            int power = stats.Attack + stats.MagicPower;

            switch (index)
            {
                case 0: // Q - Fireball
                    controller.SpawnSkillProjectile(aim, 10.5f, Mathf.RoundToInt(power * 1.35f), new Color(1f, 0.42f, 0.18f, 1f), 1);
                    break;
                case 1: // E - Ice Shard (3-way fan)
                    float[] angles = { -16f, 0f, 16f };
                    int shardDmg = Mathf.Max(4, Mathf.RoundToInt(power * 0.7f));
                    for (int a = 0; a < angles.Length; a++)
                    {
                        Vector2 dir = Rotate(aim, angles[a]);
                        controller.SpawnSkillProjectile(dir, 11.5f, shardDmg, new Color(0.45f, 0.88f, 1f, 1f), 1);
                    }
                    break;
                case 2: // R - Barrier / Heal + Defense buff
                    stats.RestoreHealth(20 + stats.MagicPower * 2);
                    stats.AddTimedBuff(ItemEffectType.IncreaseDefense, 8f, 10f);
                    break;
                case 3: // T - Shockwave AoE
                    controller.DealAreaSkillDamage(2.4f, Mathf.RoundToInt(power * 1.45f), 4.5f);
                    break;
            }
        }

        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(rad);
            float s = Mathf.Sin(rad);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c).normalized;
        }

        private static bool SkillKeyPressed(int index)
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current == null) return false;
            switch (index)
            {
                case 0: return Keyboard.current.qKey.wasPressedThisFrame;
                case 1: return Keyboard.current.eKey.wasPressedThisFrame;
                case 2: return Keyboard.current.rKey.wasPressedThisFrame;
                case 3: return Keyboard.current.tKey.wasPressedThisFrame;
                default: return false;
            }
#else
            switch (index)
            {
                case 0: return Input.GetKeyDown(KeyCode.Q);
                case 1: return Input.GetKeyDown(KeyCode.E);
                case 2: return Input.GetKeyDown(KeyCode.R);
                case 3: return Input.GetKeyDown(KeyCode.T);
                default: return false;
            }
#endif
        }
    }
}
