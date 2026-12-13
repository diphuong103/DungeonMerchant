using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class SkillDragSource : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public PlayerSpellbook Book {get;private set;}
    public string DraggedSpell {get;private set;}
    private string spellId;
    private GameObject previewCanvas;
    private RectTransform preview;
    private CanvasGroup popupGroup;
    private bool previousBlocksRaycasts;

    public static void Configure(Transform slot,PlayerSpellbook book,string id)
    {
        var source=slot.GetComponent<SkillDragSource>();
        if(source==null)source=slot.gameObject.AddComponent<SkillDragSource>();
        source.Book=book;source.spellId=id;
    }
    public void OnBeginDrag(PointerEventData data)
    {
        var definition=SpellCatalog.Get(spellId);
        if(Book==null || definition==null || definition.IsWeaponDefault || !Book.IsLearned(spellId))return;
        DraggedSpell=spellId;
        Transform popup=transform;
        while(popup!=null && !popup.name.StartsWith("Popup Canvas - "))popup=popup.parent;
        if(popup!=null)
        {
            popupGroup=popup.GetComponent<CanvasGroup>();
            if(popupGroup==null)popupGroup=popup.gameObject.AddComponent<CanvasGroup>();
            previousBlocksRaycasts=popupGroup.blocksRaycasts;popupGroup.blocksRaycasts=false;
        }
        previewCanvas=new GameObject("Dragged Skill",typeof(RectTransform),typeof(Canvas));
        var canvas=previewCanvas.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32760;
        var icon=new GameObject("Icon",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));icon.transform.SetParent(previewCanvas.transform,false);
        preview=(RectTransform)icon.transform;preview.sizeDelta=new Vector2(48,48);
        var image=icon.GetComponent<Image>();image.sprite=SpellCatalog.GetIcon(spellId);image.preserveAspect=true;image.raycastTarget=false;
        OnDrag(data);
    }
    public void OnDrag(PointerEventData data){if(preview!=null)preview.position=data.position;}
    public void OnEndDrag(PointerEventData data)=>Cleanup();
    private void OnDisable()=>Cleanup();
    private void Cleanup()
    {
        if(previewCanvas!=null)Destroy(previewCanvas);previewCanvas=null;preview=null;DraggedSpell=null;
        if(popupGroup!=null)popupGroup.blocksRaycasts=previousBlocksRaycasts;popupGroup=null;
    }
}
