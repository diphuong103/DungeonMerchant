using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonMerchant.World
{
    /// <summary>Sorts a character or solid prop by its ground footprint.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SortingGroup))]
    public sealed class CryptDepthSorting : MonoBehaviour
    {
        private SortingGroup sortingGroup;
        private Collider2D footprint;

        private void OnEnable()
        {
            sortingGroup = GetComponent<SortingGroup>();
            footprint = GetComponent<Collider2D>();
            RefreshOrder();
        }

        private void LateUpdate() => RefreshOrder();

        public void RefreshOrder()
        {
            if (sortingGroup == null) sortingGroup = GetComponent<SortingGroup>();
            if (footprint == null) footprint = GetComponent<Collider2D>();
            float groundY = footprint != null ? footprint.bounds.center.y : transform.position.y;
            sortingGroup.sortingLayerName = "Default";
            sortingGroup.sortingOrder = Mathf.Clamp(1000 - Mathf.RoundToInt(groundY * 100f), -32000, 32000);
        }
    }
}
