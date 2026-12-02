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
    /// <summary>Binds HUD - Skills slots to Q / E / R / T (avoiding W movement conflict) driven by PlayerSpellbook & SpellCatalog.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerSkillBarUI : MonoBehaviour
    {
        private static readonly string[] KeyLabels = { "Q", "E", "R", "T" };

        private readonly float[] readyAt = new float[SpellCatalog.SkillBarSlotCount];
        private readonly TMP_Text[] keyTexts = new TMP_Text[SpellCatalog.SkillBarSlotCount];
        private readonly TMP_Text[] nameTexts = new TMP_Text[SpellCatalog.SkillBarSlotCount];
        private readonly Image[] slotBackgrounds = new Image[SpellCatalog.SkillBarSlotCount];
        private readonly Image[] slotIcons = new Image[SpellCatalog.SkillBarSlotCount];

        private TopDownCharacterController controller;
        private PlayerStats stats;
        private PlayerSpellbook spellbook;
        private bool built;

        private void Awake()
        {
            ResolveReferences();
            Build();
            RefreshSlotLabels();
        }

        private void OnEnable()
        {
            ResolveReferences();
            if (!built) Build();
            RefreshSlotLabels();
        }

        private void OnDestroy()
        {
            if (spellbook != null)
                spellbook.Changed -= RefreshSlotLabels;
        }

        private void ResolveReferences()
        {
            if (controller == null) controller = FindFirstObjectByType<TopDownCharacterController>();
            if (stats == null && controller != null) stats = controller.GetComponent<PlayerStats>();
            PlayerSpellbook currentBook = controller != null ? controller.GetComponent<PlayerSpellbook>() : FindFirstObjectByType<PlayerSpellbook>();
            if (currentBook == null && controller != null)
                currentBook = controller.gameObject.AddComponent<PlayerSpellbook>();
            if (currentBook != spellbook)
            {
                if (spellbook != null) spellbook.Changed -= RefreshSlotLabels;
                spellbook = currentBook;
                if (spellbook != null)
                {
                    spellbook.Initialize();
                    spellbook.Changed += RefreshSlotLabels;
                }
            }
        }

        private void Build()
        {
            Transform bar = transform.Find("HUD - Skills");
            if (bar == null)
                return;

            for (int i = 0; i < SpellCatalog.SkillBarSlotCount; i++)
            {
                Transform slot = bar.Find("Skill Slot " + (i + 1));
                if (slot == null) continue;

                slotBackgrounds[i] = slot.GetComponent<Image>();

                // Clean up any duplicate runtime "Spell Icon" and reuse the existing "Skill Icon Placeholder"
                Transform legacyIcon = slot.Find("Spell Icon");
                Transform placeholder = slot.Find("Skill Icon Placeholder");
                if (placeholder != null)
                {
                    if (legacyIcon != null)
                        Destroy(legacyIcon.gameObject);
                    Image img = placeholder.GetComponent<Image>();
                    if (img != null)
                    {
                        img.preserveAspect = true;
                        img.raycastTarget = false;
                        slotIcons[i] = img;
                    }
                }
                else if (legacyIcon != null)
                {
                    Image img = legacyIcon.GetComponent<Image>();
                    if (img != null)
                    {
                        img.preserveAspect = true;
                        img.raycastTarget = false;
                        slotIcons[i] = img;
                    }
                }
                else
                {
                    var iconGo = new GameObject("Skill Icon Placeholder", typeof(RectTransform), typeof(Image));
                    iconGo.transform.SetParent(slot, false);
                    iconGo.transform.SetAsFirstSibling();
                    RectTransform ir = (RectTransform)iconGo.transform;
                    ir.anchorMin = new Vector2(0.10f, 0.10f);
                    ir.anchorMax = new Vector2(0.90f, 0.90f);
                    ir.offsetMin = Vector2.zero;
                    ir.offsetMax = Vector2.zero;
                    Image img = iconGo.GetComponent<Image>();
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                    slotIcons[i] = img;
                }

                Transform keyTransform = slot.Find("Skill Key");
                if (keyTransform != null)
                {
                    keyTexts[i] = keyTransform.GetComponent<TMP_Text>();
                    if (keyTexts[i] != null)
                        keyTexts[i].text = KeyLabels[i];
                }

                Transform nameTransform = slot.Find("Skill Name");
                if (nameTransform != null)
                    nameTexts[i] = nameTransform.GetComponent<TMP_Text>();

                Button btn = slot.GetComponent<Button>();
                if (btn == null) btn = slot.gameObject.AddComponent<Button>();
                btn.targetGraphic = slotBackgrounds[i];
                int index = i;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => TryCastSkill(index));
            }

            built = true;
        }

        public void RefreshSlotLabels()
        {
            if (!built) Build();
            for (int i = 0; i < SpellCatalog.SkillBarSlotCount; i++)
            {
                SpellDefinition def = spellbook != null ? spellbook.GetEquippedSpell(i) : null;
                if (slotIcons[i] != null)
                {
                    Sprite icon = def != null ? SpellCatalog.GetIcon(def.id) : null;
                    slotIcons[i].gameObject.SetActive(icon != null);
                    slotIcons[i].sprite = icon;
                }
                if (slotBackgrounds[i] != null)
                {
                    if (def != null)
                    {
                        int lv = spellbook.GetSpellLevel(def.id);
                        string costPart = def.manaCost > 0 ? $"Mana: {def.manaCost}" : $"Thể lực: {def.staminaCost:0}";
                        string extra = string.Empty;
                        if (controller != null && !controller.CanUseSkillWithCurrentWeapon(def, out string reqReason))
                            extra = $"\n<color=#FF7B7B>{reqReason}</color>";
                        UIHoverTooltipTrigger.Set(slotBackgrounds[i].transform, $"{def.name} (Cấp {lv})", $"Phím [{KeyLabels[i]}] • {costPart}{extra}");
                    }
                    else
                    {
                        UIHoverTooltipTrigger.Set(slotBackgrounds[i].transform, null);
                    }
                }
                if (nameTexts[i] != null)
                {
                    if (def != null)
                    {
                        int lv = spellbook.GetSpellLevel(def.id);
                        nameTexts[i].text = lv > 1 ? $"{def.shortName} +{lv}" : def.shortName;
                    }
                    else
                    {
                        nameTexts[i].text = "TRỐNG";
                    }
                }
            }
        }

        private void Update()
        {
            UpdateCooldownVisuals();

            if (HubMenuHotkeys.WorldInputBlocked || controller == null || controller.IsDead)
                return;

            for (int i = 0; i < SpellCatalog.SkillBarSlotCount; i++)
            {
                if (SkillKeyPressed(i))
                    TryCastSkill(i);
            }
        }

        private void UpdateCooldownVisuals()
        {
            for (int i = 0; i < SpellCatalog.SkillBarSlotCount; i++)
            {
                SpellDefinition def = spellbook != null ? spellbook.GetEquippedSpell(i) : null;
                float remaining = readyAt[i] - Time.time;
                if (keyTexts[i] != null)
                    keyTexts[i].text = remaining > 0.05f ? Mathf.CeilToInt(remaining).ToString() : KeyLabels[i];
                bool weaponBlocked = def != null && controller != null && !controller.CanUseSkillWithCurrentWeapon(def, out _);
                if (slotBackgrounds[i] != null)
                {
                    if (def == null)
                        slotBackgrounds[i].color = new Color(0.45f, 0.45f, 0.5f, 0.65f);
                    else if (weaponBlocked)
                        slotBackgrounds[i].color = new Color(0.75f, 0.36f, 0.36f, 0.80f);
                    else if (remaining > 0.05f)
                        slotBackgrounds[i].color = new Color(0.55f, 0.55f, 0.65f, 0.85f);
                    else
                        slotBackgrounds[i].color = Color.white;
                }
                if (slotIcons[i] != null && slotIcons[i].gameObject.activeSelf)
                {
                    if (weaponBlocked)
                        slotIcons[i].color = new Color(0.65f, 0.38f, 0.38f, 0.75f);
                    else
                        slotIcons[i].color = remaining > 0.05f ? new Color(0.45f, 0.45f, 0.55f, 0.85f) : Color.white;
                }
            }
        }

        public void TryCastSkill(int index)
        {
            if (index < 0 || index >= SpellCatalog.SkillBarSlotCount || HubMenuHotkeys.WorldInputBlocked)
                return;

            ResolveReferences();
            if (controller == null || stats == null || spellbook == null || controller.IsBusy)
                return;

            SpellDefinition def = spellbook.GetEquippedSpell(index);
            if (def == null)
                return;

            int level = spellbook.GetSpellLevel(def.id);
            if (level <= 0)
                return;

            if (Time.time < readyAt[index])
                return;

            if (!controller.CanUseSkillWithCurrentWeapon(def, out _))
                return;

            if ((def.manaCost > 0 && stats.CurrentMana < def.manaCost) || !stats.HasStamina(def.staminaCost))
                return;

            if (def.manaCost > 0 && !stats.TrySpendMana(def.manaCost))
                return;
            stats.TrySpendStamina(def.staminaCost, 0.65f);

            PlayerQuestLog quests = controller.GetComponent<PlayerQuestLog>();
            if (quests != null)
                quests.NotifyEvent("combat:cast_skill");

            float cdReduction = Mathf.Clamp(stats.CooldownRate, 0f, 0.5f);
            float baseCd = SpellCatalog.GetCooldown(def, level);
            readyAt[index] = Time.time + baseCd * (1f - cdReduction);

            Vector2 aim = controller.GetAimDirection();
            Color tint = def.GetAccentColor();
            int dmg = SpellCatalog.GetEstimatedDamage(def, level, stats.Attack, stats.MagicPower);
            if (def.IsPhysical && dmg > 0 && Random.value < stats.CritRate)
                dmg = Mathf.Max(1, Mathf.RoundToInt(dmg * stats.CritDamage));

            if (!def.IsPhysical)
                controller.PlayCastAnimation();

            switch (def.castType)
            {
                case "SingleProjectile":
                {
                    int maxHits = SpellCatalog.GetMaxHits(def, level);
                    controller.SpawnAnimatedSkillProjectile(aim, def.projectileSpeed, dmg, def.knockback, tint, maxHits,
                        "SpellFX/fireball_projectile", 12f, "SpellFX/fireball_impact", 16f);
                    break;
                }
                case "PiercingProjectile":
                {
                    int maxHits = SpellCatalog.GetMaxHits(def, level);
                    controller.SpawnAnimatedSkillProjectile(aim, def.projectileSpeed, dmg, def.knockback, tint, maxHits,
                        "SpellFX/shadow_bolt_projectile", 12f, "SpellFX/shadow_bolt_impact", 14f);
                    break;
                }
                case "FanProjectile":
                {
                    int count = Mathf.Max(3, SpellCatalog.GetProjectileCount(def, level));
                    float spread = count >= 5 ? 28f : 16f;
                    int shardDmg = Mathf.Max(4, dmg);
                    for (int a = 0; a < count; a++)
                    {
                        float t = count > 1 ? (float)a / (count - 1) : 0.5f;
                        float angle = Mathf.Lerp(-spread, spread, t);
                        Vector2 dir = Rotate(aim, angle);
                        controller.SpawnAnimatedSkillProjectile(dir, def.projectileSpeed, shardDmg, def.knockback, tint, SpellCatalog.GetMaxHits(def, level),
                            "SpellFX/ice_shard_projectile", 12f, "SpellFX/ice_shard_impact", 14f);
                    }
                    break;
                }
                case "RadialNova":
                {
                    controller.SpawnVfxAtPlayer("SpellFX/flame_nova_burst", 14f, 1, false);
                    int count = Mathf.Max(6, SpellCatalog.GetProjectileCount(def, level));
                    int orbDmg = Mathf.Max(4, dmg);
                    for (int a = 0; a < count; a++)
                    {
                        float angle = (360f / count) * a;
                        Vector2 dir = Rotate(aim, angle);
                        controller.SpawnAnimatedSkillProjectile(dir, def.projectileSpeed, orbDmg, def.knockback, tint, 1,
                            "SpellFX/flame_nova_ball", 12f, "SpellFX/flame_nova_ball_impact", 14f);
                    }
                    break;
                }
                case "BarrierHeal":
                {
                    int heal = SpellCatalog.GetHealAmount(def, level, stats.MagicPower);
                    float defBuff = SpellCatalog.GetBuffValue(def, level);
                    float duration = SpellCatalog.GetBuffDuration(def, level);
                    stats.RestoreHealth(heal);
                    stats.AddTimedBuff(ItemEffectType.IncreaseDefense, defBuff, duration);
                    controller.SpawnPhasedAuraAtPlayer(
                        "SpellFX/arcane_barrier_cast", 14f,
                        "SpellFX/arcane_barrier_loop", 10f,
                        "SpellFX/arcane_barrier_break", 12f,
                        Mathf.Min(duration, 6f), 2, true);
                    break;
                }
                case "WindBuff":
                {
                    float atkBuff = SpellCatalog.GetBuffValue(def, level);
                    float duration = SpellCatalog.GetBuffDuration(def, level);
                    stats.AddTimedBuff(ItemEffectType.IncreaseAttack, atkBuff, duration);
                    stats.AddTimedBuff(ItemEffectType.IncreaseMoveSpeed, 1.0f + 0.12f * (level - 1), duration);
                    stats.AddTimedBuff(ItemEffectType.IncreaseCritRate, 0.10f + 0.02f * (level - 1), duration);
                    controller.SpawnPhasedAuraAtPlayer(
                        "SpellFX/wind_haste_cast", 14f,
                        "SpellFX/wind_haste_loop", 12f,
                        null, 10f,
                        Mathf.Min(duration, 6f), 2, true);
                    break;
                }
                case "AreaShockwave":
                {
                    float radius = SpellCatalog.GetAreaRadius(def, level);
                    controller.SpawnVfxAtPlayer("SpellFX/shockwave_burst", 16f, 2, false);
                    controller.DealAreaSkillDamage(radius, dmg, def.knockback);
                    break;
                }
                case "SoulVortex":
                {
                    float radius = SpellCatalog.GetAreaRadius(def, level);
                    controller.SpawnPhasedAuraAtPlayer(
                        "SpellFX/soul_vortex_start", 12f,
                        "SpellFX/soul_vortex_loop", 10f,
                        "SpellFX/soul_vortex_end", 10f,
                        1.1f, -1, false);
                    int hitCount = controller.DealAreaSkillDamage(radius, dmg, def.knockback);
                    int baseHeal = SpellCatalog.GetHealAmount(def, level, stats.MagicPower);
                    int totalHeal = baseHeal + hitCount * (4 + level * 2);
                    stats.RestoreHealth(totalHeal);
                    break;
                }
                case "SwordArcSlash":
                {
                    float radius = SpellCatalog.GetAreaRadius(def, level);
                    controller.ExecuteSwordArcSlash(aim, radius, dmg, def.knockback);
                    break;
                }
                case "SwordDashStrike":
                {
                    float radius = SpellCatalog.GetAreaRadius(def, level);
                    float dashDist = 3.2f + 0.35f * (level - 1);
                    controller.ExecuteSwordDashStrike(aim, dashDist, radius, dmg, def.knockback);
                    break;
                }
                case "SwordWhirlwind":
                {
                    float radius = SpellCatalog.GetAreaRadius(def, level);
                    int hitsCount = Mathf.Max(3, def.projectileCount + (level >= 4 ? 1 : 0));
                    controller.ExecuteSwordWhirlwind(hitsCount, radius, dmg, def.knockback);
                    break;
                }
                case "SwordWaveProjectile":
                {
                    controller.PlaySkillCharacterAnimation("sword_soul_wave", aim, 13f);
                    int maxHits = SpellCatalog.GetMaxHits(def, level);
                    controller.SpawnAnimatedSkillProjectile(aim, def.projectileSpeed, dmg, def.knockback, tint, maxHits,
                        "SkillFX/FX/fx_sword_soul_wave_proj", 12f, null, 14f);
                    int heal = SpellCatalog.GetHealAmount(def, level, stats.MagicPower);
                    if (heal > 0) stats.RestoreHealth(heal);
                    break;
                }
                case "BowFanVolley":
                {
                    controller.PlaySkillCharacterAnimation("bow_multishot", aim, 13f);
                    int count = Mathf.Max(3, SpellCatalog.GetProjectileCount(def, level));
                    float spread = count >= 5 ? 24f : 14f;
                    int arrowDmg = Mathf.Max(4, dmg);
                    int mid = count / 2;
                    for (int a = 0; a < count; a++)
                    {
                        float t = count > 1 ? (float)a / (count - 1) : 0.5f;
                        float angle = Mathf.Lerp(-spread, spread, t);
                        Vector2 dir = Rotate(aim, angle);
                        string arrowFx = (a == mid) ? "SkillFX/FX/fx_bow_multishot_arrow_cream" : "SkillFX/FX/fx_bow_multishot_arrow_green";
                        controller.SpawnAnimatedSkillProjectile(dir, def.projectileSpeed, arrowDmg, def.knockback, tint, SpellCatalog.GetMaxHits(def, level),
                            arrowFx, 12f, null, 14f);
                    }
                    break;
                }
                case "BowBackstepShot":
                {
                    controller.ExecuteBowBackstepShot(aim, def.projectileSpeed, dmg, def.knockback, tint);
                    break;
                }
                case "BowPiercingShot":
                {
                    controller.PlaySkillCharacterAnimation("bow_pierce", aim, 13f);
                    int maxHits = SpellCatalog.GetMaxHits(def, level);
                    controller.SpawnAnimatedSkillProjectile(aim, def.projectileSpeed, dmg, def.knockback, tint, maxHits,
                        "SkillFX/FX/fx_bow_pierce_arrow", 12f, "SkillFX/FX/fx_bow_pierce_ring", 14f);
                    break;
                }
                case "BowArrowRain":
                {
                    Vector2 targetCenter = controller.GetAimWorldPoint(6.5f);
                    int waves = Mathf.Max(3, SpellCatalog.GetProjectileCount(def, level));
                    float radius = SpellCatalog.GetAreaRadius(def, level);
                    controller.ExecuteBowArrowRain(targetCenter, waves, radius, dmg, def.knockback, tint);
                    break;
                }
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
