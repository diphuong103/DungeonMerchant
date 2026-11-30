using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>Equipment slots inside the inventory window. Click an equipped item to remove it.</summary>
public sealed class EquipmentPanelUI : MonoBehaviour
{
    [SerializeField] private PlayerEquipment equipment;
    [SerializeField] private int slotSize = 72;
    [SerializeField] private int spacing = 20;

    private static readonly EquipmentSlot[] Slots =
    {
        EquipmentSlot.MainHand, EquipmentSlot.OffHand, EquipmentSlot.Armor,
        EquipmentSlot.Helmet, EquipmentSlot.Accessory
    };
    private static readonly string[] Names = { "Vũ khí 1", "Vũ khí 2", "Giáp", "Mũ", "Phụ kiện" };
    private Image[] icons;
    private TMP_Text[] labels;
    private Button[] buttons;
    private TMP_Text status;

    private void Awake()
    {
        if (equipment == null) equipment = FindFirstObjectByType<PlayerEquipment>();
        Build();
    }

    private void OnEnable()
    {
        if (equipment == null) equipment = FindFirstObjectByType<PlayerEquipment>();
        if (equipment != null) equipment.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (equipment != null) equipment.Changed -= Refresh;
    }

    public void Refresh()
    {
        if (icons == null) Build();
        if (icons == null) return;
        for (int i = 0; i < Slots.Length; i++)
        {
            ItemData item = equipment != null ? equipment.GetEquipped(Slots[i]) : null;
            icons[i].sprite = item != null ? item.Icon : null;
            icons[i].enabled = item != null && item.Icon != null;
            int enhanceLvl = item != null && equipment != null ? equipment.GetEnhancementLevel(item) : 0;
            string itemLabel = item != null ? item.ItemName + (enhanceLvl > 0 ? $" +{enhanceLvl}" : "") : "Trống";
            if (item != null && equipment != null && item.Durability > 0)
            {
                int curDur = equipment.GetDurability(item);
                int effMax = equipment.GetMaxDurability(item);
                itemLabel += curDur <= 0 ? " (HỎNG)" : $" ({curDur}/{effMax})";
            }
            labels[i].text = Names[i] + "\n" + itemLabel;
            buttons[i].interactable = item != null;
            ItemSlotBadgeHelper.Apply(
                buttons[i].transform,
                item,
                equipment,
                showEquippedBadge: true,
                font: labels[i] != null ? labels[i].font : null);
        }
    }

    private void Unequip(int index)
    {
        if (equipment == null) return;
        ItemData item = equipment.GetEquipped(Slots[index]);
        if (item == null) return;
        bool success = equipment.TryUnequip(Slots[index]);
        status.text = success ? "Đã tháo " + item.ItemName + "." : "Không thể tháo: túi đồ đã đầy.";
    }

    private void EquipDrop(int index, PointerEventData pointer)
    {
        InventoryDragSource source = pointer.pointerDrag != null
            ? pointer.pointerDrag.GetComponent<InventoryDragSource>() : null;
        ItemData item = source != null ? source.DraggedItem : null;
        if (item == null || equipment == null) return;
        bool acceptsWeapon = item.Category == ItemCategory.Weapon && item.EquipmentSlot == EquipmentSlot.MainHand &&
            (Slots[index] == EquipmentSlot.MainHand || Slots[index] == EquipmentSlot.OffHand);
        if (!item.IsEquipment || (item.EquipmentSlot != Slots[index] && !acceptsWeapon))
        {
            status.text = "Vật phẩm không phù hợp với ô này.";
            return;
        }
        bool success = equipment.TryEquipToSlot(item.ItemId, Slots[index]);
        status.text = success ? "Đã trang bị " + item.ItemName + "." :
            "Không thể trang bị: kiểm tra cấp yêu cầu và chỗ trống.";
    }

    private void Build()
    {
        Transform frame = transform.Find("Window Frame");
        TMP_Text template = frame != null ? frame.GetComponentInChildren<TMP_Text>(true) : null;
        if (frame == null || template == null)
        {
            Debug.LogWarning("Equipment UI needs the inventory window and its text style.", this);
            return;
        }

        icons = new Image[Slots.Length];
        labels = new TMP_Text[Slots.Length];
        buttons = new Button[Slots.Length];
        TMP_Text heading = MakeText("Equipment Heading", frame, template.font, 19, TextAlignmentOptions.MidlineLeft);
        Place(heading.rectTransform, new Vector2(232, -535), new Vector2(500, 25));
        heading.text = "TRANG BỊ  ·  BẤM ĐỂ THÁO  ·  [X] ĐỔI VŨ KHÍ";

        for (int i = 0; i < Slots.Length; i++)
        {
            GameObject slot = new GameObject("Equipment Slot " + Slots[i], typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform rect = (RectTransform)slot.transform;
            rect.SetParent(frame, false);
            Place(rect, new Vector2(232 + i * (slotSize + spacing), -562), new Vector2(slotSize, slotSize));
            slot.GetComponent<Image>().color = new Color(.11f, .14f, .21f, .96f);
            Button button = slot.GetComponent<Button>();
            int index = i;
            button.onClick.AddListener(() => Unequip(index));
            buttons[i] = button;
            EventTrigger trigger = slot.AddComponent<EventTrigger>();
            var drop = new EventTrigger.Entry { eventID = EventTriggerType.Drop };
            drop.callback.AddListener(data => { if (data is PointerEventData pointer) EquipDrop(index, pointer); });
            trigger.triggers.Add(drop);

            GameObject imageObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            RectTransform imageRect = (RectTransform)imageObject.transform;
            imageRect.SetParent(slot.transform, false);
            imageRect.anchorMin = Vector2.zero; imageRect.anchorMax = Vector2.one;
            imageRect.offsetMin = new Vector2(6, 6); imageRect.offsetMax = new Vector2(-6, -6);
            icons[i] = imageObject.GetComponent<Image>();
            icons[i].preserveAspect = true; icons[i].raycastTarget = false;

            labels[i] = MakeText("Label", frame, template.font, 13, TextAlignmentOptions.Top);
            Place(labels[i].rectTransform, new Vector2(226 + i * (slotSize + spacing), -638), new Vector2(slotSize + 12, 38));
            labels[i].enableAutoSizing = true;
            labels[i].fontSizeMin = 9;
            labels[i].fontSizeMax = 13;
        }
        status = MakeText("Equipment Status", frame, template.font, 15, TextAlignmentOptions.MidlineLeft);
        Place(status.rectTransform, new Vector2(232, -686), new Vector2(450, 24));
    }

    private static TMP_Text MakeText(string name, Transform parent, TMP_FontAsset font, float size, TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TMP_Text text = go.GetComponent<TMP_Text>();
        text.font = font; text.fontSize = size; text.alignment = alignment;
        text.color = new Color(.94f, .9f, .8f); text.raycastTarget = false;
        return text;
    }

    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
