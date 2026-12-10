using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DungeonMerchant.UI
{
    /// <summary>Attach to any UI icon/slot to show its name on pointer hover.</summary>
    [DisallowMultipleComponent]
    public sealed class UIHoverTooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private string title;
        private string subtitle;
        private bool hovered;

        public static void Set(Transform target, string title, string subtitle = null)
        {
            if (target == null) return;
            UIHoverTooltipTrigger trigger = target.GetComponent<UIHoverTooltipTrigger>();
            if (string.IsNullOrEmpty(title))
            {
                if (trigger != null)
                {
                    trigger.title = null;
                    trigger.subtitle = null;
                    if (trigger.hovered)
                    {
                        trigger.hovered = false;
                        UIHoverTooltip.Hide();
                    }
                }
                return;
            }

            if (trigger == null)
                trigger = target.gameObject.AddComponent<UIHoverTooltipTrigger>();

            // Ensure graphic can receive hover raycast
            Graphic graphic = target.GetComponent<Graphic>();
            if (graphic != null && !graphic.raycastTarget)
                graphic.raycastTarget = true;

            trigger.title = title;
            trigger.subtitle = subtitle;
            if (trigger.hovered)
                UIHoverTooltip.Show(title, subtitle);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (string.IsNullOrEmpty(title)) return;
            hovered = true;
            UIHoverTooltip.Show(title, subtitle);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!hovered) return;
            hovered = false;
            UIHoverTooltip.Hide();
        }

        private void OnDisable()
        {
            if (!hovered) return;
            hovered = false;
            UIHoverTooltip.Hide();
        }
    }
}
