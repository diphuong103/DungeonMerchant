using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Connects the four existing HUD slots to stable consumable assignments.</summary>
public sealed class ConsumableQuickBarUI : MonoBehaviour
{
    private const string DefaultTitle = "VẬT PHẨM SỬ DỤNG";
    public const int SlotCount = QuickSlotBindings.Capacity;
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private PlayerConsumableUse consumableUse;

    private readonly QuickSlotBindings assignments = new QuickSlotBindings();
    private readonly Image[] icons = new Image[SlotCount];
    private readonly TMP_Text[] counts = new TMP_Text[SlotCount];
    private readonly TMP_Text[] emptyLabels = new TMP_Text[SlotCount];
    private readonly Button[] buttons = new Button[SlotCount];
    // [TÌM] hiển thị thời gian hồi bình vật phẩm | [TIM] hien thi thoi gian hoi binh vat pham
    private readonly Image[] cooldownShades = new Image[SlotCount];
    private readonly TMP_Text[] cooldownTexts = new TMP_Text[SlotCount];
    private readonly int[] shownSeconds = new int[SlotCount];
    private static Sprite whiteSprite;
    private TMP_Text title;
    private float statusUntil;
    public event Action Changed;

    private void Awake()
    {
        ResolveReferences();
        Build();
    }

    private void OnEnable()
    {
        DungeonMerchant.Core.GameInputService.BindingsChanged += Refresh;
        ResolveReferences();
        if (inventory != null) inventory.Changed += Refresh;
        Refresh();
    }

    private void Start()
    {
        // The player may add its inventory in Awake after this HUD's Awake/OnEnable.
        ResolveReferences();
        if (inventory != null)
        {
            inventory.Changed -= Refresh;
            inventory.Changed += Refresh;
        }
        PlayerSaveAgent save = inventory != null ? inventory.GetComponent<PlayerSaveAgent>() : null;
        if (save != null && save.HasSavedQuickSlots)
        {
            RestoreBindings(save.QuickSlots);
            save.RegisterQuickBar(this);
            return;
        }
        // Seed the initial bar once, after the inventory has received its starting items.
        if (inventory == null) return;
        int slot = 0;
        foreach (InventoryStack stack in inventory.Stacks)
        {
            if (slot >= SlotCount) break;
            if (stack == null || stack.Item == null || !stack.Item.IsConsumable ||
                assignments.Contains(stack.Item.ItemId)) continue;
            assignments.Assign(slot++, stack.Item.ItemId);
        }
        Refresh();
        if (save != null) save.RegisterQuickBar(this);
    }

    public void RestoreBindings(string[] ids)
    {
        for (int i = 0; i < SlotCount; i++) assignments.Clear(i);
        if (ids != null)
            for (int i = 0; i < SlotCount && i < ids.Length; i++)
                if (!string.IsNullOrEmpty(ids[i])) assignments.Assign(i, ids[i]);
        Refresh();
    }

    private void OnDisable()
    {
        DungeonMerchant.Core.GameInputService.BindingsChanged -= Refresh;
        if (inventory != null) inventory.Changed -= Refresh;
    }

    private void ResolveReferences()
    {
        if (inventory == null) inventory = FindFirstObjectByType<PlayerInventory>();
        if (consumableUse == null && inventory != null) consumableUse = inventory.GetComponent<PlayerConsumableUse>();
    }

    private void Update()
    {
        if (title != null && statusUntil > 0 && Time.unscaledTime >= statusUntil)
        {
            title.text = DefaultTitle;
            title.color = titleColor;
            statusUntil = 0;
        }
        UpdateCooldowns();
        if (DungeonMerchant.Core.WorldInputGate.Blocked) return;
        for (int i = 0; i < SlotCount; i++)
            if (Pressed(i)) UseSlot(i);
    }

    private static bool Pressed(int index)
    {
        return index >= 0 && index < SlotCount && DungeonMerchant.Core.GameInputService.Pressed("QuickItem" + (index + 1));
    }

    public string GetAssignment(int index) => assignments.Get(index);

