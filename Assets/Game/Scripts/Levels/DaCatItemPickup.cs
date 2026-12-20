using DungeonMerchant.Player;
using FourSeasonsWorld;
using UnityEngine;

namespace DungeonMerchant.Levels
{
    /// <summary>One-time, auto-collected item drop for the DaCat forest sample map.</summary>
    [DisallowMultipleComponent]
    public sealed class DaCatItemPickup : MonoBehaviour
    {
        [SerializeField] private string itemId;
        [SerializeField] private string pickupId;
        [SerializeField, Min(1)] private int quantity = 1;
        [SerializeField, Min(0.2f)] private float pickupRadius = 0.9f;

        private Transform player;
        private float nextFullBagMessage;
        private Vector3 basePosition;
        private bool collected;

        public void Configure(string id, int amount, float radius = 0.9f)
        {
            itemId = id;
            quantity = Mathf.Max(1, amount);
            pickupRadius = Mathf.Max(0.2f, radius);
        }

        private void Awake()
        {
            basePosition = transform.position;
            if (string.IsNullOrWhiteSpace(pickupId))
                pickupId = gameObject.scene.name + "/" + gameObject.name;
        }

        private void Start()
        {
            if (PlayerSaveAgent.HasCollectedLevel2Pickup(pickupId))
            {
                collected = true;
                Destroy(gameObject);
            }
        }

        private void Update()
        {
            if (collected || Time.timeScale <= 0f) return;
            transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * 2.4f + GetInstanceID() * 0.01f) * 0.035f);

            if (player == null)
            {
                GameObject candidate = GameObject.FindGameObjectWithTag("Player");
                if (candidate != null) player = candidate.transform;
            }
            if (player == null || Vector2.Distance(player.position, transform.position) > pickupRadius) return;

            PlayerHealth health = player.GetComponent<PlayerHealth>();
            PlayerInventory inventory = player.GetComponent<PlayerInventory>();
            if (inventory == null || (health != null && health.IsDead)) return;

            bool added = itemId == PlayerInventory.GoldItemId
                ? inventory.AddGold(quantity)
                : inventory.AddItem(itemId, quantity);
            if (!added)
            {
                if (Time.time >= nextFullBagMessage)
                {
                    nextFullBagMessage = Time.time + 2f;
                    ShowPopup("Túi đồ đầy", new Color(1f, 0.84f, 0.35f));
                }
                return;
            }

            string itemName = inventory.Database != null && inventory.Database.TryGet(itemId, out ItemData item)
                ? item.ItemName : itemId;
            ShowPopup("+" + quantity + " " + itemName, itemId == PlayerInventory.GoldItemId
                ? new Color(1f, 0.82f, 0.32f) : new Color(0.72f, 1f, 0.82f));
            PlayerSaveAgent.RecordLevel2Pickup(pickupId);
            DungeonMerchant.Core.AudioService.Cue("pickup");
            collected = true;
            Destroy(gameObject);
        }

        private void ShowPopup(string message, Color color)
        {
            SpriteRenderer view = GetComponent<SpriteRenderer>();
            int sortingLayer = view != null ? view.sortingLayerID : 0;
            FSFloatingText.Spawn(transform.position + Vector3.up * 0.35f, message, color, sortingLayer);
        }
    }
}
