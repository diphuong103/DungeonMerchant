using DungeonMerchant.Enemies;
using DungeonMerchant.Player;
using UnityEngine;

namespace DungeonMerchant.Levels
{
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

        public void NotifySealKeyCollected()
        {
            hasSealKey = true;
            ShowToast("Đã lấy Ấn Phong Ấn");
        }

        public void NotifySealDoorOpened()
        {
            sealDoorOpened = true;
            hasSealKey = false;
            ShowToast("Cổng Boss Passage đã mở");
        }

        public void NotifyDungeonExit()
        {
            completed = true;
        }

        private void Start()
        {
            PlayerInventory inventory = FindFirstObjectByType<PlayerInventory>();
            hasSealKey = inventory != null && inventory.CountOf(SealKeyId) > 0;
        }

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

        private void ShowToast(string message)
        {
            toast = message;
            toastUntil = Time.unscaledTime + 2.2f;
        }
    }
}
