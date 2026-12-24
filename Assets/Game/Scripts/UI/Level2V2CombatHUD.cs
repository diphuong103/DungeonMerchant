using System.Collections;
using System.Collections.Generic;
using DungeonMerchant.Enemies;
using DungeonMerchant.Player;
using Cainos.PixelArtTopDown_Basic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Tilemaps;

namespace DungeonMerchant.UI
{
    /// <summary>Level 2 combat HUD: live HP/MP, equipped skill slots, and consumable quick slots.</summary>
    [DisallowMultipleComponent]
    public sealed class Level2V2CombatHUD : MonoBehaviour
    {
        [SerializeField] private Sprite panelFrame;
        [SerializeField] private Sprite skillFrame;
        [SerializeField] private Sprite itemFrame;
        [SerializeField] private Sprite portrait;
        [SerializeField] private Sprite portraitFrame;
        [SerializeField] private Sprite namePlate;
        [SerializeField] private Sprite barFrame;
        [SerializeField] private Sprite hpBarSprite;
        [SerializeField] private Sprite mpBarSprite;
        [SerializeField] private Sprite hotbarFrame;
        [SerializeField] private Sprite minimapFrame;
        [SerializeField] private Sprite minimapMask;
        [SerializeField] private Sprite playerMapIcon;
        [Tooltip("Round explorable minimap (HubRefresh/MapHUD art). When its frame is set it replaces the legacy full-map panel.")]
        [SerializeField] private DungeonMinimap.Art minimapArt;
        [SerializeField, Min(120f)] private float minimapDiameter = 230f;
        private DungeonMinimap dungeonMinimap;
        private PlayerHealth health;
        private PlayerStats stats;
        private PlayerInventory inventory;
        private PlayerConsumableUse consumables;
        private PlayerSpellbook spellbook;
        private PlayerSkillCaster caster;
        private TopDownCharacterController controller;
        [Header("Canvas objects, saved in the scene. Missing ones are rebuilt at startup.")]
        [SerializeField] private TMP_Text identityText;
        [SerializeField] private TMP_Text hpText, mpText, currencyText;
        [SerializeField] private Image hpFill, mpFill;
        // Stamina and EXP bars match the Hub/Crypt HUD; they are added at runtime to the authored panel.
        private Image staminaFill, expFill;
        private TMP_Text staminaText, expText;
        private int shownStamina = -1, shownMaxStamina = -1, shownExp = -1, shownExpNeed = -1;
        private static Sprite whiteBarSprite;
        [SerializeField] private Button[] slotButtons = new Button[6];
        [SerializeField] private Image[] slotIcons = new Image[6];
        [SerializeField] private TMP_Text[] slotCounts = new TMP_Text[6];
        [SerializeField] private TMP_Text[] slotNames = new TMP_Text[6];
        [SerializeField] private TMP_Text[] slotKeys = new TMP_Text[6];
        [SerializeField] private RawImage minimapImage;
        [SerializeField] private Image minimapPlayer;
        private readonly List<EnemyBrain> minimapEnemies = new List<EnemyBrain>();
        private readonly List<RectTransform> minimapEnemyMarkers = new List<RectTransform>();
        private static Sprite enemyDotSprite;
        private float nextEnemyRefreshAt;
        private Texture2D minimapTexture;
        private Tilemap mapGround;
        private BoundsInt mapCells;
        private TMP_Text potionStatus;
        private float statusUntil;
        private System.Action<int> levelChangedHandler;
        private bool usesSharedPlayerHud;

        private static readonly Color Gold = new Color(1f, 0.76f, 0.25f, 1f);
        private static readonly Color PanelColor = new Color(0.045f, 0.035f, 0.075f, 0.94f);

        private void Awake()
        {
            ResolvePlayer();
            if (hpFill == null) Build();
            EnsureProgressBars();
            if (minimapPlayer != null) minimapPlayer.rectTransform.sizeDelta = new Vector2(24f, 24f);
            for (int i = 0; i < slotButtons.Length; i++)
            {
                int index = i;
                if (slotButtons[i] != null) slotButtons[i].onClick.AddListener(() => ActivateSlot(index));
            }
            if (minimapArt.frame != null) BuildDungeonMinimap();
            else BuildMinimapTexture();
            RefreshIcons();
        }