    public bool Assign(int index, ItemData item)
    {
        if (index < 0 || index >= SlotCount || item == null || !item.IsConsumable ||
            inventory == null || inventory.CountOf(item.ItemId) <= 0) return false;
        // An item occupies one slot: moving it cannot accidentally duplicate a binding.
        assignments.Assign(index, item.ItemId);
        Refresh();
        Changed?.Invoke();
        return true;
    }

    public void ClearItem(string itemId)
    {
        if (!assignments.ClearItem(itemId)) return;
        Refresh();
        Changed?.Invoke();
    }

    public void ClearSlot(int index)
    {
        if (!assignments.Clear(index)) return;
        Refresh();
        Changed?.Invoke();
        ShowStatus("ĐÃ BỎ GÁN");
    }

    public void UseSlot(int index)
    {
        if (DungeonMerchant.Core.WorldInputGate.Blocked) return;
        if (index < 0 || index >= SlotCount || inventory == null || consumableUse == null) return;
        string id = assignments.Get(index);
        if (string.IsNullOrEmpty(id)) return;
        if (inventory.CountOf(id) <= 0) { ShowStatus("HẾT VẬT PHẨM", true); return; }
        // Say why (cooldown / already full) instead of a silent failure: the 5 s potion cooldown made keys look broken.
        string reason = consumableUse.GetBlockReason(id);
        if (reason != null || !consumableUse.UseItem(id)) ShowStatus(reason ?? "KHÔNG THỂ DÙNG", true);
    }

    // Mô tả: Mỗi khung hình: phủ tối ô theo tỉ lệ thời gian hồi còn lại và ghi số giây; ẩn khi đã sẵn sàng.
    private void UpdateCooldowns()
    {
        for (int i = 0; i < SlotCount; i++)
        {
            if (cooldownShades[i] == null) continue;
            string id = assignments.Get(i);
            ItemData item = consumableUse != null && inventory != null && inventory.Database != null && !string.IsNullOrEmpty(id)
                ? inventory.Database.Get(id) : null;
            float remaining = item != null ? consumableUse.GetCooldownRemaining(item) : 0f;
            bool cooling = remaining > 0.05f;
            if (cooldownShades[i].gameObject.activeSelf != cooling) cooldownShades[i].gameObject.SetActive(cooling);
            if (!cooling) { shownSeconds[i] = -1; continue; }
            cooldownShades[i].fillAmount = Mathf.Clamp01(remaining / Mathf.Max(0.01f, item.Cooldown));
            int seconds = Mathf.CeilToInt(remaining);
            if (seconds != shownSeconds[i]) { shownSeconds[i] = seconds; cooldownTexts[i].text = seconds.ToString(); }
        }
    }

    public void Refresh()
    {
        for (int i = 0; i < SlotCount; i++)
        {
            if (icons[i] == null) continue;
            string id = assignments.Get(i);
            ItemData item = inventory != null && inventory.Database != null && !string.IsNullOrEmpty(id)
                ? inventory.Database.Get(id) : null;
            int amount = item != null ? inventory.CountOf(id) : 0;
            icons[i].sprite = item != null ? item.Icon : null;
            icons[i].enabled = item != null && item.Icon != null;
            icons[i].color = amount > 0 ? Color.white : new Color(1, 1, 1, .35f);
            DungeonMerchant.UI.UIHoverTooltipTrigger.Set(icons[i].transform.parent, item != null ? item.ItemName : null,
                item != null ? $"Phím [{DungeonMerchant.Core.GameInputService.Label("Gameplay/QuickItem" + (i + 1))}] • Còn: {amount}" +
                    (item.Cooldown > 0f ? $" • Hồi: {item.Cooldown:0.#} giây" : "") : null);
            counts[i].text = item != null ? amount.ToString() : "";
            Transform quantityBadge = buttons[i] != null ? buttons[i].transform.Find("Hub Refresh Quantity Badge") : null;
            if (quantityBadge != null) quantityBadge.gameObject.SetActive(item != null && amount > 0);
            if (emptyLabels[i] != null) emptyLabels[i].gameObject.SetActive(item == null);
            if (buttons[i] != null) buttons[i].interactable = item != null;
        }
    }

