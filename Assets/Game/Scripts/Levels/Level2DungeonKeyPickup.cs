using DungeonMerchant.Player;
using UnityEngine;

namespace DungeonMerchant.Levels
{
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

        public void Configure(Level2DungeonDirector owner, string stablePickupId)
        {
            director = owner;
            pickupId = stablePickupId;
        }

        private void Awake() => basePosition = transform.position;

        private void Start()
        {
            if (PlayerSaveAgent.HasCollectedLevel2Pickup(pickupId)) Destroy(gameObject);
        }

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
            if (director != null) director.NotifySealKeyCollected();
            Destroy(gameObject);
        }
    }
}
