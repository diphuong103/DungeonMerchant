using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cainos.PixelArtTopDown_Basic
{
    [DisallowMultipleComponent]
    public sealed class SteleServicePopupUI : MonoBehaviour
    {
        enum Service { Combat, Quest, Trade, Magic, Forge, Memorial }
        public static SteleServicePopupUI Instance { get; private set; }
        [SerializeField] string[] spriteNames;
        [SerializeField] Sprite[] kitSprites;
        [SerializeField] GameObject root;
        [SerializeField] RectTransform frame;
        [SerializeField] RectTransform body;
        [SerializeField] TMP_Text title;
        int selected;
        int tab;
        bool actionUsed;
        PlayerInventory playerInventory;
        PlayerEquipment playerEquipment;
        DungeonMerchant.Player.PlayerStats playerStats;
        PlayerQuestLog playerQuests;
        int tradeFilter;
        int tradePage;
        int forgeFilter;
        int forgePage;
        int forgeQuantity = 1;
        string selectedForgeKey;
        string lastForgeStatus;
        int tradeQuantity = 1;
        string selectedTradeKey;
        string lastTradeStatus;
        readonly List<ItemData> displayedItems = new List<ItemData>();
        readonly List<CraftingRecipe> filteredForgeRecipes = new List<CraftingRecipe>();
        readonly List<ItemData> forgeEquipmentItems = new List<ItemData>();
        readonly HashSet<int> boundPopupRoots = new HashSet<int>();
        Service service;
        string serviceTitle;
        static readonly Color Gold = new Color(1f, .76f, .33f);

        public bool IsOpen { get { return root != null && root.activeSelf; } }

        void Awake()
        {
            Instance = this;
            BuildShell();
            foreach (Transform child in transform)
                if (child.name.StartsWith("Popup Canvas - ")) child.gameObject.SetActive(false);
            if (root != null) root.SetActive(false);
        }
        void OnDestroy()
        {
            if (playerInventory != null) playerInventory.Changed -= OnInventoryChanged;
            if (playerEquipment != null) playerEquipment.Changed -= OnInventoryChanged;
            if (playerStats != null) playerStats.Changed -= OnStatsChanged;
            if (playerQuests != null) playerQuests.Changed -= OnQuestChanged;
            if (Instance == this) Instance = null;
        }
        void Update() { if (!HubMenuHotkeys.IsActive && IsOpen && Input.GetKeyDown(KeyCode.Escape)) Close(); }
        public void Close() { if (root != null) root.SetActive(false); }

        public void OpenFor(string value)
        {
            serviceTitle = string.IsNullOrEmpty(value) ? "BIA TƯƠNG TÁC" : value;
            string text = serviceTitle.ToUpperInvariant();
            service = text.Contains("LÒ RÈN") ? Service.Forge :
                text.Contains("GIAO THƯƠNG") ? Service.Trade :
                text.Contains("NHIỆM VỤ") ? Service.Quest :
                text.Contains("PHÉP THUẬT") ? Service.Magic :
                text.Contains("CHIẾN LƯỢC") || text.Contains("CHIẾN ĐẤU") ? Service.Combat : Service.Memorial;
            if (service == Service.Combat) serviceTitle = "BIA CHIẾN ĐẤU";
            else if (service == Service.Magic) serviceTitle = "BIA PHÙ THỦY";
            else if (service == Service.Forge) serviceTitle = "LÒ RÈN - CHẾ TẠO TRANG BỊ";
            else if (service == Service.Trade) serviceTitle = "BIA GIAO THƯƠNG";
            else if (service == Service.Memorial) serviceTitle = "BIA HỒI HƯƠNG - CỔNG VỀ NHÀ";
            SelectPopupCanvas(service);
            selected = -1; tab = 0; actionUsed = false;
            tradeFilter = 0; tradePage = 0; forgeFilter = 0; forgePage = 0;
            forgeQuantity = 1; selectedForgeKey = null; lastForgeStatus = null;
            tradeQuantity = 1; selectedTradeKey = null; lastTradeStatus = null;
            BindPlayerInventory();
            BindPlayerStats();
            BindPlayerQuests();
            title.text = serviceTitle;
            Rebuild();
            BindCloseForCurrentPopup();
            if (service == Service.Forge && body.Find("Forge Inventory") != null) BindForgeLayout();
            if (service == Service.Magic && body.Find("Magic Layout") != null) BindMagicLayout();
            if (service == Service.Trade && body.Find("Trade Layout") != null) BindTradeLayout();
            if (service == Service.Quest && body.Find("Quest Layout") != null) BindQuestLayout();
            if (service == Service.Combat && body.Find("Combat Layout") != null) BindCombatLayout();
            if (service == Service.Trade) UpdateTradeLayout();
            if (service == Service.Forge) UpdateForgeLayout();
            if (service == Service.Combat) UpdateCombatLayout();
            if (service == Service.Quest) UpdateQuestLayout();
            if (service == Service.Memorial) { BindWaystoneLayout(); UpdateWaystoneLayout(); }
            root.transform.SetAsLastSibling();
            Transform closeButton = frame.Find("Close");
            if (closeButton != null) closeButton.SetAsLastSibling();
            root.SetActive(true);
            if (service == Service.Combat && playerQuests != null) playerQuests.NotifyEvent("service:Combat");
        }

        void BindPlayerQuests()
        {
            PlayerQuestLog current = FindFirstObjectByType<PlayerQuestLog>();
            if (current == playerQuests) return;
            if (playerQuests != null) playerQuests.Changed -= OnQuestChanged;
            playerQuests = current;
            if (playerQuests != null) playerQuests.Changed += OnQuestChanged;
        }

        void OnQuestChanged()
        {
            if (IsOpen && service == Service.Quest) UpdateQuestLayout();
        }

        void BindPlayerInventory()
        {
            PlayerInventory current = FindFirstObjectByType<PlayerInventory>();
            if (current == playerInventory) return;
            if (playerInventory != null) playerInventory.Changed -= OnInventoryChanged;
            if (playerEquipment != null) playerEquipment.Changed -= OnInventoryChanged;
            playerInventory = current;
            playerEquipment = current != null ? current.GetComponent<PlayerEquipment>() : null;
            if (playerInventory != null) playerInventory.Changed += OnInventoryChanged;
            if (playerEquipment != null) playerEquipment.Changed += OnInventoryChanged;
        }

        void OnInventoryChanged()
        {
            if (!IsOpen) return;
            if (service == Service.Trade) UpdateTradeLayout(lastTradeStatus);
            else if (service == Service.Forge) UpdateForgeLayout(lastForgeStatus);
        }

        void BindPlayerStats()
        {
            var current = FindFirstObjectByType<DungeonMerchant.Player.PlayerStats>();
            if (current == playerStats) return;
            if (playerStats != null) playerStats.Changed -= OnStatsChanged;
            playerStats = current;
            if (playerStats != null) playerStats.Changed += OnStatsChanged;
        }

        void OnStatsChanged()
        {
            if (IsOpen && service == Service.Combat) UpdateCombatLayout();
        }

        [ContextMenu("Create Editable Forge Popup Canvas")]
        public void CreateEditableForgeCanvas()
        {
            SelectPopupCanvas(Service.Forge);
            if (root == null || frame == null || body == null) BuildShell();
            service = Service.Forge;
            serviceTitle = "LÒ RÈN - CHẾ TẠO TRANG BỊ";
            if (title != null) title.text = serviceTitle;
            selected = 0; actionUsed = false;
            if (body.Find("Forge Inventory") == null) Rebuild();
            EnsureForgeCanvasHierarchy();
            SetStaticLayoutVisibility(Service.Forge);
            root.SetActive(true);
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        }

        [ContextMenu("Create Editable Wizard Popup Layout")]
        public void CreateEditableWizardLayout()
        {
            BuildShell();
            service = Service.Magic;
            serviceTitle = "BIA PHÙ THỦY";
            title.text = serviceTitle;
            selected = 0; tab = service == Service.Trade ? 2 : 0; actionUsed = false;
            if (body.Find("Magic Layout") == null) Magic();
            SetStaticLayoutVisibility(Service.Magic);
            root.SetActive(true);
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        }

        [ContextMenu("Create Editable Trade Popup Layout")]
        public void CreateEditableTradeLayout()
        {
            BuildShell();
            service = Service.Trade;
            serviceTitle = "BIA GIAO THƯƠNG";
            title.text = serviceTitle;
            selected = 0; tab = 2; actionUsed = false;
            if (body.Find("Trade Layout") == null) Trade();
            SetStaticLayoutVisibility(Service.Trade);
            UpdateTradeLayout();
            root.SetActive(true);
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        }

        [ContextMenu("Create Editable Quest Popup Layout")]
        public void CreateEditableQuestLayout()
        {
            BuildShell();
            service = Service.Quest;
            serviceTitle = "BIA NHIỆM VỤ";
            title.text = serviceTitle;
            selected = 0; tab = 0; actionUsed = false;
            if (body.Find("Quest Layout") == null) Quest();
            SetStaticLayoutVisibility(Service.Quest);
            UpdateQuestLayout();
            root.SetActive(true);
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        }

        [ContextMenu("Create Editable Combat Popup Layout")]
        public void CreateEditableCombatLayout()
        {
            BuildShell();
            service = Service.Combat;
            serviceTitle = "BIA CHIEN DAU";
            title.text = serviceTitle;
            selected = 0; actionUsed = false;
            if (body.Find("Combat Layout") == null) Combat();
            SetStaticLayoutVisibility(Service.Combat);
            UpdateCombatLayout();
            root.SetActive(true);
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        }

        void BindCombatLayout()
        {
            if (!boundPopupRoots.Add(root.GetInstanceID())) return;
        }

        void UpdateCombatLayout()
        {
            Transform layout = body != null ? body.Find("Combat Layout") : null;
            if (layout == null) return;
            var stats = playerStats != null ? playerStats : FindFirstObjectByType<DungeonMerchant.Player.PlayerStats>();
            string[] names = { "TẤN CÔNG", "PHÒNG THỦ", "SINH LỰC", "NĂNG LƯỢNG", "CHÍ MẠNG" };
            string[] values = stats != null
                ? new[] { stats.Attack.ToString(), stats.Defense.ToString(), stats.MaxHealth.ToString(),
                    stats.MaxMana.ToString(), (stats.CritRate * 100f).ToString("0.#") + "%" }
                : new[] { "—", "—", "—", "—", "—" };
            Transform points = layout.Find("Points Value");
            if (points != null) points.GetComponent<TMP_Text>().text = stats != null ? stats.SkillPoints.ToString("N0") : "—";
            Transform note = layout.Find("Combat Note");
            if (note != null) note.GetComponent<TMP_Text>().text = "Chỉ số hiện tại của nhân vật. Phân bổ nâng cấp chưa khả dụng.";
            Transform source = layout.Find("Points Source");
            if (source != null) source.GetComponent<TMP_Text>().text = "Điểm kỹ năng\nnhận khi lên cấp";
            for (int i = 0; i < names.Length; i++)
            {
                Transform row = layout.Find("Upgrade List/Upgrade Row " + i);
                if (row == null) continue;
                Transform label = row.Find("Stat Name");
                if (label != null) label.GetComponent<TMP_Text>().text = names[i];
                Transform value = row.Find("Stat Value");
                if (value != null) value.GetComponent<TMP_Text>().text = "Hiện tại: " + values[i];
                Transform button = row.Find("Upgrade Action/Label");
                if (button != null) button.GetComponent<TMP_Text>().text = "CHƯA KHẢ DỤNG";
                Button action = row.Find("Upgrade Action") != null ? row.Find("Upgrade Action").GetComponent<Button>() : null;
                if (action != null) action.interactable = false;
            }
        }

        void BindMagicLayout()
        {
            if (!boundPopupRoots.Add(root.GetInstanceID())) return;
            for (int i = 0; i < 12; i++)
            {
                Transform spell = body.Find("Magic Layout/Spell Grid/Spell Slot " + i);
                if (spell == null || !spell.gameObject.activeSelf) continue;
                int index = i;
                spell.GetComponent<Button>().onClick.AddListener(delegate
                {
                    if (index >= 8) return;
                    selected = index;
                    UpdateMagicSelection();
                });
            }
            Transform previous = body.Find("Magic Layout/Spell Grid/Page Previous");
            Transform next = body.Find("Magic Layout/Spell Grid/Page Next");
            if (previous != null) previous.GetComponent<Button>().onClick.AddListener(delegate { UpdateMagicPage(false); });
            if (next != null) next.GetComponent<Button>().onClick.AddListener(delegate { UpdateMagicPage(true); });
            Transform upgrade = body.Find("Magic Layout/Spell Details/Upgrade Action");
            Transform learn = body.Find("Magic Layout/Spell Details/Learn Action");
            if (upgrade != null) upgrade.GetComponent<Button>().onClick.AddListener(delegate { UpdateMagicStatus("Đã xác nhận nâng cấp minh họa."); });
            if (learn != null) learn.GetComponent<Button>().onClick.AddListener(delegate { UpdateMagicStatus("Đã xác nhận học phép minh họa."); });
        }

        void BindTradeLayout()
        {
            if (!boundPopupRoots.Add(root.GetInstanceID())) return;
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                Transform tradeTab = body.Find("Trade Layout/Trade Tabs/Tab " + i);
                if (tradeTab != null) tradeTab.GetComponent<Button>().onClick.AddListener(delegate
                {
                    tab = index; selected = -1; selectedTradeKey = null; tradePage = 0; tradeQuantity = 1; lastTradeStatus = null; actionUsed = false; UpdateTradeLayout();
                });
            }
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                Transform filter = body.Find("Trade Layout/Player Inventory/Inventory Filters/Filter " + i);
                if (filter != null) filter.GetComponent<Button>().onClick.AddListener(delegate
                {
                    tradeFilter = index; tradePage = 0; selected = -1; selectedTradeKey = null; tradeQuantity = 1; lastTradeStatus = null; UpdateTradeLayout();
                });
            }
            for (int i = 0; i < 12; i++)
            {
                int index = i;
                Transform slot = body.Find("Trade Layout/Player Inventory/Item Slot " + i);
                if (slot != null) slot.GetComponent<Button>().onClick.AddListener(delegate
                {
                    selected = tradePage * 12 + index;
                    selectedTradeKey = GetTradeKeyAtIndex(selected);
                    tradeQuantity = 1;
                    lastTradeStatus = null;
                    UpdateTradeLayout();
                });
            }
            Transform inventory = body.Find("Trade Layout/Player Inventory");
            if (inventory != null)
            {
                for (int i = 12; i < 16; i++)
                {
                    Transform extra = inventory.Find("Item Slot " + i);
                    if (extra != null) extra.gameObject.SetActive(false);
                }
                MakePageControls(inventory, false);
            }
            BuildTradeQuantityBar();
            Transform primaryAction = body.Find("Trade Layout/Trade Details/Primary Action");
            if (primaryAction != null && primaryAction.GetComponent<Button>() != null)
            {
                primaryAction.GetComponent<Button>().onClick.RemoveAllListeners();
                primaryAction.GetComponent<Button>().onClick.AddListener(ExecuteTradeAction);
            }
        }

        void BuildTradeQuantityBar()
        {
            Transform card = body != null ? body.Find("Trade Layout/Trade Details/Offered Item Card") : null;
            if (card == null || card.Find("Trade Quantity Bar") != null) return;

            // Keep Selected Item Name in the upper portion so quantity bar fits cleanly at the bottom-right
            Transform nameObj = card.Find("Selected Item Name");
            if (nameObj is RectTransform nameRect)
                nameRect.anchorMin = new Vector2(nameRect.anchorMin.x, 0.38f);

            RectTransform bar = Rect("Trade Quantity Bar", card, new Vector2(0.24f, 0.06f), new Vector2(0.95f, 0.36f), Vector2.zero, Vector2.zero);
            Txt("Qty Title", bar, "Số lượng:", 13, new Color(0.86f, 0.88f, 0.92f), new Vector2(0f, 0f), new Vector2(0.32f, 1f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);
            Btn("Qty Minus", bar, "-", "tab_inactive", new Vector2(0.33f, 0.05f), new Vector2(0.47f, 0.95f), Vector2.zero, Vector2.zero, () => AdjustTradeQuantity(-1));
            Txt("Qty Value", bar, "1", 15, Gold, new Vector2(0.48f, 0f), new Vector2(0.66f, 1f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            Btn("Qty Plus", bar, "+", "tab_inactive", new Vector2(0.67f, 0.05f), new Vector2(0.81f, 0.95f), Vector2.zero, Vector2.zero, () => AdjustTradeQuantity(1));
            Btn("Qty Max", bar, "MAX", "tab_inactive", new Vector2(0.82f, 0.05f), new Vector2(1f, 0.95f), Vector2.zero, Vector2.zero, () => SetTradeQuantityMax());
        }

        void AdjustTradeQuantity(int delta)
        {
            int maxQty = GetCurrentMaxTradeQuantity();
            tradeQuantity = Mathf.Clamp(tradeQuantity + delta, 1, Mathf.Max(1, maxQty));
            lastTradeStatus = null;
            UpdateTradeLayout();
        }

        void SetTradeQuantityMax()
        {
            tradeQuantity = Mathf.Max(1, GetCurrentMaxTradeQuantity());
            lastTradeStatus = null;
            UpdateTradeLayout();
        }

        int GetCurrentMaxTradeQuantity()
        {
            if (playerInventory == null) return 1;
            if (tab == 2)
            {
                var offers = TradeExchangeCatalog.Offers;
                if (selected < 0 || selected >= offers.Count) return 1;
                return Mathf.Clamp(TradeExchangeCatalog.GetMaxExchangeCount(offers[selected], playerInventory), 1, 99);
            }
            if (selected < 0 || selected >= displayedItems.Count) return 1;
            ItemData item = displayedItems[selected];
            if (item == null) return 1;
            if (tab == 0)
            {
                if (item.BuyPrice <= 0) return 1;
                int affordable = playerInventory.Gold / item.BuyPrice;
                int cap = item.IsEquipment ? 10 : 99;
                return Mathf.Clamp(affordable, 1, cap);
            }
            return Mathf.Clamp(playerInventory.CountOf(item.ItemId), 1, 99);
        }

        string GetTradeKeyAtIndex(int index)
        {
            if (tab == 2)
            {
                var offers = TradeExchangeCatalog.Offers;
                return index >= 0 && index < offers.Count ? offers[index].id : null;
            }
            return index >= 0 && index < displayedItems.Count && displayedItems[index] != null ? displayedItems[index].ItemId : null;
        }

        int FindTradeIndexByKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return -1;
            if (tab == 2)
            {
                var offers = TradeExchangeCatalog.Offers;
                for (int i = 0; i < offers.Count; i++)
                    if (offers[i].id == key) return i;
                return -1;
            }
            for (int i = 0; i < displayedItems.Count; i++)
                if (displayedItems[i] != null && displayedItems[i].ItemId == key) return i;
            return -1;
        }

        void ExecuteTradeAction()
        {
            if (playerInventory == null || playerInventory.Database == null)
                return;

            int qty = Mathf.Max(1, tradeQuantity);

            if (tab == 2)
            {
                var offers = TradeExchangeCatalog.Offers;
                if (selected < 0 || selected >= offers.Count) return;
                selectedTradeKey = offers[selected].id;
                TradeExchangeCatalog.TryExchange(offers[selected], playerInventory, qty, out string msg);
                lastTradeStatus = msg;
                UpdateTradeLayout(msg);
                return;
            }

            if (selected < 0 || selected >= displayedItems.Count)
                return;

            ItemData item = displayedItems[selected];
            if (item == null) return;
            selectedTradeKey = item.ItemId;

            if (tab == 0)
            {
                int totalCost = item.BuyPrice * qty;
                if (item.BuyPrice <= 0)
                {
                    lastTradeStatus = "Vật phẩm này không thể mua.";
                    UpdateTradeLayout(lastTradeStatus);
                    return;
                }
                if (playerInventory.Gold < totalCost)
                {
                    lastTradeStatus = $"Không đủ Vàng! Cần {totalCost:N0}, hiện có {playerInventory.Gold:N0}.";
                    UpdateTradeLayout(lastTradeStatus);
                    return;
                }
                if (!playerInventory.TrySpendGold(totalCost))
                {
                    lastTradeStatus = "Không thể trừ Vàng.";
                    UpdateTradeLayout(lastTradeStatus);
                    return;
                }
                if (!playerInventory.AddItem(item, qty))
                {
                    playerInventory.AddGold(totalCost);
                    lastTradeStatus = "Túi đồ đã đầy, không thể mua thêm!";
                    UpdateTradeLayout(lastTradeStatus);
                    return;
                }
                lastTradeStatus = $"Đã mua {qty}× {item.ItemName} (-{totalCost:N0} Vàng).";
                UpdateTradeLayout(lastTradeStatus);
            }
            else if (tab == 1)
            {
                int owned = playerInventory.CountOf(item.ItemId);
                int sellQty = Mathf.Min(qty, owned);
                if (item.SellPrice <= 0 || item.Category == ItemCategory.Currency || sellQty <= 0)
                {
                    lastTradeStatus = "Vật phẩm này không thể bán.";
                    UpdateTradeLayout(lastTradeStatus);
                    return;
                }
                if (!playerInventory.RemoveItem(item.ItemId, sellQty))
                {
                    lastTradeStatus = "Không tìm thấy vật phẩm để bán.";
                    UpdateTradeLayout(lastTradeStatus);
                    return;
                }
                int gainGold = item.SellPrice * sellQty;
                playerInventory.AddGold(gainGold);
                lastTradeStatus = $"Đã bán {sellQty}× {item.ItemName} (+{gainGold:N0} Vàng).";
                UpdateTradeLayout(lastTradeStatus);
            }
        }

        void UpdateTradeLayout(string overrideStatus = null)
        {
            Transform layout = body != null ? body.Find("Trade Layout") : null;
            if (layout == null) return;
            displayedItems.Clear();

            var exchangeOffers = TradeExchangeCatalog.Offers;
            ItemDatabase db = playerInventory != null ? playerInventory.Database : null;
            ItemData goldItem = db != null ? db.Get(PlayerInventory.GoldItemId) : null;
            int totalEntries = 0;

            if (tab == 2)
            {
                totalEntries = exchangeOffers.Count;
            }
            else if (playerInventory != null)
            {
                if (tab == 0 && db != null)
                {
                    foreach (ItemData item in db.Items)
                        if (item != null && item.RuntimeEnabled && !item.IsLegacy && item.IsTradable &&
                            item.Category != ItemCategory.Currency &&
                            item.BuyPrice > 0 && MatchesTradeFilter(item))
                            displayedItems.Add(item);
                }
                else if (tab == 1)
                {
                    foreach (InventoryStack stack in playerInventory.Stacks)
                        if (stack != null && stack.Item != null &&
                            stack.Item.Category != ItemCategory.Currency &&
                            stack.Item.SellPrice > 0 &&
                            MatchesTradeFilter(stack.Item) && !displayedItems.Contains(stack.Item))
                            displayedItems.Add(stack.Item);
                }
                totalEntries = displayedItems.Count;
            }

            // Preserve selected item across Buy / Sell / Exchange refreshes
            if (!string.IsNullOrEmpty(selectedTradeKey))
            {
                int foundIdx = FindTradeIndexByKey(selectedTradeKey);
                if (foundIdx >= 0)
                {
                    selected = foundIdx;
                    tradePage = selected / 12;
                }
                else
                {
                    selectedTradeKey = null;
                    selected = totalEntries > 0 ? Mathf.Clamp(selected, 0, totalEntries - 1) : -1;
                }
            }

            tradePage = Mathf.Clamp(tradePage, 0, Mathf.Max(0, (totalEntries - 1) / 12));
            if (selected < 0 && totalEntries > 0)
            {
                selected = tradePage * 12;
                selectedTradeKey = GetTradeKeyAtIndex(selected);
            }
            else if (selected >= totalEntries || selected < tradePage * 12 || selected >= (tradePage + 1) * 12)
            {
                selected = totalEntries > 0 ? tradePage * 12 : -1;
                selectedTradeKey = GetTradeKeyAtIndex(selected);
            }

            int maxQty = GetCurrentMaxTradeQuantity();
            tradeQuantity = Mathf.Clamp(tradeQuantity, 1, Mathf.Max(1, maxQty));

            string[] labels = { "MUA", "BÁN", "TRAO ĐỔI" };
            for (int i = 0; i < labels.Length; i++)
            {
                Transform button = layout.Find("Trade Tabs/Tab " + i);
                if (button == null) continue;
                button.GetComponent<Image>().sprite = SpriteFor(i == tab ? "tab_active" : "tab_inactive");
                Transform text = button.Find("Label");
                if (text != null) text.GetComponent<TMP_Text>().text = labels[i];
            }

            Transform inventoryTitle = layout.Find("Player Inventory/Inventory Heading");
            if (inventoryTitle != null)
                inventoryTitle.GetComponent<TMP_Text>().text = tab == 0 ? "CỬA HÀNG GIAO THƯƠNG" : tab == 1 ? "HÒM ĐỒ CỦA BẠN" : "GÓI TRAO ĐỔI THƯƠNG NHÂN";

            for (int i = 0; i < 4; i++)
            {
                Transform filter = layout.Find("Player Inventory/Inventory Filters/Filter " + i);
                if (filter != null)
                {
                    filter.gameObject.SetActive(tab != 2);
                    filter.GetComponent<Image>().sprite = SpriteFor(i == tradeFilter ? "tab_active" : "tab_inactive");
                }
            }

            for (int i = 0; i < 12; i++)
            {
                Transform slot = layout.Find("Player Inventory/Item Slot " + i);
                if (slot == null) continue;
                int index = tradePage * 12 + i;
                ItemData slotItem = null;
                int count = 0;

                if (tab == 2)
                {
                    if (index < exchangeOffers.Count && db != null)
                    {
                        slotItem = db.Get(exchangeOffers[index].outputItemId);
                        count = exchangeOffers[index].outputQuantity;
                    }
                }
                else if (index < displayedItems.Count)
                {
                    slotItem = displayedItems[index];
                    count = tab == 1 && playerInventory != null ? playerInventory.CountOf(slotItem.ItemId) : 0;
                }

                slot.GetComponent<Image>().sprite = SpriteFor(slotItem != null && index == selected ? "slot_selected" : "slot_empty");
                Button button = slot.GetComponent<Button>();
                if (button != null) button.interactable = slotItem != null;
                ShowItemIcon(slot, slotItem, count, showBadges: true, showOwnedCheck: tab != 1, isCatalogPreview: tab != 1);
            }

            UpdatePageLabel(layout.Find("Player Inventory"), tradePage, totalEntries, 12);

            Transform heading = layout.Find("Trade Details/Mode Heading");
            if (heading != null) heading.GetComponent<TMP_Text>().text = tab == 0 ? "MUA VẬT PHẨM" : tab == 1 ? "BÁN VẬT PHẨM" : "TRAO ĐỔI VẬT PHẨM";

            Transform qtyValue = layout.Find("Trade Details/Offered Item Card/Trade Quantity Bar/Qty Value");
            if (qtyValue != null) qtyValue.GetComponent<TMP_Text>().text = "×" + tradeQuantity;

            Transform itemSlot = layout.Find("Trade Details/Offered Item Card/Selected Item Slot");
            Transform itemName = layout.Find("Trade Details/Offered Item Card/Selected Item Name");
            Transform reqHeading = layout.Find("Trade Details/Trade Requirements/Requirements Heading");
            Transform reqSlot0 = layout.Find("Trade Details/Trade Requirements/Requirement Slot 0");
            Transform reqSlot1 = layout.Find("Trade Details/Trade Requirements/Requirement Slot 1");
            Transform reqLabel0 = layout.Find("Trade Details/Trade Requirements/Requirement Label 0");
            Transform reqValue0 = layout.Find("Trade Details/Trade Requirements/Requirement Value 0");
            Transform reqLabel1 = layout.Find("Trade Details/Trade Requirements/Requirement Label 1");
            Transform reqValue1 = layout.Find("Trade Details/Trade Requirements/Requirement Value 1");
            Transform status = layout.Find("Trade Details/Trade Status");
            Transform action = layout.Find("Trade Details/Primary Action");

            int currentGold = playerInventory != null ? playerInventory.Gold : 0;
            bool canAct = false;
            string defaultStatus = string.Empty;

            if (reqHeading != null)
                reqHeading.GetComponent<TMP_Text>().text = tab == 0 ? "CHI TIẾT MUA" : tab == 1 ? "CHI TIẾT BÁN" : "TRAO ĐỔI YÊU CẦU";

            if (tab == 2)
            {
                TradeExchangeOffer offer = selected >= 0 && selected < exchangeOffers.Count ? exchangeOffers[selected] : null;
                ItemData outItem = offer != null && db != null ? db.Get(offer.outputItemId) : null;
                ItemData inItem = offer != null && db != null ? db.Get(offer.inputItemId) : null;

                if (itemSlot != null) ShowItemIcon(itemSlot, outItem, offer != null ? offer.outputQuantity * tradeQuantity : 0);
                if (itemName != null) itemName.GetComponent<TMP_Text>().text = offer == null ? "Chưa chọn gói trao đổi" :
                    $"{offer.title}\nNhận: {offer.outputQuantity * tradeQuantity}× {(outItem != null ? outItem.ItemName : offer.outputItemId)}";

                if (reqSlot0 != null) ShowItemIcon(reqSlot0, inItem, 0);
                if (reqSlot1 != null) ShowItemIcon(reqSlot1, goldItem, 0);

                int ownedIn = offer != null && playerInventory != null ? playerInventory.CountOf(offer.inputItemId) : 0;
                int needIn = offer != null ? offer.inputQuantity * tradeQuantity : 0;
                int needGold = offer != null ? offer.goldFee * tradeQuantity : 0;

                if (reqLabel0 != null) reqLabel0.GetComponent<TMP_Text>().text = inItem != null ? inItem.ItemName : "Vật phẩm cần";
                if (reqValue0 != null) reqValue0.GetComponent<TMP_Text>().text = offer != null ? $"{ownedIn} / {needIn}" : "—";
                if (reqLabel1 != null) reqLabel1.GetComponent<TMP_Text>().text = "Phí Vàng yêu cầu";
                if (reqValue1 != null) reqValue1.GetComponent<TMP_Text>().text = offer == null ? "—" : (needGold > 0 ? needGold.ToString("N0") : "Miễn phí");

                string reason = string.Empty;
                canAct = offer != null && TradeExchangeCatalog.CanExchange(offer, playerInventory, tradeQuantity, out reason);
                defaultStatus = offer == null ? "Chọn một gói trao đổi." : (canAct ? $"Sẵn sàng trao đổi ×{tradeQuantity}." : reason);
            }
            else
            {
                ItemData selectedItem = selected >= 0 && selected < displayedItems.Count ? displayedItems[selected] : null;
                int ownedCount = selectedItem != null && playerInventory != null ? playerInventory.CountOf(selectedItem.ItemId) : 0;

                if (itemSlot != null) ShowItemIcon(itemSlot, selectedItem, 0);
                if (itemName != null) itemName.GetComponent<TMP_Text>().text = selectedItem == null ? "Chưa chọn vật phẩm" :
                    selectedItem.ItemName + "\n" + selectedItem.ItemId + $"  (Đang có: {ownedCount})";

                if (reqSlot0 != null) ShowItemIcon(reqSlot0, goldItem, 0);
                if (reqSlot1 != null) ShowItemIcon(reqSlot1, selectedItem, 0);

                if (tab == 0)
                {
                    int totalPrice = selectedItem != null ? selectedItem.BuyPrice * tradeQuantity : 0;
                    if (reqLabel0 != null) reqLabel0.GetComponent<TMP_Text>().text = "Tổng Vàng cần";
                    if (reqValue0 != null) reqValue0.GetComponent<TMP_Text>().text = selectedItem == null ? "—" : totalPrice.ToString("N0");
                    if (reqLabel1 != null) reqLabel1.GetComponent<TMP_Text>().text = "Đang có trong túi";
                    if (reqValue1 != null) reqValue1.GetComponent<TMP_Text>().text = selectedItem == null ? "—" : ownedCount.ToString("N0");

                    if (selectedItem == null)
                        defaultStatus = "Chọn một vật phẩm để mua.";
                    else
                    {
                        canAct = currentGold >= totalPrice;
                        defaultStatus = canAct ? $"Mua {tradeQuantity}× với giá {totalPrice:N0} Vàng." : $"Không đủ Vàng (cần {totalPrice:N0}).";
                    }
                }
                else
                {
                    int totalGain = selectedItem != null ? selectedItem.SellPrice * tradeQuantity : 0;
                    if (reqLabel0 != null) reqLabel0.GetComponent<TMP_Text>().text = "Vàng nhận được";
                    if (reqValue0 != null) reqValue0.GetComponent<TMP_Text>().text = selectedItem == null ? "—" : "+" + totalGain.ToString("N0");
                    if (reqLabel1 != null) reqLabel1.GetComponent<TMP_Text>().text = "Đang có trong túi";
                    if (reqValue1 != null) reqValue1.GetComponent<TMP_Text>().text = selectedItem == null ? "—" : ownedCount.ToString("N0");

                    if (selectedItem == null)
                        defaultStatus = "Chọn một vật phẩm trong túi để bán.";
                    else
                    {
                        canAct = ownedCount >= tradeQuantity && selectedItem.SellPrice > 0;
                        defaultStatus = canAct ? $"Bán {tradeQuantity}× nhận +{totalGain:N0} Vàng." : "Không đủ số lượng để bán.";
                    }
                }
            }

            if (status != null)
                status.GetComponent<TMP_Text>().text = !string.IsNullOrEmpty(overrideStatus) ? overrideStatus : defaultStatus;

            if (action != null)
            {
                Transform label = action.Find("Label");
                if (label != null) label.GetComponent<TMP_Text>().text = tab == 0 ? $"MUA (×{tradeQuantity})" : tab == 1 ? $"BÁN (×{tradeQuantity})" : $"TRAO ĐỔI (×{tradeQuantity})";
                Button button = action.GetComponent<Button>();
                if (button != null) button.interactable = canAct;
            }
        }

        bool MatchesTradeFilter(ItemData item)
        {
            return tradeFilter == 0 || (tradeFilter == 1 && item.IsEquipment) ||
                (tradeFilter == 2 && item.IsConsumable) || (tradeFilter == 3 && item.Category == ItemCategory.Material);
        }

        void BindQuestLayout()
        {
            if (!boundPopupRoots.Add(root.GetInstanceID())) return;
            for (int i = 0; i < 2; i++)
            {
                int index = i;
                Transform questTab = body.Find("Quest Layout/Quest Tabs/Tab " + i);
                if (questTab != null) questTab.GetComponent<Button>().onClick.AddListener(delegate
                {
                    tab = index; selected = 0; actionUsed = false; UpdateQuestLayout();
                });
            }
            for (int i = 0; i < 5; i++)
            {
                int index = i;
                Transform row = body.Find("Quest Layout/Quest List/Quest Row " + i);
                if (row != null) row.GetComponent<Button>().onClick.AddListener(delegate
                {
                    selected = index; actionUsed = false; UpdateQuestLayout();
                });
            }
            Transform action = body.Find("Quest Layout/Quest Details/Accept Action");
            if (action != null) action.GetComponent<Button>().onClick.AddListener(delegate
            {
                List<QuestDefinition> entries = VisibleQuests();
                if (playerQuests == null || selected < 0 || selected >= entries.Count) return;
                string id = entries[selected].id;
                if (playerQuests.GetState(id) == 0) playerQuests.Accept(id);
                else if (playerQuests.GetState(id) == 2) playerQuests.Claim(id);
                UpdateQuestLayout();
            });
        }

        List<QuestDefinition> VisibleQuests()
        {
            var entries = new List<QuestDefinition>();
            if (playerQuests != null)
                foreach (QuestDefinition q in playerQuests.Definitions)
                    if (q.category == (tab == 0 ? "Main" : "Side")) entries.Add(q);
            return entries;
        }

        void UpdateQuestLayout()
        {
            Transform layout = body != null ? body.Find("Quest Layout") : null;
            if (layout == null) return;
            List<QuestDefinition> entries = VisibleQuests();
            selected = entries.Count == 0 ? -1 : Mathf.Clamp(selected, 0, Mathf.Min(entries.Count, 5) - 1);
            for (int i = 0; i < 2; i++)
            {
                Transform button = layout.Find("Quest Tabs/Tab " + i);
                if (button == null) continue;
                button.GetComponent<Image>().sprite = SpriteFor(i == tab ? "tab_active" : "tab_inactive");
                Transform label = button.Find("Label");
                if (label != null) label.GetComponent<TMP_Text>().text = i == 0 ? "NHIỆM VỤ CHÍNH" : "NHIỆM VỤ PHỤ";
            }
            for (int i = 0; i < 5; i++)
            {
                Transform row = layout.Find("Quest List/Quest Row " + i);
                if (row == null) continue;
                row.gameObject.SetActive(i < entries.Count);
                if (i >= entries.Count) continue;
                row.GetComponent<Image>().sprite = SpriteFor(i == selected ? "row_selected" : "row_normal");
                Transform label = row.Find("Quest Name");
                int state = playerQuests.GetState(entries[i].id);
                if (label != null) label.GetComponent<TMP_Text>().text = entries[i].title +
                    (state == 1 ? "  • ĐANG LÀM" : state == 2 ? "  • NHẬN THƯỞNG" : state == 3 ? "  • HOÀN THÀNH" : "");
            }
            Transform details = layout.Find("Quest Details");
            if (details == null) return;
            QuestDefinition quest = selected >= 0 && selected < entries.Count ? entries[selected] : null;
            int questState = quest != null ? playerQuests.GetState(quest.id) : 0;
            Transform name = details.Find("Quest Name");
            if (name != null) name.GetComponent<TMP_Text>().text = quest != null ? quest.title : "CHƯA CÓ NHIỆM VỤ";
            Transform description = details.Find("Quest Description");
            if (description != null) description.GetComponent<TMP_Text>().text = quest != null ? quest.description : "";
            Transform objectives = details.Find("Quest Objectives");
            if (objectives != null) objectives.GetComponent<TMP_Text>().text = quest != null
                ? "• " + quest.objective + (questState >= 2 ? "  (1/1)" : "  (0/1)") : "";
            Transform rewards = details.Find("Quest Rewards");
            if (rewards != null) rewards.GetComponent<TMP_Text>().text = quest != null ? quest.experienceReward + " EXP" : "";
            Transform action = details.Find("Accept Action");
            if (action != null)
            {
                Transform label = action.Find("Label");
                Button button = action.GetComponent<Button>();
                if (button != null) button.interactable = quest != null && (questState == 0 || questState == 2);
                if (label != null) label.GetComponent<TMP_Text>().text = questState == 1 ? "ĐANG THỰC HIỆN" :
                    questState == 2 ? "NHẬN THƯỞNG" : questState == 3 ? "ĐÃ HOÀN THÀNH" : "NHẬN NHIỆM VỤ";
            }
            Transform status = details.Find("Quest Status");
            if (status != null) status.GetComponent<TMP_Text>().text = quest == null ? "Chưa có nhiệm vụ trong mục này." :
                questState == 1 ? "Hãy hoàn thành mục tiêu." : questState == 2 ? "Mục tiêu hoàn tất, hãy nhận thưởng." :
                questState == 3 ? "Đã nhận phần thưởng." : "Nhận nhiệm vụ để bắt đầu theo dõi.";
        }

        void UpdateMagicSelection()
        {
            Transform grid = body.Find("Magic Layout/Spell Grid");
            if (grid == null) return;
            for (int i = 0; i < 8; i++)
            {
                Transform slot = grid.Find("Spell Slot " + i);
                if (slot != null) slot.GetComponent<Image>().sprite = SpriteFor(i == selected ? "slot_selected" : "slot_empty");
            }
            Transform spellTitle = body.Find("Magic Layout/Spell Details/Spell Name");
            if (spellTitle != null) spellTitle.GetComponent<TMP_Text>().text = SpellName(selected) + " - CẤP 5";
        }

        void UpdateMagicPage(bool forward)
        {
            Transform page = body.Find("Magic Layout/Spell Grid/Page Label");
            if (page != null) page.GetComponent<TMP_Text>().text = forward ? "5: 2/2" : "5: 1/2";
            UpdateMagicStatus("Danh sách phép minh họa.");
        }

        void UpdateMagicStatus(string message)
        {
            Transform status = body.Find("Magic Layout/Spell Details/Status");
            if (status != null) status.GetComponent<TMP_Text>().text = message;
        }

        static string SpellName(int index)
        {
            string[] names = { "HỎA CẦU", "BĂNG TIỄN", "HỒ CHÂN", "ĐỘI THÁP", "HỖN PHÁP", "HỎA CẦU", "TRẬY SẤU", "CHẤT PHÚC" };
            return names[Mathf.Clamp(index, 0, names.Length - 1)];
        }

        void BindForgeLayout()
        {
            if (!boundPopupRoots.Add(root.GetInstanceID())) return;
            EnsureForgeCanvasHierarchy();

            // Bind Top Tabs
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                Transform tabObj = body.Find("Forge Tabs/Tab " + i);
                Button btn = tabObj != null ? tabObj.GetComponent<Button>() : null;
                if (btn == null) continue;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(delegate
                {
                    tab = index;
                    forgePage = 0;
                    selected = -1;
                    selectedForgeKey = null;
                    forgeQuantity = 1;
                    lastForgeStatus = null;
                    UpdateForgeLayout();
                });
            }

            // Bind Category Filters
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                Transform filterObj = body.Find("Forge Inventory/Forge Filters/Filter " + i);
                Button btn = filterObj != null ? filterObj.GetComponent<Button>() : null;
                if (btn == null) continue;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(delegate
                {
                    forgeFilter = index;
                    forgePage = 0;
                    selected = -1;
                    selectedForgeKey = null;
                    forgeQuantity = 1;
                    lastForgeStatus = null;
                    UpdateForgeLayout();
                });
            }

            // Bind 5 List Rows
            for (int i = 0; i < 5; i++)
            {
                int index = i;
                Transform row = body.Find("Forge Inventory/Weapon Row " + i);
                Button btn = row != null ? row.GetComponent<Button>() : null;
                if (btn == null) continue;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(delegate
                {
                    selected = forgePage * 5 + index;
                    selectedForgeKey = GetForgeKeyAtIndex(selected);
                    forgeQuantity = 1;
                    lastForgeStatus = null;
                    UpdateForgeLayout();
                });
            }

            // Bind Page Controls (works for both baked Canvas buttons and dynamically created ones)
            Transform prevObj = body.Find("Forge Inventory/Item Pages/Previous");
            Button prevBtn = prevObj != null ? prevObj.GetComponent<Button>() : null;
            if (prevBtn != null)
            {
                prevBtn.onClick.RemoveAllListeners();
                prevBtn.onClick.AddListener(delegate
                {
                    forgePage = Mathf.Max(0, forgePage - 1);
                    selected = -1;
                    selectedForgeKey = null;
                    forgeQuantity = 1;
                    lastForgeStatus = null;
                    UpdateForgeLayout();
                });
            }
            Transform nextObj = body.Find("Forge Inventory/Item Pages/Next");
            Button nextBtn = nextObj != null ? nextObj.GetComponent<Button>() : null;
            if (nextBtn != null)
            {
                nextBtn.onClick.RemoveAllListeners();
                nextBtn.onClick.AddListener(delegate
                {
                    forgePage++;
                    selected = -1;
                    selectedForgeKey = null;
                    forgeQuantity = 1;
                    lastForgeStatus = null;
                    UpdateForgeLayout();
                });
            }

            // Bind Quantity Selector Buttons
            BindSimpleButton(body.Find("Forge Details/Forge Quantity Bar/Qty Minus"), () => AdjustForgeQuantity(-1));
            BindSimpleButton(body.Find("Forge Details/Forge Quantity Bar/Qty Plus"), () => AdjustForgeQuantity(1));
            BindSimpleButton(body.Find("Forge Details/Forge Quantity Bar/Qty Max"), SetForgeQuantityMax);

            // Bind Primary Action Button
            BindSimpleButton(body.Find("Forge Details/Action"), ExecuteForgeAction);
        }

        static void BindSimpleButton(Transform target, UnityEngine.Events.UnityAction action)
        {
            Button btn = target != null ? target.GetComponent<Button>() : null;
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(action);
        }

        public void EnsureForgeCanvasHierarchy()
        {
            if (body == null) return;
            Transform inventory = body.Find("Forge Inventory");
            Transform detail = body.Find("Forge Details");
            if (inventory == null || detail == null) return;

            // 1. Top Tabs: CHẾ TẠO / CƯỜNG HÓA / SỬA CHỮA
            if (body.Find("Forge Tabs") == null)
            {
                if (inventory is RectTransform invRect && invRect.offsetMax.y > -40f)
                    invRect.offsetMax = new Vector2(invRect.offsetMax.x, -48f);
                if (detail is RectTransform detRect && detRect.offsetMax.y > -40f)
                    detRect.offsetMax = new Vector2(detRect.offsetMax.x, -48f);

                RectTransform tabBar = Rect("Forge Tabs", body, new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(0f, -42f), Vector2.zero);
                string[] tabLabels = { "CHẾ TẠO", "CƯỜNG HÓA", "SỬA CHỮA" };
                for (int i = 0; i < tabLabels.Length; i++)
                {
                    Btn("Tab " + i, tabBar, tabLabels[i], i == 0 ? "tab_active" : "tab_inactive",
                        new Vector2(i / 3f, 0f), new Vector2((i + 1) / 3f, 1f),
                        new Vector2(4f, 0f), new Vector2(-4f, 0f), delegate { });
                }
            }

            // 2. Category Filters inside Forge Inventory (shown on Craft tab)
            if (inventory.Find("Forge Filters") == null)
            {
                Transform heading = inventory.Find("Inventory Heading");
                if (heading is RectTransform headRect)
                {
                    headRect.offsetMin = new Vector2(0f, -38f);
                    headRect.offsetMax = new Vector2(0f, -6f);
                }

                RectTransform filters = Rect("Forge Filters", inventory, new Vector2(0.03f, 1f), new Vector2(0.97f, 1f),
                    new Vector2(0f, -68f), new Vector2(0f, -40f));
                string[] filterLabels = { "TẤT CẢ", "VŨ KHÍ", "GIÁP", "THUỐC" };
                for (int i = 0; i < filterLabels.Length; i++)
                {
                    Button fb = Btn("Filter " + i, filters, filterLabels[i], i == 0 ? "tab_active" : "tab_inactive",
                        new Vector2(i / 4f, 0f), new Vector2((i + 1) / 4f, 1f),
                        new Vector2(2f, 0f), new Vector2(-2f, 0f), delegate { });
                    TMP_Text fl = fb.GetComponentInChildren<TMP_Text>();
                    if (fl != null) fl.fontSize = 11;
                }

                // Set clean default spacing for the 5 rows once (user can customize freely in Scene afterwards)
                for (int i = 0; i < 5; i++)
                {
                    Transform row = inventory.Find("Weapon Row " + i);
                    if (row is RectTransform rrt)
                    {
                        float top = -74f - i * 58f;
                        rrt.offsetMin = new Vector2(0f, top - 52f);
                        rrt.offsetMax = new Vector2(0f, top);
                    }
                    Transform slot = row != null ? row.Find("Empty Weapon Slot") : null;
                    if (slot is RectTransform srt) srt.sizeDelta = new Vector2(42f, 42f);
                }
            }

            // 3. Page Controls inside Forge Inventory
            MakePageControls(inventory, true);

            // 4. Quantity selector bar for Crafting (placed in detail header area)
            if (detail.Find("Forge Quantity Bar") == null)
            {
                RectTransform bar = Rect("Forge Quantity Bar", detail, new Vector2(0.30f, 0.61f), new Vector2(0.96f, 0.72f),
                    Vector2.zero, Vector2.zero);
                Txt("Qty Title", bar, "Số lượng:", 14, new Color(0.86f, 0.88f, 0.92f),
                    new Vector2(0f, 0f), new Vector2(0.30f, 1f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);
                Btn("Qty Minus", bar, "-", "tab_inactive", new Vector2(0.31f, 0.06f), new Vector2(0.45f, 0.94f),
                    Vector2.zero, Vector2.zero, delegate { });
                Txt("Qty Value", bar, "×1", 15, Gold, new Vector2(0.46f, 0f), new Vector2(0.64f, 1f),
                    Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
                Btn("Qty Plus", bar, "+", "tab_inactive", new Vector2(0.65f, 0.06f), new Vector2(0.79f, 0.94f),
                    Vector2.zero, Vector2.zero, delegate { });
                Btn("Qty Max", bar, "MAX", "tab_inactive", new Vector2(0.81f, 0.06f), new Vector2(1f, 0.94f),
                    Vector2.zero, Vector2.zero, delegate { });
            }

            // 5. Icon-based requirement rows inside Materials Card
            Transform materialsCard = detail.Find("Materials Card");
            if (materialsCard != null && materialsCard.Find("Materials List") == null)
            {
                RectTransform list = Rect("Materials List", materialsCard, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.74f),
                    Vector2.zero, Vector2.zero);
                for (int i = 0; i < 4; i++)
                {
                    float yMax = 1f - i * 0.25f;
                    float yMin = yMax - 0.23f;
                    RectTransform row = Rect("Mat Row " + i, list, new Vector2(0f, yMin), new Vector2(1f, yMax),
                        Vector2.zero, Vector2.zero);
                    Img("Mat Slot", row, "slot_empty", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                        new Vector2(16f, 0f), new Vector2(28f, 28f));
                    Txt("Mat Text", row, "Nguyên liệu " + (i + 1), 14, Color.white, new Vector2(0f, 0f), new Vector2(1f, 1f),
                        new Vector2(36f, 0f), new Vector2(-4f, 0f), TextAlignmentOptions.MidlineLeft);
                }
            }
        }

        void AdjustForgeQuantity(int delta)
        {
            int maxQty = GetCurrentMaxForgeQuantity();
            forgeQuantity = Mathf.Clamp(forgeQuantity + delta, 1, Mathf.Max(1, maxQty));
            lastForgeStatus = null;
            UpdateForgeLayout();
        }

        void SetForgeQuantityMax()
        {
            forgeQuantity = Mathf.Max(1, GetCurrentMaxForgeQuantity());
            lastForgeStatus = null;
            UpdateForgeLayout();
        }

        int GetCurrentMaxForgeQuantity()
        {
            if (tab != 0 || playerInventory == null) return 1;
            if (selected < 0 || selected >= filteredForgeRecipes.Count) return 1;
            return Mathf.Clamp(CraftingRecipeCatalog.GetMaxCraftable(filteredForgeRecipes[selected], playerInventory), 1, 99);
        }

        string GetForgeKeyAtIndex(int index)
        {
            if (tab == 0)
                return index >= 0 && index < filteredForgeRecipes.Count ? filteredForgeRecipes[index].outputItemId : null;
            return index >= 0 && index < forgeEquipmentItems.Count && forgeEquipmentItems[index] != null
                ? forgeEquipmentItems[index].ItemId : null;
        }

        int FindForgeIndexByKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return -1;
            if (tab == 0)
            {
                for (int i = 0; i < filteredForgeRecipes.Count; i++)
                    if (filteredForgeRecipes[i].outputItemId == key) return i;
                return -1;
            }
            for (int i = 0; i < forgeEquipmentItems.Count; i++)
                if (forgeEquipmentItems[i] != null && forgeEquipmentItems[i].ItemId == key) return i;
            return -1;
        }

        void RebuildForgeDataLists(ItemDatabase db)
        {
            filteredForgeRecipes.Clear();
            forgeEquipmentItems.Clear();

            if (tab == 0)
            {
                var allRecipes = CraftingRecipeCatalog.Recipes;
                for (int i = 0; i < allRecipes.Count; i++)
                {
                    CraftingRecipe r = allRecipes[i];
                    ItemData output = db != null ? db.Get(r.outputItemId) : null;
                    if (output == null) continue;
                    if (MatchesForgeFilter(output, forgeFilter))
                        filteredForgeRecipes.Add(r);
                }
                return;
            }

            var seen = new HashSet<string>();
            if (playerEquipment != null)
            {
                EquipmentSlot[] slots = { EquipmentSlot.MainHand, EquipmentSlot.OffHand, EquipmentSlot.Armor, EquipmentSlot.Helmet, EquipmentSlot.Accessory };
                for (int i = 0; i < slots.Length; i++)
                {
                    ItemData eq = playerEquipment.GetEquipped(slots[i]);
                    if (eq == null || !eq.IsEquipment) continue;
                    if (tab == 2 && eq.Durability <= 0) continue;
                    if (seen.Add(eq.ItemId))
                        forgeEquipmentItems.Add(eq);
                }
            }
            if (playerInventory != null)
            {
                foreach (InventoryStack stack in playerInventory.Stacks)
                {
                    ItemData item = stack != null ? stack.Item : null;
                    if (item == null || !item.IsEquipment) continue;
                    if (tab == 2 && item.Durability <= 0) continue;
                    if (seen.Add(item.ItemId))
                        forgeEquipmentItems.Add(item);
                }
            }
        }

        static bool MatchesForgeFilter(ItemData item, int filter)
        {
            if (filter == 0 || item == null) return true;
            if (filter == 1) return item.Category == ItemCategory.Weapon;
            if (filter == 2) return item.Category == ItemCategory.Armor || item.Category == ItemCategory.Helmet || item.Category == ItemCategory.Accessory;
            return item.Category == ItemCategory.Consumable;
        }

        void ExecuteForgeAction()
        {
            if (playerInventory == null) return;

            if (tab == 0)
            {
                if (selected < 0 || selected >= filteredForgeRecipes.Count) return;
                CraftingRecipe recipe = filteredForgeRecipes[selected];
                selectedForgeKey = recipe.outputItemId;
                CraftingRecipeCatalog.TryCraft(recipe, playerInventory, playerQuests, Mathf.Max(1, forgeQuantity), out string msg);
                lastForgeStatus = msg;
                UpdateForgeLayout(msg);
                return;
            }

            if (selected < 0 || selected >= forgeEquipmentItems.Count) return;
            ItemData item = forgeEquipmentItems[selected];
            if (item == null) return;
            selectedForgeKey = item.ItemId;

            if (tab == 1)
            {
                ForgeEnhancementCatalog.TryEnhance(item, playerInventory, playerEquipment, playerQuests, out string msg);
                lastForgeStatus = msg;
                UpdateForgeLayout(msg);
            }
            else
            {
                ForgeEnhancementCatalog.TryRepair(item, playerInventory, playerEquipment, out string msg);
                lastForgeStatus = msg;
                UpdateForgeLayout(msg);
            }
        }

        void SetForgeMaterialRow(Transform list, int rowIndex, ItemData iconItem, string text, bool sufficient)
        {
            if (list == null) return;
            Transform row = list.Find("Mat Row " + rowIndex);
            if (row == null) return;
            row.gameObject.SetActive(true);
            Transform slot = row.Find("Mat Slot");
            if (slot != null)
            {
                slot.gameObject.SetActive(iconItem != null);
                if (iconItem != null) ShowItemIcon(slot, iconItem, 0, showBadges: false);
            }
            Transform label = row.Find("Mat Text");
            if (label != null)
            {
                TMP_Text tmp = label.GetComponent<TMP_Text>();
                tmp.text = text;
                tmp.color = sufficient ? new Color(0.56f, 0.94f, 0.65f) : new Color(1f, 0.48f, 0.48f);
                if (label is RectTransform lrt)
                    lrt.offsetMin = new Vector2(iconItem != null ? 36f : 4f, 0f);
            }
        }

        void HideUnusedForgeMaterialRows(Transform list, int usedCount)
        {
            if (list == null) return;
            for (int i = usedCount; i < 4; i++)
            {
                Transform row = list.Find("Mat Row " + i);
                if (row != null) row.gameObject.SetActive(false);
            }
        }

        static string FormatItemFullStats(ItemData item, int enhanceLevel = 0)
        {
            if (item == null) return "—";
            var lines = new List<string>();
            int atk = ForgeEnhancementCatalog.GetEnhancedIntStat(item.AttackBonus, enhanceLevel);
            int mag = ForgeEnhancementCatalog.GetEnhancedIntStat(item.MagicPowerBonus, enhanceLevel);
            int def = ForgeEnhancementCatalog.GetEnhancedIntStat(item.DefenseBonus, enhanceLevel);
            int mdef = ForgeEnhancementCatalog.GetEnhancedIntStat(item.MagicDefenseBonus, enhanceLevel);
            int hp = ForgeEnhancementCatalog.GetEnhancedIntStat(item.HPBonus, enhanceLevel);
            int mp = ForgeEnhancementCatalog.GetEnhancedIntStat(item.ManaBonus, enhanceLevel);

            if (atk != 0) lines.Add("Tấn công: +" + atk);
            if (mag != 0) lines.Add("Phép thuật: +" + mag);
            if (def != 0) lines.Add("Phòng thủ: +" + def);
            if (mdef != 0) lines.Add("Kháng phép: +" + mdef);
            if (hp != 0) lines.Add("HP tối đa: +" + hp);
            if (mp != 0) lines.Add("Mana tối đa: +" + mp);
            if (item.CritRateBonus > 0f) lines.Add($"Chí mạng: +{item.CritRateBonus * 100f:0.#}%");
            if (item.CritDamageBonus > 0f) lines.Add($"ST chí mạng: +{item.CritDamageBonus * 100f:0.#}%");
            if (item.AttackSpeedBonus > 0f) lines.Add($"Tốc đánh: +{item.AttackSpeedBonus * 100f:0.#}%");
            if (item.MoveSpeedBonus > 0f) lines.Add($"Tốc chạy: +{item.MoveSpeedBonus:0.##}");
            if (item.Durability > 0) lines.Add("Độ bền tối đa: " + item.Durability);
            if (item.IsConsumable)
            {
                if (!string.IsNullOrEmpty(item.Description)) lines.Add(item.Description);
                if (item.EffectDuration > 0f) lines.Add($"Hiệu lực: {item.EffectDuration:0.#} giây");
                if (item.Cooldown > 0f) lines.Add($"Hồi chiêu: {item.Cooldown:0.#} giây");
            }
            return lines.Count > 0 ? string.Join("\n", lines) : (string.IsNullOrEmpty(item.Description) ? "—" : item.Description);
        }

        static string FormatEnhancementPreviewStats(ItemData item, int curLevel, int nextLevel)
        {
            if (item == null) return "—";
            var lines = new List<string>();
            AppendEnhancedStatLine(lines, "Tấn công", item.AttackBonus, curLevel, nextLevel);
            AppendEnhancedStatLine(lines, "Phép thuật", item.MagicPowerBonus, curLevel, nextLevel);
            AppendEnhancedStatLine(lines, "Phòng thủ", item.DefenseBonus, curLevel, nextLevel);
            AppendEnhancedStatLine(lines, "Kháng phép", item.MagicDefenseBonus, curLevel, nextLevel);
            AppendEnhancedStatLine(lines, "HP tối đa", item.HPBonus, curLevel, nextLevel);
            AppendEnhancedStatLine(lines, "Mana tối đa", item.ManaBonus, curLevel, nextLevel);
            if (lines.Count == 0)
                return FormatItemFullStats(item, curLevel);
            return string.Join("\n", lines);
        }

        static void AppendEnhancedStatLine(List<string> lines, string label, int baseVal, int curLevel, int nextLevel)
        {
            if (baseVal <= 0) return;
            int cur = ForgeEnhancementCatalog.GetEnhancedIntStat(baseVal, curLevel);
            if (nextLevel <= curLevel)
            {
                lines.Add($"{label}: +{cur}");
                return;
            }
            int next = ForgeEnhancementCatalog.GetEnhancedIntStat(baseVal, nextLevel);
            int delta = next - cur;
            lines.Add($"{label}: {cur}  →  {next} (+{delta})");
        }

        void UpdateForgeLayout(string overrideStatus = null)
        {
            if (body == null) return;
            Transform inventory = body.Find("Forge Inventory");
            Transform detail = body.Find("Forge Details");
            if (inventory == null || detail == null) return;

            ItemDatabase db = playerInventory != null ? playerInventory.Database : null;
            ItemData goldItem = db != null ? db.Get(PlayerInventory.GoldItemId) : null;

            // Update popup title & top tabs
            if (title != null)
            {
                title.text = tab == 0 ? "LÒ RÈN - CHẾ TẠO TRANG BỊ"
                    : tab == 1 ? "LÒ RÈN - CƯỜNG HÓA TRANG BỊ"
                    : "LÒ RÈN - SỬA CHỮA ĐỘ BỀN";
            }
            for (int i = 0; i < 3; i++)
            {
                Transform t = body.Find("Forge Tabs/Tab " + i);
                if (t != null) t.GetComponent<Image>().sprite = SpriteFor(i == tab ? "tab_active" : "tab_inactive");
            }

            // Update inventory heading & category filters
            Transform heading = inventory.Find("Inventory Heading");
            if (heading != null)
            {
                heading.GetComponent<TMP_Text>().text = tab == 0 ? "CÔNG THỨC CHẾ TẠO"
                    : tab == 1 ? "TRANG BỊ SỞ HỮU"
                    : "VŨ KHÍ / TRANG BỊ";
            }

            Transform filtersRoot = inventory.Find("Forge Filters");
            if (filtersRoot != null)
            {
                filtersRoot.gameObject.SetActive(tab == 0);
                for (int i = 0; i < 4; i++)
                {
                    Transform f = filtersRoot.Find("Filter " + i);
                    if (f != null) f.GetComponent<Image>().sprite = SpriteFor(i == forgeFilter ? "tab_active" : "tab_inactive");
                }
            }

            RebuildForgeDataLists(db);
            int totalEntries = tab == 0 ? filteredForgeRecipes.Count : forgeEquipmentItems.Count;

            // Restore selection by key so crafting/enhancing/repairing does not jump selection
            if (!string.IsNullOrEmpty(selectedForgeKey))
            {
                int found = FindForgeIndexByKey(selectedForgeKey);
                if (found >= 0)
                {
                    selected = found;
                    forgePage = found / 5;
                }
                else
                {
                    selectedForgeKey = null;
                }
            }

            forgePage = Mathf.Clamp(forgePage, 0, Mathf.Max(0, (totalEntries - 1) / 5));
            if (selected < 0 && totalEntries > 0) selected = forgePage * 5;
            if (selected >= totalEntries || selected < forgePage * 5 || selected >= (forgePage + 1) * 5)
                selected = totalEntries > 0 ? forgePage * 5 : -1;
            selectedForgeKey = GetForgeKeyAtIndex(selected);

            // Populate 5 rows (preserving user-edited RectTransforms in Scene Canvas)
            for (int i = 0; i < 5; i++)
            {
                Transform row = inventory.Find("Weapon Row " + i);
                if (row == null) continue;

                int index = forgePage * 5 + i;
                ItemData item = null;
                string displayName = "—";
                int badgeCount = 0;

                if (tab == 0 && index < filteredForgeRecipes.Count)
                {
                    CraftingRecipe r = filteredForgeRecipes[index];
                    item = db != null ? db.Get(r.outputItemId) : null;
                    if (item != null)
                    {
                        displayName = item.ItemName;
                        badgeCount = playerInventory != null ? playerInventory.CountOf(item.ItemId) : 0;
                    }
                }
                else if (tab != 0 && index < forgeEquipmentItems.Count)
                {
                    item = forgeEquipmentItems[index];
                    if (item != null)
                    {
                        int lvl = playerEquipment != null ? playerEquipment.GetEnhancementLevel(item) : 0;
                        bool equipped = playerEquipment != null && playerEquipment.IsEquipped(item);
                        if (tab == 1)
                        {
                            string lvlTag = lvl > 0 ? $" +{lvl}" : "";
                            string eqTag = equipped ? "\n<size=11><color=#FFD36E>[ĐANG MẶC]</color></size>" : "";
                            displayName = item.ItemName + lvlTag + eqTag;
                        }
                        else
                        {
                            int curDur = playerEquipment != null ? playerEquipment.GetDurability(item) : item.Durability;
                            int effMax = playerEquipment != null ? playerEquipment.GetMaxDurability(item) : item.Durability;
                            string durColor = curDur <= 0 ? "#FF6666" : (curDur < effMax ? "#FFD36E" : "#80E89B");
                            displayName = $"{item.ItemName}\n<size=12><color={durColor}>Độ bền: {curDur}/{effMax}</color></size>";
                        }
                    }
                }

                row.GetComponent<Image>().sprite = SpriteFor(item != null && index == selected ? "row_selected" : "row_normal");
                Button button = row.GetComponent<Button>();
                if (button != null) button.interactable = item != null;
                Transform label = row.Find("Weapon Name");
                if (label != null) label.GetComponent<TMP_Text>().text = displayName;
                Transform slot = row.Find("Empty Weapon Slot");
                if (slot != null) ShowItemIcon(slot, item, badgeCount, showBadges: true, showOwnedCheck: tab == 0, isCatalogPreview: tab == 0);
            }

            UpdatePageLabel(inventory, forgePage, totalEntries, 5);

            // Populate Details Panel
            Transform selectedSlot = detail.Find("Empty Selected Item");
            Transform nameObj = detail.Find("Selected Weapon Name");
            Transform fromObj = detail.Find("Upgrade From");
            Transform toObj = detail.Find("Upgrade To");
            Transform arrowObj = detail.Find("Upgrade Arrow");
            Transform qtyBar = detail.Find("Forge Quantity Bar");
            Transform statsHeading = detail.Find("Stats Card/Stats Heading");
            Transform statsObj = detail.Find("Stats Card/Stats Values");
            Transform matHeading = detail.Find("Materials Card/Materials Heading");
            Transform matPlainObj = detail.Find("Materials Card/Materials Values");
            Transform matList = detail.Find("Materials Card/Materials List");
            Transform statusObj = detail.Find("Status");
            Transform actionObj = detail.Find("Action");

            if (matPlainObj != null) matPlainObj.gameObject.SetActive(false);

            bool canAct = false;
            string defaultStatus = string.Empty;
            string actionLabel = tab == 0 ? "CHẾ TẠO" : tab == 1 ? "CƯỜNG HÓA" : "SỬA CHỮA";

            if (tab == 0)
            {
                CraftingRecipe chosenRecipe = selected >= 0 && selected < filteredForgeRecipes.Count ? filteredForgeRecipes[selected] : null;
                ItemData chosen = chosenRecipe != null && db != null ? db.Get(chosenRecipe.outputItemId) : null;
                int maxCraft = chosenRecipe != null ? CraftingRecipeCatalog.GetMaxCraftable(chosenRecipe, playerInventory) : 1;
                forgeQuantity = Mathf.Clamp(forgeQuantity, 1, Mathf.Max(1, maxCraft));

                if (selectedSlot != null) ShowItemIcon(selectedSlot, chosen, 0, showBadges: true, showOwnedCheck: true, isCatalogPreview: true);
                if (nameObj != null)
                {
                    int owned = chosen != null && playerInventory != null ? playerInventory.CountOf(chosen.ItemId) : 0;
                    nameObj.GetComponent<TMP_Text>().text = chosen != null
                        ? $"{chosen.ItemName}\n<size=13><color=#C8D2E0>Cấp yêu cầu: {chosen.RequiredLevel}  •  {chosen.Rarity}  •  Đang có: {owned}</color></size>"
                        : "Chọn công thức";
                }
                if (fromObj != null) fromObj.gameObject.SetActive(false);
                if (toObj != null) toObj.gameObject.SetActive(false);
                if (arrowObj != null) arrowObj.gameObject.SetActive(false);
                if (qtyBar != null)
                {
                    qtyBar.gameObject.SetActive(chosenRecipe != null);
                    Transform qv = qtyBar.Find("Qty Value");
                    if (qv != null) qv.GetComponent<TMP_Text>().text = "×" + forgeQuantity;
                }

                if (statsHeading != null) statsHeading.GetComponent<TMP_Text>().text = "CHỈ SỐ VẬT PHẨM";
                if (statsObj != null) statsObj.GetComponent<TMP_Text>().text = FormatItemFullStats(chosen);

                if (matHeading != null) matHeading.GetComponent<TMP_Text>().text = "NGUYÊN LIỆU CẦN THIẾT";
                int rowIdx = 0;
                if (chosenRecipe != null && playerInventory != null && db != null)
                {
                    for (int i = 0; i < chosenRecipe.ingredients.Length && rowIdx < 3; i++)
                    {
                        CraftingIngredient ing = chosenRecipe.ingredients[i];
                        if (ing == null || string.IsNullOrEmpty(ing.itemId) || ing.quantity <= 0) continue;
                        ItemData mat = db.Get(ing.itemId);
                        int need = ing.quantity * forgeQuantity;
                        int owned = playerInventory.CountOf(ing.itemId);
                        string matName = mat != null ? mat.ItemName : ing.itemId;
                        SetForgeMaterialRow(matList, rowIdx++, mat, $"{matName}: {owned} / {need}", owned >= need);
                    }
                    int totalGold = chosenRecipe.goldCost * forgeQuantity;
                    if (totalGold > 0 && rowIdx < 4)
                    {
                        int ownedGold = playerInventory.Gold;
                        SetForgeMaterialRow(matList, rowIdx++, goldItem, $"Vàng: {ownedGold:N0} / {totalGold:N0}", ownedGold >= totalGold);
                    }
                }
                HideUnusedForgeMaterialRows(matList, rowIdx);

                string reason = string.Empty;
                canAct = chosenRecipe != null && CraftingRecipeCatalog.CanCraft(chosenRecipe, playerInventory, forgeQuantity, out reason);
                defaultStatus = chosenRecipe == null ? "Chọn một vật phẩm để chế tạo."
                    : (canAct ? "Đủ nguyên liệu — sẵn sàng chế tạo!" : reason);
                actionLabel = forgeQuantity > 1 ? $"CHẾ TẠO (×{forgeQuantity})" : "CHẾ TẠO";
            }
            else if (tab == 1)
            {
                ItemData chosen = selected >= 0 && selected < forgeEquipmentItems.Count ? forgeEquipmentItems[selected] : null;
                int curLevel = chosen != null && playerEquipment != null ? playerEquipment.GetEnhancementLevel(chosen) : 0;
                bool isMax = curLevel >= ForgeEnhancementCatalog.MaxEnhancementLevel;
                int nextLevel = isMax ? curLevel : curLevel + 1;
                bool equipped = chosen != null && playerEquipment != null && playerEquipment.IsEquipped(chosen);

                if (selectedSlot != null) ShowItemIcon(selectedSlot, chosen, 0, showBadges: true, showOwnedCheck: false, isCatalogPreview: false);
                if (nameObj != null)
                {
                    string eqText = equipped ? "  <size=13><color=#FFD36E>[ĐANG MẶC]</color></size>" : "  <size=13><color=#9AA6B8>[TRONG TÚI]</color></size>";
                    nameObj.GetComponent<TMP_Text>().text = chosen != null ? chosen.ItemName + eqText : "Chưa có trang bị";
                }
                if (qtyBar != null) qtyBar.gameObject.SetActive(false);
                if (fromObj != null)
                {
                    fromObj.gameObject.SetActive(chosen != null);
                    fromObj.GetComponent<TMP_Text>().text = $"CẤP +{curLevel}";
                }
                if (arrowObj != null) arrowObj.gameObject.SetActive(chosen != null && !isMax);
                if (toObj != null)
                {
                    toObj.gameObject.SetActive(chosen != null);
                    toObj.GetComponent<TMP_Text>().text = isMax ? "TỐI ĐA" : $"+{nextLevel}";
                }

                if (statsHeading != null) statsHeading.GetComponent<TMP_Text>().text = isMax ? "CHỈ SỐ TỐI ĐA" : "CHỈ SỐ SAU CƯỜNG HÓA";
                if (statsObj != null) statsObj.GetComponent<TMP_Text>().text = FormatEnhancementPreviewStats(chosen, curLevel, nextLevel);

                if (matHeading != null) matHeading.GetComponent<TMP_Text>().text = "CHI PHÍ CƯỜNG HÓA";
                int rowIdx = 0;
                if (chosen != null && !isMax && playerInventory != null && db != null)
                {
                    ForgeEnhancementCost cost = ForgeEnhancementCatalog.GetEnhancementCost(chosen, curLevel);
                    ItemData mat = db.Get(cost.MaterialItemId);
                    int ownedMat = playerInventory.CountOf(cost.MaterialItemId);
                    string matName = mat != null ? mat.ItemName : cost.MaterialItemId;
                    SetForgeMaterialRow(matList, rowIdx++, mat, $"{matName}: {ownedMat} / {cost.MaterialQuantity}", ownedMat >= cost.MaterialQuantity);
                    int ownedGold = playerInventory.Gold;
                    SetForgeMaterialRow(matList, rowIdx++, goldItem, $"Vàng: {ownedGold:N0} / {cost.GoldCost:N0}", ownedGold >= cost.GoldCost);
                }
                else if (chosen != null && isMax)
                {
                    SetForgeMaterialRow(matList, rowIdx++, null, $"Đã đạt cấp tối đa (+{ForgeEnhancementCatalog.MaxEnhancementLevel}).", true);
                }
                HideUnusedForgeMaterialRows(matList, rowIdx);

                string reason = string.Empty;
                canAct = chosen != null && ForgeEnhancementCatalog.CanEnhance(chosen, curLevel, playerInventory, out reason);
                defaultStatus = chosen == null ? "Không có trang bị nào để cường hóa."
                    : (canAct ? $"Sẵn sàng cường hóa lên +{nextLevel} (tỷ lệ 100%)." : reason);
                actionLabel = isMax ? "ĐÃ TỐI ĐA" : $"CƯỜNG HÓA (+{nextLevel})";
            }
            else
            {
                ItemData chosen = selected >= 0 && selected < forgeEquipmentItems.Count ? forgeEquipmentItems[selected] : null;
                ForgeRepairPreview preview = chosen != null && playerEquipment != null
                    ? ForgeEnhancementCatalog.GetRepairPreview(chosen, playerEquipment)
                    : default;
                int curDur = preview.CurrentDurability;
                int curMax = preview.CurrentMaxDurability;
                int baseMax = preview.BaseMaxDurability;
                bool needsRepair = chosen != null && curDur < curMax;
                bool equipped = chosen != null && playerEquipment != null && playerEquipment.IsEquipped(chosen);

                if (selectedSlot != null) ShowItemIcon(selectedSlot, chosen, 0, showBadges: true, showOwnedCheck: false, isCatalogPreview: false);
                if (nameObj != null)
                {
                    string eqText = equipped ? "  <size=13><color=#FFD36E>[ĐANG MẶC]</color></size>" : "  <size=13><color=#9AA6B8>[TRONG TÚI]</color></size>";
                    nameObj.GetComponent<TMP_Text>().text = chosen != null ? chosen.ItemName + eqText : "Chưa có trang bị";
                }
                if (qtyBar != null) qtyBar.gameObject.SetActive(false);
                if (fromObj != null)
                {
                    fromObj.gameObject.SetActive(chosen != null);
                    fromObj.GetComponent<TMP_Text>().text = chosen != null ? $"{curDur}/{curMax}" : "";
                }
                if (arrowObj != null) arrowObj.gameObject.SetActive(needsRepair);
                if (toObj != null)
                {
                    toObj.gameObject.SetActive(chosen != null);
                    toObj.GetComponent<TMP_Text>().text = needsRepair ? $"{preview.NewMaxDurability}/{preview.NewMaxDurability}" : "100%";
                }

                if (statsHeading != null) statsHeading.GetComponent<TMP_Text>().text = "TRẠNG THÁI ĐỘ BỀN";
                if (statsObj != null)
                {
                    TMP_Text st = statsObj.GetComponent<TMP_Text>();
                    if (chosen == null) st.text = "—";
                    else
                    {
                        int pct = curMax > 0 ? Mathf.RoundToInt(100f * curDur / curMax) : 100;
                        string cond = curDur <= 0 ? "<color=#FF6666>ĐÃ HỎNG (Cần sửa để dùng)</color>"
                            : (needsRepair ? "<color=#FFD36E>Bị mòn</color>" : "<color=#80E89B>Đầy độ bền hiện tại</color>");
                        string maxInfo = curMax < baseMax
                            ? $"Độ bền: {curDur}/{curMax} (gốc {baseMax}) · {pct}%"
                            : $"Độ bền: {curDur}/{curMax} ({pct}%)";
                        string lossPreview = needsRepair && preview.MaxDurabilityLoss > 0
                            ? $"\nSau sửa: <color=#FFD36E>{preview.NewMaxDurability}/{preview.NewMaxDurability}</color> <color=#FF9966>(-{preview.MaxDurabilityLoss} tối đa)</color>"
                            : (preview.AtMinimumCap ? "\n<color=#FF9966>Đã chạm ngưỡng cũ — cường hóa để hồi 100% gốc</color>" : "");
                        int lvl = playerEquipment != null ? playerEquipment.GetEnhancementLevel(chosen) : 0;
                        st.text = $"{maxInfo}\nTình trạng: {cond}{lossPreview}\n" + FormatItemFullStats(chosen, lvl);
                    }
                }

                if (matHeading != null) matHeading.GetComponent<TMP_Text>().text = "CHI PHÍ SỬA CHỮA";
                int rowIdx = 0;
                int repairCost = 0;
                string reason = string.Empty;
                canAct = chosen != null && ForgeEnhancementCatalog.CanRepair(chosen, playerEquipment, playerInventory, out repairCost, out reason);
                if (chosen != null)
                {
                    if (needsRepair)
                    {
                        int ownedGold = playerInventory != null ? playerInventory.Gold : 0;
                        SetForgeMaterialRow(matList, rowIdx++, goldItem, $"Phí sửa: {ownedGold:N0} / {repairCost:N0} Vàng", ownedGold >= repairCost);
                        if (preview.MaxDurabilityLoss > 0)
                            SetForgeMaterialRow(matList, rowIdx++, null, $"Hao hụt tối đa: -{preview.MaxDurabilityLoss} ({curMax} → {preview.NewMaxDurability})", true);
                    }
                    else
                    {
                        SetForgeMaterialRow(matList, rowIdx++, null, "Độ bền hiện tại đã đầy — không cần sửa.", true);
                    }
                }
                HideUnusedForgeMaterialRows(matList, rowIdx);

                defaultStatus = chosen == null ? "Không có trang bị nào có độ bền."
                    : (canAct ? $"Sửa về {preview.NewMaxDurability}/{preview.NewMaxDurability} với {repairCost:N0} Vàng." : reason);
                actionLabel = needsRepair ? $"SỬA ({repairCost:N0} VÀNG)" : "ĐỘ BỀN ĐẦY";
            }

            if (statusObj != null)
                statusObj.GetComponent<TMP_Text>().text = !string.IsNullOrEmpty(overrideStatus) ? overrideStatus : defaultStatus;

            if (actionObj != null)
            {
                Button btn = actionObj.GetComponent<Button>();
                if (btn != null) btn.interactable = canAct;
                Transform label = actionObj.Find("Label");
                if (label != null) label.GetComponent<TMP_Text>().text = actionLabel;
            }
        }

        void BindWaystoneLayout()
        {
            Transform layout = body != null ? body.Find("Memorial Layout") : null;
            if (layout == null || !boundPopupRoots.Add(layout.GetInstanceID())) return;
            Transform list = layout.Find("Blessings");
            if (list != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    int idx = i;
                    Transform row = list.Find("Blessing Row " + i);
                    if (row == null) continue;
                    Button btn = row.GetComponent<Button>();
                    if (btn == null) btn = row.gameObject.AddComponent<Button>();
                    btn.targetGraphic = row.GetComponent<Image>();
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() => { selected = idx; UpdateWaystoneLayout(); });
                }
            }
            Transform action = layout.Find("Blessing Details/Memorial Action");
            if (action != null && action.GetComponent<Button>() != null)
            {
                action.GetComponent<Button>().onClick.RemoveAllListeners();
                action.GetComponent<Button>().onClick.AddListener(ApplyWaystoneBlessing);
            }
        }

        void UpdateWaystoneLayout(string feedback = null)
        {
            Transform layout = body != null ? body.Find("Memorial Layout") : null;
            if (layout == null) return;
            if (selected < 0 || selected > 2) selected = 0;

            string[] names = { "HỒI PHỤC HÀNH TRANG", "PHƯỚC LÀNH CHIẾN Ý", "PHƯỚC LÀNH HỘ THÂN" };
            Transform heading = layout.Find("Blessings/Memorial Heading");
            if (heading != null) heading.GetComponent<TMP_Text>().text = "CỔNG HỒI HƯƠNG";

            for (int i = 0; i < 3; i++)
            {
                Transform row = layout.Find("Blessings/Blessing Row " + i);
                if (row != null && row.GetComponent<Image>() != null)
                    row.GetComponent<Image>().sprite = SpriteFor(i == selected ? "row_selected" : "row_normal");
                Transform label = layout.Find("Blessings/Blessing Name " + i);
                if (label != null && label.GetComponent<TMP_Text>() != null)
                    label.GetComponent<TMP_Text>().text = names[i];
            }

            int cleared = (WorldMapProgress.IsCleared("crypt") ? 1 : 0)
                + (WorldMapProgress.IsCleared("spider") ? 1 : 0)
                + (WorldMapProgress.IsCleared("demon") ? 1 : 0)
                + (WorldMapProgress.IsCleared("moon") ? 1 : 0)
                + (WorldMapProgress.IsCleared("eye") ? 1 : 0);

            string progressLine = $"TIẾN ĐỘ ĐƯỜNG VỀ NHÀ: {cleared} / 5 HẦM NGỤC\n"
                + $"• Hầm Mộ Cổ: {(WorldMapProgress.IsCleared("crypt") ? "Đã vượt" : "Chưa vượt")}\n\n";

            string detailDesc = selected == 0
                ? "HỒI PHỤC HÀNH TRANG\nHồi đầy 100% HP, Mana, Thể lực và sửa độ bền vũ khí đang trang bị."
                : selected == 1
                ? "PHƯỚC LÀNH CHIẾN Ý\nTăng +8 Tấn công trong 5 phút để chinh phục hầm ngục."
                : "PHƯỚC LÀNH HỘ THÂN\nTăng +8 Phòng thủ trong 5 phút để sống sót trước Boss.";

            if (!string.IsNullOrEmpty(feedback))
                detailDesc += "\n\n" + feedback;

            Transform info = layout.Find("Blessing Details/Memorial Info");
            if (info != null && info.GetComponent<TMP_Text>() != null)
                info.GetComponent<TMP_Text>().text = progressLine + detailDesc;

            Transform btnLabel = layout.Find("Blessing Details/Memorial Action/Label");
            if (btnLabel != null && btnLabel.GetComponent<TMP_Text>() != null)
                btnLabel.GetComponent<TMP_Text>().text = selected == 0 ? "HỒI ĐẦY HP / MANA" : "NHẬN PHƯỚC LÀNH";
        }

        void ApplyWaystoneBlessing()
        {
            if (playerStats == null) BindPlayerStats();
            if (playerStats == null) return;

            if (selected == 0)
            {
                playerStats.RestoreHealth(playerStats.MaxHealth);
                playerStats.RestoreMana(playerStats.MaxMana);
                playerStats.RestoreFullStamina();
                if (playerEquipment != null) playerEquipment.RepairAllEquippedWeapons();
                UpdateWaystoneLayout("Đã hồi đầy HP/Mana/Thể lực và sửa độ bền vũ khí!");
            }
            else if (selected == 1)
            {
                playerStats.AddTimedBuff(ItemEffectType.IncreaseAttack, 8f, 300f);
                UpdateWaystoneLayout("Đã nhận +8 Tấn công (5 phút)!");
            }
            else
            {
                playerStats.AddTimedBuff(ItemEffectType.IncreaseDefense, 8f, 300f);
                UpdateWaystoneLayout("Đã nhận +8 Phòng thủ (5 phút)!");
            }
        }

        void BuildShell()
        {
            if (root != null && frame != null && body != null && title != null) return;
            Transform existing = transform.Find("Popup Canvas - Combat");
            if (existing == null) existing = transform.Find("Stele Service Popup Canvas");
            if (existing != null)
            {
                root = existing.gameObject;
                frame = existing.Find("Popup Frame") as RectTransform;
                body = frame != null ? frame.Find("Popup Body") as RectTransform : null;
                Transform existingTitle = frame != null ? frame.Find("Title") : null;
                title = existingTitle != null ? existingTitle.GetComponent<TMP_Text>() : null;
                if (frame != null && body != null && title != null) return;
            }
            root = Rect("Stele Service Popup Canvas", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            // This is a regular panel under the existing UI - Rough Frame Canvas.
            // A nested Canvas hid the popup in Scene view and added no value here;
            // the parent Canvas and GraphicRaycaster already handle rendering/input.
            Image shade = root.AddComponent<Image>(); shade.color = new Color(.02f, .03f, .05f, .78f);
            Button shadeButton = root.AddComponent<Button>(); shadeButton.transition = Selectable.Transition.None; shadeButton.onClick.AddListener(Close);
            frame = Rect("Popup Frame", root.transform, new Vector2(.5f,.5f), new Vector2(.5f,.5f), Vector2.zero, new Vector2(1080,680));
            frame.localScale = Vector3.one * 1.28f;
            Image frameImage = frame.gameObject.AddComponent<Image>(); frameImage.type = Image.Type.Sliced;
            Button blocker = frame.gameObject.AddComponent<Button>(); blocker.transition = Selectable.Transition.None; blocker.onClick.AddListener(delegate { });
            Img("Title Crest", frame, "crest_top", new Vector2(.5f,1), new Vector2(.5f,1), new Vector2(0,-4), new Vector2(124,68));
            Img("Title Banner", frame, "title_banner", new Vector2(.5f,1), new Vector2(.5f,1), new Vector2(0,-18), new Vector2(620,86));
            title = Txt("Title", frame, "BIA", 27, Gold, new Vector2(.12f,1), new Vector2(.88f,1), new Vector2(0,-72), new Vector2(0,-24), TextAlignmentOptions.Center);
            Btn("Close", frame, "×", "btn_close_red", new Vector2(1,1), new Vector2(1,1), new Vector2(-48,-38), new Vector2(48,48), Close);
            body = Rect("Popup Body", frame, Vector2.zero, Vector2.one, new Vector2(40,38), new Vector2(-40,-112));
        }

        void SelectPopupCanvas(Service selectedService)
        {
            string canvasName = "Popup Canvas - " + selectedService;
            Transform selectedCanvas = transform.Find(canvasName);
            if (selectedCanvas == null) return;
            foreach (Transform child in transform)
                if (child.name.StartsWith("Popup Canvas - ")) child.gameObject.SetActive(false);
            root = selectedCanvas.gameObject;
            frame = selectedCanvas.Find("Popup Frame") as RectTransform;
            body = frame != null ? frame.Find("Popup Body") as RectTransform : null;
            Transform titleObject = frame != null ? frame.Find("Title") : null;
            title = titleObject != null ? titleObject.GetComponent<TMP_Text>() : null;
        }

        public void PreviewPopupCanvas(string serviceName)
        {
            if (!System.Enum.TryParse(serviceName, out Service previewService)) return;
            SelectPopupCanvas(previewService);
            if (root == null || frame == null || body == null || title == null) return;
            service = previewService;
            SetStaticLayoutVisibility(service);
            title.text = service == Service.Combat ? "BIA CHIEN DAU" :
                service == Service.Forge ? "LO REN - NANG CAP VU KHI" :
                service == Service.Magic ? "BIA PHU THUY" :
                service == Service.Trade ? "BIA GIAO THUONG" :
                service == Service.Quest ? "BIA NHIEM VU" : "QUANG TRUONG TUONG NIEM";
            root.SetActive(true);
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        }

        public void HidePopupPreviews()
        {
            foreach (Transform child in transform)
                if (child.name.StartsWith("Popup Canvas - ")) child.gameObject.SetActive(false);
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        }

        void BindCloseForCurrentPopup()
        {
            if (root == null || frame == null) return;
            Transform close = frame.Find("Close");
            if (close == null || !boundPopupRoots.Add(close.GetInstanceID())) return;
            Button button = close.GetComponent<Button>();
            if (button != null)
            {
                button.onClick.RemoveListener(Close);
                button.onClick.AddListener(Close);
            }
        }

        void Rebuild()
        {
            if (service == Service.Forge && body.Find("Forge Inventory") != null)
            {
                SetStaticLayoutVisibility(Service.Forge);
                return;
            }
            if (service == Service.Magic && body.Find("Magic Layout") != null)
            {
                SetStaticLayoutVisibility(Service.Magic);
                return;
            }
            if (service == Service.Trade && body.Find("Trade Layout") != null)
            {
                SetStaticLayoutVisibility(Service.Trade);
                UpdateTradeLayout();
                return;
            }
            if (service == Service.Quest && body.Find("Quest Layout") != null)
            {
                SetStaticLayoutVisibility(Service.Quest);
                UpdateQuestLayout();
                return;
            }
            if (service == Service.Combat && body.Find("Combat Layout") != null)
            {
                SetStaticLayoutVisibility(Service.Combat);
                UpdateCombatLayout();
                return;
            }
            if (service == Service.Memorial)
            {
                if (body.Find("Memorial Layout") == null) Memorial();
                SetStaticLayoutVisibility(Service.Memorial);
                return;
            }
            for (int i=body.childCount-1;i>=0;i--) Destroy(body.GetChild(i).gameObject);
            switch(service)
            {
                case Service.Combat: Combat(); break;
                case Service.Quest: Quest(); break;
                case Service.Trade: Trade(); break;
                case Service.Magic: Magic(); break;
                case Service.Forge: Forge(); break;
                default: Memorial(); break;
            }
        }

        void MakePageControls(Transform parent, bool forge)
        {
            if (parent.Find("Item Pages") != null) return;
            RectTransform pages = Rect("Item Pages", parent, new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(12, 4), new Vector2(-12, 38));
            Btn("Previous", pages, "‹", "tab_inactive", new Vector2(0, 0), new Vector2(.24f, 1),
                Vector2.zero, Vector2.zero, delegate
                {
                    if (forge) { forgePage = Mathf.Max(0, forgePage - 1); selected = -1; selectedForgeKey = null; forgeQuantity = 1; lastForgeStatus = null; UpdateForgeLayout(); }
                    else { tradePage = Mathf.Max(0, tradePage - 1); selected = -1; UpdateTradeLayout(); }
                });
            Txt("Page Label", pages, "1 / 1", 15, Color.white, new Vector2(.25f, 0), new Vector2(.75f, 1),
                Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            Btn("Next", pages, "›", "tab_inactive", new Vector2(.76f, 0), new Vector2(1, 1),
                Vector2.zero, Vector2.zero, delegate
                {
                    if (forge) { forgePage++; selected = -1; selectedForgeKey = null; forgeQuantity = 1; lastForgeStatus = null; UpdateForgeLayout(); }
                    else { tradePage++; selected = -1; UpdateTradeLayout(); }
                });
        }

        void UpdatePageLabel(Transform parent, int page, int count, int pageSize)
        {
            if (parent == null) return;
            Transform label = parent.Find("Item Pages/Page Label");
            if (label != null) label.GetComponent<TMP_Text>().text = (page + 1) + " / " + Mathf.Max(1, (count + pageSize - 1) / pageSize);
        }

        void ShowItemIcon(Transform slot, ItemData item, int count, bool showBadges = true, bool showOwnedCheck = false, bool isCatalogPreview = false)
        {
            Transform iconTransform = slot.Find("Runtime Item Icon");
            Image icon;
            if (iconTransform == null)
            {
                GameObject go = new GameObject("Runtime Item Icon", typeof(RectTransform), typeof(Image));
                RectTransform rect = (RectTransform)go.transform;
                rect.SetParent(slot, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(7, 7);
                rect.offsetMax = new Vector2(-7, -7);
                icon = go.GetComponent<Image>();
                icon.preserveAspect = true;
                icon.raycastTarget = false;
            }
            else icon = iconTransform.GetComponent<Image>();
            icon.sprite = item != null ? item.Icon : null;
            icon.enabled = icon.sprite != null;
            Transform existing = slot.Find("Runtime Item Count");
            TMP_Text quantity = existing != null ? existing.GetComponent<TMP_Text>() :
                Txt("Runtime Item Count", slot, "", 15, Color.white, Vector2.zero, Vector2.one,
                    new Vector2(2, 2), new Vector2(-4, -2), TextAlignmentOptions.BottomRight);
            quantity.text = count > 1 ? count.ToString() : "";

            if (showBadges)
            {
                int owned = item != null && playerInventory != null ? playerInventory.CountOf(item.ItemId) : 0;
                ItemSlotBadgeHelper.Apply(
                    slot,
                    item,
                    playerEquipment,
                    showEquippedBadge: !isCatalogPreview,
                    showOwnedCheck: showOwnedCheck,
                    ownedCount: owned,
                    font: quantity.font,
                    isCatalogPreview: isCatalogPreview);
            }
            else
            {
                ItemSlotBadgeHelper.Apply(slot, null);
            }
        }

        void SetStaticLayoutVisibility(Service show)
        {
            Transform magic = body.Find("Magic Layout");
            Transform forgeTabs = body.Find("Forge Tabs");
            Transform forgeInventory = body.Find("Forge Inventory");
            Transform forgeDetails = body.Find("Forge Details");
            Transform trade = body.Find("Trade Layout");
            Transform quest = body.Find("Quest Layout");
            Transform combat = body.Find("Combat Layout");
            Transform memorial = body.Find("Memorial Layout");
            if (magic != null) magic.gameObject.SetActive(show == Service.Magic);
            if (forgeTabs != null) forgeTabs.gameObject.SetActive(show == Service.Forge);
            if (forgeInventory != null) forgeInventory.gameObject.SetActive(show == Service.Forge);
            if (forgeDetails != null) forgeDetails.gameObject.SetActive(show == Service.Forge);
            if (trade != null) trade.gameObject.SetActive(show == Service.Trade);
            if (quest != null) quest.gameObject.SetActive(show == Service.Quest);
            if (combat != null) combat.gameObject.SetActive(show == Service.Combat);
            if (memorial != null) memorial.gameObject.SetActive(show == Service.Memorial);
        }

        void Combat()
        {
            SetFrame("popup_frame_steel_cyan");
            RectTransform layout = Rect("Combat Layout", body, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform profile = Panel("Combat Summary", layout, "panel_inset_dark", new Vector2(0,0), new Vector2(.30f,1), new Vector2(0,0), new Vector2(-10,0));
            RectTransform upgrades = Panel("Upgrade List", layout, "panel_inset_dark", new Vector2(.30f,0), Vector2.one, new Vector2(8,0), Vector2.zero);
            Txt("Summary Heading", profile, "DIEM NANG CAP", 18, Gold, new Vector2(.05f,1), new Vector2(.95f,1), new Vector2(0,-48), new Vector2(0,-12), TextAlignmentOptions.Center);
            Txt("Points Value", profile, "—", 38, Color.white, new Vector2(.05f,.64f), new Vector2(.95f,.84f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            Txt("Points Source", profile, "Diem nhan khi hoan thanh\nham nguc", 17, Color.white, new Vector2(.08f,.48f), new Vector2(.92f,.64f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            Img("Points Divider", profile, "divider_ornate", new Vector2(.08f,.42f), new Vector2(.92f,.46f), Vector2.zero, Vector2.zero);
            Txt("Combat Note", profile, "Moi lan nang cap ton 250 diem.\n\nDu lieu hien tai la minh hoa.", 15, new Color(.78f,.84f,.92f), new Vector2(.09f,.17f), new Vector2(.91f,.40f), Vector2.zero, Vector2.zero, TextAlignmentOptions.TopLeft);
            Txt("Upgrade Heading", upgrades, "NANG CAP THUOC TINH", 20, Gold, new Vector2(.04f,1), new Vector2(.96f,1), new Vector2(0,-40), new Vector2(0,-8), TextAlignmentOptions.Center);
            string[] names = { "TAN CONG", "PHONG THU", "SINH LUC", "NANG LUONG", "CHI MANG" };
            string[] values = { "Cap 15  |  +10 sat thuong", "Cap 15  |  +8 giap", "Cap 15  |  +50 HP toi da", "Cap 15  |  +20 Mana toi da", "Cap 15  |  +2%" };
            for (int i = 0; i < names.Length; i++)
            {
                float top = -48 - i * 76;
                RectTransform row = Panel("Upgrade Row " + i, upgrades, i == 0 ? "row_selected" : "row_normal", new Vector2(.035f,1), new Vector2(.965f,1), new Vector2(0,top-68), new Vector2(0,top));
                Txt("Stat Name", row, names[i], 17, Gold, new Vector2(.04f,.52f), new Vector2(.53f,.95f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);
                Txt("Stat Value", row, values[i], 14, Color.white, new Vector2(.04f,.12f), new Vector2(.56f,.52f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);
                Btn("Upgrade Action", row, "NANG CAP (250)", "btn_ornate_teal", new Vector2(.59f,.17f), new Vector2(.98f,.83f), Vector2.zero, Vector2.zero, delegate { });
            }
        }

        void Quest()
        {
            SetFrame("popup_frame_brass");
            RectTransform layout = Rect("Quest Layout", body, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform tabs = Rect("Quest Tabs", layout, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -44), Vector2.zero);
            string[] tabLabels = { "NHIỆM VỤ CHÍNH", "NHIỆM VỤ PHỤ" };
            for (int i = 0; i < tabLabels.Length; i++)
                Btn("Tab " + i, tabs, tabLabels[i], i == tab ? "tab_active" : "tab_inactive",
                    new Vector2(i * .5f, 0), new Vector2((i + 1) * .5f, 1), new Vector2(4, 1), new Vector2(-4, -1), delegate { });

            RectTransform list = Panel("Quest List", layout, "panel_inset_dark",
                new Vector2(0, 0), new Vector2(.44f, 1), Vector2.zero, new Vector2(-10, -56));
            RectTransform detail = Panel("Quest Details", layout, "panel_light",
                new Vector2(.45f, 0), new Vector2(1, 1), new Vector2(8, 0), new Vector2(0, -56));
            Txt("List Heading", list, "DANH SÁCH NHIỆM VỤ", 16, Gold,
                new Vector2(.04f, 1), new Vector2(.96f, 1), new Vector2(0, -34), new Vector2(0, -6), TextAlignmentOptions.Center);

            string[][] questNames =
            {
                new[] { "GIẢI CỨU LÀNG", "KHÁM PHÁ HANG ĐỘNG", "TÌM DẤU VẾT", "DỌN SẠCH QUÁI VẬT", "ĐƯA HÀNG ĐẾN LÀNG" },
                new[] { "THU THẬP DƯỢC THẢO", "SĂN SÓI ĐỒNG", "TÌM NGƯỜI MẤT TÍCH", "GIAO HÀNG", "TÌM DI VẬT CỔ" }
            };
            for (int i = 0; i < 5; i++)
            {
                float top = -48 - i * 72;
                RectTransform row = Rect("Quest Row " + i, list,
                    new Vector2(.035f, 1), new Vector2(.965f, 1), new Vector2(0, top - 62), new Vector2(0, top));
                Image background = row.gameObject.AddComponent<Image>();
                background.sprite = SpriteFor(i == selected ? "row_selected" : "row_normal");
                background.type = Image.Type.Sliced;
                Button button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = background;
                button.transition = Selectable.Transition.None;
                Txt("Quest Name", row, questNames[tab][i], 15, Gold,
                    new Vector2(.06f, 0), new Vector2(.95f, 1), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);
            }

            Txt("Quest Name", detail, questNames[tab][Mathf.Clamp(selected, 0, 4)], 22, new Color(.24f, .17f, .11f),
                new Vector2(.05f, 1), new Vector2(.95f, 1), new Vector2(0, -42), new Vector2(0, -8), TextAlignmentOptions.Center);
            Img("Quest Divider", detail, "divider_ornate",
                new Vector2(.06f, .87f), new Vector2(.94f, .90f), Vector2.zero, Vector2.zero);
            Txt("Quest Description", detail, "", 15, new Color(.22f, .17f, .12f),
                new Vector2(.07f, .66f), new Vector2(.93f, .86f), Vector2.zero, Vector2.zero, TextAlignmentOptions.TopLeft);
            Txt("Objectives Heading", detail, "MỤC TIÊU", 18, new Color(.27f, .16f, .10f),
                new Vector2(.07f, .59f), new Vector2(.93f, .65f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);
            Txt("Quest Objectives", detail, "", 15, new Color(.22f, .17f, .12f),
                new Vector2(.07f, .39f), new Vector2(.93f, .59f), Vector2.zero, Vector2.zero, TextAlignmentOptions.TopLeft);
            Txt("Rewards Heading", detail, "PHẦN THƯỞNG", 18, new Color(.27f, .16f, .10f),
                new Vector2(.07f, .31f), new Vector2(.93f, .38f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);
            Txt("Quest Rewards", detail, "", 16, new Color(.22f, .17f, .12f),
                new Vector2(.07f, .20f), new Vector2(.93f, .30f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);
            Txt("Quest Status", detail, "", 11, new Color(.30f, .43f, .34f),
                new Vector2(.06f, .13f), new Vector2(.94f, .18f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            Btn("Accept Action", detail, "NHẬN NHIỆM VỤ", "btn_ornate_teal",
                new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-145, 8), new Vector2(290, 48), delegate { });
        }

        void Trade()
        {
            SetFrame("popup_frame_brass");
            RectTransform layout = Rect("Trade Layout", body, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform tabBar = Rect("Trade Tabs", layout, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -44), Vector2.zero);
            string[] tabLabels = { "MUA", "BÁN", "TRAO ĐỔI" };
            for (int i = 0; i < tabLabels.Length; i++)
                Btn("Tab " + i, tabBar, tabLabels[i], i == tab ? "tab_active" : "tab_inactive",
                    new Vector2(i / 3f, 0), new Vector2((i + 1) / 3f, 1), new Vector2(4, 1), new Vector2(-4, -1), delegate { });

            RectTransform inventory = Panel("Player Inventory", layout, "panel_inset_dark",
                new Vector2(0, 0), new Vector2(.57f, 1), Vector2.zero, new Vector2(-12, -56));
            RectTransform detail = Panel("Trade Details", layout, "panel_card",
                new Vector2(.58f, 0), new Vector2(1, 1), new Vector2(10, 0), new Vector2(0, -56));
            Txt("Inventory Heading", inventory, "HÒM ĐỒ CỦA BẠN", 18, Gold,
                new Vector2(.04f, 1), new Vector2(.96f, 1), new Vector2(0, -38), new Vector2(0, -8), TextAlignmentOptions.Center);

            RectTransform filters = Rect("Inventory Filters", inventory,
                new Vector2(.03f, 1), new Vector2(.97f, 1), new Vector2(0, -88), new Vector2(0, -48));
            string[] filterLabels = { "TẤT CẢ", "TRANG BỊ", "TIÊU HAO", "NGUYÊN LIỆU" };
            for (int i = 0; i < filterLabels.Length; i++)
                Btn("Filter " + i, filters, filterLabels[i], i == 0 ? "tab_active" : "tab_inactive",
                    new Vector2(i / 4f, 0), new Vector2((i + 1) / 4f, 1), new Vector2(2, 1), new Vector2(-2, -1), delegate { });

            float cell = 76, gap = 16, left = 28, top = -108;
            for (int i = 0; i < 16; i++)
            {
                int row = i / 4, col = i % 4;
                float x = left + col * (cell + gap), y = top - row * (cell + gap);
                Btn("Item Slot " + i, inventory, "", i == selected ? "slot_selected" : "slot_empty",
                    new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y - cell), new Vector2(cell, cell), delegate { });
            }

            Txt("Mode Heading", detail, "CHI TIẾT TRAO ĐỔI", 20, Gold,
                new Vector2(.05f, 1), new Vector2(.95f, 1), new Vector2(0, -42), new Vector2(0, -8), TextAlignmentOptions.Center);
            RectTransform offered = Panel("Offered Item Card", detail, "panel_inset_dark",
                new Vector2(.05f, .58f), new Vector2(.95f, .84f), Vector2.zero, Vector2.zero);
            Txt("Offered Item Heading", offered, "VẬT PHẨM TRAO ĐỔI", 15, Gold,
                new Vector2(.04f, 1), new Vector2(.96f, 1), new Vector2(0, -30), new Vector2(0, -6), TextAlignmentOptions.Center);
            Image itemSlot = Img("Selected Item Slot", offered, "slot_empty",
                new Vector2(.08f, .12f), new Vector2(.08f, .12f), Vector2.zero, new Vector2(64, 64));
            itemSlot.type = Image.Type.Simple; itemSlot.preserveAspect = true;
            Txt("Selected Item Name", offered, "Chưa chọn vật phẩm", 17, Color.white,
                new Vector2(.24f, .12f), new Vector2(.94f, .88f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);

            RectTransform requirements = Panel("Trade Requirements", detail, "panel_inset_dark",
                new Vector2(.05f, .18f), new Vector2(.95f, .54f), Vector2.zero, Vector2.zero);
            Txt("Requirements Heading", requirements, "TRAO ĐỔI YÊU CẦU", 17, Gold,
                new Vector2(.04f, 1), new Vector2(.96f, 1), new Vector2(0, -32), new Vector2(0, -6), TextAlignmentOptions.Center);
            for (int i = 0; i < 2; i++)
            {
                float y = .67f - i * .38f;
                Image requirementSlot = Img("Requirement Slot " + i, requirements, "slot_empty",
                    new Vector2(.10f, y), new Vector2(.10f, y), Vector2.zero, new Vector2(42, 42));
                requirementSlot.type = Image.Type.Simple; requirementSlot.preserveAspect = true;
                Txt("Requirement Label " + i, requirements, i == 0 ? "Vật phẩm cần" : "Phí giao dịch",
                    15, Color.white, new Vector2(.25f, y - .06f), new Vector2(.78f, y + .06f), Vector2.zero, Vector2.zero,
                    TextAlignmentOptions.MidlineLeft);
                Txt("Requirement Value " + i, requirements, "—",
                    16, Gold, new Vector2(.78f, y - .06f), new Vector2(.94f, y + .06f), Vector2.zero, Vector2.zero,
                    TextAlignmentOptions.MidlineRight);
            }
            Txt("Trade Status", detail, "Chưa chọn vật phẩm. Dữ liệu giao dịch là minh họa.", 12,
                new Color(.7f, .85f, .78f), new Vector2(.05f, .12f), new Vector2(.95f, .18f), Vector2.zero, Vector2.zero,
                TextAlignmentOptions.Center);
            Btn("Primary Action", detail, "ĐĂNG TIN TRAO ĐỔI", "btn_ornate_gold",
                new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-145, 10), new Vector2(290, 48), delegate { });
        }

        void Magic()
        {
            SetFrame("popup_frame_steel_cyan");
            RectTransform layout = Rect("Magic Layout", body, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform book = Panel("Spell Grid", layout, "panel_inset_dark",
                new Vector2(0, 0), new Vector2(.53f, 1), new Vector2(0, 0), new Vector2(-10, 0));
            RectTransform detail = Panel("Spell Details", layout, "panel_card",
                new Vector2(.55f, 0), new Vector2(1, 1), new Vector2(8, 0), Vector2.zero);

            Txt("Spell Heading", book, "CHIÊU PHÉP", 20, Color.white,
                new Vector2(.04f, 1), new Vector2(.96f, 1), new Vector2(0, -45), new Vector2(0, -8), TextAlignmentOptions.Center);

            string[] labels = { "HỎA CẦU", "ICE SHARD", "HỒ CHÂN", "ĐỘI THÁP", "HỖN PHÁP", "HỎA CẦU", "TRẬY SẤU", "CHẤT PHÚC" };
            float cell = 80, gapX = 18, gapY = 22, left = 34, top = -62;
            for (int i = 0; i < 12; i++)
            {
                int index = i;
                int row = i / 3, col = i % 3;
                float x = left + col * (cell + gapX), y = top - row * (cell + gapY);
                bool locked = i >= 8;
                Button slot = Btn("Spell Slot " + i, book, "",
                    locked ? "slot_locked" : (i == selected ? "slot_selected" : "slot_empty"),
                    new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y - cell), new Vector2(cell, cell),
                    delegate { if (!locked) { selected = index; Rebuild(); } });
                slot.interactable = !locked;
                if (!locked)
                    Txt("Spell Label", slot.transform, labels[i], 10, Color.white,
                        new Vector2(.02f, 0), new Vector2(.98f, .34f), new Vector2(0, 3), Vector2.zero, TextAlignmentOptions.Center);
            }

            Btn("Page Previous", book, "", "icon_page_prev", new Vector2(0, 0), new Vector2(0, 0), new Vector2(34, 8), new Vector2(36, 36), delegate { });
            Txt("Page Label", book, "5: 1/2", 16, Color.white,
                new Vector2(.37f, 0), new Vector2(.63f, 0), new Vector2(0, 9), new Vector2(0, 35), TextAlignmentOptions.Center);
            Btn("Page Next", book, "", "icon_page_next", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-70, 8), new Vector2(36, 36), delegate { });

            Txt("Detail Heading", detail, "THÔNG TIN CHI TIẾT", 22, Color.white,
                new Vector2(.04f, 1), new Vector2(.96f, 1), new Vector2(0, -44), new Vector2(0, -8), TextAlignmentOptions.Center);
            Image selectedSpellSlot = Img("Selected Spell Slot", detail, "slot_empty",
                new Vector2(.13f, .71f), new Vector2(.13f, .71f), Vector2.zero, new Vector2(64, 64));
            selectedSpellSlot.type = Image.Type.Simple;
            selectedSpellSlot.preserveAspect = true;
            Txt("Spell Name", detail, SpellName(selected) + " - CẤP 5", 22, Gold,
                new Vector2(.27f, .78f), new Vector2(.96f, .95f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);
            Txt("Spell Description", detail, "Phép thuật gây sát thương lên mục tiêu trong phạm vi.", 14, Color.white,
                new Vector2(.27f, .67f), new Vector2(.96f, .81f), Vector2.zero, Vector2.zero, TextAlignmentOptions.TopLeft);
            Txt("Spell Stats", detail, "Sát thương: 250  →  280\nMana tiêu hao: 100", 18, Color.white,
                new Vector2(.06f, .48f), new Vector2(.94f, .64f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);
            Img("Stats Divider", detail, "divider_ornate",
                new Vector2(.06f, .45f), new Vector2(.94f, .48f), Vector2.zero, Vector2.zero);
            Txt("Upgrade Heading", detail, "YÊU CẦU NÂNG CẤP", 19, Color.white,
                new Vector2(.04f, .39f), new Vector2(.96f, .45f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);

            string[] requirements = { "x5", "x1", "30" };
            string[] requirementSprites = { "slot_empty", "slot_empty", "slot_empty" };
            for (int i = 0; i < requirements.Length; i++)
            {
                float x = .06f + i * .17f;
                Image requirement = Img("Requirement " + i, detail, requirementSprites[i], new Vector2(x, .28f), new Vector2(x, .28f), Vector2.zero, new Vector2(58, 56));
                requirement.type = Image.Type.Simple;
                requirement.preserveAspect = true;
                Txt("Requirement Count " + i, detail, requirements[i], 13, Color.white,
                    new Vector2(x, .25f), new Vector2(x, .25f), new Vector2(35, 1), new Vector2(22, 18), TextAlignmentOptions.BottomRight);
            }
            Img("Gold Icon", detail, "icon_coin", new Vector2(.66f, .29f), new Vector2(.66f, .29f), Vector2.zero, new Vector2(28, 28));
            Txt("Gold Requirement", detail, "200\nVÀNG", 15, Gold,
                new Vector2(.72f, .23f), new Vector2(.96f, .34f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);
            Txt("Status", detail, "Dữ liệu nâng cấp minh họa.", 11, new Color(.7f, .85f, .78f),
                new Vector2(.05f, .15f), new Vector2(.95f, .20f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            Btn("Upgrade Action", detail, "NÂNG CẤP", "btn_ornate_teal",
                new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-150, 56), new Vector2(300, 50), delegate { });
            Btn("Learn Action", detail, "HỌC", "btn_blue",
                new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-100, 4), new Vector2(200, 44), delegate { });
        }

void Forge()
{
    SetFrame("popup_frame_steel_gold");

    RectTransform inventory = Panel("Forge Inventory", body, "panel_inset_dark",
        new Vector2(0, 0), new Vector2(.33f, 1), new Vector2(0, 0), new Vector2(-10, 0));
    RectTransform detail = Rect("Forge Details", body,
        new Vector2(.33f, 0), new Vector2(1, 1), new Vector2(8, 0), Vector2.zero);

    Txt("Inventory Heading", inventory, "VŨ KHÍ CỦA BẠN", 19, Gold,
        new Vector2(.04f, 1), new Vector2(.96f, 1), new Vector2(0, -48), new Vector2(0, -10),
        TextAlignmentOptions.Center);

    string[] weapons = { "THANH KIẾM DŨNG SĨ", "KIẾM SẮT", "RÌU CHIẾN", "KHIÊN ĐỒNG", "CUNG GỖ" };
    for (int i = 0; i < weapons.Length; i++)
    {
        int index = i;
        float top = -56 - i * 76;
        Button row = Btn("Weapon Row " + i, inventory, "",
            i == selected ? "row_selected" : "row_normal",
            new Vector2(.04f, 1), new Vector2(.96f, 1),
            new Vector2(0, top - 68), new Vector2(0, top),
            delegate { selected = index; actionUsed = false; Rebuild(); });

        Img("Empty Weapon Slot", row.transform, i == selected ? "slot_selected" : "slot_empty",
            new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(34, 0), new Vector2(48, 48));
        Txt("Weapon Name", row.transform, weapons[i], 15, Color.white,
            new Vector2(0, 0), new Vector2(1, 1), new Vector2(70, 0), new Vector2(-8, 0),
            TextAlignmentOptions.MidlineLeft);
    }

    Image emptyItem = Img("Empty Selected Item", detail, "slot_empty",
        new Vector2(.15f, .77f), new Vector2(.15f, .77f), Vector2.zero, new Vector2(88, 88));
    emptyItem.type = Image.Type.Simple;
    emptyItem.preserveAspect = true;

    Txt("Selected Weapon Name", detail, weapons[Mathf.Clamp(selected, 0, weapons.Length - 1)],
        21, Gold, new Vector2(.30f, .77f), new Vector2(.96f, .95f),
        Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);
    Txt("Upgrade From", detail, "CẤP +5", 18, Color.white,
        new Vector2(.30f, .64f), new Vector2(.52f, .77f),
        Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);
    Img("Upgrade Arrow", detail, "icon_arrow_right_green",
        new Vector2(.55f, .65f), new Vector2(.62f, .76f), Vector2.zero, Vector2.zero);
    Txt("Upgrade To", detail, "+6", 20, Color.white,
        new Vector2(.64f, .64f), new Vector2(.82f, .77f),
        Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);

    RectTransform stats = Panel("Stats Card", detail, "panel_card",
        new Vector2(.035f, .27f), new Vector2(.48f, .59f), new Vector2(0, 0), new Vector2(0, 0));
    RectTransform materials = Panel("Materials Card", detail, "panel_card",
        new Vector2(.52f, .27f), new Vector2(.965f, .59f), new Vector2(0, 0), new Vector2(0, 0));

    Txt("Stats Heading", stats, "CHỈ SỐ", 18, Gold,
        new Vector2(.04f, .7f), new Vector2(.96f, .98f), Vector2.zero, Vector2.zero,
        TextAlignmentOptions.Center);
    Txt("Stats Values", stats, "TẤN CÔNG\n150  ->  180",
        17, Color.white, new Vector2(.06f, .12f), new Vector2(.94f, .72f),
        Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);

    Txt("Materials Heading", materials, "NGUYÊN LIỆU CẦN THIẾT", 16, Gold,
        new Vector2(.03f, .7f), new Vector2(.97f, .98f), Vector2.zero, Vector2.zero,
        TextAlignmentOptions.Center);
    Txt("Materials Values", materials, "ĐÁ CƯỜNG HÓA   5 / 10\nVÀNG     1000 / 2000",
        15, Color.white, new Vector2(.06f, .12f), new Vector2(.94f, .7f),
        Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);

    Action(detail, "NÂNG CẤP", "btn_ornate_gold");
}

        void Memorial()
        {
            SetFrame("popup_frame_brass");
            RectTransform layout = Rect("Memorial Layout", body, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform list = Panel("Blessings", layout, "panel_card", new Vector2(0,0), new Vector2(.42f,1), new Vector2(0,0), new Vector2(-10,0));
            RectTransform detail = Panel("Blessing Details", layout, "panel_light", new Vector2(.42f,0), Vector2.one, new Vector2(10,0), Vector2.zero);
            string[] names = { "LOI KHAN BINH AN", "TUONG NIEM ANH HUNG", "PHUOC LANH CHIEN BINH" };
            Txt("Memorial Heading", list, "TUONG NIEM", 19, Gold, new Vector2(.04f,1), new Vector2(.96f,1), new Vector2(0,-44), new Vector2(0,-10), TextAlignmentOptions.Center);
            for (int i = 0; i < names.Length; i++)
            {
                float top = -52 - i * 74;
                Panel("Blessing Row " + i, list, i == 0 ? "row_selected" : "row_normal", new Vector2(.04f,1), new Vector2(.96f,1), new Vector2(0,top-64), new Vector2(0,top));
                Txt("Blessing Name " + i, list, names[i], 15, Gold, new Vector2(.09f,1), new Vector2(.38f,1), new Vector2(0,top-62), new Vector2(0,top+2), TextAlignmentOptions.MidlineLeft);
            }
            Txt("Memorial Info", detail, "LOI KHAN BINH AN\n\nHieu ung minh hoa: tang tinh than\nThoi luong: 5 phut\n\nXem loi khan va tuong niem cac anh hung.\n\nPhan thuong se duoc ket noi voi du lieu game sau.", 18, new Color(.22f,.17f,.12f), new Vector2(.09f,.27f), new Vector2(.91f,.91f), Vector2.zero, Vector2.zero, TextAlignmentOptions.TopLeft);
            Btn("Memorial Action", detail, "NHAN PHUOC LANH", "btn_ornate_gold", new Vector2(.5f,0), new Vector2(.5f,0), new Vector2(-132,12), new Vector2(264,52), delegate { });
        }

        void Tabs(string[] labels)
        {
            RectTransform bar=Rect("Tabs",body,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-47),Vector2.zero);
            for(int i=0;i<labels.Length;i++)
            {
                int ix=i;
                Btn("Tab "+i,bar,labels[i],i==tab?"tab_active":"tab_inactive",new Vector2(i/(float)labels.Length,0),new Vector2((i+1)/(float)labels.Length,1),new Vector2(4,1),new Vector2(-4,-1),delegate{tab=ix;selected=0;Rebuild();});
            }
        }

        void Rows(RectTransform panel,string[] names,float height,string icon)
        {
            for(int i=0;i<names.Length;i++)
            {
                int ix=i; float y=-10-i*height;
                Button row=Btn("Entry "+i,panel,"",i==selected?"row_selected":"row_normal",new Vector2(.03f,1),new Vector2(.97f,1),new Vector2(0,y),new Vector2(0,y-height+6),delegate{selected=ix;Rebuild();});
                Img("Icon",row.transform,icon,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(30,0),new Vector2(42,42));
                Txt("Name",row.transform,names[i],17,Color.white,new Vector2(0,0),new Vector2(1,1),new Vector2(68,0),new Vector2(-6,0),TextAlignmentOptions.MidlineLeft);
            }
        }

        void Grid(RectTransform panel,string[] names,int cols,int rows,float cell,float gap,float panelWidth)
        {
            float left=(panelWidth-(cols*cell+(cols-1)*gap))*.5f;
            string[] slots={"slot_rare","slot_uncommon","slot_common","slot_epic"};
            for(int i=0;i<names.Length;i++)
            {
                int ix=i; float x=left+(i%cols)*(cell+gap); float y=-84-(i/cols)*(cell+gap);
                RectTransform fill=Rect("Item Fill "+i,panel,new Vector2(0,1),new Vector2(0,1),new Vector2(x,y),new Vector2(cell,cell));
                Image fillImage=fill.gameObject.AddComponent<Image>();fillImage.color=new Color(.055f,.07f,.09f,.95f);
                Button slot=Btn("Item "+i,panel,"",i==selected?"slot_selected":slots[i%slots.Length],new Vector2(0,1),new Vector2(0,1),new Vector2(x,y),new Vector2(cell,cell),delegate{selected=ix;Rebuild();});
                Txt("Glyph",slot.transform,names[i].Substring(0,1).ToUpperInvariant(),17,new Color(.98f,.83f,.56f),Vector2.zero,Vector2.one,new Vector2(3,3),new Vector2(-3,-3),TextAlignmentOptions.Center);
                Txt("Count",slot.transform,(i+2).ToString(),12,Color.white,new Vector2(1,0),new Vector2(1,0),new Vector2(-24,1),new Vector2(22,17),TextAlignmentOptions.BottomRight);
            }
        }

        void Action(RectTransform panel,string label,string button)
        {
            string message=actionUsed?"Đã xác nhận demo • không trừ vật phẩm.":"Dữ liệu/công thức hiện là minh họa.";
            Txt("Status",panel,message,14,new Color(.62f,.88f,.72f),new Vector2(.06f,.13f),new Vector2(.94f,.21f),Vector2.zero,Vector2.zero,TextAlignmentOptions.Center);
            Btn("Action",panel,actionUsed?"ĐÃ XÁC NHẬN":label,button,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-132,12),new Vector2(264,52),delegate{actionUsed=true;Rebuild();});
        }

        void SetFrame(string name){Image image=frame.GetComponent<Image>();image.sprite=SpriteFor(name);image.type=Image.Type.Sliced;}
        string Selected(string[] a){return a.Length==0?string.Empty:a[Mathf.Clamp(selected,0,a.Length-1)];}
        Sprite SpriteFor(string name){if(spriteNames==null||kitSprites==null)return null;for(int i=0;i<spriteNames.Length&&i<kitSprites.Length;i++)if(spriteNames[i]==name)return kitSprites[i];return null;}
        RectTransform Rect(string name,Transform parent,Vector2 amin,Vector2 amax,Vector2 omin,Vector2 omax)
        {
            GameObject go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);RectTransform rt=(RectTransform)go.transform;rt.anchorMin=amin;rt.anchorMax=amax;
            if(amin==amax){rt.anchoredPosition=omin;rt.sizeDelta=omax;}else{rt.offsetMin=omin;rt.offsetMax=omax;}return rt;
        }
        RectTransform Panel(string name,Transform parent,string sprite,Vector2 amin,Vector2 amax,Vector2 omin,Vector2 omax)
        {
            RectTransform rt=Rect(name,parent,amin,amax,omin,omax);Image image=rt.gameObject.AddComponent<Image>();image.sprite=SpriteFor(sprite);image.type=Image.Type.Sliced;return rt;
        }
        Image Img(string name,Transform parent,string sprite,Vector2 amin,Vector2 amax,Vector2 omin,Vector2 omax)
        {
            RectTransform rt=Rect(name,parent,amin,amax,omin,omax);Image image=rt.gameObject.AddComponent<Image>();image.sprite=SpriteFor(sprite);image.type=Image.Type.Sliced;image.raycastTarget=false;return image;
        }
        TMP_Text Txt(string name,Transform parent,string value,int size,Color color,Vector2 amin,Vector2 amax,Vector2 omin,Vector2 omax,TextAlignmentOptions align)
        {
            RectTransform rt=Rect(name,parent,amin,amax,omin,omax);TMP_Text t=rt.gameObject.AddComponent<TextMeshProUGUI>();t.text=value;t.fontSize=size;t.color=color;t.alignment=align;t.textWrappingMode=TextWrappingModes.Normal;t.raycastTarget=false;return t;
        }
        Button Btn(string name,Transform parent,string label,string sprite,Vector2 amin,Vector2 amax,Vector2 omin,Vector2 omax,UnityEngine.Events.UnityAction action)
        {
            RectTransform rt=Rect(name,parent,amin,amax,omin,omax);Image image=rt.gameObject.AddComponent<Image>();image.sprite=SpriteFor(sprite);image.type=Image.Type.Sliced;
            Button b=rt.gameObject.AddComponent<Button>();b.targetGraphic=image;b.onClick.AddListener(action);
            if(!string.IsNullOrEmpty(label))Txt("Label",rt,label,16,Color.white,Vector2.zero,Vector2.one,new Vector2(5,2),new Vector2(-5,-2),TextAlignmentOptions.Center);
            return b;
        }
    }
}
