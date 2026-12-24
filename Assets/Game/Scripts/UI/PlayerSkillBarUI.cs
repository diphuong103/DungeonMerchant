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
    [DefaultExecutionOrder(-50)]
    public sealed class PlayerSkillBarUI : MonoBehaviour
    {
        private static string KeyLabel(int index) => DungeonMerchant.Core.GameInputService.Label("Gameplay/Skill" + (index + 1));

        private PlayerSkillCaster caster;
        private readonly TMP_Text[] keyTexts = new TMP_Text[SpellCatalog.SkillBarSlotCount];
        // Countdown sits over the icon so the corner label always shows the bound key (Q/E/R/T or a rebind).
        private readonly TMP_Text[] cooldownTexts = new TMP_Text[SpellCatalog.SkillBarSlotCount];
        private readonly TMP_Text[] nameTexts = new TMP_Text[SpellCatalog.SkillBarSlotCount];
        private readonly Image[] slotBackgrounds = new Image[SpellCatalog.SkillBarSlotCount];
        private readonly Image[] slotIcons = new Image[SpellCatalog.SkillBarSlotCount];
        private TMP_Text weaponActionHint;
        private string lastWeaponHint;
        private string lastWeaponTooltipId;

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
            DungeonMerchant.Core.GameInputService.BindingsChanged += RefreshSlotLabels;
            ResolveReferences();
            if (!built) Build();
            RefreshSlotLabels();
        }

        private void OnDestroy()
        {
            if (spellbook != null)
                spellbook.Changed -= RefreshSlotLabels;
        }

        private void OnDisable()
        {
            DungeonMerchant.Core.GameInputService.BindingsChanged -= RefreshSlotLabels;
        }

        private void ResolveReferences()
        {
            if (controller == null) controller = FindFirstObjectByType<TopDownCharacterController>();
            if (caster == null && controller != null) caster = controller.GetComponent<PlayerSkillCaster>() ?? controller.gameObject.AddComponent<PlayerSkillCaster>();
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
            // [TÌM] hotbar prefab PF_Hotbar | [TIM] hotbar prefab PF_Hotbar
            // Hotbar nằm trong prefab PF_Hotbar (con trực tiếp của canvas); vẫn hỗ trợ bố cục cũ đặt thẳng dưới canvas.
            Transform bar = HotbarLookup.Find(transform, "HUD - Skills");
            if (bar == null)
                return;

            for (int i = 0; i < SpellCatalog.SkillBarSlotCount; i++)
            {
                Transform slot = bar.Find("Skill Slot " + (i + 1));
                if (slot == null) continue;
                var dropTarget = slot.GetComponent<SkillSlotDropTarget>() ?? slot.gameObject.AddComponent<SkillSlotDropTarget>();
                dropTarget.slotIndex = i;

                slotBackgrounds[i] = slot.GetComponent<Image>();

                // Clean up any duplicate runtime "Spell Icon" and reuse the existing "Skill Icon Placeholder"
                Transform legacyIcon = slot.Find("Spell Icon");
                Transform placeholder = slot.Find("Skill Icon Placeholder");
                if (placeholder != null)
                {
                    if (legacyIcon != null)
                        Destroy(legacyIcon.gameObject);
                    // Authoring-time "1..4" marker baked into some HUD copies; it reads like the item hotkeys 1-4.
                    Transform authoringMark = placeholder.Find("Icon Mark");
                    if (authoringMark != null)
                        authoringMark.gameObject.SetActive(false);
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
                    {
                        keyTexts[i].text = KeyLabel(i);
                        cooldownTexts[i] = CreateCooldownText(slot, keyTexts[i]);
                    }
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

            // Dòng gợi ý đã dựng sẵn trong prefab thì dùng luôn (giữ vị trí/kiểu chữ người dùng chỉnh), chỉ tạo mới khi thiếu.
            Transform bakedHint = bar.Find("Weapon Action Hint");
            if (bakedHint != null && bakedHint.GetComponent<TMP_Text>() != null)
            {
                weaponActionHint = bakedHint.GetComponent<TMP_Text>();
                weaponActionHint.text = string.Empty;
                built = true;
                return;
            }
            var hintObject = new GameObject("Weapon Action Hint", typeof(RectTransform), typeof(TextMeshProUGUI));
            hintObject.transform.SetParent(bar, false);
            var hintRect = (RectTransform)hintObject.transform;
            // [TÌM] dòng gợi ý chiêu vũ khí dưới ô chiêu
            // [TIM] dong goi y chieu vu khi duoi o chieu
            // Căn giữa dưới 4 ô chiêu, chừa lề phải để chữ không bị khung/đồ trang trí giữa thanh che (dùng chung mọi màn).
            hintRect.anchorMin = new Vector2(0.02f, 0.05f);
            hintRect.anchorMax = new Vector2(0.84f, 0.19f);
            hintRect.offsetMin = Vector2.zero;
            hintRect.offsetMax = Vector2.zero;
            weaponActionHint = hintObject.GetComponent<TextMeshProUGUI>();
            weaponActionHint.font = bar.GetComponentInChildren<TMP_Text>(true)?.font ?? TMP_Settings.defaultFontAsset;
            weaponActionHint.fontSize = 14f;
            weaponActionHint.textWrappingMode = TextWrappingModes.NoWrap;
            weaponActionHint.alignment = TextAlignmentOptions.Center;
            weaponActionHint.color = new Color(1f, 0.84f, 0.48f, 1f);
            weaponActionHint.raycastTarget = true;
            weaponActionHint.text = string.Empty;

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
                        string costPart = def.manaCost > 0 ? $"Mana: {SpellCatalog.GetManaCost(def)}" : $"Thể lực: {SpellCatalog.GetStaminaCost(def):0}";
                        string extra = string.Empty;
                        if (controller != null && !controller.CanUseSkillWithCurrentWeapon(def, out string reqReason))
                            extra = $"\n<color=#FF7B7B>{reqReason}</color>";
                        if (SpellCatalog.IsGroundTargeted(def)) extra += "\nChọn vùng · " + DungeonMerchant.Core.GameInputService.Label("Gameplay/Attack") + " xác nhận · " + DungeonMerchant.Core.GameInputService.Label("Gameplay/WeaponSkill") + " / Esc hủy";
                        UIHoverTooltipTrigger.Set(slotBackgrounds[i].transform, $"{def.name} (Cấp {lv})", $"Phím [{KeyLabel(i)}] • {costPart}{extra}");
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

            if (DungeonMerchant.Core.WorldInputGate.Blocked || controller == null || controller.IsDead)
                return;

            for (int i = 0; i < SpellCatalog.SkillBarSlotCount; i++)
            {
                if (SkillKeyPressed(i))
                    TryCastSkill(i);
            }
        }

        private static TMP_Text CreateCooldownText(Transform slot, TMP_Text styleSource)
        {
            Transform existing = slot.Find("Skill Cooldown");
            if (existing != null) return existing.GetComponent<TMP_Text>();
            var go = new GameObject("Skill Cooldown", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = (RectTransform)go.transform;
            rect.SetParent(slot, false);
            rect.anchorMin = new Vector2(0.1f, 0.2f); rect.anchorMax = new Vector2(0.9f, 0.85f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var text = go.GetComponent<TextMeshProUGUI>();
            text.font = styleSource.font;
            text.fontSize = Mathf.Max(18f, styleSource.fontSize * 1.8f);
            text.fontStyle = FontStyles.Bold;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            go.SetActive(false);
            return text;
        }

        private void UpdateCooldownVisuals()
        {
            UpdateWeaponActionHint();
            for (int i = 0; i < SpellCatalog.SkillBarSlotCount; i++)
            {
                SpellDefinition def = spellbook != null ? spellbook.GetEquippedSpell(i) : null;
                float remaining = caster != null ? caster.GetCooldownRemaining(i) : 0f;
                if (keyTexts[i] != null)
                    keyTexts[i].text = KeyLabel(i);
                if (cooldownTexts[i] != null)
                {
                    bool cooling = remaining > 0.05f;
                    if (cooldownTexts[i].gameObject.activeSelf != cooling) cooldownTexts[i].gameObject.SetActive(cooling);
                    if (cooling) cooldownTexts[i].text = Mathf.CeilToInt(remaining).ToString();
                }
                bool weaponBlocked = def != null && controller != null && !controller.CanUseSkillWithCurrentWeapon(def, out _);
                var stats = controller != null ? controller.GetComponent<PlayerStats>() : null;
                bool resourceBlocked = def != null && stats != null &&
                    (stats.CurrentMana < SpellCatalog.GetManaCost(def) || !stats.HasStamina(SpellCatalog.GetStaminaCost(def)));
                if (slotBackgrounds[i] != null)
                {
                    if (def == null)
                        slotBackgrounds[i].color = new Color(0.45f, 0.45f, 0.5f, 0.65f);
                    else if (weaponBlocked)
                        slotBackgrounds[i].color = new Color(0.75f, 0.36f, 0.36f, 0.80f);
                    else if (resourceBlocked)
                        slotBackgrounds[i].color = new Color(0.4f, 0.55f, 0.8f, 0.8f);
                    else if (remaining > 0.05f)
                        slotBackgrounds[i].color = new Color(0.55f, 0.55f, 0.65f, 0.85f);
                    else if (caster != null && caster.TargetingSlot == i)
                        slotBackgrounds[i].color = Color.Lerp(def.GetAccentColor(),Color.white,0.3f);
                    else
                        slotBackgrounds[i].color = Color.white;
                }
                if (slotIcons[i] != null && slotIcons[i].gameObject.activeSelf)
                {
                    if (weaponBlocked || resourceBlocked)
                        slotIcons[i].color = new Color(0.65f, 0.38f, 0.38f, 0.75f);
                    else
                        slotIcons[i].color = remaining > 0.05f ? new Color(0.45f, 0.45f, 0.55f, 0.85f) : Color.white;
                }
            }
        }

        private void UpdateWeaponActionHint()
        {
            if (weaponActionHint == null || caster == null) return;
            SpellDefinition def = caster.WeaponAction;
            string value = def == null ? string.Empty : $"{DungeonMerchant.Core.GameInputService.Label("Gameplay/WeaponSkill")} · {(def.RequiresSword ? "Kiếm" : "Cung")} · {def.shortName}";
            float remaining = caster.GetWeaponActionCooldownRemaining();
            if (remaining > 0.05f) value += $"  {remaining:0.0}s";
            if (value != lastWeaponHint)
            {
                lastWeaponHint = value;
                weaponActionHint.text = value;
            }
            string id = def != null ? def.id : string.Empty;
            string tooltipKey = id + DungeonMerchant.Core.GameInputService.Label("Gameplay/WeaponSkill");
            if (tooltipKey == lastWeaponTooltipId) return;
            lastWeaponTooltipId = tooltipKey;
            if (def == null) UIHoverTooltipTrigger.Set(weaponActionHint.transform, null);
            else
            {
                int level = Mathf.Max(1, spellbook != null ? spellbook.GetSpellLevel(def.id) : 1);
                UIHoverTooltipTrigger.Set(weaponActionHint.transform, def.name,
                    $"{DungeonMerchant.Core.GameInputService.Label("Gameplay/WeaponSkill")}: {def.description}\nMana: {SpellCatalog.GetManaCost(def)} · Thể lực: {SpellCatalog.GetStaminaCost(def):0} · Hồi chiêu: {SpellCatalog.GetCooldown(def, level):0.#} giây.");
            }
        }

        public void TryCastSkill(int index)
        {
            ResolveReferences();
            if (caster != null && !caster.TryCastSkill(index))
            {
                string reason = caster.GetSkillBlockReason(index);
                var run = DungeonMerchant.Levels.CryptLevelController.Instance;
                if (run != null && !string.IsNullOrEmpty(reason)) run.Notify(reason, 1.5f);
            }
        }

        private static bool SkillKeyPressed(int index)
        {
            return index >= 0 && index < SpellCatalog.SkillBarSlotCount &&
                DungeonMerchant.Core.GameInputService.Pressed("Skill" + (index + 1));
        }
    }
}
