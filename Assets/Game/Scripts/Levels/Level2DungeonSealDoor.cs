using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.Core;
using DungeonMerchant.Player;
using UnityEngine;

namespace DungeonMerchant.Levels
{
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

        public void Configure(Collider2D blocker, Level2DungeonSpriteAnimation animation, Level2DungeonDirector owner)
        {
            blockingCollider = blocker;
            openingAnimation = animation;
            director = owner;
        }

        private void Start()
        {
            if (blockingCollider == null) blockingCollider = GetComponent<Collider2D>();
            if (openingAnimation != null) openingAnimation.Completed += FinishOpening;
        }

        private void OnDestroy()
        {
            if (openingAnimation != null) openingAnimation.Completed -= FinishOpening;
        }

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

        private void FinishOpening()
        {
            if (blockingCollider != null) blockingCollider.enabled = false;
        }

        private void OnGUI()
        {
            bool nearby = player != null && Vector2.Distance(player.position, transform.position) <= interactionRadius;
            if (!nearby && Time.unscaledTime > messageUntil) return;
            string text = nearby ? "F  DÙNG ẤN PHONG ẤN" : message;
            GUIStyle style = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            GUI.Box(new Rect((Screen.width - 340f) * 0.5f, Screen.height - 88f, 340f, 36f), text, style);
        }

        private void ShowMessage(string text)
        {
            message = text;
            messageUntil = Time.unscaledTime + 2.5f;
        }
    }
}
