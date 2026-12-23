using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonMerchant.World
{
    /// <summary>Sorts a character or solid prop by its ground footprint.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SortingGroup))]
    public sealed class CryptDepthSorting : MonoBehaviour
    {
        private static int defaultLayerId = -1;
        private SortingGroup sortingGroup;
        private Collider2D footprint;
        private float lastY = float.NaN;

        // Mô tả: Khi bật component: lấy SortingGroup và Collider2D (chân đế), đưa về sorting layer "Default" rồi tính thứ tự vẽ ban đầu.
        private void OnEnable()
        {
            sortingGroup = GetComponent<SortingGroup>();
            footprint = GetComponent<Collider2D>();
            if (defaultLayerId < 0) defaultLayerId = SortingLayer.NameToID("Default");
            sortingGroup.sortingLayerID = defaultLayerId;
            RefreshOrder();
        }

        // Static props never move, so after the first frame this is one float comparison.
        // [TÌM] sắp xếp lớp theo trục Y | y sort
        // [TIM] sap xep lop theo truc y | y sort
        // [BC-SORTING] Y-sort: vật có y nhỏ hơn (ở dưới màn hình) được vẽ đè lên -> nhân vật đi trước/sau cột, tường tự nhiên.
        // Mô tả: Chạy sau khi mọi vật đã di chuyển trong frame: chỉ tính lại thứ tự vẽ khi vị trí Y thay đổi (vật đứng yên thì gần như không tốn gì).
        private void LateUpdate()
        {
            if (transform.position.y != lastY) RefreshOrder();
        }

        // Mô tả: Tính sortingOrder theo Y của chân đế (tâm collider): order = 1000 - y x 100.
        //   Y càng thấp (càng gần đáy màn hình) thì order càng lớn -> được vẽ đè lên vật ở phía trên.
        //   Kẹp trong khoảng -32000..32000 vì giới hạn của Unity; chỉ gán khi giá trị thay đổi.
        public void RefreshOrder()
        {
            if (sortingGroup == null) sortingGroup = GetComponent<SortingGroup>();
            if (footprint == null) footprint = GetComponent<Collider2D>();
            lastY = transform.position.y;
            float groundY = footprint != null ? footprint.bounds.center.y : lastY;
            if (defaultLayerId < 0) defaultLayerId = SortingLayer.NameToID("Default");
            sortingGroup.sortingLayerID = defaultLayerId;
            int order = Mathf.Clamp(1000 - Mathf.RoundToInt(groundY * 100f), -32000, 32000);
            if (sortingGroup.sortingOrder != order) sortingGroup.sortingOrder = order;
        }
    }
}
