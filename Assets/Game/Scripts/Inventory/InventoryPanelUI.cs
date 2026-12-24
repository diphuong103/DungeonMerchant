using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class InventoryPanelUI : MonoBehaviour
{
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private PlayerEquipment equipment;
    [SerializeField] private PlayerConsumableUse consumableUse;
    private ConsumableQuickBarUI quickBar;
    [Min(1)] [SerializeField] private int slotCount = 20;
    [Min(0f)] [SerializeField] private float iconPadding = 8f;
    [SerializeField] private Sprite normalSlotSprite;
    [SerializeField] private Sprite selectedSlotSprite;

    private readonly List<InventoryStack> visibleStacks = new List<InventoryStack>();
    private Image[] icons;
    private TMP_Text[] quantities;
    private Button[] slotButtons;
    private TMP_Text detailText;
    private TMP_Text statusText;
    private TMP_Text capacityText;
    private TMP_Text actionLabel;
    private Button actionButton;
    private GameObject quickAssignments;
    private TMP_Text[] quickLabels;
    private ItemData selected;
    private InventoryStack selectedStack;
    private int category;
    private int page;
    private Button previousPageButton;
    private Button nextPageButton;
    private TMP_Text pageLabel;
    private int PageCount => Mathf.Max(1, Mathf.CeilToInt(visibleStacks.Count / (float)slotCount));

    private void Awake()
    {
        ResolveReferences();
        Build();
        // [TÌM] ô trang bị trong túi đồ hầm ngục
        // [TIM] o trang bi trong tui do ham nguc
        // Scene Sảnh gắn sẵn EquipmentPanelUI; túi đồ ở Level 1/Level 2 thì chưa -> tự thêm để mọi màn đều có
        // dải ô Vũ khí 1/2, Giáp, Mũ, Phụ kiện (bấm để tháo, kéo thả để mặc).
        if (GetComponent<EquipmentPanelUI>() == null) gameObject.AddComponent<EquipmentPanelUI>();
    }

    private void OnEnable()
    {
        ResolveReferences();
        if (inventory != null) inventory.Changed += Refresh;
        if (equipment != null) equipment.Changed += Refresh;
        if (quickBar != null) quickBar.Changed += RefreshDetails;
        Refresh();
    }

    private void OnDisable()
    {
        if (inventory != null) inventory.Changed -= Refresh;
        if (equipment != null) equipment.Changed -= Refresh;
        if (quickBar != null) quickBar.Changed -= RefreshDetails;
    }

    private void ResolveReferences()
    {
        if (inventory == null) inventory = FindFirstObjectByType<PlayerInventory>();
        if (equipment == null && inventory != null) equipment = inventory.GetComponent<PlayerEquipment>();
        if (consumableUse == null && inventory != null) consumableUse = inventory.GetComponent<PlayerConsumableUse>();
        if (quickBar == null) quickBar = FindFirstObjectByType<ConsumableQuickBarUI>();
    }

    public void Refresh()
    {
        if (icons == null) Build();
        if (icons == null) return;
        visibleStacks.Clear();
        if (inventory != null)
            foreach (InventoryStack stack in inventory.Stacks)
                if (stack != null && stack.Item != null &&
                    stack.Item.Category != ItemCategory.Currency &&
                    MatchesCategory(stack.Item))
                    visibleStacks.Add(stack);

        if (selected != null && (inventory == null || !visibleStacks.Contains(selectedStack)))
        {
            selected = null;
            selectedStack = null;
        }

        page = Mathf.Clamp(page, 0, PageCount - 1);
        if (pageLabel != null) pageLabel.text = $"{page + 1} / {PageCount}";
        if (previousPageButton != null) previousPageButton.interactable = page > 0;
        if (nextPageButton != null) nextPageButton.interactable = page + 1 < PageCount;

        for (int i = 0; i < icons.Length; i++)
        {
            int stackIndex = page * slotCount + i;
            InventoryStack stack = stackIndex < visibleStacks.Count ? visibleStacks[stackIndex] : null;
            if (icons[i] == null) continue;
            ItemData slotItem = stack != null ? stack.Item : null;
            icons[i].sprite = slotItem != null ? slotItem.Icon : null;
            icons[i].enabled = icons[i].sprite != null;
            quantities[i].text = stack != null && stack.Quantity > 1 ? stack.Quantity.ToString() : "";
            slotButtons[i].interactable = stack != null;
            ItemSlotBadgeHelper.Apply(
                slotButtons[i].transform,
                slotItem,
                equipment,
                showEquippedBadge: false,
                showOwnedCheck: false,
                ownedCount: stack != null ? stack.Quantity : 0,
                font: quantities[i] != null ? quantities[i].font : null);
        }
        if (capacityText != null)
            capacityText.text = inventory == null ? "Không tìm thấy túi đồ" : $"Ô đã dùng: {inventory.UsedItemSlots}/{inventory.Capacity}";
        RefreshDetails();
    }

    private bool MatchesCategory(ItemData item)
    {
        switch (category)
        {
            case 1: return item.IsEquipment;
            case 2: return item.IsConsumable;
            case 3: return item.Category == ItemCategory.Material;
            case 4: return item.Category == ItemCategory.QuestItem || item.Category == ItemCategory.KeyItem;
            default: return true;
        }
    }

    private void SelectSlot(int index)
    {
        ItemData item = GetVisibleItem(index);
        if (item == null) return;
        selected = item;
        selectedStack = visibleStacks[page * slotCount + index];
        if (statusText != null) statusText.text = "";
        RefreshDetails();
    }

    public ItemData GetVisibleItem(int index) =>
        index >= 0 && index < slotCount && page * slotCount + index < visibleStacks.Count
            ? visibleStacks[page * slotCount + index].Item : null;

    private void ChangePage(int delta)
    {
        page = Mathf.Clamp(page + delta, 0, PageCount - 1);
        selected = null;
        selectedStack = null;
        if (statusText != null) statusText.text = "";
        Refresh();
    }

    private void SetCategory(int value)
    {
        category = value;
        page = 0;
        selected = null;
        selectedStack = null;
        if (statusText != null) statusText.text = "";
        Refresh();
    }

    private void PerformAction()
    {
        if (selected == null) return;
        ItemData item = selected;
        var stats = inventory != null ? inventory.GetComponent<DungeonMerchant.Player.PlayerStats>() : null;
        if (stats != null && item.RequiredLevel > stats.Level)
        {
            statusText.text = "Cần đạt cấp " + item.RequiredLevel + " để sử dụng.";
            return;
        }
        bool success = item.IsEquipment
            ? equipment != null && equipment.TryEquip(item.ItemId)
            : item.IsConsumable && consumableUse != null && consumableUse.UseItem(item.ItemId);
        if (statusText != null)
            statusText.text = success ? (item.IsEquipment ? "Đã trang bị." : "Đã sử dụng.")
                : item.IsEquipment ? "Không thể trang bị. Hãy kiểm tra chỗ trống trong túi."
                : "Không thể sử dụng ở trạng thái hiện tại.";
        Refresh();
    }

    private void RefreshDetails()
    {
        RefreshSelectionBorder();
        if (detailText == null) return;
        if (selected == null)
        {
            detailText.text = "CHI TIẾT VẬT PHẨM\n\nChọn một vật phẩm để xem thông tin.";
            actionButton.gameObject.SetActive(false);
            if (quickAssignments != null) quickAssignments.SetActive(false);
            return;
        }

        int enhanceLvl = selected.IsEquipment && equipment != null ? equipment.GetEnhancementLevel(selected) : 0;
        string rarityHex = ItemSlotBadgeHelper.GetRarityHex(selected.Rarity);
        string rarityLabel = ItemSlotBadgeHelper.GetRarityLabel(selected.Rarity);
        string enhanceSuffix = enhanceLvl > 0 ? $" <color=#FFD36E>+{enhanceLvl}</color>" : "";
        int ownedCount = inventory != null ? inventory.CountOf(selected.ItemId) : 0;

        string info = $"<b><color={rarityHex}>{selected.ItemName}</color></b>{enhanceSuffix}\n{selected.ItemId}  •  <color={rarityHex}>{rarityLabel}</color>\n\n{selected.Description}";
        if (selected.IsConsumable)
            info += $"\n\nSố lần sử dụng còn lại: <b>{ownedCount}</b> lần\nCấp yêu cầu: {selected.RequiredLevel}";
        else
            info += $"\n\nSố lượng sở hữu: {ownedCount}\nCấp yêu cầu: {selected.RequiredLevel}";

        if (selected.IsEquipment)
        {
            info += $"\nVị trí: {FormatEquipmentSlot(selected.EquipmentSlot)}";
            if (enhanceLvl > 0) info += $"\nCường hóa: <color=#FFD36E>+{enhanceLvl} / +{ForgeEnhancementCatalog.MaxEnhancementLevel}</color>";
            AppendEquipmentStat(ref info, "Tấn công", selected.AttackBonus, enhanceLvl);
            AppendEquipmentStat(ref info, "Phép thuật", selected.MagicPowerBonus, enhanceLvl);
            AppendEquipmentStat(ref info, "Phòng thủ", selected.DefenseBonus, enhanceLvl);
            AppendEquipmentStat(ref info, "Kháng phép", selected.MagicDefenseBonus, enhanceLvl);
            AppendEquipmentStat(ref info, "HP", selected.HPBonus, enhanceLvl);
            AppendEquipmentStat(ref info, "Mana", selected.ManaBonus, enhanceLvl);
            if (selected.CritRateBonus > 0f) info += $"\nChí mạng: +{Mathf.RoundToInt(selected.CritRateBonus * 100f)}%";
            if (selected.AttackSpeedBonus > 0f) info += $"\nTốc đánh: +{Mathf.RoundToInt(selected.AttackSpeedBonus * 100f)}%";
            if (selected.Durability > 0 && equipment != null)
            {
                int curDur = equipment.GetDurability(selected);
                int effMax = equipment.GetMaxDurability(selected);
                int pct = effMax > 0 ? Mathf.RoundToInt(100f * curDur / effMax) : 0;
                string durNote = curDur <= 0
                    ? " <color=#FF5C5C>(HỎNG - Sửa tại Bia Lò Rèn)</color>"
                    : (curDur < effMax ? " <color=#FFD36E>(Bị mòn)</color>" : " <color=#5CE07E>(Đầy)</color>");
                string baseSuffix = effMax < selected.Durability ? $" [gốc {selected.Durability}]" : "";
                info += $"\nĐộ bền: {curDur}/{effMax}{baseSuffix} ({pct}%){durNote}";
            }
        }
        else if (selected.IsConsumable)
        {
            info += $"\nHiệu ứng: {FormatEffect(selected.EffectType, selected.EffectValue, selected.EffectDuration)}";
            if (selected.Cooldown > 0f) info += $"\nHồi chiêu: {selected.Cooldown:0.#} giây";
        }
        detailText.text = info;
        bool actionable = selected.IsEquipment || selected.IsConsumable;
        actionButton.gameObject.SetActive(actionable);
        actionLabel.text = selected.IsEquipment ? "TRANG BỊ" : "SỬ DỤNG";
        if (quickAssignments != null)
        {
            quickAssignments.SetActive(selected.IsConsumable && quickBar != null);
            if (quickLabels != null && quickBar != null)
                for (int i = 0; i < ConsumableQuickBarUI.SlotCount; i++)
                    quickLabels[i].text = quickBar.GetAssignment(i) == selected.ItemId ? (i + 1) + " *" : (i + 1).ToString();
        }
    }

    private static void AppendEquipmentStat(ref string info, string label, int baseValue, int enhanceLevel)
    {
        if (baseValue == 0) return;
        int total = ForgeEnhancementCatalog.GetEnhancedIntStat(baseValue, enhanceLevel);
        int bonus = total - baseValue;
        info += bonus > 0
            ? $"\n{label}: +{total} <color=#FFD36E>(+{baseValue} gốc, +{bonus} cường hóa)</color>"
            : $"\n{label}: +{total}";
    }

    private void RefreshSelectionBorder()
    {
        if (slotButtons == null) return;
        for (int i = 0; i < slotButtons.Length; i++)
        {
            Image background = slotButtons[i] != null ? slotButtons[i].targetGraphic as Image : null;
            if (background == null) continue;
            int index = page * slotCount + i;
            bool isSelected = selectedStack != null && index < visibleStacks.Count &&
                visibleStacks[index] == selectedStack;
            // An unconfigured panel keeps its authored slot art instead of turning into blank white squares.
            Sprite frame = isSelected ? selectedSlotSprite : normalSlotSprite;
            if (frame != null) background.sprite = frame;
        }
    }

    private void Build()
    {
        Transform frame = transform.Find("Window Frame");
        Transform detail = frame != null ? frame.Find("Item Details") : null;
        Transform rail = frame != null ? frame.Find("Category Rail") : null;
        if (frame == null || detail == null || rail == null)
        {
            Debug.LogWarning("Inventory panel is missing its frame, category rail or item details.", this);
            return;
        }
        TMP_Text template = detail.GetComponentInChildren<TMP_Text>(true);
        if (template == null)
        {
            Debug.LogWarning("Inventory panel needs its existing TextMeshPro detail text.", this);
            return;
        }
        TMP_FontAsset font = template.font;
        template.gameObject.SetActive(false);
        Transform oldCategories = rail.Find("Categories");
        if (oldCategories != null) oldCategories.gameObject.SetActive(false);

        icons = new Image[slotCount];
        quantities = new TMP_Text[slotCount];
        slotButtons = new Button[slotCount];
        for (int i = 0; i < slotCount; i++)
        {
            Transform slot = frame.Find($"Inventory Slot {i + 1}");
            if (slot == null) continue;
            GameObject iconObject = new GameObject("Item Icon", typeof(RectTransform), typeof(Image));
            RectTransform iconRect = (RectTransform)iconObject.transform;
            iconRect.SetParent(slot, false);
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = new Vector2(iconPadding, iconPadding);
            iconRect.offsetMax = new Vector2(-iconPadding, -iconPadding);
            icons[i] = iconObject.GetComponent<Image>();
            icons[i].preserveAspect = true;
            icons[i].raycastTarget = false;
            quantities[i] = MakeText("Quantity", slot, font, 21, TextAlignmentOptions.BottomRight,
                new Vector2(0, 0), new Vector2(1, 1), new Vector2(3, 2), new Vector2(-4, -2));
            Button button = slot.GetComponent<Button>();
            if (button == null) button = slot.gameObject.AddComponent<Button>();
            button.targetGraphic = slot.GetComponent<Image>();
            // The authored slot backgrounds are decorative until wired as buttons.
            // Receive pointer events here; icons and quantity labels stay non-blocking.
            if (button.targetGraphic != null) button.targetGraphic.raycastTarget = true;
            int index = i;
            button.onClick.AddListener(() => SelectSlot(index));
            slotButtons[i] = button;
            InventoryDragSource drag = slot.GetComponent<InventoryDragSource>();
            if (drag == null) drag = slot.gameObject.AddComponent<InventoryDragSource>();
            drag.Configure(this, i);
        }

        detailText = MakeText("Item Details Text", detail, font, 22, TextAlignmentOptions.TopLeft,
            Vector2.zero, Vector2.one, new Vector2(20, 190), new Vector2(-20, -20));
        statusText = MakeText("Action Status", detail, font, 16, TextAlignmentOptions.MidlineLeft,
            new Vector2(0, 0), new Vector2(1, 0), new Vector2(20, 60), new Vector2(-20, 105));
        actionButton = MakeButton("Item Action", detail, font, new Vector2(20, 14), new Vector2(-20, 56), out actionLabel);
        actionButton.onClick.AddListener(PerformAction);
        BuildQuickAssignments(detail, font);
        capacityText = MakeText("Capacity", frame, font, 20, TextAlignmentOptions.MidlineLeft,
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(232, -535), new Vector2(450, -495));
        BuildPageControls(frame, font);

        string[] filters = { "TẤT CẢ", "TRANG BỊ", "TIÊU HAO", "NGUYÊN LIỆU", "NHIỆM VỤ" };
        for (int i = 0; i < filters.Length; i++)
        {
            int index = i;
            TMP_Text label;
            Button button = MakeButton("Category " + i, rail, font, new Vector2(12, -75 - i * 70), new Vector2(-12, -20 - i * 70), out label, true);
            label.text = filters[i];
            button.onClick.AddListener(() => SetCategory(index));
        }
    }

    private void BuildPageControls(Transform frame, TMP_FontAsset font)
    {
        var group = new GameObject("Inventory Pages", typeof(RectTransform)).GetComponent<RectTransform>();
        group.SetParent(frame, false);
        group.anchorMin = group.anchorMax = new Vector2(0, 1);
        group.pivot = new Vector2(0, 1);
        group.anchoredPosition = new Vector2(470, -495);
        group.sizeDelta = new Vector2(208, 40);
        previousPageButton = MakeButton("Previous Page", group, font, Vector2.zero, new Vector2(-148, 40), out TMP_Text previous);
        previous.text = "<";
        previousPageButton.onClick.AddListener(() => ChangePage(-1));
        pageLabel = MakeText("Page Number", group, font, 20, TextAlignmentOptions.Center,
            Vector2.zero, Vector2.one, new Vector2(60, 0), new Vector2(-60, 0));
        nextPageButton = MakeButton("Next Page", group, font, new Vector2(148, 0), new Vector2(0, 40), out TMP_Text next);
        next.text = ">";
        nextPageButton.onClick.AddListener(() => ChangePage(1));
    }

    private void BuildQuickAssignments(Transform detail, TMP_FontAsset font)
    {
        quickAssignments = new GameObject("Quick Slot Assignments", typeof(RectTransform));
        RectTransform group = (RectTransform)quickAssignments.transform;
        group.SetParent(detail, false);
        group.anchorMin = new Vector2(0, 0); group.anchorMax = new Vector2(1, 0);
        group.offsetMin = new Vector2(20, 105); group.offsetMax = new Vector2(-20, 175);
        MakeText("Heading", group, font, 16, TextAlignmentOptions.MidlineLeft,
            new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -25), new Vector2(0, 0)).text = "GÁN NHANH 1–4  ·  CHUỘT PHẢI ĐỂ BỎ";
        quickLabels = new TMP_Text[ConsumableQuickBarUI.SlotCount];
        for (int i = 0; i < ConsumableQuickBarUI.SlotCount + 1; i++)
        {
            GameObject obj = new GameObject("Quick Slot " + (i + 1), typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform rect = (RectTransform)obj.transform;
            rect.SetParent(group, false);
            rect.anchorMin = new Vector2(i / 5f, 0);
            rect.anchorMax = new Vector2((i + 1) / 5f, 0);
            rect.offsetMin = new Vector2(2, 0); rect.offsetMax = new Vector2(-2, 40);
            obj.GetComponent<Image>().color = new Color(.22f, .19f, .16f, .95f);
            TMP_Text label = MakeText("Label", obj.transform, font, 16, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            int index = i;
            if (i < ConsumableQuickBarUI.SlotCount)
            {
                quickLabels[i] = label;
                obj.GetComponent<Button>().onClick.AddListener(() =>
                {
                    if (selected != null && quickBar != null && quickBar.Assign(index, selected))
                        statusText.text = "Đã gán vào ô nhanh " + (index + 1) + ".";
                });
            }
            else
            {
                label.text = "BỎ GÁN";
                obj.GetComponent<Button>().onClick.AddListener(() =>
                {
                    if (selected == null || quickBar == null) return;
                    quickBar.ClearItem(selected.ItemId);
                    statusText.text = "Đã bỏ gán vật phẩm.";
                });
            }
        }
        quickAssignments.SetActive(false);
    }

    private static TMP_Text MakeText(string name, Transform parent, TMP_FontAsset font, float size,
        TextAlignmentOptions alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 min, Vector2 max)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin; rect.anchorMax = anchorMax;
        rect.offsetMin = min; rect.offsetMax = max;
        TMP_Text text = go.GetComponent<TMP_Text>();
        text.font = font; text.fontSize = size; text.alignment = alignment;
        text.color = new Color(0.94f, 0.9f, 0.8f); text.raycastTarget = false;
        return text;
    }

    private static Button MakeButton(string name, Transform parent, TMP_FontAsset font,
        Vector2 min, Vector2 max, out TMP_Text label, bool top = false)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0, top ? 1 : 0);
        rect.anchorMax = new Vector2(1, top ? 1 : 0);
        rect.offsetMin = min; rect.offsetMax = max;
        go.GetComponent<Image>().color = new Color(0.22f, 0.19f, 0.16f, 0.95f);
        label = MakeText("Label", go.transform, font, 18, TextAlignmentOptions.Center,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return go.GetComponent<Button>();
    }

    private static string FormatEquipmentSlot(EquipmentSlot slot)
    {
        switch (slot)
        {
            case EquipmentSlot.MainHand: return "Vũ khí (1 / 2)";
            case EquipmentSlot.OffHand: return "Vũ khí 2";
            case EquipmentSlot.Armor: return "Giáp";
            case EquipmentSlot.Helmet: return "Mũ";
            case EquipmentSlot.Accessory: return "Phụ kiện";
            default: return "Khác";
        }
    }

    private static string FormatEffect(ItemEffectType effect, float value, float duration)
    {
        string dur = duration > 0f ? $" ({Mathf.RoundToInt(duration)}s)" : "";
        switch (effect)
        {
            case ItemEffectType.HealHP: return $"Hồi +{Mathf.RoundToInt(value)} HP";
            case ItemEffectType.RestoreMana: return $"Hồi +{Mathf.RoundToInt(value)} Mana";
            case ItemEffectType.IncreaseAttack: return $"Tăng +{Mathf.RoundToInt(value)} Tấn công{dur}";
            case ItemEffectType.IncreaseDefense: return $"Tăng +{Mathf.RoundToInt(value)} Phòng thủ{dur}";
            case ItemEffectType.IncreaseMoveSpeed: return $"Tăng +{value:0.#} Tốc chạy{dur}";
            case ItemEffectType.IncreaseCritRate: return $"Tăng Chí mạng{dur}";
            case ItemEffectType.Teleport: return "Dịch chuyển về Sảnh";
            default: return effect.ToString();
        }
    }
}