        // [TÌM] đồng bộ HUD hầm ngục với Hub | [TIM] dong bo hud ham nguc voi hub
        // Mô tả: Nếu canvas overlay có khung "HUD - Player" dùng chung (như Hub và Màn 1) thì ẩn khung
        //   "Player Status" riêng và dòng chữ phím tắt cứng; hàng nút TÚI ĐỒ / TẠM DỪNG thay thế dòng chữ đó.
        private void Start()
        {
            DungeonHudSync shared = DungeonHudSync.Instance;
            if (shared == null || !shared.HasPlayerHud) return;
            usesSharedPlayerHud = true;
            foreach (string legacy in new[] { "Player Status", "Menu Keys" })
            {
                Transform target = transform.Find(legacy);
                if (target != null) target.gameObject.SetActive(false);
            }
            RefreshCurrency();
        }

        private void OnEnable()
        {
            DungeonMerchant.Core.GameInputService.BindingsChanged += RefreshKeyLabels;
            RefreshKeyLabels();
            StartCoroutine(BindAfterPlayerInitializes());
        }

        private void OnDisable()
        {
            DungeonMerchant.Core.GameInputService.BindingsChanged -= RefreshKeyLabels;
            if (spellbook != null) spellbook.Changed -= RefreshIcons;
            if (health != null) health.HealthChanged -= RefreshHealth;
            if (stats != null)
            {
                stats.ManaChanged -= RefreshMana;
                if (levelChangedHandler != null) stats.LevelChanged -= levelChangedHandler;
                stats.Changed -= RefreshIdentity;
            }
            if (inventory != null) inventory.Changed -= RefreshInventory;
        }

        private IEnumerator BindAfterPlayerInitializes()
        {
            // PlayerHealth and the inventory are initialized from Player.Awake.
            for (int i = 0; i < 120 && (health == null || stats == null || inventory == null || consumables == null); i++)
            {
                ResolvePlayer();
                if (health == null || stats == null || inventory == null || consumables == null) yield return null;
            }
            if (health != null)
            {
                health.HealthChanged -= RefreshHealth;
                health.HealthChanged += RefreshHealth;
                RefreshHealth(health.CurrentHealth, health.MaxHealth);
            }
            if (stats != null)
            {
                stats.ManaChanged -= RefreshMana;
                stats.ManaChanged += RefreshMana;
                if (levelChangedHandler == null) levelChangedHandler = _ => RefreshIdentity();
                stats.LevelChanged -= levelChangedHandler;
                stats.LevelChanged += levelChangedHandler;
                stats.Changed -= RefreshIdentity;
                stats.Changed += RefreshIdentity;
                RefreshMana(stats.CurrentMana, stats.MaxMana);
                RefreshIdentity();
            }
            if (inventory != null)
            {
                inventory.Changed -= RefreshInventory;
                inventory.Changed += RefreshInventory;
                RefreshInventory();
            }
        }

        private void ResolvePlayer()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) return;
            health = player.GetComponent<PlayerHealth>();
            stats = player.GetComponent<PlayerStats>();
            inventory = player.GetComponent<PlayerInventory>();
            consumables = player.GetComponent<PlayerConsumableUse>();
            spellbook = player.GetComponent<PlayerSpellbook>();
            caster = player.GetComponent<PlayerSkillCaster>();
            controller = player.GetComponent<TopDownCharacterController>();

