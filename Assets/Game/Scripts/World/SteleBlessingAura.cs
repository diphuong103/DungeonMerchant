using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.Core;
using DungeonMerchant.Player;
using UnityEngine;

namespace DungeonMerchant.World
{
    // [TÌM] hồi phục khi đứng gần bia | ân phước bia | quảng trường tưởng niệm hồi máu
    // [TIM] hoi phuc khi dung gan bia | an phuoc bia | quang truong tuong niem hoi mau
    // [BC-STATS] Đứng trong tầm một bia ở khu an toàn (Sảnh) -> mỗi giây hồi HP, năng lượng, thể lực và nhận một ít EXP.
    // Gắn tự động cùng SteleInteractionController. Không áp dụng cho các cổng dịch chuyển miền ở bản đồ ngoài trời
    // (tiêu đề có chữ "MIỀN") vì ở đó có quái. Có vòng sáng vàng dưới chân nhân vật khi đang được ban phước.
    [DisallowMultipleComponent]
    public sealed class SteleBlessingAura : MonoBehaviour
    {
        [SerializeField, Min(0.2f)] private float tickSeconds = 1f;
        [SerializeField, Range(0f, 1f)] private float healthPercentPerTick = 0.05f;
        [SerializeField, Range(0f, 1f)] private float manaPercentPerTick = 0.08f;
        [SerializeField, Range(0f, 1f)] private float staminaPercentPerTick = 0.12f;
        [SerializeField, Range(0f, 0.2f)] private float experiencePercentPerTick = 0.01f;

        private PlayerStats stats;
        private float nextTick;
        private bool blessed;
        private float lastAnnounced = -999f;
        private SpriteRenderer aura;
        private SpriteRenderer playerSprite;
        private static Sprite auraSprite;

        // Mô tả: Người chơi đang được ban phước (đứng gần bia hợp lệ).
        public bool IsBlessing => blessed;

        // Mô tả: Mỗi khung: kiểm tra có bia hợp lệ trong tầm không; khi vào vùng thì báo một lần,
        //   đủ chu kỳ thì hồi chỉ số + cộng EXP; cập nhật vòng sáng dưới chân.
        private void Update()
        {
            if (stats == null) stats = FindFirstObjectByType<PlayerStats>();
            bool near = stats != null && stats.CurrentHealth > 0 && IsNearBlessedStele();
            if (near && !blessed)
            {
                nextTick = Time.time + 0.25f;
                if (Time.time - lastAnnounced > 20f)
                {
                    lastAnnounced = Time.time;
                    GameNotifications.Raise("Ân phước của bia: đang hồi Máu, Năng lượng, Thể lực và nhận EXP.");
                }
            }
            blessed = near;
            if (blessed && Time.time >= nextTick)
            {
                nextTick = Time.time + tickSeconds;
                ApplyTick();
            }
            UpdateAura();
        }

        // Mô tả: Có bia hợp lệ (không phải cổng miền ngoài trời) nằm trong tầm người chơi không.
        private static bool IsNearBlessedStele()
        {
            var controller = SteleInteractionController.Instance;
            if (controller == null) return false;
            foreach (var stele in controller.NearbySteles)
            {
                if (stele == null) continue;
                string title = stele.InteractionTitle ?? string.Empty;
                if (title.ToUpperInvariant().Contains("MIỀN")) continue;
                return true;
            }
            return false;
        }

        // [TÌM] lượng hồi phục ở bia
        // [TIM] luong hoi phuc o bia
        // Mô tả: Một lần ban phước: +5% máu, +8% năng lượng, +12% thể lực tối đa và +1% EXP cần để lên cấp (nếu chưa tối đa cấp).
        private void ApplyTick()
        {
            stats.RestoreHealth(Mathf.Max(5, Mathf.RoundToInt(stats.MaxHealth * healthPercentPerTick)));
            if (stats.MaxMana > 0) stats.RestoreMana(Mathf.Max(3, Mathf.RoundToInt(stats.MaxMana * manaPercentPerTick)));
            stats.RestoreStamina(stats.EffectiveMaxStamina * staminaPercentPerTick);
            if (stats.Level < stats.MaxLevel && experiencePercentPerTick > 0f)
                stats.AddExperience(Mathf.Max(1, Mathf.RoundToInt(stats.ExperienceToNextLevel * experiencePercentPerTick)));
        }

        // Mô tả: Vòng sáng vàng nhấp nháy dưới chân nhân vật khi đang được ban phước, mờ dần khi rời đi.
        private void UpdateAura()
        {
            if (stats == null) return;
            if (aura == null)
            {
                if (!blessed) return;
                playerSprite = stats.GetComponentInChildren<SpriteRenderer>();
                var go = new GameObject("Blessing Aura");
                go.transform.SetParent(stats.transform, false);
                go.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                aura = go.AddComponent<SpriteRenderer>();
                aura.sprite = GetAuraSprite();
                aura.color = new Color(1f, 1f, 1f, 0f);
            }
            if (playerSprite != null)
            {
                aura.sortingLayerID = playerSprite.sortingLayerID;
                aura.sortingOrder = playerSprite.sortingOrder - 1;
            }
            float target = blessed ? 0.55f + 0.25f * Mathf.Sin(Time.time * 3f) : 0f;
            Color c = aura.color;
            c.a = Mathf.MoveTowards(c.a, target, Time.deltaTime * 2f);
            aura.color = c;
            float s = 1f + 0.06f * Mathf.Sin(Time.time * 3f);
            aura.transform.localScale = new Vector3(s, s, 1f);
            aura.enabled = c.a > 0.01f;
        }

        // Mô tả: Tạo (một lần) sprite vòng elip vàng 48x24 px kiểu pixel art cho vòng ân phước.
        private static Sprite GetAuraSprite()
        {
            if (auraSprite != null) return auraSprite;
            const int w = 48, h = 24;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            var gold = new Color(1f, 0.85f, 0.4f);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x + 0.5f - w * 0.5f) / (w * 0.5f), dy = (y + 0.5f - h * 0.5f) / (h * 0.5f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.82f) / 0.12f);
                float fill = d < 0.82f ? 0.18f * (1f - d) : 0f;
                float a = Mathf.Round(Mathf.Max(ring, fill) * 6f) / 6f;
                tex.SetPixel(x, y, new Color(gold.r, gold.g, gold.b, a));
            }
            tex.Apply();
            auraSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
            auraSprite.hideFlags = HideFlags.HideAndDontSave;
            return auraSprite;
        }
    }
}
