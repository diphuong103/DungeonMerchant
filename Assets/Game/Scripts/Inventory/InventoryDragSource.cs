using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// [TÌM] kéo thả vật phẩm
// [TIM] keo tha vat pham
// [BC-UI] Kéo thả vật phẩm: cài IBeginDragHandler / IDragHandler / IEndDragHandler của Unity EventSystem.
/// <summary>Drags an inventory item to an equipment or quick slot without changing inventory until drop.</summary>
public sealed class InventoryDragSource : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private InventoryPanelUI panel;
    private int index;
    private GameObject preview;
    private RectTransform canvasRect;
    private Camera uiCamera;
    public ItemData DraggedItem { get; private set; }

    // Mô tả: Gán bảng túi đồ sở hữu ô này và chỉ số ô, để biết đang kéo vật phẩm nào.
    public void Configure(InventoryPanelUI owner, int slotIndex)
    {
        panel = owner;
        index = slotIndex;
    }

    // Mô tả: Unity EventSystem gọi khi bắt đầu kéo chuột trên ô túi đồ.
    //   Chỉ cho kéo trang bị hoặc vật phẩm tiêu hao; tạo một ảnh xem trước (icon 64x64) trên canvas gốc để đi theo con trỏ.
    public void OnBeginDrag(PointerEventData eventData)
    {
        DraggedItem = panel != null ? panel.GetVisibleItem(index) : null;
        if (DraggedItem == null || (!DraggedItem.IsEquipment && !DraggedItem.IsConsumable))
        {
            DraggedItem = null;
            return;
        }
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) { DraggedItem = null; return; }
        canvas = canvas.rootCanvas;
        canvasRect = canvas.transform as RectTransform;
        uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        preview = new GameObject("Dragged Item Preview", typeof(RectTransform), typeof(Image));
        RectTransform rect = (RectTransform)preview.transform;
        rect.SetParent(canvas.transform, false);
        rect.SetAsLastSibling();
        rect.sizeDelta = new Vector2(64, 64);
        Image icon = preview.GetComponent<Image>();
        icon.sprite = DraggedItem.Icon;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        OnDrag(eventData);
    }

    // Mô tả: Gọi liên tục khi đang kéo: đổi tọa độ màn hình của chuột sang tọa độ canvas và di chuyển ảnh xem trước theo.
    public void OnDrag(PointerEventData eventData)
    {
        if (preview == null || canvasRect == null) return;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, eventData.position, uiCamera, out Vector2 point))
            ((RectTransform)preview.transform).anchoredPosition = point;
    }

    // Mô tả: Kết thúc kéo: xóa ảnh xem trước. Việc đặt vật phẩm do ô nhận thả xử lý (EquipmentPanelUI, ConsumableQuickBarUI đọc DraggedItem khi thả).
    public void OnEndDrag(PointerEventData eventData)
    {
        if (preview != null) Destroy(preview);
        preview = null;
        DraggedItem = null;
    }

    // Mô tả: Khi bảng túi đồ bị đóng giữa lúc kéo: dọn ảnh xem trước để không bị sót trên màn hình.
    private void OnDisable()
    {
        if (preview != null) Destroy(preview);
        preview = null;
        DraggedItem = null;
    }
}
