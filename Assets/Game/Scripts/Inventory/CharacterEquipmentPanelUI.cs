using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Displays actual equipment in the existing character panel.</summary>
public sealed class CharacterEquipmentPanelUI : MonoBehaviour
{
    private static readonly EquipmentSlot[] Slots =
    {
        EquipmentSlot.MainHand, EquipmentSlot.OffHand, EquipmentSlot.Armor,
        EquipmentSlot.Helmet, EquipmentSlot.Accessory
    };
    private static readonly string[] Paths = { "Vũ khí", "Tay", "Thân", "Đầu", "Phụ kiện" };
    private static readonly string[] Titles = { "Vũ khí 1", "Vũ khí 2", "Giáp", "Mũ", "Phụ kiện" };
    private readonly Image[] icons = new Image[5];
    private readonly TMP_Text[] labels = new TMP_Text[5];
    private readonly Button[] buttons = new Button[5];
    private PlayerEquipment equipment;
    private TMP_Text status;
    private bool built;

    private void Awake()
    {
        equipment = FindFirstObjectByType<PlayerEquipment>();
        Build();
    }

    private void OnEnable()
    {
        if (equipment == null) equipment = FindFirstObjectByType<PlayerEquipment>();
        if (!built) Build();
        if (equipment != null) equipment.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (equipment != null) equipment.Changed -= Refresh;
    }

    private void Build()
    {
        Transform profile = transform.Find("Window Frame/Stats Panel/Profile Content");
        if (profile == null) return;
        for (int i = 0; i < Slots.Length; i++)
        {
            Transform slot = profile.Find("Equipment Slot - " + Paths[i]);
            Transform label = profile.Find("Equipment Label - " + Paths[i]);
            if (slot == null || label == null) continue;
            labels[i] = label.GetComponent<TMP_Text>();
            Button button = slot.GetComponent<Button>();
            if (button == null) button = slot.gameObject.AddComponent<Button>();
            button.targetGraphic = slot.GetComponent<Image>();
            int index = i;
            button.onClick.AddListener(() => Unequip(index));
            buttons[i] = button;

            GameObject image = new GameObject("Equipment Icon", typeof(RectTransform), typeof(Image));
            RectTransform rect = (RectTransform)image.transform;
            rect.SetParent(slot, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(5, 5); rect.offsetMax = new Vector2(-5, -5);
            icons[i] = image.GetComponent<Image>();
            icons[i].preserveAspect = true; icons[i].raycastTarget = false;
        }
        Transform unsupportedLabel = profile.Find("Equipment Label - Chân");
        if (unsupportedLabel != null) unsupportedLabel.gameObject.SetActive(false);
        Transform unsupportedSlot = profile.Find("Equipment Slot - Chân");
        if (unsupportedSlot != null) unsupportedSlot.gameObject.SetActive(false);
        Transform heading = profile.Find("Equipment Heading");
        status = heading != null ? heading.GetComponent<TMP_Text>() : null;
        built = true;
    }

    private void Refresh()
    {
        for (int i = 0; i < Slots.Length; i++)
        {
            ItemData item = equipment != null ? equipment.GetEquipped(Slots[i]) : null;
            if (icons[i] != null)
            {
                icons[i].sprite = item != null ? item.Icon : null;
                icons[i].enabled = item != null && item.Icon != null;
            }
            if (buttons[i] != null)
            {
                buttons[i].interactable = item != null;
                ItemSlotBadgeHelper.Apply(
                    buttons[i].transform,
                    item,
                    equipment,
                    showEquippedBadge: true,
                    font: labels[i] != null ? labels[i].font : null);
            }
            if (labels[i] != null)
            {
                int enhanceLvl = item != null && equipment != null ? equipment.GetEnhancementLevel(item) : 0;
                string nameText = item != null ? item.ItemName + (enhanceLvl > 0 ? $" +{enhanceLvl}" : "") : "Trống";
                if (item != null && equipment != null && item.Durability > 0 && equipment.GetDurability(item) <= 0)
                    nameText += " (HỎNG)";
                labels[i].text = Titles[i] + "\n" + nameText;
            }
        }
    }

    private void Unequip(int index)
    {
        if (equipment == null) return;
        ItemData item = equipment.GetEquipped(Slots[index]);
        if (item == null) return;
        bool success = equipment.TryUnequip(Slots[index]);
        if (status != null)
            status.text = success ? "ĐÃ THÁO " + item.ItemName : "KHÔNG THỂ THÁO: TÚI ĐỒ ĐẦY";
    }
}
