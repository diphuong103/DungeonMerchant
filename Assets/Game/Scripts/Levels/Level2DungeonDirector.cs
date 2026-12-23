using DungeonMerchant.Enemies;
using DungeonMerchant.Player;
using UnityEngine;

namespace DungeonMerchant.Levels
{
    // [TÌM] quản lý màn 2 | màn 2 đầm lầy
    // [TIM] quan ly man 2 | man 2 dam lay
    // [BC-LEVEL] Điều phối Level 2: nhặt Ấn Phong Ấn -> mở cổng đá -> hạ boss -> cổng thoát.
    /// <summary>Owns the objective order for the redesigned dungeon scene.</summary>
    [DisallowMultipleComponent]
    public sealed class Level2DungeonDirector : MonoBehaviour
    {
        private const string SealKeyId = "I054";
        [SerializeField] private EnemyBrain boss;
        private bool hasSealKey;
        private bool sealDoorOpened;
        private bool completed;
        private string toast;
        private float toastUntil;

        // Mô tả: Được gọi khi người chơi nhặt Ấn Phong Ấn: chuyển mục tiêu sang mở cổng và hiện thông báo.
        public void NotifySealKeyCollected()
        {
            hasSealKey = true;
            ShowToast("Đã lấy Ấn Phong Ấn");
        }

        // Mô tả: Được gọi khi cổng đá Boss Passage mở (đã dùng Ấn): mục tiêu chuyển sang hạ boss Cự Thần Đầm Lầy.
        public void NotifySealDoorOpened()
        {
            sealDoorOpened = true;
            hasSealKey = false;
            ShowToast("Cổng Boss Passage đã mở");
        }

        // Mô tả: Được gọi khi người chơi đi qua cổng thoát: đánh dấu hầm ngục đã hoàn thành.
        public void NotifyDungeonExit()
        {
            completed = true;
        }

        // Mô tả: Đầu màn: kiểm tra túi đồ đã có Ấn Phong Ấn chưa (trường hợp nhặt rồi nhưng chưa mở cổng).
        private void Start()
        {
            PlayerInventory inventory = FindFirstObjectByType<PlayerInventory>();
            hasSealKey = inventory != null && inventory.CountOf(SealKeyId) > 0;
        }

        // Mô tả: Vẽ khung mục tiêu ở giữa phía trên màn hình theo tiến trình màn 2:
        //   tìm Ấn -> mở cổng -> hạ boss -> thoát qua cổng Bắc -> hoàn thành; kèm thông báo ngắn nếu còn thời gian hiển thị.
        private void OnGUI()
        {
            string objective = completed ? "Hầm ngục đã hoàn thành"
                : boss != null && boss.IsDead ? "Mục tiêu: Thoát qua cổng Bắc"
                : sealDoorOpened ? "Mục tiêu: Hạ Cự Thần Đầm Lầy"
                : hasSealKey ? "Mục tiêu: Mở cổng Boss Passage"
                : "Mục tiêu: Tìm Ấn Phong Ấn ở Western Reliquary";

            GUIStyle style = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            GUI.Box(new Rect((Screen.width - 460f) * 0.5f, 18f, 460f, 38f), objective, style);
            if (Time.unscaledTime <= toastUntil)
                GUI.Box(new Rect((Screen.width - 360f) * 0.5f, 62f, 360f, 34f), toast, style);
        }

        // Mô tả: Hiện một thông báo ngắn dưới khung mục tiêu trong 2.2 giây (tính theo thời gian thực, không bị ảnh hưởng khi tạm dừng).
        private void ShowToast(string message)
        {
            toast = message;
            toastUntil = Time.unscaledTime + 2.2f;
        }
    }
}
