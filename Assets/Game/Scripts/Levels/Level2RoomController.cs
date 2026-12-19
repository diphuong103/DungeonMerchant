using UnityEngine;

namespace DungeonMerchant.Levels
{
    /// <summary>Turns on a room encounter the first time the player enters its trigger.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class Level2RoomController : MonoBehaviour
    {
        [SerializeField] private string roomId;
        [SerializeField] private GameObject[] encounterActors = System.Array.Empty<GameObject>();
        private bool activated;

        public string RoomId => roomId;

        public void Configure(string id, GameObject[] actors)
        {
            roomId = id;
            encounterActors = actors ?? System.Array.Empty<GameObject>();
        }

        private void Awake()
        {
            Collider2D trigger = GetComponent<Collider2D>();
            trigger.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (activated || !other.CompareTag("Player")) return;
            activated = true;
            foreach (GameObject actor in encounterActors)
                if (actor != null) actor.SetActive(true);
        }
    }
}