    private Color titleColor = Color.white;

    private void ShowStatus(string message, bool warning = false)
    {
        if (title == null) return;
        title.text = message;
        title.color = warning ? new Color(1f, 0.55f, 0.45f, 1f) : titleColor;
        statusUntil = Time.unscaledTime + 2f;
    }

    private void Build()
    {
        // Hotbar nằm trong prefab PF_Hotbar (con trực tiếp của canvas); vẫn hỗ trợ bố cục cũ đặt thẳng dưới canvas.
        Transform bar = DungeonMerchant.UI.HotbarLookup.Find(transform, "HUD - Quick Items");
        if (bar == null)
        {
            Debug.LogWarning("The existing HUD - Quick Items panel was not found.", this);
            return;
        }
        Transform titleObject = bar.Find("Hotbar Title");
        title = titleObject != null ? titleObject.GetComponent<TMP_Text>() : null;
        if (title != null) titleColor = title.color;
        for (int i = 0; i < SlotCount; i++)
        {
            Transform slot = bar.Find("Quick Slot " + (i + 1));
            if (slot == null) continue;
            TMP_Text template = slot.GetComponentInChildren<TMP_Text>(true);
            Transform empty = slot.Find("Slot Empty");
            emptyLabels[i] = empty != null ? empty.GetComponent<TMP_Text>() : null;
            Button button = slot.GetComponent<Button>();
            if (button == null) button = slot.gameObject.AddComponent<Button>();
            button.targetGraphic = slot.GetComponent<Image>();
            int index = i;
            button.onClick.AddListener(() => UseSlot(index));
            buttons[i] = button;
            EventTrigger trigger = slot.GetComponent<EventTrigger>();
            if (trigger == null) trigger = slot.gameObject.AddComponent<EventTrigger>();
            var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            entry.callback.AddListener(data =>
            {
                if (data is PointerEventData pointer && pointer.button == PointerEventData.InputButton.Right)
                    ClearSlot(index);
            });
            trigger.triggers.Add(entry);
            var drop = new EventTrigger.Entry { eventID = EventTriggerType.Drop };
            drop.callback.AddListener(data =>
            {
                if (!(data is PointerEventData pointer) || pointer.pointerDrag == null) return;
                InventoryDragSource source = pointer.pointerDrag.GetComponent<InventoryDragSource>();
                if (source != null && source.DraggedItem != null && Assign(index, source.DraggedItem))
                    ShowStatus("ĐÃ GÁN Ô " + (index + 1));
            });
            trigger.triggers.Add(drop);

            // [TÌM] ô vật phẩm dựng sẵn trong prefab | [TIM] o vat pham dung san trong prefab
            // Icon / số lượng / vòng hồi chiêu đã có sẵn trong prefab PF_Hotbar thì dùng lại nguyên kiểu người dùng chỉnh;
            // chỉ tạo mới (kiểu mặc định) khi thiếu.
            if (whiteSprite == null)
                whiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f), 100f);
            bool created = false;
            icons[i] = slot.Find("Item Icon") is Transform bakedIcon ? bakedIcon.GetComponent<Image>() : null;
            if (icons[i] == null)
            {
                created = true;
                GameObject iconObject = new GameObject("Item Icon", typeof(RectTransform), typeof(Image));
                RectTransform rect = (RectTransform)iconObject.transform;
                rect.SetParent(slot, false);
                rect.SetAsFirstSibling();
                rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(9, 7); rect.offsetMax = new Vector2(-9, -7);
                icons[i] = iconObject.GetComponent<Image>();
                icons[i].preserveAspect = true; icons[i].raycastTarget = false;
            }

