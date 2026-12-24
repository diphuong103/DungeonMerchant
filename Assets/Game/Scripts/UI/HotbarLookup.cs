using UnityEngine;

namespace DungeonMerchant.UI
{
    // [TÌM] hotbar prefab PF_Hotbar | [TIM] hotbar prefab PF_Hotbar
    /// <summary>
    /// Finds the hotbar parts ("HUD - Skills", "HUD - Quick Items") on a HUD canvas.
    /// The hotbar is the shared prefab Assets/Game/Prefabs/UI/PF_Hotbar.prefab placed as a direct child of the canvas
    /// (Hub "UI - Rough Frame", dungeon "PF_DungeonOverlayUI"); older layouts put the parts straight under the canvas.
    /// </summary>
    public static class HotbarLookup
    {
        // Mô tả: Trả phần hotbar tên 'name' nằm ngay dưới canvas, hoặc trong một con trực tiếp của canvas (instance PF_Hotbar,
        //   tên object gốc có thể đổi tùy ý). Không thấy thì trả null.
        public static Transform Find(Transform canvas, string name)
        {
            if (canvas == null) return null;
            Transform direct = canvas.Find(name);
            if (direct != null) return direct;
            foreach (Transform child in canvas)
            {
                Transform nested = child.Find(name);
                if (nested != null) return nested;
            }
            return null;
        }
    }
}
