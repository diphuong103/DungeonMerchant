using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Drags an inventory item to an equipment or quick slot without changing inventory until drop.</summary>
public sealed class InventoryDragSource : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private InventoryPanelUI panel;
    private int index;
    private GameObject preview;
    private RectTransform canvasRect;
    private Camera uiCamera;
    public ItemData DraggedItem { get; private set; }

    public void Configure(InventoryPanelUI owner, int slotIndex)
    {
        panel = owner;
        index = slotIndex;
    }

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

    public void OnDrag(PointerEventData eventData)
    {
        if (preview == null || canvasRect == null) return;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, eventData.position, uiCamera, out Vector2 point))
            ((RectTransform)preview.transform).anchoredPosition = point;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (preview != null) Destroy(preview);
        preview = null;
        DraggedItem = null;
    }

    private void OnDisable()
    {
        if (preview != null) Destroy(preview);
        preview = null;
        DraggedItem = null;
    }
}
