using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.Core;
using DungeonMerchant.Player;
using FourSeasonsWorld;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonMerchant.Levels
{
    /// <summary>One-use boss-preparation chest for the Level 2 V2 crypt.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-1000)]
    public sealed class Level2V2TreasureChest : MonoBehaviour
    {
        [SerializeField] private string chestId = "Level2V2/BossPreparationChest";
        [SerializeField] private Sprite openedSprite;
        [SerializeField, Min(0.5f)] private float interactionRadius = 3f;
        [SerializeField, Min(0)] private int healthPotions = 2;
        [SerializeField, Min(0)] private int manaPotions = 3;
        [SerializeField, Min(0)] private int goldReward = 40;
        [SerializeField, Min(0)] private int manaRestored = 60;
        [SerializeField, Tooltip("Item consumed to open the chest. Empty means unlocked.")] private string requiredItemId;
        private Transform player;
        private PlayerInventory inventory;
        private PlayerStats stats;
        private SpriteRenderer chestRenderer;
        private TextMeshPro prompt;
        private bool opened;

        // Mô tả: Gán hình rương đã mở và bán kính tương tác.
        public void Configure(Sprite openSprite, float radius = 3f)
        {
            openedSprite = openSprite;
            interactionRadius = Mathf.Max(0.5f, radius);
        }

        // Mô tả: Cấu hình đầy đủ rương: id duy nhất (để nhớ trong save), số bình máu, bình mana, vàng và lượng mana hồi khi mở.
        public void Configure(Sprite openSprite, string uniqueId, float radius, int healthPotionCount,
            int manaPotionCount, int gold, int manaRestore)
        {
            Configure(openSprite, radius);
            chestId = uniqueId;
            healthPotions = Mathf.Max(0, healthPotionCount);
            manaPotions = Mathf.Max(0, manaPotionCount);
            goldReward = Mathf.Max(0, gold);
            manaRestored = Mathf.Max(0, manaRestore);
        }

        // Mô tả: Kiểm tra save xem rương đã mở chưa (đã mở thì đổi sang hình mở); tạo dòng chữ nhắc phía trên rương, ẩn sẵn.
        private void Awake()
        {
            chestRenderer = GetComponent<SpriteRenderer>();
            opened = PlayerSaveAgent.HasCollectedLevel2Pickup(chestId);
            if (opened && openedSprite != null && chestRenderer != null) chestRenderer.sprite = openedSprite;

            var promptObject = new GameObject("Chest Interaction Prompt");
            promptObject.transform.SetParent(transform, false);
            promptObject.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            prompt = promptObject.AddComponent<TextMeshPro>();
            prompt.font = TMP_Settings.defaultFontAsset;
            prompt.fontSize = 2.6f;
            prompt.alignment = TextAlignmentOptions.Center;
            prompt.color = new Color(1f, 0.83f, 0.34f);
            prompt.outlineWidth = 0.2f;
            prompt.outlineColor = Color.black;
            prompt.gameObject.SetActive(false);
            var textRenderer = prompt.GetComponent<MeshRenderer>();
            if (textRenderer != null) textRenderer.sortingOrder = 100;
        }

        // Mô tả: Mỗi frame: tìm người chơi, hiện "F MỞ RƯƠNG" (hoặc "CẦN CHÌA KHÓA") khi đứng gần; bấm Tương tác thì gọi Open().
        private void Update()
        {
            if (opened || Time.timeScale <= 0f) { if (prompt != null) prompt.gameObject.SetActive(false); return; }
            if (player == null)
            {
                var candidate = GameObject.FindGameObjectWithTag("Player");
                if (candidate != null)
                {
                    player = candidate.transform;
                    inventory = candidate.GetComponent<PlayerInventory>();
                    stats = candidate.GetComponent<PlayerStats>();
                }
            }
            bool near = player != null && Vector2.Distance(player.position, transform.position) <= interactionRadius;
            if (prompt != null)
            {
                prompt.gameObject.SetActive(near);
                if (near) prompt.text = HasKey ? GameplayInput.InteractionLabel + " MỞ RƯƠNG" : "CẦN CHÌA KHÓA ĐỂ MỞ";
            }
            if (!near || DungeonMerchant.Core.WorldInputGate.Blocked) return;
            // Only the rebindable Interact action opens the chest (the old hard-coded E key clashed with Skill 2).
            if (GameplayInput.InteractionPressed)
                Open();
        }

        // Mô tả: Rương không cần chìa (requiredItemId rỗng) hoặc túi có chìa khóa thì mở được.
        private bool HasKey => string.IsNullOrEmpty(requiredItemId) || (inventory != null && inventory.CountOf(requiredItemId) > 0);

        // [TÌM] mở rương màn 2
        // [TIM] mo ruong man 2
        // Mô tả: Mở rương màn 2: nới túi thêm 2 ô, thêm bình máu (I127) và bình mana (I130); không thêm được thì hủy.
        //   Trừ chìa khóa (nếu có), cộng vàng, hồi mana, đổi hình rương, ghi vào save để không mở lại được,
        //   phát âm thanh, hiện gợi ý lần đầu và chữ phần thưởng bay lên.
        private void Open()
        {
            if (inventory == null || !HasKey) return;
            inventory.Initialize();
            // Reserve two slots first so the guaranteed boss supplies cannot be lost to a full bag.
            inventory.EnsureCapacity(inventory.UsedItemSlots + 2);
            bool healthPotionAdded = healthPotions == 0 || inventory.AddItem("I127", healthPotions);
            bool manaPotionAdded = manaPotions == 0 || inventory.AddItem("I130", manaPotions);
            if (!healthPotionAdded || !manaPotionAdded) return;
            if (!string.IsNullOrEmpty(requiredItemId)) inventory.RemoveItem(requiredItemId, 1);

            if (goldReward > 0) inventory.AddGold(goldReward);
            if (stats != null && manaRestored > 0) stats.RestoreMana(manaRestored);
            opened = true;
            if (openedSprite != null && chestRenderer != null) chestRenderer.sprite = openedSprite;
            if (prompt != null) prompt.gameObject.SetActive(false);
            PlayerSaveAgent.RecordLevel2Pickup(chestId);
            DungeonMerchant.Core.AudioService.Cue("pickup");
            DungeonMerchant.UI.FirstTimeHints.Show("chest");
            FSFloatingText.Spawn(transform.position + Vector3.up * 1.2f,
                $"RƯƠNG MỞ: +{healthPotions} BÌNH MÁU • +{manaPotions} BÌNH MANA • +{goldReward} VÀNG" +
                (manaRestored > 0 ? $" • HỒI {manaRestored} MANA" : ""),
                new Color(1f, 0.84f, 0.35f), chestRenderer != null ? chestRenderer.sortingLayerID : 0);
            Debug.Log($"Rương {chestId}: +{healthPotions} bình máu, +{manaPotions} bình mana, +{goldReward} vàng, hồi {manaRestored} mana.", this);
        }
    }
}
