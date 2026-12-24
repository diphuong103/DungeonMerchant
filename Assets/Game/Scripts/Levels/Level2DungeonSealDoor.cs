using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.Core;
using DungeonMerchant.Player;
using UnityEngine;

namespace DungeonMerchant.Levels
{
    // [TÌM] mở cổng đá màn 2
    // [TIM] mo cong da man 2
    /// <summary>Consumes the existing I054 seal key to open the path into the boss chamber.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class Level2DungeonSealDoor : MonoBehaviour
    {
        private const string SealKeyId = "I054";
        [SerializeField] private Collider2D blockingCollider;
        [SerializeField] private Level2DungeonSpriteAnimation openingAnimation;
        [SerializeField] private Level2DungeonDirector director;
        [SerializeField, Min(0.5f)] private float interactionRadius = 1.5f;
        private Transform player;
        private bool opened;
        private string message;
        private float messageUntil;

        // Mô tả: Gán collider chặn đường, animation mở cổng và director của màn 2. Được gọi bởi công cụ dựng map.
        public void Configure(Collider2D blocker, Level2DungeonSpriteAnimation animation, Level2DungeonDirector owner)
        {
            blockingCollider = blocker;
            openingAnimation = animation;
            director = owner;
        }

        // Mô tả: Lấy collider nếu chưa gán; đăng ký sự kiện animation mở cổng kết thúc.
        private void Start()
        {
            if (blockingCollider == null) blockingCollider = GetComponent<Collider2D>();
            if (openingAnimation != null) openingAnimation.Completed += FinishOpening;
        }

        // Mô tả: Hủy đăng ký sự kiện animation.
        private void OnDestroy()
        {
            if (openingAnimation != null) openingAnimation.Completed -= FinishOpening;
        }

        // Mô tả: Khi người chơi đứng gần cổng đá và bấm Tương tác: trừ 1 Ấn Phong Ấn (I054) khỏi túi.
        //   Không có Ấn thì báo "Cần Ấn Phong Ấn"; có thì đánh dấu đã mở, báo director và phát animation mở cổng.
        private void Update()
        {
            if (opened) return;
            if (player == null)
            {
                GameObject candidate = GameObject.FindGameObjectWithTag("Player");
                if (candidate != null) player = candidate.transform;
            }
            if (player == null || Vector2.Distance(player.position, transform.position) > interactionRadius
                || !GameplayInput.InteractionPressed) return;

            PlayerInventory inventory = player.GetComponent<PlayerInventory>();
            if (inventory == null || !inventory.RemoveItem(SealKeyId, 1))
            {
                ShowMessage("Cần Ấn Phong Ấn từ Western Reliquary");
                return;
            }
            opened = true;
            if (director != null) director.NotifySealDoorOpened();
            if (openingAnimation != null) openingAnimation.Play();
            else FinishOpening();
        }

        // Mô tả: Animation mở xong: tắt collider để người chơi đi qua.
        private void FinishOpening()
        {
            if (blockingCollider != null) blockingCollider.enabled = false;
        }

        // Mô tả: Vẽ dòng nhắc ở cuối màn hình: "F DÙNG ẤN PHONG ẤN" khi đứng gần, hoặc thông báo lỗi trong 2.5 giây.
        private void OnGUI()
        {
            bool nearby = player != null && Vector2.Distance(player.position, transform.position) <= interactionRadius;
            if (!nearby && Time.unscaledTime > messageUntil) return;
            string text = nearby ? "F  DÙNG ẤN PHONG ẤN" : message;
            GUIStyle style = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.Max(12, Mathf.RoundToInt(17f * Screen.height / 1080f)),
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            // [TÌM] dòng nhắc đè lên hotbar | [TIM] dong nhac de len hotbar
            // Hotbar chiếm ~200 px đáy (khung 1080p) nên dòng nhắc đặt phía trên nó.
            float scale = Screen.height / 1080f, width = 380f * scale, height = 40f * scale;
            GUI.Box(new Rect((Screen.width - width) * 0.5f, Screen.height - 240f * scale - height, width, height), text, style);
        }

        // Mô tả: Lưu thông báo và thời điểm hết hiển thị (2.5 giây theo thời gian thực).
        private void ShowMessage(string text)
        {
            message = text;
            messageUntil = Time.unscaledTime + 2.5f;
        }
    }
}
