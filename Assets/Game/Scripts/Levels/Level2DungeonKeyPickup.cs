using DungeonMerchant.Player;
using UnityEngine;

namespace DungeonMerchant.Levels
{
    // [TÌM] nhặt ấn màn 2
    // [TIM] nhat an man 2
    /// <summary>One-time seal key pickup that uses the project's existing inventory and pickup save.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class Level2DungeonKeyPickup : MonoBehaviour
    {
        private const string SealKeyId = "I054";
        [SerializeField] private string pickupId = "Level02_Dungeon_Redesign/WesternReliquarySealKey";
        [SerializeField] private Level2DungeonDirector director;
        [SerializeField, Min(0.2f)] private float radius = 0.9f;
        private Transform player;
        private Vector3 basePosition;

        // Mô tả: Gán director của màn 2 và id cố định của vật phẩm (dùng để nhớ trong save là đã nhặt rồi). Được gọi bởi công cụ dựng map.
        public void Configure(Level2DungeonDirector owner, string stablePickupId)
        {
            director = owner;
            pickupId = stablePickupId;
        }

        // Mô tả: Lưu vị trí gốc để hiệu ứng lơ lửng dao động quanh điểm này.
        private void Awake() => basePosition = transform.position;

        // Mô tả: Nếu save ghi nhận Ấn Phong Ấn này đã được nhặt ở lần chơi trước thì xóa nó khỏi map (không cho nhặt lại).
        private void Start()
        {
            if (PlayerSaveAgent.HasCollectedLevel2Pickup(pickupId)) Destroy(gameObject);
        }

        // Mô tả: Mỗi frame: làm vật phẩm nhấp nhô lên xuống (hàm sin), tìm người chơi theo tag "Player".
        //   Khi người chơi đến gần trong bán kính 'radius': thêm Ấn Phong Ấn (I054) vào túi; túi đầy thì báo lỗi và chờ.
        //   Nhặt thành công: ghi vào save, phát âm thanh, hiện gợi ý lần đầu, báo director rồi xóa vật phẩm khỏi map.
        private void Update()
        {
            transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * 2.2f) * 0.04f);
            if (player == null)
            {
                GameObject candidate = GameObject.FindGameObjectWithTag("Player");
                if (candidate != null) player = candidate.transform;
            }
            if (player == null || Vector2.Distance(player.position, transform.position) > radius) return;
            PlayerInventory inventory = player.GetComponent<PlayerInventory>();
            if (inventory == null) return;
            if (!inventory.AddItem(SealKeyId, 1))
            {
                DungeonMerchant.Core.GameNotifications.Raise("Không thể nhặt chìa khóa ấn phong ấn.");
                return;
            }
            PlayerSaveAgent.RecordLevel2Pickup(pickupId);
            DungeonMerchant.Core.AudioService.Cue("pickup");
            DungeonMerchant.UI.FirstTimeHints.Show("level2-seal-key");
            if (director != null) director.NotifySealKeyCollected();
            Destroy(gameObject);
        }
    }
}
