using UnityEngine;
using UnityEngine.EventSystems;

public sealed class SkillSlotDropTarget : MonoBehaviour, IDropHandler
{
    public int slotIndex;
    public void OnDrop(PointerEventData data)
    {
        var source=data.pointerDrag!=null?data.pointerDrag.GetComponent<SkillDragSource>():null;
        if(source==null || source.Book==null || string.IsNullOrEmpty(source.DraggedSpell))return;
        var player=GameObject.FindGameObjectWithTag("Player");
        if(player==null || player.GetComponent<PlayerSpellbook>()!=source.Book)return;
        if(source.Book.EquipSpell(slotIndex,source.DraggedSpell))ServiceFeedback.Play(gameObject,"equip_skill");
    }
}
