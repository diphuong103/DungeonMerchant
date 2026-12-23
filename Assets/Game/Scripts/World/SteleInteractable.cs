using UnityEngine;

namespace Cainos.PixelArtTopDown_Basic
{
    // [BC-COMPONENT][BC-INTERACT] Component gắn lên bia đá/cổng: tên dịch vụ + vùng trigger (CircleCollider2D) để người chơi đứng gần thì hiện nút Tương tác.
    [DisallowMultipleComponent]
    public sealed class SteleInteractable : MonoBehaviour
    {
        [SerializeField] private string interactionTitle = "TƯƠNG TÁC";
        [SerializeField, TextArea(1, 2)] private string interactionHint = "";
        [SerializeField] private bool opensWorldMap;
        [SerializeField] private bool opensBlacksmith;

        public string InteractionTitle => interactionTitle;
        public string InteractionHint => interactionHint;
        public bool OpensWorldMap => opensWorldMap;
        public bool OpensBlacksmith => opensBlacksmith;
    }
}