            if (inventory != null) inventory.Initialize();
            if (spellbook != null)
            {
                spellbook.Initialize();
                spellbook.Changed -= RefreshIcons;
                spellbook.Changed += RefreshIcons;
                // Older saves may only contain fireball. Fill empty slots from the learned starter set,
                // while preserving every spell the player has already assigned.
                for (int i = 0; i < PlayerSpellbook.DefaultSlotIds.Length && i < SpellCatalog.SkillBarSlotCount; i++)
                {
                    string defaultId = PlayerSpellbook.DefaultSlotIds[i];
                    if (string.IsNullOrEmpty(spellbook.GetEquippedSpellId(i)) &&
                        spellbook.FindEquippedSlot(defaultId) < 0 && spellbook.IsLearned(defaultId))
                        spellbook.EquipSpell(i, defaultId);
                }
            }
        }

        [ContextMenu("Create Editable HUD")]
        private void Build()
        {
            RectTransform root = transform as RectTransform;
            if (root == null) return;
            BuildPlayerPanel(root);
            CreateText("Menu Keys", "B: Túi đồ  •  Tab: Nhân vật  •  P: Tạm dừng", root,
                new Vector2(16f, -138f), new Vector2(420f, 22f), 14f, Gold, TextAlignmentOptions.Left);
            BuildBossFreeMapPanel(root);
            BuildHotbar(root);
        }

        private void BuildPlayerPanel(RectTransform root)
        {
            RectTransform panel = CreatePanel("Player Status", root, Vector2.zero, Vector2.zero,
                Vector2.zero, new Vector2(392f, 122f), panelFrame);
            SetTopLeft(panel, root, new Vector2(10f, -10f));
            AddImage("Hero Portrait", panel, portrait, new Vector2(12f, -10f), new Vector2(82f, 82f), true);
            AddImage("Hero Portrait Frame", panel, portraitFrame, new Vector2(8f, -7f), new Vector2(90f, 90f), true);
            RectTransform plaque = CreatePanel("Hero Name Plate", panel, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(102f, -8f), new Vector2(278f, 24f), namePlate);
            identityText = CreateText("Player Title", "CHIẾN BINH HẦM NGỤC     LV.1", plaque,
                new Vector2(24f, -1f), new Vector2(240f, 22f), 13f, Gold, TextAlignmentOptions.Left);
            hpFill = CreateArtBar("HP", panel, new Vector2(104f, -39f), new Vector2(270f, 18f), hpBarSprite, out hpText);
            mpFill = CreateArtBar("MP", panel, new Vector2(104f, -63f), new Vector2(270f, 16f), mpBarSprite, out mpText);
            currencyText = CreateText("Currency", "VÀNG: 0    CHÌA KHÓA: 0", panel,
                new Vector2(106f, -87f), new Vector2(270f, 18f), 12f, Gold, TextAlignmentOptions.Left);
        }

        private void BuildBossFreeMapPanel(RectTransform root)
        {
            RectTransform frame = CreatePanel("Minimap Frame", root, Vector2.zero, Vector2.zero,
                Vector2.zero, new Vector2(190f, 150f), minimapFrame);
            SetTopRight(frame, root, new Vector2(-12f, -10f));
            RectTransform map = CreatePanel("Minimap Mask", frame, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, minimapMask);
            map.offsetMin = new Vector2(12f, 12f); map.offsetMax = new Vector2(-12f, -12f);
            var mask = map.gameObject.AddComponent<Mask>(); mask.showMaskGraphic = false;
            var rawObject = new GameObject("Dungeon Map Image", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            var rawRect = (RectTransform)rawObject.transform; rawRect.SetParent(map, false); rawRect.anchorMin = Vector2.zero; rawRect.anchorMax = Vector2.one; rawRect.offsetMin = rawRect.offsetMax = Vector2.zero;
            minimapImage = rawObject.GetComponent<RawImage>(); minimapImage.raycastTarget = false;
            var marker = new GameObject("Player Map Marker", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var markerRect = (RectTransform)marker.transform; markerRect.SetParent(map, false); markerRect.sizeDelta = new Vector2(24f, 24f);
            minimapPlayer = marker.GetComponent<Image>(); minimapPlayer.sprite = playerMapIcon; minimapPlayer.raycastTarget = false;
        }

        private void BuildHotbar(RectTransform root)
        {
            RectTransform bar = CreatePanel("Action Bar", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 10f), new Vector2(492f, 100f), hotbarFrame);
            string[] labels = { "HỎA CẦU", "BĂNG", "KHIÊN", "SÓNG XUNG KÍCH", "BÌNH MÁU", "BÌNH MANA" };
            for (int i = 0; i < 6; i++)
            {
                RectTransform slot = CreatePanel("Action Slot " + (i + 1), bar,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(12f + 78f * i, 0f), new Vector2(66f, 72f),
                    i < 4 ? skillFrame : itemFrame);
                string key = i < SpellCatalog.SkillBarSlotCount
                    ? DungeonMerchant.Core.GameInputService.Label("Gameplay/Skill" + (i + 1))
                    : DungeonMerchant.Core.GameInputService.Label("Gameplay/QuickItem" + (i - SpellCatalog.SkillBarSlotCount + 1));
                slotKeys[i] = CreateText("Key " + key, key, slot, new Vector2(5f, -3f),
                    new Vector2(55f, 17f), 11f, Gold, TextAlignmentOptions.Left);
                GameObject iconObject = new GameObject("Action Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var iconRect = (RectTransform)iconObject.transform;
                iconRect.SetParent(slot, false);
                iconRect.anchorMin = new Vector2(0.5f, 0.5f);
                iconRect.anchorMax = new Vector2(0.5f, 0.5f);
                iconRect.pivot = new Vector2(0.5f, 0.5f);
                iconRect.anchoredPosition = new Vector2(0f, -2f);
                iconRect.sizeDelta = new Vector2(38f, 38f);
                slotIcons[i] = iconObject.GetComponent<Image>();
                slotIcons[i].preserveAspect = true;
                slotIcons[i].raycastTarget = false;
                slotNames[i] = CreateText("Action Name", labels[i], slot, new Vector2(2f, -54f),
                    new Vector2(62f, 14f), 8f, new Color(0.93f, 0.87f, 0.74f, 1f), TextAlignmentOptions.Center);
                slotCounts[i] = CreateText("Quantity", "", slot, Vector2.zero,
                    new Vector2(18f, 16f), 10f, Color.white, TextAlignmentOptions.Right);
                slotCounts[i].rectTransform.anchorMin = new Vector2(1f, 0f);
                slotCounts[i].rectTransform.anchorMax = new Vector2(1f, 0f);
                slotCounts[i].rectTransform.pivot = new Vector2(1f, 0f);
                slotCounts[i].rectTransform.anchoredPosition = new Vector2(-3f, 2f);

                Button button = slot.gameObject.AddComponent<Button>();
                button.targetGraphic = slot.GetComponent<Image>();
                slotButtons[i] = button;
            }
        }

        private void Update()
        {
            if (health == null || stats == null || inventory == null || consumables == null) ResolvePlayer();
            // When the shared Hub hotbar (PlayerSkillBarUI / ConsumableQuickBarUI) replaces this Action Bar,
            // those components own the skill and quick-item keys; handling them here too would fire twice.
            bool ownsHotbar = slotButtons.Length > 0 && slotButtons[0] != null && slotButtons[0].gameObject.activeInHierarchy;
            if (ownsHotbar)
            {
                for (int i = 0; i < SpellCatalog.SkillBarSlotCount; i++)
                    if (DungeonMerchant.Core.GameInputService.Pressed("Skill" + (i + 1))) ActivateSkill(i);
                if (DungeonMerchant.Core.GameInputService.Pressed("QuickItem1")) UsePotion(0);
                if (DungeonMerchant.Core.GameInputService.Pressed("QuickItem2")) UsePotion(1);
            }
            RefreshProgressBars();
            if (dungeonMinimap != null) UpdateDungeonMinimapObjective();
            else UpdateMinimapMarker();
            if (potionStatus != null && statusUntil > 0f && Time.unscaledTime >= statusUntil)
            {
                potionStatus.text = "";
                statusUntil = 0f;
            }
        }

        private void ActivateSlot(int index)
        {
            ResolvePlayer();
            switch (index)
            {
                case 0: case 1: case 2: case 3: ActivateSkill(index); break;
                case 4: UsePotion(0); break;
                case 5: UsePotion(1); break;
            }
        }

        private void ActivateSkill(int slot)
        {
            ResolvePlayer();
            if (caster != null && caster.TryCastSkill(slot)) return;
            string reason = caster != null ? caster.GetSkillBlockReason(slot) : "Không tìm thấy bộ điều khiển kỹ năng.";
            if (!string.IsNullOrEmpty(reason))
                DungeonMerchant.Levels.CryptLevelController.Instance?.Notify(reason, 1.5f);
        }

        private void RefreshKeyLabels()
        {
            for (int i = 0; i < slotKeys.Length; i++)
            {
                if (slotKeys[i] == null) continue;
                string label = i < SpellCatalog.SkillBarSlotCount
                    ? DungeonMerchant.Core.GameInputService.Label("Gameplay/Skill" + (i + 1))
                    : DungeonMerchant.Core.GameInputService.Label("Gameplay/QuickItem" + (i - SpellCatalog.SkillBarSlotCount + 1));
                slotKeys[i].text = label;
            }
        }

        private void UsePotion(int slot)
        {
            if (inventory == null || consumables == null) return;
            string itemId = slot == 0 ? "I127" : "I130";
            if (consumables.UseItem(itemId)) RefreshInventory();
        }

        private void RefreshHealth(int current, int maximum)
        {
            if (hpText != null) hpText.text = $"{current} / {maximum}";
            if (hpFill != null) hpFill.fillAmount = maximum > 0 ? Mathf.Clamp01((float)current / maximum) : 0f;
        }

        private void RefreshMana(int current, int maximum)
        {
            if (mpText != null) mpText.text = $"{current} / {maximum}";
            if (mpFill != null) mpFill.fillAmount = maximum > 0 ? Mathf.Clamp01((float)current / maximum) : 0f;
        }

        private void EnsureProgressBars()
        {
            if (expFill != null || hpFill == null) return;
            RectTransform hpFrame = hpFill.transform.parent as RectTransform;
            RectTransform panel = hpFrame != null ? hpFrame.parent as RectTransform : null;
            if (panel == null) return;
            if (whiteBarSprite == null)
                whiteBarSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 100f);
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, Mathf.Max(panel.sizeDelta.y, 150f));
            staminaFill = CreateArtBar("Stamina", panel, new Vector2(104f, -83f), new Vector2(270f, 13f), whiteBarSprite, out staminaText);
            staminaFill.color = new Color(0.45f, 0.86f, 0.38f, 1f);
            staminaText.fontSize = 9f;
            expFill = CreateArtBar("EXP", panel, new Vector2(104f, -100f), new Vector2(270f, 13f), whiteBarSprite, out expText);
            expFill.color = new Color(0.98f, 0.78f, 0.25f, 1f);
            expText.fontSize = 9f;
            if (currencyText != null)
                currencyText.rectTransform.anchoredPosition = new Vector2(currencyText.rectTransform.anchoredPosition.x, -120f);
            // The key hint sits under the panel; push it below the taller panel.
            Transform hint = transform.Find("Menu Keys");
            if (hint is RectTransform hintRect)
                hintRect.anchoredPosition = new Vector2(hintRect.anchoredPosition.x, Mathf.Min(hintRect.anchoredPosition.y, -166f));
        }

        private void RefreshProgressBars()
        {
            if (stats == null || expFill == null) return;
            int stamina = Mathf.RoundToInt(stats.CurrentStamina);
            int maxStamina = Mathf.RoundToInt(stats.EffectiveMaxStamina);
            if (stamina != shownStamina || maxStamina != shownMaxStamina)
            {
                shownStamina = stamina; shownMaxStamina = maxStamina;
                staminaFill.fillAmount = maxStamina > 0 ? Mathf.Clamp01((float)stamina / maxStamina) : 0f;
                staminaText.text = $"THỂ LỰC  {stamina} / {maxStamina}";
            }
            int exp = Mathf.Max(0, stats.ExperienceInLevel);
            int need = Mathf.Max(0, stats.ExperienceToNextLevel);
            if (exp != shownExp || need != shownExpNeed)
            {
                shownExp = exp; shownExpNeed = need;
                expFill.fillAmount = need > 0 ? Mathf.Clamp01((float)exp / need) : 1f;
                expText.text = need > 0 ? $"EXP  {exp} / {need}" : "EXP  TỐI ĐA";
            }
        }

        private void RefreshIdentity()
        {
            if (identityText != null && stats != null)
                identityText.text = $"CHIẾN BINH HẦM NGỤC     LV.{stats.Level}";
            RefreshCurrency();
        }

        private void RefreshInventory()
        {
            RefreshIcons();
            RefreshCurrency();
        }

        // Mô tả: Cập nhật vàng + chìa khóa. Khi dùng khung HUD chung (vàng đã hiện ở huy hiệu ảnh đại diện),
        //   chỉ hiện số chìa khóa ở dòng thông tin dưới hàng nút điều hướng.
        private void RefreshCurrency()
        {
            if (inventory == null) return;
            int keys = inventory.CountOf("I054");
            if (usesSharedPlayerHud && DungeonHudSync.Instance != null)
                DungeonHudSync.Instance.SetInfo($"CHÌA KHÓA: {keys}");
            else if (currencyText != null)
                currencyText.text = $"VÀNG: {inventory.Gold}    CHÌA KHÓA: {keys}";
        }

        private void RefreshIcons()
        {
            for (int i = 0; i < SpellCatalog.SkillBarSlotCount; i++)
            {
                SpellDefinition def = spellbook != null ? spellbook.GetEquippedSpell(i) : null;
                if (slotIcons[i] != null) slotIcons[i].sprite = def != null ? SpellCatalog.GetIcon(def.id) : null;
                if (slotNames[i] != null) slotNames[i].text = def != null ? def.shortName : "TRỐNG";
                if (slotCounts[i] != null) slotCounts[i].text = "";
            }
            for (int i = 0; i < 2; i++)
            {
                string id = i == 0 ? "I127" : "I130";
                ItemData item = inventory != null && inventory.Database != null && inventory.Database.TryGet(id, out ItemData found) ? found : null;
                int amount = inventory != null ? inventory.CountOf(id) : 0;
                if (slotIcons[i + 4] != null) slotIcons[i + 4].sprite = item != null ? item.Icon : null;
                if (slotCounts[i + 4] != null) slotCounts[i + 4].text = amount > 0 ? amount.ToString() : "";
            }
        }

        private Image CreateArtBar(string name, RectTransform parent, Vector2 offset, Vector2 size, Sprite fillSprite, out TMP_Text value)
        {
            RectTransform back = CreatePanel(name + " Frame", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), offset, size, barFrame);
            RectTransform fillRect = CreatePanel(name + " Fill", back, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, null);
            fillRect.offsetMin = new Vector2(4f, 3f); fillRect.offsetMax = new Vector2(-4f, -3f);
            Image fill = fillRect.GetComponent<Image>(); fill.sprite = fillSprite; fill.color = Color.white;
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            value = CreateText(name + " Value", "", back, Vector2.zero, size, 11f, Color.white, TextAlignmentOptions.Center);
            value.rectTransform.anchorMin = Vector2.zero; value.rectTransform.anchorMax = Vector2.one;
            value.rectTransform.offsetMin = Vector2.zero; value.rectTransform.offsetMax = Vector2.zero;
            value.rectTransform.sizeDelta = Vector2.zero;
            value.textWrappingMode = TextWrappingModes.NoWrap;
            value.overflowMode = TextOverflowModes.Ellipsis;
            return fill;
        }

        private static Image AddImage(string name, RectTransform parent, Sprite sprite, Vector2 offset, Vector2 size, bool preserve)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rect = (RectTransform)go.transform; rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f); rect.anchorMax = new Vector2(0f, 1f); rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = offset; rect.sizeDelta = size;
            var image = go.GetComponent<Image>(); image.sprite = sprite; image.preserveAspect = preserve; image.raycastTarget = false;
            return image;
        }

        private static void SetTopLeft(RectTransform rect, RectTransform parent, Vector2 offset)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f); rect.pivot = new Vector2(0f, 1f); rect.anchoredPosition = offset;
        }

        private static void SetTopRight(RectTransform rect, RectTransform parent, Vector2 offset)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f); rect.pivot = new Vector2(1f, 1f); rect.anchoredPosition = offset;
        }

        private void BuildMinimapTexture()
        {
            var grid = GameObject.Find("Dungeon Grid");
            if (grid == null || minimapImage == null) return;
            mapGround = grid.transform.Find("Ground") != null ? grid.transform.Find("Ground").GetComponent<Tilemap>() : null;
            var walls = grid.transform.Find("Walls") != null ? grid.transform.Find("Walls").GetComponent<Tilemap>() : null;
            if (mapGround == null) return;
            mapCells = mapGround.cellBounds;
            const int width = 160, height = 96;
            minimapTexture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            { name = "Level 2 V2 Minimap", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Color32 voidColor = new Color32(8, 10, 17, 255);
            Color32 floorColor = new Color32(92, 91, 85, 255);
            Color32 wallColor = new Color32(38, 39, 43, 255);
            var pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = voidColor;
            foreach (var cell in mapCells.allPositionsWithin)
            {
                bool floor = mapGround.HasTile(cell);
                bool wall = walls != null && walls.HasTile(cell);
                if (!floor && !wall) continue;
                int x0 = Mathf.FloorToInt((cell.x - mapCells.xMin) * width / (float)mapCells.size.x);
                int x1 = Mathf.Max(x0 + 1, Mathf.FloorToInt((cell.x - mapCells.xMin + 1) * width / (float)mapCells.size.x));
                int y0 = Mathf.FloorToInt((cell.y - mapCells.yMin) * height / (float)mapCells.size.y);
                int y1 = Mathf.Max(y0 + 1, Mathf.FloorToInt((cell.y - mapCells.yMin + 1) * height / (float)mapCells.size.y));
                Color32 color = floor ? floorColor : wallColor;
                for (int y = y0; y < Mathf.Min(y1, height); y++)
                    for (int x = x0; x < Mathf.Min(x1, width); x++) pixels[y * width + x] = color;
            }
            minimapTexture.SetPixels32(pixels); minimapTexture.Apply(false, false);
            minimapImage.texture = minimapTexture;
        }

        private void BuildDungeonMinimap()
        {
            var grid = GameObject.Find("Dungeon Grid");
            var groundTransform = grid != null ? grid.transform.Find("Ground") : null;
            var wallsTransform = grid != null ? grid.transform.Find("Walls") : null;
            var groundMap = groundTransform != null ? groundTransform.GetComponent<Tilemap>() : null;
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            var canvas = GetComponentInParent<Canvas>();
            if (groundMap == null || player == null || canvas == null) { BuildMinimapTexture(); return; }
            // The legacy full-map panel gives way to the shared round minimap used in the crypt.
            if (minimapImage != null)
            {
                var legacy = minimapImage.transform;
                while (legacy.parent != null && legacy.parent != canvas.transform) legacy = legacy.parent;
                if (legacy.name == "Minimap Frame") legacy.gameObject.SetActive(false);
            }
            dungeonMinimap = DungeonMinimap.Create((RectTransform)canvas.transform, groundMap,
                wallsTransform != null ? wallsTransform.GetComponent<Tilemap>() : null, player.transform,
                minimapArt, minimapDiameter, new Vector2(-24f, -20f));
        }

        private void UpdateDungeonMinimapObjective()
        {
            var results = DungeonMerchant.Levels.Level2RunResults.Instance;
            if (results != null && results.TryGetObjective(out Vector2 point, out bool isExit))
                dungeonMinimap.SetObjective(point, isExit);
            else dungeonMinimap.SetObjective(null);
        }

        private void UpdateMinimapMarker()
        {
            if (minimapPlayer == null || mapGround == null) return;
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) return;
            Vector3Int cell = mapGround.WorldToCell(player.transform.position);
            float x = Mathf.Clamp01((cell.x - mapCells.xMin + 0.5f) / Mathf.Max(1f, mapCells.size.x));
            float y = Mathf.Clamp01((cell.y - mapCells.yMin + 0.5f) / Mathf.Max(1f, mapCells.size.y));
            RectTransform parent = (RectTransform)minimapPlayer.transform.parent;
            minimapPlayer.rectTransform.anchoredPosition = new Vector2((x - 0.5f) * parent.rect.width, (y - 0.5f) * parent.rect.height);
            Vector2 facing = controller != null ? controller.Facing : Vector2.down;
            minimapPlayer.rectTransform.localRotation = Quaternion.FromToRotation(Vector3.up, new Vector3(facing.x, facing.y, 0f));

            if (Time.unscaledTime >= nextEnemyRefreshAt)
            {
                nextEnemyRefreshAt = Time.unscaledTime + 0.5f;
                minimapEnemies.Clear();
                minimapEnemies.AddRange(FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None));
                while (minimapEnemyMarkers.Count < minimapEnemies.Count)
                {
                    var markerObject = new GameObject("Enemy Map Dot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    RectTransform markerRect = (RectTransform)markerObject.transform;
                    markerRect.SetParent(parent, false);
                    markerRect.sizeDelta = new Vector2(10f, 10f);
                    Image markerImage = markerObject.GetComponent<Image>();
                    markerImage.sprite = GetEnemyDotSprite();
                    markerImage.color = Color.red;
                    markerImage.raycastTarget = false;
                    minimapEnemyMarkers.Add(markerRect);
                }
            }

            for (int i = 0; i < minimapEnemyMarkers.Count; i++)
            {
                bool active = i < minimapEnemies.Count && minimapEnemies[i] != null && !minimapEnemies[i].IsDead;
                RectTransform marker = minimapEnemyMarkers[i];
                if (marker.gameObject.activeSelf != active) marker.gameObject.SetActive(active);
                if (!active) continue;
                Vector3Int enemyCell = mapGround.WorldToCell(minimapEnemies[i].transform.position);
                float enemyX = Mathf.Clamp01((enemyCell.x - mapCells.xMin + 0.5f) / Mathf.Max(1f, mapCells.size.x));
                float enemyY = Mathf.Clamp01((enemyCell.y - mapCells.yMin + 0.5f) / Mathf.Max(1f, mapCells.size.y));
                marker.anchoredPosition = new Vector2((enemyX - 0.5f) * parent.rect.width, (enemyY - 0.5f) * parent.rect.height);
            }
            minimapPlayer.rectTransform.SetAsLastSibling();
        }

        private static Sprite GetEnemyDotSprite()
        {
            if (enemyDotSprite != null) return enemyDotSprite;
            const int size = 16;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Enemy Map Dot" };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x - 7.5f, dy = y - 7.5f;
                    pixels[y * size + x] = dx * dx + dy * dy <= 49f ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            enemyDotSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            return enemyDotSprite;
        }

        private static Image CreateBar(string name, RectTransform parent, Vector2 offset, Vector2 size,
            Color color, out TMP_Text label)
        {
            RectTransform back = CreatePanel(name + " Back", parent, new Vector2(0f, 1f), new Vector2(0f, 1f),
                offset, size, null);
            back.GetComponent<Image>().color = new Color(0.14f, 0.13f, 0.17f, 1f);
            RectTransform fill = CreatePanel(name + " Fill", back, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, null);
            fill.offsetMin = new Vector2(2f, 2f);
            fill.offsetMax = new Vector2(-2f, -2f);
            Image image = fill.GetComponent<Image>();
            image.color = color;
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = (int)Image.OriginHorizontal.Left;
            label = CreateText(name + " Value", "", back, Vector2.zero, size, 12f, Color.white, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            return image;
        }

        private static RectTransform CreatePanel(string name, RectTransform parent, Vector2 anchorMin,
            Vector2 anchorMax, Vector2 anchoredPosition, Vector2 size, Sprite frame)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(anchorMin.x == 0f ? 0f : anchorMin.x == 1f ? 1f : 0.5f,
                anchorMin.y == 0f ? 0f : anchorMin.y == 1f ? 1f : 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            Image image = gameObject.GetComponent<Image>();
            image.sprite = frame;
            image.type = frame != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = frame != null ? Color.white : PanelColor;
            image.raycastTarget = true;
            Outline outline = gameObject.GetComponent<Outline>();
            outline.effectColor = new Color(0.65f, 0.43f, 0.13f, 0.95f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.useGraphicAlpha = true;
            return rect;
        }

        private static TMP_Text CreateText(string name, string value, RectTransform parent, Vector2 anchoredPosition,
            Vector2 size, float fontSize, Color color, TextAlignmentOptions alignment)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            TMP_Text text = gameObject.GetComponent<TMP_Text>();
            text.font = TMP_Settings.defaultFontAsset;
            text.text = value;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            return text;
        }
    }
}