            counts[i] = slot.Find("Item Count") is Transform bakedCount ? bakedCount.GetComponent<TMP_Text>() : null;
            RectTransform countRect = counts[i] != null ? counts[i].rectTransform : null;
            if (counts[i] == null)
            {
                created = true;
                GameObject countObject = new GameObject("Item Count", typeof(RectTransform), typeof(TextMeshProUGUI));
                countRect = (RectTransform)countObject.transform;
                countRect.SetParent(slot, false);
                countRect.anchorMin = Vector2.zero; countRect.anchorMax = Vector2.one;
                countRect.offsetMin = new Vector2(2, 1); countRect.offsetMax = new Vector2(-4, -2);
                counts[i] = countObject.GetComponent<TMP_Text>();
                if (template != null) counts[i].font = template.font;
                counts[i].fontSize = 19; counts[i].alignment = TextAlignmentOptions.BottomRight;
                counts[i].color = Color.white; counts[i].raycastTarget = false;
            }

            // Cooldown: dark radial shade over the icon (empties clockwise) and the seconds left.
            Transform bakedShade = slot.Find("Item Cooldown");
            cooldownShades[i] = bakedShade != null ? bakedShade.GetComponent<Image>() : null;
            cooldownTexts[i] = bakedShade != null && bakedShade.Find("Item Cooldown Seconds") is Transform bakedSeconds
                ? bakedSeconds.GetComponent<TMP_Text>() : null;
            if (cooldownShades[i] == null || cooldownTexts[i] == null)
            {
                created = true;
                if (bakedShade != null) Destroy(bakedShade.gameObject);
                GameObject shadeObject = new GameObject("Item Cooldown", typeof(RectTransform), typeof(Image));
                RectTransform shadeRect = (RectTransform)shadeObject.transform;
                shadeRect.SetParent(slot, false);
                shadeRect.anchorMin = Vector2.zero; shadeRect.anchorMax = Vector2.one;
                shadeRect.offsetMin = new Vector2(7, 7); shadeRect.offsetMax = new Vector2(-7, -7);
                cooldownShades[i] = shadeObject.GetComponent<Image>();
                cooldownShades[i].color = new Color(0f, 0f, 0f, 0.62f);
                cooldownShades[i].type = Image.Type.Filled;
                cooldownShades[i].fillMethod = Image.FillMethod.Radial360;
                cooldownShades[i].fillOrigin = (int)Image.Origin360.Top;
                cooldownShades[i].fillClockwise = false;
                cooldownShades[i].raycastTarget = false;
                GameObject secondsObject = new GameObject("Item Cooldown Seconds", typeof(RectTransform), typeof(TextMeshProUGUI));
                RectTransform secondsRect = (RectTransform)secondsObject.transform;
                secondsRect.SetParent(shadeRect, false);
                secondsRect.anchorMin = Vector2.zero; secondsRect.anchorMax = Vector2.one;
                secondsRect.offsetMin = secondsRect.offsetMax = Vector2.zero;
                cooldownTexts[i] = secondsObject.GetComponent<TMP_Text>();
                if (template != null) cooldownTexts[i].font = template.font;
                cooldownTexts[i].fontSize = 30; cooldownTexts[i].fontStyle = FontStyles.Bold;
                cooldownTexts[i].alignment = TextAlignmentOptions.Center;
                cooldownTexts[i].color = Color.white; cooldownTexts[i].raycastTarget = false;
            }
            // A filled (radial) Image needs a sprite to fill; the prefab can leave it empty.
            if (cooldownShades[i].sprite == null) cooldownShades[i].sprite = whiteSprite;
            if (cooldownShades[i].type != Image.Type.Filled)
            {
                cooldownShades[i].type = Image.Type.Filled;
                cooldownShades[i].fillMethod = Image.FillMethod.Radial360;
            }
            cooldownShades[i].gameObject.SetActive(false);
            shownSeconds[i] = -1;
            if (!created) continue;
            // Keep the key badge and the count above the shade.
            Transform keyBadge = slot.Find("Hub Refresh Key Badge");
            if (keyBadge != null) keyBadge.SetAsLastSibling();
            Transform key = slot.Find("Slot Key");
            if (key != null) key.SetAsLastSibling();
            countRect.SetAsLastSibling();
        }
    }
}
