// ============================================================================
//  FSForageable.cs  –  Điểm thu thập (bụi quả, nấm, hạt, tinh thể băng...)
//  Đặt NGOÀI thư mục Editor. Tool Build tự gắn lên các vật thể thuộc nhóm "Forage".
//
//  - Người chơi bước vào bán kính pickupRadius -> tự thu thập (autoCollect) hoặc
//    bạn gọi Harvest() từ hệ thống input của mình (không dùng UnityEngine.Input
//    để chạy được với cả Input System mới).
//  - Hiện chữ nổi "+5 Crimberry" như ảnh tham chiếu, rồi đổi sang sprite "đã hái"
//    (hoặc ẩn) và tự hồi lại sau respawnSeconds.
//  - Nối với kho đồ của bạn bằng sự kiện tĩnh FSForageable.Harvested hoặc UnityEvent.
// ============================================================================
using System;
using UnityEngine;
using UnityEngine.Events;

namespace FourSeasonsWorld
{
    public class FSForageable : MonoBehaviour
    {
        [Serializable] public class HarvestEvent : UnityEvent<string, int> { }

        public string itemId = "item";
        public int amount = 1;
        public float respawnSeconds = 90f;
        public Sprite depletedSprite;                 // null = ẩn khi đã hái
        public float pickupRadius = 1.0f;
        public bool autoCollect = true;
        public bool showPopup = true;
        public HarvestEvent onHarvested = new HarvestEvent();

        /// <summary>Bắn ra khi hái xong: nối vào kho đồ (itemId, amount).</summary>
        public static event Action<FSForageable> Harvested;

        static Transform playerT;
        SpriteRenderer sr;
        Sprite fullSprite;
        bool ready = true;
        float respawnAt;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            if (sr != null) fullSprite = sr.sprite;
        }

        static Transform FindPlayer()
        {
            if (playerT != null) return playerT;
            GameObject go = null;
            try { go = GameObject.FindWithTag("Player"); } catch { }
            if (go == null) go = GameObject.Find("Player");
            if (go != null) playerT = go.transform;
            return playerT;
        }

        public bool CanHarvest { get { return ready; } }

        public bool PlayerInRange()
        {
            var p = FindPlayer();
            if (p == null) return false;
            Vector2 d = (Vector2)p.position - (Vector2)transform.position;
            d.y *= 1.3f;
            return d.sqrMagnitude <= pickupRadius * pickupRadius;
        }

        void Update()
        {
            if (!ready)
            {
                if (Time.time >= respawnAt && !PlayerInRange()) Restore();
                return;
            }
            // chỉ kiểm tra mỗi vài frame cho nhẹ
            if (autoCollect && (Time.frameCount + GetInstanceID()) % 4 == 0 && PlayerInRange()) Harvest();
        }

        /// <summary>Gọi từ input của bạn nếu tắt autoCollect.</summary>
        public bool Harvest()
        {
            if (!ready || !PlayerInRange() || Time.timeScale <= 0f || Cainos.PixelArtTopDown_Basic.HubMenuHotkeys.WorldInputBlocked) return false;
            var player = FindPlayer();
            var inventory = player != null ? player.GetComponent<PlayerInventory>() : null;
            var health = player != null ? player.GetComponent<DungeonMerchant.Player.PlayerHealth>() : null;
            if (inventory == null || (health != null && health.IsDead)) return false;
            string resolvedId = ResolveItemId(itemId);
            if (!inventory.AddItem(resolvedId, amount)) return false;
            ready = false;
            DungeonMerchant.Core.AudioService.Cue("pickup");
            respawnAt = Time.time + respawnSeconds;
            if (sr != null)
            {
                if (depletedSprite != null) sr.sprite = depletedSprite; else sr.enabled = false;
            }
            if (showPopup) FSFloatingText.Spawn(transform.position + Vector3.up * 0.8f, "+" + amount + " " + inventory.Database.Get(resolvedId).ItemName, PopupColor(itemId), sr != null ? sr.sortingLayerID : 0);
            if (onHarvested != null) onHarvested.Invoke(itemId, amount);
            if (Harvested != null) Harvested(this);
            return true;
        }

        // Legacy world-generator names map to existing authored materials.
        // The notification events below are informational; inventory is committed here once.
        public static string ResolveItemId(string id)
        {
            switch (id)
            {
                case "crimberry": return "I107";
                case "red_mushroom": return "I109";
                case "swamp_mushroom": return "I108";
                case "forest_nuts": return "I101";
                case "ice_crystal": return "I102";
                default: return id;
            }
        }

        void Restore()
        {
            ready = true;
            if (sr != null) { sr.enabled = true; sr.sprite = fullSprite; }
        }

        static string Pretty(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            string s = id.Replace('_', ' ');
            return char.ToUpper(s[0]) + s.Substring(1);
        }

        static Color PopupColor(string id)
        {
            switch (id)
            {
                case "crimberry": return new Color(1f, 0.45f, 0.5f);
                case "red_mushroom": case "swamp_mushroom": return new Color(1f, 0.6f, 0.45f);
                case "forest_nuts": return new Color(0.95f, 0.8f, 0.45f);
                case "ice_crystal": return new Color(0.7f, 0.92f, 1f);
                default: return Color.white;
            }
        }
    }

    /// <summary>Chữ nổi bay lên rồi mờ dần (không cần Canvas).</summary>
    public class FSFloatingText : MonoBehaviour
    {
        TextMesh tm; float t; Vector3 start; Color baseColor;
        const float Life = 1.1f;

        public static void Spawn(Vector3 pos, string text, Color color, int sortingLayerId)
        {
            var go = new GameObject("FS Popup");
            go.transform.position = pos;
            var tm = go.AddComponent<TextMesh>();
#if UNITY_2022_2_OR_NEWER
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
            var font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
            tm.font = font; tm.text = text; tm.fontSize = 64; tm.characterSize = 0.07f;
            tm.anchor = TextAnchor.MiddleCenter; tm.color = color;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = font.material;
            mr.sortingLayerID = sortingLayerId; mr.sortingOrder = 100;
            var f = go.AddComponent<FSFloatingText>();
            f.tm = tm; f.start = pos; f.baseColor = color;
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = t / Life;
            transform.position = start + new Vector3(0f, k * 0.9f, 0f);
            var c = baseColor; c.a = 1f - Mathf.Clamp01((k - 0.5f) * 2f);
            tm.color = c;
            if (t >= Life) Destroy(gameObject);
        }
    }
}
