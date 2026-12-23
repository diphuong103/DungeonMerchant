using DungeonMerchant.Core;
using DungeonMerchant.Player;
using FourSeasonsWorld;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using Cainos.PixelArtTopDown_Basic;

namespace DungeonMerchant.Levels
{
    // [TÌM] bàn thờ hồi máu màn 2
    // [TIM] ban tho hoi mau man 2
    /// <summary>Reusable rest point for the west crypt branch.</summary>
    [DisallowMultipleComponent]
    public sealed class Level2V2HealingAltar : MonoBehaviour
    {
        [SerializeField, Min(0.5f)] private float interactionRadius = 2.4f;
        [Header("Restored per use: a share of the maximum (enemy damage scales by level), never below the flat minimum")]
        [SerializeField, Range(0.05f, 1f)] private float healthFraction = 0.35f;
        [SerializeField, Range(0.05f, 1f)] private float manaFraction = 0.35f;
        [SerializeField, Min(1), FormerlySerializedAs("healthRestored")] private int minimumHealth = 55;
        [SerializeField, Min(1), FormerlySerializedAs("manaRestored")] private int minimumMana = 35;
        [SerializeField, Min(1f)] private float cooldownSeconds = 45f;

        private Transform player;
        private PlayerStats stats;
        private TextMeshPro prompt;
        private float readyAt;

        // Mô tả: Tạo dòng chữ nhắc (TextMeshPro) phía trên tế đàn, ẩn sẵn cho tới khi người chơi đến gần.
        private void Awake()
        {
            var promptObject = new GameObject("Healing Altar Prompt");
            promptObject.transform.SetParent(transform, false);
            promptObject.transform.localPosition = Vector3.up * 1.15f;
            prompt = promptObject.AddComponent<TextMeshPro>();
            prompt.font = TMP_Settings.defaultFontAsset;
            prompt.fontSize = 2.2f;
            prompt.alignment = TextAlignmentOptions.Center;
            prompt.color = new Color(0.58f, 0.88f, 1f, 1f);
            prompt.outlineWidth = 0.2f;
            prompt.outlineColor = Color.black;
            prompt.gameObject.SetActive(false);
            var renderer = prompt.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sortingOrder = 100;
        }

        // Mô tả: Mỗi frame: tìm người chơi, hiện chữ nhắc khi đứng gần (đếm ngược nếu đang hồi).
        //   Khi bấm phím Tương tác (và không có UI chặn): nếu máu/mana đã đầy thì báo;
        //   ngược lại hồi 35% máu và mana tối đa (tối thiểu 55 máu / 35 mana), đặt thời gian hồi 45 giây, phát âm thanh và chữ "HỒI PHỤC".
        private void Update()
        {
            if (Time.timeScale <= 0f) { if (prompt != null) prompt.gameObject.SetActive(false); return; }
            if (player == null)
            {
                var candidate = GameObject.FindGameObjectWithTag("Player");
                if (candidate != null)
                {
                    player = candidate.transform;
                    stats = candidate.GetComponent<PlayerStats>();
                }
            }

            bool near = player != null && Vector2.Distance(player.position, transform.position) <= interactionRadius;
            if (prompt != null)
            {
                prompt.gameObject.SetActive(near);
                if (near)
                    prompt.text = Time.time < readyAt
                        ? $"ĐÀN HỒI PHỤC · {Mathf.CeilToInt(readyAt - Time.time)}s"
                        : GameplayInput.InteractionLabel + " NGHỈ TẠI TẾ ĐÀN";
            }
            if (!near || Time.time < readyAt || DungeonMerchant.Core.WorldInputGate.Blocked || !GameplayInput.InteractionPressed) return;
            if (stats == null || stats.CurrentHealth >= stats.MaxHealth && stats.CurrentMana >= stats.MaxMana)
            {
                CryptLevelController.Instance?.Notify("Sinh lực và mana đã đầy.", 1.5f);
                return;
            }

            int healthRestored = Mathf.Max(minimumHealth, Mathf.CeilToInt(stats.MaxHealth * healthFraction));
            int manaRestored = Mathf.Max(minimumMana, Mathf.CeilToInt(stats.MaxMana * manaFraction));
            stats.RestoreHealth(healthRestored);
            stats.RestoreMana(manaRestored);
            readyAt = Time.time + cooldownSeconds;
            DungeonMerchant.Core.AudioService.Cue("service");
            DungeonMerchant.UI.FirstTimeHints.Show("altar");
            var spriteRenderer = GetComponent<SpriteRenderer>();
            FSFloatingText.Spawn(transform.position + Vector3.up * 1.35f,
                $"HỒI PHỤC +{healthRestored} MÁU · +{manaRestored} MANA",
                new Color(0.58f, 0.88f, 1f, 1f), spriteRenderer != null ? spriteRenderer.sortingLayerID : 0);
        }
    }
}
