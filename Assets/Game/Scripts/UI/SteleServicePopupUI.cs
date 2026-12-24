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
        PlayerSpellbook playerSpellbook;
        int tradeFilter;
        int tradePage;
        int forgeFilter;
        int forgePage;
        int magicPage;
        int forgeQuantity = 1;
        string selectedForgeKey;
        string lastForgeStatus;
        int tradeQuantity = 1;
        string selectedTradeKey;
        string lastTradeStatus;
        string selectedMagicId;
        string lastMagicStatus;
        int combatWeaponFilter;
        string selectedCombatSkillId;
        string lastCombatStatus;
        int questPage;
        string selectedQuestId;
        string lastQuestStatus;
        readonly int[] pendingStatDeltas = new int[DungeonMerchant.Player.PlayerStats.StatAxisCount];
        readonly List<ItemData> displayedItems = new List<ItemData>();
        readonly List<CraftingRecipe> filteredForgeRecipes = new List<CraftingRecipe>();
        readonly List<ItemData> forgeEquipmentItems = new List<ItemData>();
        readonly HashSet<int> boundPopupRoots = new HashSet<int>();
        Service service;
        string serviceTitle;
        static readonly Color Gold = new Color(1f, .76f, .33f);

        public bool IsOpen { get { return root != null && root.activeSelf; } }

        // Mô tả: Đăng ký Instance (singleton), dựng khung popup (BuildShell),
        //   ẩn mọi canvas 'Popup Canvas - ...' và root để popup chỉ hiện khi tương tác với bia.
        void Awake()
        {
            Instance = this;
            BuildShell();
            foreach (Transform child in transform)
                if (child.name.StartsWith("Popup Canvas - ")) child.gameObject.SetActive(false);
            if (root != null) root.SetActive(false);
        }
        // Mô tả: Hủy đăng ký mọi sự kiện Changed/StaminaChanged của túi đồ, trang bị, chỉ số,
        //   nhiệm vụ và sổ phép để tránh gọi vào object đã bị hủy.
        void OnDestroy()
        {
            if (playerInventory != null) playerInventory.Changed -= OnInventoryChanged;
            if (playerEquipment != null) playerEquipment.Changed -= OnInventoryChanged;
            if (playerStats != null) playerStats.Changed -= OnStatsChanged;
            if (playerStats != null) playerStats.StaminaChanged -= OnStaminaChanged;
            if (playerQuests != null) playerQuests.Changed -= OnQuestChanged;
            if (playerSpellbook != null) playerSpellbook.Changed -= OnSpellbookChanged;
            if (Instance == this) Instance = null;
        }
        // Mô tả: Mỗi khung: nhấn Cancel (Esc) thì đóng popup; khi đang mở Bia Phù Thủy hoặc tab Võ kỹ
        //   của Bia Chiến Lược thì kiểm tra phím gán nhanh kỹ năng vào ô 1-4.
        void Update()
        {
            if (!HubMenuHotkeys.IsActive && IsOpen && DungeonMerchant.Core.GameInputService.UIPressed("Cancel"))
            {
                Close();
                return;
            }
            if (IsOpen && service == Service.Magic)
                HandleMagicQuickBindKeys();
            else if (IsOpen && service == Service.Combat && tab == 0)
                HandleCombatQuickBindKeys();
        }

        // Mô tả: Đọc phím AssignSkill1..4; nếu có phím được nhấn thì gán võ kỹ đang chọn vào ô tương ứng
        //   (gọi ExecuteCombatEquip).
        void HandleCombatQuickBindKeys()
        {
            int keySlot = -1;
            for (int i = 0; i < 4; i++)
                if (DungeonMerchant.Core.GameInputService.UIPressed("AssignSkill" + (i + 1))) { keySlot = i; break; }
            if (keySlot >= 0)
                ExecuteCombatEquip(keySlot);
        }

        // Mô tả: Đọc phím AssignSkill1..4; nếu có phím được nhấn thì gán phép đang chọn vào ô tương ứng
        //   (gọi ExecuteMagicEquip).
        void HandleMagicQuickBindKeys()
        {
            int keySlot = -1;
            for (int i = 0; i < 4; i++)
                if (DungeonMerchant.Core.GameInputService.UIPressed("AssignSkill" + (i + 1))) { keySlot = i; break; }
            if (keySlot >= 0)
                ExecuteMagicEquip(keySlot);
        }
        // Mô tả: Đóng popup bia: ẩn tooltip đang hiện và tắt root canvas.
        public void Close()
        {
            DungeonMerchant.UI.UIHoverTooltip.Hide();
            if (root != null) root.SetActive(false);
        }

        // [TÌM] mở popup bia đá
        // [TIM] mo popup bia da
        // [BC-UI] Mở popup dịch vụ của bia đá (Nhiệm vụ, Giao thương, Lò rèn, Chiến lược, Phép thuật, Cổng dịch chuyển).
        // Mô tả: Mở popup đúng dịch vụ theo tên bia (gọi từ SteleInteractionController):
        //   'LÒ RÈN'→Forge, 'GIAO THƯƠNG'→Trade, 'NHIỆM VỤ'→Quest, 'PHÙ THỦY/PHÉP THUẬT'→Magic,
        //   'CHIẾN LƯỢC/CHIẾN ĐẤU'→Combat, còn lại→Cổng dịch chuyển (Memorial).
        //   Reset trạng thái chọn/trang/số lượng, bind dữ liệu người chơi, dựng + cập nhật layout,
        //   hiện popup, hiện gợi ý lần đầu và báo sự kiện 'service:<tên>' cho nhật ký nhiệm vụ.
        public void OpenFor(string value)
        {
            serviceTitle = string.IsNullOrEmpty(value) ? "BIA TƯƠNG TÁC" : value;
            DungeonMerchant.Core.AudioService.Cue("npc");
            string text = serviceTitle.ToUpperInvariant();
            service = text.Contains("LÒ RÈN") ? Service.Forge :
                text.Contains("GIAO THƯƠNG") ? Service.Trade :
                text.Contains("NHIỆM VỤ") ? Service.Quest :
                text.Contains("PHÉP THUẬT") || text.Contains("PHÙ THỦY") ? Service.Magic :
                text.Contains("CHIẾN LƯỢC") || text.Contains("CHIẾN ĐẤU") ? Service.Combat : Service.Memorial;
            if (service == Service.Combat) serviceTitle = "BIA CHIẾN LƯỢC";
            else if (service == Service.Magic) serviceTitle = "BIA PHÙ THỦY";
            else if (service == Service.Forge) serviceTitle = "LÒ RÈN - CHẾ TẠO TRANG BỊ";
            else if (service == Service.Trade) serviceTitle = "BIA GIAO THƯƠNG";
            else if (service == Service.Memorial) serviceTitle = "CỔNG DỊCH CHUYỂN";
            SelectPopupCanvas(service);
            DungeonMerchant.UI.FirstTimeHints.Show("stele-" + service.ToString().ToLowerInvariant());
            selected = -1; tab = 0; actionUsed = false;
            tradeFilter = 0; tradePage = 0; forgeFilter = 0; forgePage = 0; magicPage = 0;
            forgeQuantity = 1; selectedForgeKey = null; lastForgeStatus = null;
            tradeQuantity = 1; selectedTradeKey = null; lastTradeStatus = null;
            selectedMagicId = null; lastMagicStatus = null;
            combatWeaponFilter = 0; selectedCombatSkillId = null; lastCombatStatus = null;
            questPage = 0; selectedQuestId = null; lastQuestStatus = null;
            System.Array.Clear(pendingStatDeltas, 0, pendingStatDeltas.Length);
            BindPlayerInventory();
            BindPlayerStats();
            BindPlayerQuests();
            BindPlayerSpellbook();
            title.text = serviceTitle;
            Rebuild();
            BindCloseForCurrentPopup();
            if (service == Service.Forge && body.Find("Forge Inventory") != null) BindForgeLayout();
            if (service == Service.Magic && body.Find("Magic Layout") != null) BindMagicLayout();
            if (service == Service.Trade && body.Find("Trade Layout") != null) BindTradeLayout();
            if (service == Service.Quest && body.Find("Quest Layout") != null) { EnsureQuestCanvasHierarchy(); BindQuestLayout(); }
            if (service == Service.Combat && body.Find("Combat Layout") != null) BindCombatLayout();
            if (service == Service.Trade) UpdateTradeLayout();
            if (service == Service.Forge) UpdateForgeLayout();
            if (service == Service.Magic) UpdateMagicLayout();
            if (service == Service.Combat) UpdateCombatLayout();
            if (service == Service.Quest) UpdateQuestLayout();
            if (service == Service.Memorial) { BindWaystoneLayout(); UpdateWaystoneLayout(); }
            root.transform.SetAsLastSibling();
            Transform closeButton = frame.Find("Close");
            if (closeButton != null) closeButton.SetAsLastSibling();
            root.SetActive(true);
            if (playerQuests != null)
            {
                playerQuests.NotifyEvent("service:" + service);
                // The first main quest asks the player to inspect the sealed home gate.
                if (service == Service.Memorial) playerQuests.NotifyEvent("memorial:any");
            }
        }

        // Mô tả: Tìm PlayerQuestLog trong scene; nếu khác cái đang giữ thì chuyển đăng ký sự kiện Changed sang cái mới.
        void BindPlayerQuests()
        {
            PlayerQuestLog current = FindFirstObjectByType<PlayerQuestLog>();
            if (current == playerQuests) return;
            if (playerQuests != null) playerQuests.Changed -= OnQuestChanged;
            playerQuests = current;
            if (playerQuests != null) playerQuests.Changed += OnQuestChanged;
        }

        // Mô tả: Khi nhiệm vụ thay đổi: làm mới Bia Nhiệm Vụ hoặc Cổng dịch chuyển (vì mở khóa vùng phụ thuộc nhiệm vụ) nếu đang mở.
        void OnQuestChanged()
        {
            if (IsOpen && service == Service.Quest) UpdateQuestLayout();
            if (IsOpen && service == Service.Memorial) UpdateWaystoneLayout();
        }

        // Mô tả: Tìm PlayerSpellbook (tự thêm vào nhân vật nếu chưa có) và đăng ký sự kiện Changed.
        void BindPlayerSpellbook()
        {
            PlayerSpellbook current = FindFirstObjectByType<PlayerSpellbook>();
            if (current == null && playerInventory != null)
                current = playerInventory.gameObject.AddComponent<PlayerSpellbook>();
            if (current == playerSpellbook) return;
            if (playerSpellbook != null) playerSpellbook.Changed -= OnSpellbookChanged;
            playerSpellbook = current;
            if (playerSpellbook != null)
            {
                playerSpellbook.Initialize();
                playerSpellbook.Changed += OnSpellbookChanged;
            }
        }

        // Mô tả: Khi sổ phép thay đổi: làm mới Bia Phù Thủy hoặc Bia Chiến Lược nếu đang mở.
        void OnSpellbookChanged()
        {
            if (IsOpen && service == Service.Magic) UpdateMagicLayout(lastMagicStatus);
            else if (IsOpen && service == Service.Combat) UpdateCombatLayout(lastCombatStatus);
        }

        // Mô tả: Tìm PlayerInventory và PlayerEquipment của nhân vật, chuyển đăng ký sự kiện Changed sang chúng.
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

        // Mô tả: Khi túi đồ/trang bị thay đổi: làm mới layout dịch vụ đang mở (giao thương, lò rèn, phép, chiến lược).
        void OnInventoryChanged()
        {
            if (!IsOpen) return;
            if (service == Service.Trade) UpdateTradeLayout(lastTradeStatus);
            else if (service == Service.Forge) UpdateForgeLayout(lastForgeStatus);
            else if (service == Service.Magic) UpdateMagicLayout(lastMagicStatus);
            else if (service == Service.Combat) UpdateCombatLayout(lastCombatStatus);
        }

        // Mô tả: Tìm PlayerStats và đăng ký sự kiện Changed + StaminaChanged.
        void BindPlayerStats()
        {
            var current = FindFirstObjectByType<DungeonMerchant.Player.PlayerStats>();
            if (current == playerStats) return;
            if (playerStats != null) playerStats.Changed -= OnStatsChanged;
            if (playerStats != null) playerStats.StaminaChanged -= OnStaminaChanged;
            playerStats = current;
            if (playerStats != null)
            {
                playerStats.Changed += OnStatsChanged;
                playerStats.StaminaChanged += OnStaminaChanged;
            }
        }

        // Mô tả: Khi thể lực thay đổi và đang ở tab chỉ số của Bia Chiến Lược: chỉ cập nhật dòng xem trước của trục Thể lực.
        void OnStaminaChanged(float current, float maximum)
        {
            if (!IsOpen || service != Service.Combat || tab != 1 || body == null) return;
            int axis = DungeonMerchant.Player.PlayerStats.AxisStamina;
            Transform row = body.Find("Combat Layout/Radar Tab Content/Allocation Panel/Stat Row " + axis);
            SetChildText(row, "Stat Preview", FormatAxisStatPreview(axis, pendingStatDeltas[axis]));
        }

        // Mô tả: Khi chỉ số nhân vật thay đổi: làm mới Bia Chiến Lược hoặc Bia Phù Thủy nếu đang mở.
        void OnStatsChanged()
        {
            if (!IsOpen) return;
            if (service == Service.Combat) UpdateCombatLayout();
            else if (service == Service.Magic) UpdateMagicLayout(lastMagicStatus);
        }

        // Mô tả: [Editor] Tạo/hiển thị canvas Lò Rèn trong scene để chỉnh sửa giao diện bằng tay.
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

        // Mô tả: [Editor] Tạo/hiển thị layout Bia Phù Thủy trong scene để chỉnh sửa giao diện.
        [ContextMenu("Create Editable Wizard Popup Layout")]
        public void CreateEditableWizardLayout()
        {
            SelectPopupCanvas(Service.Magic);
            if (root == null || frame == null || body == null) BuildShell();
            service = Service.Magic;
            serviceTitle = "BIA PHÙ THỦY";
            if (title != null) title.text = serviceTitle;
            selected = 0; tab = 0; magicPage = 0; selectedMagicId = null; lastMagicStatus = null; actionUsed = false;
            if (body.Find("Magic Layout") == null) Magic();
            EnsureMagicCanvasHierarchy();
            SetStaticLayoutVisibility(Service.Magic);
            UpdateMagicLayout();
            root.SetActive(true);
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        }

        // Mô tả: [Editor] Tạo/hiển thị layout Bia Giao Thương (mặc định tab TRAO ĐỔI) để chỉnh sửa.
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

        // Mô tả: [Editor] Tạo/hiển thị canvas Bia Nhiệm Vụ trong scene để chỉnh sửa.
        [ContextMenu("Create Editable Quest Popup Layout")]
        public void CreateEditableQuestLayout()
        {
            SelectPopupCanvas(Service.Quest);
            if (root == null || frame == null || body == null) BuildShell();
            if (root != null) root.name = "Popup Canvas - Quest";
            service = Service.Quest;
            serviceTitle = "BIA NHIỆM VỤ";
            if (title != null) title.text = serviceTitle;
            selected = 0; tab = 0; questPage = 0; selectedQuestId = null; lastQuestStatus = null; actionUsed = false;
            if (body.Find("Quest Layout") == null) Quest();
            EnsureQuestCanvasHierarchy();
            SetStaticLayoutVisibility(Service.Quest);
            UpdateQuestLayout();
            if (root != null) root.SetActive(true);
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        }

        // Mô tả: [Editor] Tạo/hiển thị canvas Cổng Dịch Chuyển trong scene để chỉnh sửa.
        [ContextMenu("Create Editable Gateway Popup Canvas")]
        public void CreateEditableGatewayCanvas()
        {
            SelectPopupCanvas(Service.Memorial);
            service = Service.Memorial;
            serviceTitle = "CỔNG DỊCH CHUYỂN";
            if (title != null) title.text = serviceTitle;
            selected = 0; tab = 0;
            Rebuild();
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        }

        // Mô tả: [Editor] Tạo/hiển thị canvas Bia Chiến Lược (võ kỹ + chỉ số) trong scene để chỉnh sửa.
        [ContextMenu("Create Editable Combat Popup Canvas")]
        public void CreateEditableCombatLayout()
        {
            SelectPopupCanvas(Service.Combat);
            if (root == null || frame == null || body == null) BuildShell();
            if (root != null) root.name = "Popup Canvas - Combat";
            service = Service.Combat;
            serviceTitle = "BIA CHIẾN LƯỢC";
            if (title != null) title.text = serviceTitle;
            selected = 0; tab = 0; combatWeaponFilter = 0; selectedCombatSkillId = null; lastCombatStatus = null; actionUsed = false;
            System.Array.Clear(pendingStatDeltas, 0, pendingStatDeltas.Length);

            // Replace legacy Combat Layout if it lacks the new 2-tab hierarchy
            Transform existing = body.Find("Combat Layout");
            if (existing != null && existing.Find("Combat Tabs") == null)
            {
                if (Application.isPlaying) Destroy(existing.gameObject);
                else DestroyImmediate(existing.gameObject);
                existing = null;
            }
            if (existing == null) Combat();

            // Pre-populate sample radar values in Edit Mode so the spider-web polygon is visible when editing
            Transform chartObj = body.Find("Combat Layout/Radar Tab Content/Radar Panel/Radar Chart");
            if (chartObj != null)
            {
                var chart = chartObj.GetComponent<DungeonMerchant.UI.RadarChartGraphic>();
                if (chart != null)
                    chart.SetValues(new[] { 0.55f, 0.35f, 0.45f, 0.60f, 0.40f, 0.30f }, new[] { 0.75f, 0.35f, 0.55f, 0.60f, 0.40f, 0.30f }, true);
            }

            SetStaticLayoutVisibility(Service.Combat);
            UpdateCombatLayout();
            if (root != null) root.SetActive(true);
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        }

        // Mô tả: Gắn sự kiện click cho Bia Chiến Lược (chỉ một lần mỗi canvas): 2 tab, bộ lọc vũ khí,
        //   danh sách võ kỹ, nút học/nâng cấp, các ô gán phím, nút +/- cộng điểm chỉ số, xác nhận và tẩy điểm.
        void BindCombatLayout()
        {
            if (body == null) return;
            Transform layout = body.Find("Combat Layout");
            if (layout == null || layout.Find("Combat Tabs") == null) return;
            if (!boundPopupRoots.Add(root.GetInstanceID())) return;

            for (int i = 0; i < 2; i++)
            {
                int tabIdx = i;
                Transform tabBtn = layout.Find("Combat Tabs/Tab " + i);
                if (tabBtn != null && tabBtn.GetComponent<Button>() != null)
                {
                    tabBtn.GetComponent<Button>().onClick.RemoveAllListeners();
                    tabBtn.GetComponent<Button>().onClick.AddListener(delegate
                    {
                        tab = tabIdx;
                        lastCombatStatus = null;
                        UpdateCombatLayout();
                    });
                }
            }

            // Tab 0: Weapon filters
            for (int i = 0; i < 3; i++)
            {
                int filterIdx = i;
                Transform fBtn = layout.Find("Skills Tab Content/Skill List Panel/Weapon Filters/Filter " + i);
                if (fBtn != null && fBtn.GetComponent<Button>() != null)
                {
                    fBtn.GetComponent<Button>().onClick.RemoveAllListeners();
                    fBtn.GetComponent<Button>().onClick.AddListener(delegate
                    {
                        combatWeaponFilter = filterIdx;
                        selectedCombatSkillId = null;
                        lastCombatStatus = null;
                        UpdateCombatLayout();
                    });
                }
            }

            // Tab 0: 8 Skill slots
            for (int i = 0; i < 8; i++)
            {
                int slotIdx = i;
                Transform slot = layout.Find("Skills Tab Content/Skill List Panel/Skill Slot " + i);
                if (slot != null && slot.GetComponent<Button>() != null)
                {
                    slot.GetComponent<Button>().onClick.RemoveAllListeners();
                    slot.GetComponent<Button>().onClick.AddListener(delegate
                    {
                        var skills = GetFilteredCombatSkills();
                        if (slotIdx < 0 || slotIdx >= skills.Count) return;
                        selectedCombatSkillId = skills[slotIdx].id;
                        lastCombatStatus = null;
                        UpdateCombatLayout();
                    });
                }
            }

            // Tab 0: Learn / Upgrade button
            Transform learnBtn = layout.Find("Skills Tab Content/Skill Details Panel/Learn Action");
            if (learnBtn != null && learnBtn.GetComponent<Button>() != null)
            {
                learnBtn.GetComponent<Button>().onClick.RemoveAllListeners();
                learnBtn.GetComponent<Button>().onClick.AddListener(ExecuteCombatLearnOrUpgrade);
            }

            // Tab 0: Quick-equip bar Q/E/R/T
            for (int i = 0; i < SpellCatalog.SkillBarSlotCount; i++)
            {
                int slotIdx = i;
                Transform eqBtn = layout.Find("Skills Tab Content/Combat Equip Bar/Equip Slot " + i);
                if (eqBtn != null && eqBtn.GetComponent<Button>() != null)
                {
                    eqBtn.GetComponent<Button>().onClick.RemoveAllListeners();
                    eqBtn.GetComponent<Button>().onClick.AddListener(delegate { ExecuteCombatEquip(slotIdx); });
                }
            }

            // Tab 1: Stat allocation +/- buttons (rows/labels are created first if the baked layout has fewer axes)
            EnsureStatAxisLayout(layout.Find("Radar Tab Content"));
            for (int i = 0; i < DungeonMerchant.Player.PlayerStats.StatAxisCount; i++)
            {
                int axisIdx = i;
                Transform minusBtn = layout.Find($"Radar Tab Content/Allocation Panel/Stat Row {i}/Minus Button");
                Transform plusBtn = layout.Find($"Radar Tab Content/Allocation Panel/Stat Row {i}/Plus Button");
                if (minusBtn != null && minusBtn.GetComponent<Button>() != null)
                {
                    minusBtn.GetComponent<Button>().onClick.RemoveAllListeners();
                    minusBtn.GetComponent<Button>().onClick.AddListener(delegate { AdjustPendingStat(axisIdx, -1); });
                }
                if (plusBtn != null && plusBtn.GetComponent<Button>() != null)
                {
                    plusBtn.GetComponent<Button>().onClick.RemoveAllListeners();
                    plusBtn.GetComponent<Button>().onClick.AddListener(delegate { AdjustPendingStat(axisIdx, 1); });
                }
            }

            Transform confirmBtn = layout.Find("Radar Tab Content/Allocation Panel/Confirm Allocation");
            if (confirmBtn != null && confirmBtn.GetComponent<Button>() != null)
            {
                confirmBtn.GetComponent<Button>().onClick.RemoveAllListeners();
                confirmBtn.GetComponent<Button>().onClick.AddListener(ExecuteConfirmStatAllocations);
            }

            Transform resetBtn = layout.Find("Radar Tab Content/Allocation Panel/Reset Allocation");
            if (resetBtn != null && resetBtn.GetComponent<Button>() != null)
            {
                resetBtn.GetComponent<Button>().onClick.RemoveAllListeners();
                resetBtn.GetComponent<Button>().onClick.AddListener(ExecuteResetStatAllocations);
            }
        }

        // Mô tả: Đảm bảo bảng phân bổ điểm có đủ dòng cho mọi trục chỉ số (clone dòng mẫu nếu thiếu)
        //   và xếp lại vị trí các dòng.
        /// <summary>
        /// Makes the radar tab match PlayerStats.StatAxisCount: clones missing stat rows / axis labels
        /// from the last existing one, fits all rows into the allocation panel and places the axis
        /// labels around the N-gon. Works on both the scene-baked layout and the code-built one.
        /// </summary>
        static void EnsureStatAxisLayout(Transform radarTab)
        {
            if (radarTab == null) return;
            var radarPanel = radarTab.Find("Radar Panel") as RectTransform;
            var allocPanel = radarTab.Find("Allocation Panel") as RectTransform;
            if (radarPanel == null || allocPanel == null) return;
            int count = DungeonMerchant.Player.PlayerStats.StatAxisCount;

            // --- Allocation rows: fit between the header (-44) and the status text (22% from the bottom).
            const float firstTop = -44f, gap = 5f;
            float panelHeight = allocPanel.rect.height > 1f ? allocPanel.rect.height : 478f;
            float usable = panelHeight * (1f - 0.22f) + firstTop - 4f;
            float pitch = Mathf.Min(54f, usable / count);
            float rowHeight = pitch - gap;
            for (int i = 0; i < count; i++)
            {
                var row = EnsureClone(allocPanel, "Stat Row " + i, "Stat Row " + (i - 1)) as RectTransform;
                if (row == null) continue;
                float top = firstTop - i * pitch;
                row.anchorMin = new Vector2(0.03f, 1f);
                row.anchorMax = new Vector2(0.97f, 1f);
                row.offsetMin = new Vector2(0f, top - rowHeight);
                row.offsetMax = new Vector2(0f, top);
            }

            // --- Radar chart + axis labels placed just outside each vertex.
            var chartRect = radarPanel.Find("Radar Chart") as RectTransform;
            var chart = chartRect != null ? chartRect.GetComponent<DungeonMerchant.UI.RadarChartGraphic>() : null;
            if (chart == null) return;
            chart.AxisCount = count;
            Vector2 panelSize = radarPanel.rect.size.sqrMagnitude > 1f ? radarPanel.rect.size : new Vector2(524f, 478f);
            Vector2 chartSize = Vector2.Scale(panelSize, chartRect.anchorMax - chartRect.anchorMin);
            Vector2 centerNorm = (chartRect.anchorMin + chartRect.anchorMax) * 0.5f;
            float labelRadius = Mathf.Min(chartSize.x, chartSize.y) * 0.46f + 30f;
            for (int i = 0; i < count; i++)
            {
                var label = EnsureClone(radarPanel, "Axis Label " + i, "Axis Label " + (i - 1)) as RectTransform;
                if (label == null) continue;
                label.anchorMin = label.anchorMax = centerNorm;
                label.pivot = new Vector2(0.5f, 0.5f);
                label.sizeDelta = new Vector2(130f, 40f);
                label.anchoredPosition = chart.GetAxisDirection(i) * labelRadius;
            }
        }

        // Mô tả: Trả về con tên 'name'; nếu chưa có thì nhân bản từ con mẫu 'templateName'.
        static Transform EnsureClone(Transform parent, string name, string templateName)
        {
            Transform existing = parent.Find(name);
            if (existing != null) return existing;
            Transform template = parent.Find(templateName);
            if (template == null) return null;
            Transform clone = Instantiate(template.gameObject, parent).transform;
            clone.name = name;
            clone.SetSiblingIndex(template.GetSiblingIndex() + 1);
            return clone;
        }

        // Mô tả: Lấy danh sách võ kỹ vật lý theo bộ lọc vũ khí: Tất cả / Kiếm / Cung.
        List<SpellDefinition> GetFilteredCombatSkills()
        {
            string filter = combatWeaponFilter == 1 ? "Sword" : (combatWeaponFilter == 2 ? "Bow" : "All");
            return SpellCatalog.GetPhysicalSpells(filter);
        }

        // Mô tả: Học hoặc nâng cấp võ kỹ đang chọn (trừ nguyên liệu/điểm qua PlayerSpellbook), phát hiệu ứng và cập nhật giao diện.
        void ExecuteCombatLearnOrUpgrade()
        {
            BindPlayerSpellbook();
            BindPlayerInventory();
            BindPlayerStats();
            BindPlayerQuests();
            if (playerSpellbook == null || string.IsNullOrEmpty(selectedCombatSkillId)) return;

            if (playerSpellbook.TryLearnOrUpgrade(selectedCombatSkillId, playerInventory, playerStats, playerQuests, out string msg)) ServiceFeedback.Play(gameObject, "learn_combat", true);
            lastCombatStatus = msg;
            UpdateCombatLayout(lastCombatStatus);
        }

        // Mô tả: Gán võ kỹ đang chọn vào ô kỹ năng slotIndex (phím Q/E/R/T) và báo kết quả.
        void ExecuteCombatEquip(int slotIndex)
        {
            BindPlayerSpellbook();
            if (playerSpellbook == null || string.IsNullOrEmpty(selectedCombatSkillId)) return;

            SpellDefinition def = SpellCatalog.Get(selectedCombatSkillId);
            if (def == null) return;

            string[] keys = { "Q", "E", "R", "T" };
            if (playerSpellbook.EquipSpell(slotIndex, def.id))
                lastCombatStatus = $"Đã gắn {def.name} vào phím [{keys[slotIndex]}].";
            else
                lastCombatStatus = "Hãy học võ kỹ này trước khi trang bị.";

            UpdateCombatLayout(lastCombatStatus);
        }

        // Mô tả: Tổng số điểm chỉ số đang cộng tạm (chưa xác nhận).
        int GetPendingDeltaSum()
        {
            int sum = 0;
            for (int i = 0; i < pendingStatDeltas.Length; i++) sum += pendingStatDeltas[i];
            return sum;
        }

        // Mô tả: Cộng/trừ tạm 1 điểm vào trục chỉ số; không vượt quá số điểm kỹ năng còn lại và không âm.
        void AdjustPendingStat(int axisIndex, int delta)
        {
            BindPlayerStats();
            if (playerStats == null || axisIndex < 0 || axisIndex >= pendingStatDeltas.Length) return;

            if (delta > 0)
            {
                int remaining = playerStats.SkillPoints - GetPendingDeltaSum();
                if (remaining <= 0) return;
                pendingStatDeltas[axisIndex]++;
            }
            else if (delta < 0)
            {
                if (pendingStatDeltas[axisIndex] <= 0) return;
                pendingStatDeltas[axisIndex]--;
            }

            lastCombatStatus = null;
            UpdateCombatLayout();
        }

        // Mô tả: Xác nhận phân bổ điểm tạm vào PlayerStats (TryCommitStatAllocations), xóa điểm tạm, báo kết quả.
        void ExecuteConfirmStatAllocations()
        {
            BindPlayerStats();
            if (playerStats == null) return;

            int totalAdded = 0;
            for (int i = 0; i < pendingStatDeltas.Length; i++) totalAdded += Mathf.Max(0, pendingStatDeltas[i]);

            if (playerStats.TryCommitStatAllocations(pendingStatDeltas, out string msg))
            {
                System.Array.Clear(pendingStatDeltas, 0, pendingStatDeltas.Length);
                if (playerQuests != null && totalAdded > 0)
                {
                    playerQuests.NotifyEvent("stat:allocate", totalAdded);
                    playerQuests.NotifyEvent("growth:any", totalAdded);
                }
            }

            lastCombatStatus = msg;
            UpdateCombatLayout(lastCombatStatus);
        }

        // Mô tả: Tẩy điểm: hoàn lại toàn bộ điểm chỉ số đã cộng với phí vàng StatResetGoldCost.
        void ExecuteResetStatAllocations()
        {
            BindPlayerStats();
            BindPlayerInventory();
            if (playerStats == null) return;

            System.Array.Clear(pendingStatDeltas, 0, pendingStatDeltas.Length);
            playerStats.TryResetStatAllocations(playerInventory, DungeonMerchant.Player.PlayerStats.StatResetGoldCost, out string msg);
            lastCombatStatus = msg;
            UpdateCombatLayout(lastCombatStatus);
        }

        // Mô tả: Vẽ lại Bia Chiến Lược: bật tab đang chọn và gọi cập nhật tab Võ kỹ hoặc tab Chỉ số.
        void UpdateCombatLayout(string overrideStatus = null)
        {
            Transform layout = body != null ? body.Find("Combat Layout") : null;
            if (layout == null) return;

            BindPlayerSpellbook();
            BindPlayerInventory();
            BindPlayerStats();

            Transform skillsTab = layout.Find("Skills Tab Content");
            Transform radarTab = layout.Find("Radar Tab Content");
            if (skillsTab == null || radarTab == null) return;

            for (int i = 0; i < 2; i++)
            {
                Transform tabObj = layout.Find("Combat Tabs/Tab " + i);
                if (tabObj == null) continue;
                Image img = tabObj.GetComponent<Image>();
                if (img != null) img.sprite = SpriteFor(tab == i ? "tab_active" : "tab_inactive");
            }

            skillsTab.gameObject.SetActive(tab == 0);
            radarTab.gameObject.SetActive(tab == 1);

            if (tab == 0) UpdateCombatSkillsTab(skillsTab, overrideStatus);
            else UpdateCombatRadarTab(radarTab, overrideStatus);
        }

        // Mô tả: Vẽ tab Võ kỹ: nút lọc vũ khí, danh sách kỹ năng (cấp, trạng thái học), khung chi tiết
        //   (mô tả, yêu cầu, chi phí), nút học/nâng cấp và thanh 4 ô kỹ năng đã gán.
        void UpdateCombatSkillsTab(Transform skillsTab, string overrideStatus)
        {
            Transform listPanel = skillsTab.Find("Skill List Panel");
            Transform details = skillsTab.Find("Skill Details Panel");
            Transform equipBar = skillsTab.Find("Combat Equip Bar");
            if (listPanel == null || details == null) return;

            for (int i = 0; i < 3; i++)
            {
                Transform fBtn = listPanel.Find("Weapon Filters/Filter " + i);
                if (fBtn == null) continue;
                Image fImg = fBtn.GetComponent<Image>();
                if (fImg != null) fImg.sprite = SpriteFor(combatWeaponFilter == i ? "tab_active" : "tab_inactive");
            }

            List<SpellDefinition> skills = GetFilteredCombatSkills();
            SpellDefinition selectedDef = null;
            for (int i = 0; i < skills.Count; i++)
            {
                if (string.Equals(skills[i].id, selectedCombatSkillId, System.StringComparison.OrdinalIgnoreCase))
                {
                    selectedDef = skills[i];
                    break;
                }
            }
            if (selectedDef == null && skills.Count > 0)
            {
                selectedDef = skills[0];
                selectedCombatSkillId = selectedDef.id;
            }

            string[] hotkeyLabels = { "Q", "E", "R", "T" };
            for (int i = 0; i < 8; i++)
            {
                Transform slot = listPanel.Find("Skill Slot " + i);
                if (slot == null) continue;
                bool hasSkill = i < skills.Count;
                SkillDragSource.Configure(slot, playerSpellbook, hasSkill ? skills[i].id : null);
                Button btn = slot.GetComponent<Button>();
                Image bg = slot.GetComponent<Image>();
                EnsureMagicSlotChrome(slot, out Image accentBar, out Image iconImg, out TMP_Text nameText, out TMP_Text lvText, out TMP_Text keyText);

                if (!hasSkill)
                {
                    if (btn != null) btn.interactable = false;
                    if (bg != null) { bg.sprite = SpriteFor("slot_locked"); bg.color = new Color(0.65f, 0.65f, 0.7f, 0.55f); }
                    if (accentBar != null) accentBar.gameObject.SetActive(false);
                    if (iconImg != null) iconImg.gameObject.SetActive(false);
                    if (nameText != null) nameText.text = "";
                    if (lvText != null) lvText.text = "";
                    if (keyText != null) keyText.text = "";
                    DungeonMerchant.UI.UIHoverTooltipTrigger.Set(slot, null);
                    continue;
                }

                SpellDefinition def = skills[i];
                int lv = playerSpellbook != null ? playerSpellbook.GetSpellLevel(def.id) : 0;
                bool learned = lv > 0;
                bool isSel = selectedDef != null && string.Equals(def.id, selectedDef.id, System.StringComparison.OrdinalIgnoreCase);
                int equippedIdx = playerSpellbook != null ? playerSpellbook.FindEquippedSlot(def.id) : -1;

                if (btn != null) btn.interactable = true;
                if (bg != null)
                {
                    bg.sprite = SpriteFor(isSel ? "slot_selected" : (learned ? "slot_empty" : "slot_locked"));
                    bg.color = learned ? Color.white : new Color(0.75f, 0.78f, 0.85f, 0.92f);
                }
                if (accentBar != null)
                {
                    accentBar.gameObject.SetActive(true);
                    accentBar.color = def.GetAccentColor();
                }

                Sprite icon = SpellCatalog.GetIcon(def.id);
                if (iconImg != null)
                {
                    iconImg.gameObject.SetActive(icon != null);
                    iconImg.sprite = icon;
                    iconImg.color = learned ? Color.white : new Color(0.55f, 0.58f, 0.65f, 0.85f);
                }

                if (nameText != null)
                {
                    nameText.text = def.shortName;
                    nameText.color = learned ? Color.white : new Color(0.72f, 0.76f, 0.84f);
                }
                if (lvText != null)
                {
                    lvText.text = learned ? $"Lv.{lv}" : $"B{def.minWeaponRarity + 1}";
                    lvText.color = learned ? Gold : new Color(0.72f, 0.80f, 0.90f);
                }
                if (keyText != null)
                    keyText.text = equippedIdx >= 0 ? $"[{hotkeyLabels[equippedIdx]}]" : "";

                string reqLabel = SpellCatalog.GetWeaponRequirementLabel(def);
                DungeonMerchant.UI.UIHoverTooltipTrigger.Set(slot, def.name,
                    (learned ? $"Cấp {lv}/{def.GetEffectiveMaxLevel()} • " : "Chưa học • ") + reqLabel);
            }

            // Right details panel
            if (selectedDef != null)
            {
                int lv = playerSpellbook != null ? playerSpellbook.GetSpellLevel(selectedDef.id) : 0;
                bool learned = lv > 0;
                int maxLv = selectedDef.GetEffectiveMaxLevel();
                bool isMax = lv >= maxLv;

                Transform selIconObj = details.Find("Selected Skill Slot/Selected Skill Icon");
                if (selIconObj != null)
                {
                    Image selIcon = selIconObj.GetComponent<Image>();
                    Sprite sp = SpellCatalog.GetIcon(selectedDef.id);
                    if (selIcon != null)
                    {
                        selIcon.gameObject.SetActive(sp != null);
                        selIcon.sprite = sp;
                    }
                }

                SetChildText(details, "Skill Name", $"{selectedDef.name}  " + (learned ? $"(Cấp {lv}/{maxLv})" : "(Chưa học)"));

                var controller = FindFirstObjectByType<TopDownCharacterController>();
                bool meetsWeapon = controller != null && controller.CanUseSkillWithCurrentWeapon(selectedDef, out _);
                string reqColor = meetsWeapon ? "#6EE7B7" : "#FCA5A5";
                SetChildText(details, "Weapon Req", $"<color={reqColor}>Yêu cầu vũ khí: {SpellCatalog.GetWeaponRequirementLabel(selectedDef)}</color>");

                SetChildText(details, "Skill Description", selectedDef.description);

                int atk = playerStats != null ? playerStats.Attack : 10;
                int mag = playerStats != null ? playerStats.MagicPower : 5;
                SetChildText(details, "Skill Stats", SpellCatalog.BuildStatSummary(selectedDef, lv, atk, mag));

                if (isMax)
                {
                    SetChildText(details, "Skill Cost", "Đã đạt cấp tối đa.");
                }
                else
                {
                    SpellActionCost cost = SpellCatalog.GetLearnOrUpgradeCost(selectedDef, lv);
                    int pLv = playerStats != null ? playerStats.Level : 1;
                    int gold = playerInventory != null ? playerInventory.Gold : 0;
                    var sb = new System.Text.StringBuilder();
                    sb.Append(pLv >= cost.RequiredPlayerLevel
                        ? $"<color=#A7F3D0>Cấp nhân vật: {cost.RequiredPlayerLevel}</color>"
                        : $"<color=#FCA5A5>Cấp nhân vật: {pLv}/{cost.RequiredPlayerLevel}</color>");
                    if (cost.GoldCost > 0)
                    {
                        sb.Append("  |  ");
                        sb.Append(gold >= cost.GoldCost
                            ? $"<color=#FDE68A>Vàng: {cost.GoldCost:N0}</color>"
                            : $"<color=#FCA5A5>Vàng: {gold:N0}/{cost.GoldCost:N0}</color>");
                    }
                    ItemDatabase db = playerInventory != null ? playerInventory.Database : null;
                    if (!string.IsNullOrEmpty(cost.Material1Id) && cost.Material1Qty > 0)
                    {
                        int own1 = playerInventory != null ? playerInventory.CountOf(cost.Material1Id) : 0;
                        ItemData m1 = db != null ? db.Get(cost.Material1Id) : null;
                        string n1 = m1 != null ? m1.ItemName : cost.Material1Id;
                        sb.Append($"\n{(own1 >= cost.Material1Qty ? "<color=#A7F3D0>" : "<color=#FCA5A5>")}{n1}: {own1}/{cost.Material1Qty}</color>");
                    }
                    if (!string.IsNullOrEmpty(cost.Material2Id) && cost.Material2Qty > 0)
                    {
                        int own2 = playerInventory != null ? playerInventory.CountOf(cost.Material2Id) : 0;
                        ItemData m2 = db != null ? db.Get(cost.Material2Id) : null;
                        string n2 = m2 != null ? m2.ItemName : cost.Material2Id;
                        sb.Append($"   {(own2 >= cost.Material2Qty ? "<color=#A7F3D0>" : "<color=#FCA5A5>")}{n2}: {own2}/{cost.Material2Qty}</color>");
                    }
                    SetChildText(details, "Skill Cost", sb.ToString());
                }

                bool canDo = !isMax && playerSpellbook != null && playerSpellbook.CanLearnOrUpgrade(selectedDef.id, playerInventory, playerStats, out string cantReason);
                string statusMsg = !string.IsNullOrEmpty(overrideStatus)
                    ? overrideStatus
                    : (isMax ? "Kỹ năng đã đạt cảnh giới tối đa." : (canDo ? "Đủ điều kiện học / nâng cấp." : ""));
                SetChildText(details, "Skill Status", statusMsg);

                Transform learnAction = details.Find("Learn Action");
                if (learnAction != null)
                {
                    Button btn = learnAction.GetComponent<Button>();
                    if (btn != null) btn.interactable = canDo;
                    SetChildText(learnAction, "Label", isMax ? "ĐÃ TỐI ĐA" : (learned ? $"NÂNG CẤP (Lv.{lv + 1})" : "HỌC VÕ KỸ"));
                }
            }

            // Bottom quick-equip bar Q/E/R/T
            if (equipBar != null)
            {
                for (int i = 0; i < SpellCatalog.SkillBarSlotCount; i++)
                {
                    Transform eqSlot = equipBar.Find("Equip Slot " + i);
                    if (eqSlot == null) continue;
                    SpellDefinition eqDef = playerSpellbook != null ? playerSpellbook.GetEquippedSpell(i) : null;
                    bool isSelectedHere = selectedDef != null && eqDef != null &&
                        string.Equals(selectedDef.id, eqDef.id, System.StringComparison.OrdinalIgnoreCase);
                    Image bg = eqSlot.GetComponent<Image>();
                    if (bg != null)
                        bg.sprite = SpriteFor(isSelectedHere ? "slot_selected" : "slot_empty");
                    Transform iconT = eqSlot.Find("Slot Icon");
                    if (iconT != null)
                    {
                        Image img = iconT.GetComponent<Image>();
                        Sprite sp = eqDef != null ? SpellCatalog.GetIcon(eqDef.id) : null;
                        if (img != null)
                        {
                            img.gameObject.SetActive(sp != null);
                            img.sprite = sp;
                        }
                    }
                    DungeonMerchant.UI.UIHoverTooltipTrigger.Set(eqSlot,
                        eqDef != null ? $"[{hotkeyLabels[i]}] {eqDef.name}" : $"Ô phím [{hotkeyLabels[i]}] trống",
                        "Click hoặc nhấn phím để gắn võ kỹ đang chọn.");
                }
            }
        }

        // Mô tả: Vẽ tab chỉ số: biểu đồ mạng nhện (giá trị hiện tại và xem trước khi cộng điểm),
        //   điểm còn lại, xem trước từng trục và trạng thái các nút cộng/trừ/xác nhận/tẩy điểm.
        void UpdateCombatRadarTab(Transform radarTab, string overrideStatus)
        {
            Transform radarPanel = radarTab.Find("Radar Panel");
            Transform allocPanel = radarTab.Find("Allocation Panel");
            if (radarPanel == null || allocPanel == null) return;

            int count = DungeonMerchant.Player.PlayerStats.StatAxisCount;
            float maxPts = DungeonMerchant.Player.PlayerStats.MaxRadarDisplayPoints;
            float[] normCur = new float[count];
            float[] normPre = new float[count];

            int pendingSum = GetPendingDeltaSum();
            int availPoints = playerStats != null ? playerStats.SkillPoints : 0;
            int remainingPoints = Mathf.Max(0, availPoints - pendingSum);

            for (int i = 0; i < count; i++)
            {
                int cur = playerStats != null ? playerStats.GetAllocatedPoints(i) : 0;
                int pre = cur + pendingStatDeltas[i];
                normCur[i] = Mathf.Clamp01(cur / maxPts);
                normPre[i] = Mathf.Clamp01(pre / maxPts);

                string labelText = pendingStatDeltas[i] > 0
                    ? $"{DungeonMerchant.Player.PlayerStats.StatAxisNames[i]}\n<color=#7DD3FC>{cur}</color> <color=#FDE047>(+{pendingStatDeltas[i]})</color>"
                    : $"{DungeonMerchant.Player.PlayerStats.StatAxisNames[i]}\n<color=#7DD3FC>{cur}</color>";
                SetChildText(radarPanel, "Axis Label " + i, labelText);
            }

            Transform chartObj = radarPanel.Find("Radar Chart");
            if (chartObj != null)
            {
                var chart = chartObj.GetComponent<DungeonMerchant.UI.RadarChartGraphic>();
                if (chart != null) chart.SetValues(normCur, normPre);
            }

            SetChildText(allocPanel, "Points Header",
                $"ĐIỂM KỸ NĂNG CÒN LẠI:  <color=#FDE047>{remainingPoints}</color>" +
                (pendingSum > 0 ? $"  <size=13><color=#94A3B8>(đang chọn +{pendingSum})</color></size>" : ""));

            for (int i = 0; i < count; i++)
            {
                Transform row = allocPanel.Find("Stat Row " + i);
                if (row == null) continue;
                int curPts = playerStats != null ? playerStats.GetAllocatedPoints(i) : 0;
                int delta = pendingStatDeltas[i];

                SetChildText(row, "Stat Name", DungeonMerchant.Player.PlayerStats.StatAxisNames[i]);
                SetChildText(row, "Stat Preview", FormatAxisStatPreview(i, delta));
                SetChildText(row, "Point Count", delta > 0 ? $"{curPts}<color=#FDE047>+{delta}</color>" : curPts.ToString());

                Transform minusT = row.Find("Minus Button");
                if (minusT != null && minusT.GetComponent<Button>() != null)
                    minusT.GetComponent<Button>().interactable = delta > 0;

                Transform plusT = row.Find("Plus Button");
                if (plusT != null && plusT.GetComponent<Button>() != null)
                    plusT.GetComponent<Button>().interactable = remainingPoints > 0;

                DungeonMerchant.UI.UIHoverTooltipTrigger.Set(row,
                    DungeonMerchant.Player.PlayerStats.StatAxisNames[i],
                    DungeonMerchant.Player.PlayerStats.StatAxisBonusDescriptions[i]);
            }

            int totalAllocated = playerStats != null ? playerStats.GetTotalAllocatedPoints() : 0;
            int resetCost = DungeonMerchant.Player.PlayerStats.StatResetGoldCost;
            bool canReset = totalAllocated > 0 && playerInventory != null && playerInventory.Gold >= resetCost;

            Transform confirmBtn = allocPanel.Find("Confirm Allocation");
            if (confirmBtn != null && confirmBtn.GetComponent<Button>() != null)
                confirmBtn.GetComponent<Button>().interactable = pendingSum > 0;

            Transform resetBtn = allocPanel.Find("Reset Allocation");
            if (resetBtn != null && resetBtn.GetComponent<Button>() != null)
                resetBtn.GetComponent<Button>().interactable = canReset;

            string status = !string.IsNullOrEmpty(overrideStatus)
                ? overrideStatus
                : (pendingSum > 0
                    ? "Nhấn XÁC NHẬN để chốt chỉ số mới trên lưới mạng nhện."
                    : "Bấm [+] để xem trước hình dáng mạng nhện, lên cấp để nhận thêm điểm.");
            SetChildText(allocPanel, "Allocation Status", status);
        }

        // Mô tả: Tạo chuỗi xem trước chỉ số của một trục: giá trị hiện tại → giá trị sau khi cộng delta điểm (tô vàng).
        string FormatAxisStatPreview(int axisIndex, int delta)
        {
            if (playerStats == null) return "—";
            switch (axisIndex)
            {
                case 0:
                {
                    int cur = playerStats.Attack;
                    return delta > 0 ? $"Tấn công {cur} → <color=#FDE047>{cur + delta * 2}</color>" : $"Tấn công {cur}";
                }
                case 1:
                {
                    float cur = playerStats.CritRate * 100f;
                    float next = Mathf.Min(100f, cur + delta * 1.5f);
                    float dmg = playerStats.CritDamage;
                    return delta > 0
                        ? $"Tỉ lệ {cur:0.#}%→<color=#FDE047>{next:0.#}%</color>  ST x{dmg:0.##}→<color=#FDE047>{dmg + delta * 0.05f:0.##}</color>"
                        : $"Tỉ lệ {cur:0.#}%  |  ST x{dmg:0.##}";
                }
                case 2:
                {
                    float atk = playerStats.AttackSpeed;
                    float run = playerStats.MoveSpeed;
                    return delta > 0
                        ? $"Đánh x{atk:0.00}→<color=#FDE047>{atk + delta * 0.04f:0.00}</color>  Chạy {run:0.##}→<color=#FDE047>{run + delta * 0.08f:0.##}</color>"
                        : $"Tốc đánh x{atk:0.00}  |  Tốc chạy {run:0.##}";
                }
                case 3:
                {
                    int cur = playerStats.MaxHealth;
                    return delta > 0 ? $"Máu {cur} → <color=#FDE047>{cur + delta * 18}</color>" : $"Máu tối đa {cur}";
                }
                case 4:
                {
                    int cur = playerStats.Defense;
                    int next = cur + delta * 2;
                    float red = cur * 100f / (100f + cur);
                    float redNext = next * 100f / (100f + next);
                    return delta > 0
                        ? $"Giáp {cur}→<color=#FDE047>{next}</color>  Giảm ST {red:0.#}%→<color=#FDE047>{redNext:0.#}%</color>"
                        : $"Giáp {cur}  |  Giảm sát thương {red:0.#}%";
                }
                case 5:
                {
                    int mp = playerStats.MaxMana;
                    int mag = playerStats.MagicPower;
                    return delta > 0
                        ? $"Phép {mag}→<color=#FDE047>{mag + delta * 2}</color>  MP {mp}→<color=#FDE047>{mp + delta * 10}</color>"
                        : $"Phép thuật {mag}  |  Năng lượng {mp}";
                }
                case DungeonMerchant.Player.PlayerStats.AxisStamina:
                {
                    int max = Mathf.CeilToInt(playerStats.EffectiveMaxStamina);
                    float regen = playerStats.StaminaRegenPerSecond;
                    int nextMax = max + delta * DungeonMerchant.Player.PlayerStats.StaminaPerPoint;
                    float nextRegen = regen + delta * DungeonMerchant.Player.PlayerStats.StaminaRegenPerPoint;
                    return delta > 0
                        ? $"Tối đa {max}→<color=#FDE047>{nextMax}</color>  Hồi {regen:0.#}→<color=#FDE047>{nextRegen:0.#}</color>/s"
                        : $"Thể lực {Mathf.CeilToInt(playerStats.CurrentStamina)}/{max}  |  Hồi {regen:0.#}/giây";
                }
                default: return "—";
            }
        }

        // Mô tả: Tiện ích: gán text cho TMP_Text tại đường dẫn con childPath (bỏ qua nếu không tìm thấy).
        static void SetChildText(Transform parent, string childPath, string value)
        {
            if (parent == null) return;
            Transform t = parent.Find(childPath);
            if (t == null) return;
            TMP_Text txt = t.GetComponent<TMP_Text>();
            if (txt != null) txt.text = value;
        }

        // Mô tả: Gắn sự kiện cho Bia Phù Thủy (một lần): 12 ô phép, nút trang trước/sau, nút học/nâng cấp và các ô gán phím.
        void BindMagicLayout()
        {
            if (!boundPopupRoots.Add(root.GetInstanceID())) return;
            EnsureMagicCanvasHierarchy();
            for (int i = 0; i < 12; i++)
            {
                Transform spell = body.Find("Magic Layout/Spell Grid/Spell Slot " + i);
                if (spell == null) continue;
                int slotIndex = i;
                Button btn = spell.GetComponent<Button>();
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(delegate
                    {
                        var spells = SpellCatalog.MagicSpells;
                        int absolute = magicPage * 12 + slotIndex;
                        if (absolute < 0 || absolute >= spells.Count) return;
                        selected = absolute;
                        selectedMagicId = spells[absolute].id;
                        lastMagicStatus = null;
                        UpdateMagicLayout();
                    });
                }
            }
            Transform previous = body.Find("Magic Layout/Spell Grid/Page Previous");
            Transform next = body.Find("Magic Layout/Spell Grid/Page Next");
            if (previous != null && previous.GetComponent<Button>() != null)
            {
                previous.GetComponent<Button>().onClick.RemoveAllListeners();
                previous.GetComponent<Button>().onClick.AddListener(delegate { UpdateMagicPage(false); });
            }
            if (next != null && next.GetComponent<Button>() != null)
            {
                next.GetComponent<Button>().onClick.RemoveAllListeners();
                next.GetComponent<Button>().onClick.AddListener(delegate { UpdateMagicPage(true); });
            }
            Transform upgrade = body.Find("Magic Layout/Spell Details/Upgrade Action");
            if (upgrade != null && upgrade.GetComponent<Button>() != null)
            {
                upgrade.GetComponent<Button>().onClick.RemoveAllListeners();
                upgrade.GetComponent<Button>().onClick.AddListener(ExecuteMagicLearnOrUpgrade);
            }
            Transform learn = body.Find("Magic Layout/Spell Details/Learn Action");
            if (learn != null && learn.GetComponent<Button>() != null)
            {
                learn.GetComponent<Button>().onClick.RemoveAllListeners();
                learn.GetComponent<Button>().onClick.AddListener(ExecuteMagicLearnOrUpgrade);
            }
            BindMagicEquipBarButtons();
        }

        // Mô tả: Tìm thanh gán phép 'Magic Equip Bar' (trực tiếp trong layout hoặc trong khung chi tiết).
        Transform FindMagicEquipBar()
        {
            if (body == null) return null;
            Transform layout = body.Find("Magic Layout");
            if (layout == null) return null;
            Transform direct = layout.Find("Magic Equip Bar");
            if (direct != null) return direct;
            Transform details = layout.Find("Spell Details");
            return details != null ? details.Find("Magic Equip Bar") : null;
        }

        // Mô tả: Nâng cấp cấu trúc canvas phép cũ: đảm bảo lưới phép, khung chi tiết và các phần tử cần thiết tồn tại.
        public void EnsureMagicCanvasHierarchy()
        {
            if (body == null) return;
            Transform layout = body.Find("Magic Layout");
            if (layout == null) return;
            Transform grid = layout.Find("Spell Grid");
            Transform details = layout.Find("Spell Details");

            // Bake slot icons & badges on all 12 slots so they are editable in Scene View
            if (grid != null)
            {
                for (int i = 0; i < 12; i++)
                {
                    Transform slot = grid.Find("Spell Slot " + i);
                    if (slot != null)
                        EnsureMagicSlotChrome(slot, out _, out _, out _, out _, out _);
                }
            }

            // Bake Selected Spell Icon inside Selected Spell Slot
            if (details != null)
            {
                Transform selSlot = details.Find("Selected Spell Slot");
                if (selSlot != null && selSlot.Find("Selected Spell Icon") == null)
                {
                    var go = new GameObject("Selected Spell Icon", typeof(RectTransform), typeof(Image));
                    go.transform.SetParent(selSlot, false);
                    go.transform.SetAsFirstSibling();
                    RectTransform r = (RectTransform)go.transform;
                    r.anchorMin = new Vector2(0.10f, 0.10f);
                    r.anchorMax = new Vector2(0.90f, 0.90f);
                    r.offsetMin = Vector2.zero;
                    r.offsetMax = Vector2.zero;
                    Image img = go.GetComponent<Image>();
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                }
            }

            // Bake Magic Equip Bar as a real editable Canvas panel (with 4 icon slots Q/E/R/T)
            EnsureMagicEquipBar();
        }

        // Mô tả: Tạo thanh 4 ô gán phép (Q/E/R/T) nếu canvas chưa có.
        void EnsureMagicEquipBar()
        {
            Transform layout = body != null ? body.Find("Magic Layout") : null;
            if (layout == null) return;

            Transform existing = FindMagicEquipBar();
            if (existing != null) return;

            // Lift Spell Grid and Spell Details so the bottom full-width Magic Equip Bar never overlaps them
            Transform grid = layout.Find("Spell Grid");
            Transform details = layout.Find("Spell Details");
            if (grid is RectTransform gridRect && gridRect.offsetMin.y < 60f)
                gridRect.offsetMin = new Vector2(gridRect.offsetMin.x, 64f);
            if (details is RectTransform detRect && detRect.offsetMin.y < 60f)
                detRect.offsetMin = new Vector2(detRect.offsetMin.x, 64f);

            RectTransform bar = Panel("Magic Equip Bar", layout, "panel_inset_dark",
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(0f, 0f), new Vector2(0f, 58f));

            Txt("Equip Title", bar, "GẮN PHÍM NHANH (nhấn Q / E / R / T):", 14, new Color(0.88f, 0.92f, 0.98f),
                new Vector2(0.02f, 0f), new Vector2(0.44f, 1f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);

            string[] keys = { "Q", "E", "R", "T" };
            for (int i = 0; i < keys.Length; i++)
            {
                int slotIdx = i;
                float x0 = 0.46f + i * 0.132f;
                float x1 = x0 + 0.120f;
                Button slotBtn = Btn("Equip Slot " + i, bar, "", "slot_empty",
                    new Vector2(x0, 0.08f), new Vector2(x1, 0.92f), Vector2.zero, Vector2.zero,
                    delegate { ExecuteMagicEquip(slotIdx); });

                var iconGo = new GameObject("Slot Icon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(slotBtn.transform, false);
                iconGo.transform.SetAsFirstSibling();
                RectTransform ir = (RectTransform)iconGo.transform;
                ir.anchorMin = new Vector2(0.08f, 0.08f);
                ir.anchorMax = new Vector2(0.56f, 0.92f);
                ir.offsetMin = Vector2.zero;
                ir.offsetMax = Vector2.zero;
                Image iconImg = iconGo.GetComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                Txt("Key Label", slotBtn.transform, keys[i], 16, Gold,
                    new Vector2(0.56f, 0f), new Vector2(0.95f, 1f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            }
        }

        // Mô tả: Gắn click cho từng ô thanh gán phép → ExecuteMagicEquip(ô).
        void BindMagicEquipBarButtons()
        {
            Transform bar = FindMagicEquipBar();
            if (bar == null) return;
            for (int i = 0; i < SpellCatalog.SkillBarSlotCount; i++)
            {
                int slotIdx = i;
                Transform btnT = bar.Find("Equip Slot " + i);
                Button btn = btnT != null ? btnT.GetComponent<Button>() : null;
                if (btn == null) continue;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(delegate { ExecuteMagicEquip(slotIdx); });
            }
        }

        // Mô tả: Học hoặc nâng cấp phép đang chọn qua PlayerSpellbook, phát hiệu ứng và cập nhật giao diện.
        void ExecuteMagicLearnOrUpgrade()
        {
            BindPlayerSpellbook();
            BindPlayerInventory();
            BindPlayerStats();
            BindPlayerQuests();
            if (playerSpellbook == null || string.IsNullOrEmpty(selectedMagicId)) return;

            if (playerSpellbook.TryLearnOrUpgrade(selectedMagicId, playerInventory, playerStats, playerQuests, out string msg)) ServiceFeedback.Play(gameObject, "learn_magic", true);
            lastMagicStatus = msg;
            UpdateMagicLayout(lastMagicStatus);
        }

        // Mô tả: Gán phép đang chọn vào ô kỹ năng slotIndex (phím Q/E/R/T) và báo kết quả.
        void ExecuteMagicEquip(int slotIndex)
        {
            BindPlayerSpellbook();
            if (playerSpellbook == null || string.IsNullOrEmpty(selectedMagicId)) return;

            SpellDefinition def = SpellCatalog.Get(selectedMagicId);
            if (def == null) return;

            string[] keys = { "Q", "E", "R", "T" };
            if (playerSpellbook.EquipSpell(slotIndex, def.id))
                lastMagicStatus = $"Đã gắn {def.name} vào phím [{keys[slotIndex]}].";
            else
                lastMagicStatus = "Hãy học phép này trước khi trang bị.";

            UpdateMagicLayout(lastMagicStatus);
        }

        // Mô tả: Gắn sự kiện Bia Giao Thương (một lần): 3 tab MUA/BÁN/TRAO ĐỔI, bộ lọc, ô vật phẩm,
        //   phân trang, thanh số lượng và nút thực hiện.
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

        // Mô tả: Dựng thanh chọn số lượng (-, +, Tối đa) trong thẻ vật phẩm giao dịch nếu chưa có.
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

        // Mô tả: Tăng/giảm số lượng giao dịch, kẹp trong [1, số tối đa có thể giao dịch].
        void AdjustTradeQuantity(int delta)
        {
            int maxQty = GetCurrentMaxTradeQuantity();
            tradeQuantity = Mathf.Clamp(tradeQuantity + delta, 1, Mathf.Max(1, maxQty));
            lastTradeStatus = null;
            UpdateTradeLayout();
        }

        // Mô tả: Đặt số lượng giao dịch bằng mức tối đa có thể.
        void SetTradeQuantityMax()
        {
            tradeQuantity = Mathf.Max(1, GetCurrentMaxTradeQuantity());
            lastTradeStatus = null;
            UpdateTradeLayout();
        }

        // Mô tả: Số lượng tối đa cho lựa chọn hiện tại: trao đổi theo nguyên liệu đang có,
        //   mua theo số vàng, bán theo số đang sở hữu (tối đa 99).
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

        // Mô tả: Lấy khóa (id gói trao đổi hoặc ItemId) của mục ở vị trí index để giữ lựa chọn khi danh sách thay đổi.
        string GetTradeKeyAtIndex(int index)
        {
            if (tab == 2)
            {
                var offers = TradeExchangeCatalog.Offers;
                return index >= 0 && index < offers.Count ? offers[index].id : null;
            }
            return index >= 0 && index < displayedItems.Count && displayedItems[index] != null ? displayedItems[index].ItemId : null;
        }

        // Mô tả: Tìm lại vị trí của mục theo khóa đã lưu; -1 nếu không còn.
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

        // Mô tả: Thực hiện giao dịch theo tab: MUA (trừ vàng, thêm đồ, hoàn vàng nếu túi đầy),
        //   BÁN (bớt đồ, cộng vàng theo SellPrice), TRAO ĐỔI (TradeExchangeCatalog.TryExchange);
        //   báo sự kiện 'trade:*' cho nhiệm vụ và hiện thông báo kết quả.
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
                if (TradeExchangeCatalog.TryExchange(offers[selected], playerInventory, qty, out string msg))
                {
                    if (playerQuests != null)
                    {
                        playerQuests.NotifyEvent("trade:exchange", qty);
                        playerQuests.NotifyEvent("trade:any", qty);
                    }
                }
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
                // [TÌM] mua vật phẩm
                // [TIM] mua vat pham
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
                if (playerQuests != null)
                {
                    playerQuests.NotifyEvent("trade:buy", qty);
                    playerQuests.NotifyEvent("trade:any", qty);
                }
                lastTradeStatus = $"Đã mua {qty}× {item.ItemName} (-{totalCost:N0} Vàng).";
                UpdateTradeLayout(lastTradeStatus);
            }
            else if (tab == 1)
            {
                int owned = playerInventory.CountOf(item.ItemId);
                // [TÌM] bán vật phẩm
                // [TIM] ban vat pham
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
                if (playerQuests != null)
                {
                    playerQuests.NotifyEvent("trade:sell", sellQty);
                    playerQuests.NotifyEvent("trade:any", sellQty);
                }
                lastTradeStatus = $"Đã bán {sellQty}× {item.ItemName} (+{gainGold:N0} Vàng).";
                UpdateTradeLayout(lastTradeStatus);
            }
        }

        // Mô tả: Vẽ lại Bia Giao Thương: lập danh sách vật phẩm theo tab + bộ lọc, ô vật phẩm và phân trang,
        //   thẻ chi tiết (giá, số lượng, tổng tiền), vàng hiện có, nhãn và trạng thái nút thực hiện.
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

        // Mô tả: Kiểm tra vật phẩm có khớp bộ lọc giao thương: Tất cả / Trang bị / Tiêu hao / Nguyên liệu.
        bool MatchesTradeFilter(ItemData item)
        {
            return tradeFilter == 0 || (tradeFilter == 1 && item.IsEquipment) ||
                (tradeFilter == 2 && item.IsConsumable) || (tradeFilter == 3 && item.Category == ItemCategory.Material);
        }

        // Mô tả: Nâng cấp canvas nhiệm vụ cũ (2 tab) lên 3 tab CHÍNH TUYẾN / PHỤ / SĂN THƯỞNG và bổ sung phần tử còn thiếu.
        void EnsureQuestCanvasHierarchy()
        {
            if (body == null) return;
            Transform layout = body.Find("Quest Layout");
            if (layout == null) return;

            // 1. Ensure 3 Quest Tabs (Main, Side, Bounty) without overwriting already-baked Canvas transforms
            Transform tabs = layout.Find("Quest Tabs");
            if (tabs != null)
            {
                bool upgradingFromLegacyTwoTabs = tabs.Find("Tab 2") == null;
                string[] labels = { "CHÍNH TUYẾN", "NHIỆM VỤ PHỤ", "SĂN THƯỞNG" };
                for (int i = 0; i < 3; i++)
                {
                    Transform t = tabs.Find("Tab " + i);
                    if (t == null)
                    {
                        Btn("Tab " + i, (RectTransform)tabs, labels[i], i == tab ? "tab_active" : "tab_inactive",
                            new Vector2(i / 3f, 0f), new Vector2((i + 1) / 3f, 1f), new Vector2(4, 1), new Vector2(-4, -1), delegate { });
                    }
                    else if (upgradingFromLegacyTwoTabs)
                    {
                        // One-time re-anchor into 3 equal columns when upgrading a legacy 2-tab canvas
                        RectTransform rt = (RectTransform)t;
                        rt.anchorMin = new Vector2(i / 3f, 0f);
                        rt.anchorMax = new Vector2((i + 1) / 3f, 1f);
                        rt.offsetMin = new Vector2(4, 1);
                        rt.offsetMax = new Vector2(-4, -1);
                    }
                }
            }

            // 2. Ensure Pagination Bar inside Quest List
            Transform list = layout.Find("Quest List");
            if (list != null && list.Find("Quest Pages") == null)
            {
                RectTransform pages = Rect("Quest Pages", (RectTransform)list,
                    new Vector2(.05f, 0f), new Vector2(.95f, 0f), new Vector2(0, 8), new Vector2(0, 42));
                Btn("Previous", pages, "‹", "tab_inactive",
                    new Vector2(0f, 0f), new Vector2(.26f, 1f), Vector2.zero, Vector2.zero, delegate { });
                Txt("Page Label", pages, "1 / 1", 14, Gold,
                    new Vector2(.28f, 0f), new Vector2(.72f, 1f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
                Btn("Next", pages, "›", "tab_inactive",
                    new Vector2(.74f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, delegate { });
                pages.SetAsLastSibling();
            }

            // 3. Ensure Quest Meta, Reward Bar & Track Action inside Quest Details
            Transform detail = layout.Find("Quest Details");
            if (detail != null)
            {
                RectTransform dRect = (RectTransform)detail;
                if (detail.Find("Quest Meta") == null)
                {
                    Txt("Quest Meta", dRect, "", 12, new Color(.44f, .29f, .16f),
                        new Vector2(.06f, .81f), new Vector2(.94f, .87f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
                }

                if (detail.Find("Quest Reward Bar") == null)
                {
                    RectTransform rewardBar = Rect("Quest Reward Bar", dRect,
                        new Vector2(.06f, .19f), new Vector2(.94f, .31f), Vector2.zero, Vector2.zero);
                    Txt("Reward Summary", rewardBar, "", 14, new Color(.22f, .17f, .12f),
                        new Vector2(0f, 0f), new Vector2(.62f, 1f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);

                    for (int i = 0; i < 2; i++)
                    {
                        float xMin = 0.64f + i * 0.18f;
                        RectTransform slot = Rect("Reward Slot " + i, rewardBar,
                            new Vector2(xMin, .06f), new Vector2(xMin + 0.16f, .94f), Vector2.zero, Vector2.zero);
                        Image bg = slot.gameObject.AddComponent<Image>();
                        bg.sprite = SpriteFor("slot_empty");
                        bg.type = Image.Type.Sliced;
                    }
                }

                if (detail.Find("Track Action") == null)
                {
                    // Adjust Accept Action slightly left and add Track Action on the right
                    Transform accept = detail.Find("Accept Action");
                    if (accept is RectTransform aRect)
                    {
                        aRect.anchorMin = new Vector2(.06f, 0f);
                        aRect.anchorMax = new Vector2(.62f, 0f);
                        aRect.offsetMin = new Vector2(0, 8);
                        aRect.offsetMax = new Vector2(-4, 54);
                    }
                    Btn("Track Action", dRect, "THEO DÕI", "tab_inactive",
                        new Vector2(.64f, 0f), new Vector2(.94f, 0f), new Vector2(4, 8), new Vector2(0, 54), delegate { });
                }
            }
        }

        // Mô tả: Gắn sự kiện Bia Nhiệm Vụ (một lần): 3 tab, các dòng nhiệm vụ, phân trang, nút nhận/nhận thưởng và nút theo dõi.
        void BindQuestLayout()
        {
            if (body == null) return;
            Transform layout = body.Find("Quest Layout");
            if (layout == null) return;
            if (!boundPopupRoots.Add(layout.GetInstanceID())) return;

            for (int i = 0; i < 3; i++)
            {
                int index = i;
                Transform questTab = layout.Find("Quest Tabs/Tab " + i);
                if (questTab != null && questTab.GetComponent<Button>() != null)
                {
                    questTab.GetComponent<Button>().onClick.RemoveAllListeners();
                    questTab.GetComponent<Button>().onClick.AddListener(delegate
                    {
                        tab = index; questPage = 0; selected = 0; selectedQuestId = null; lastQuestStatus = null; actionUsed = false;
                        UpdateQuestLayout();
                    });
                }
            }

            for (int i = 0; i < 5; i++)
            {
                int rowIndex = i;
                Transform row = layout.Find("Quest List/Quest Row " + i);
                if (row != null && row.GetComponent<Button>() != null)
                {
                    row.GetComponent<Button>().onClick.RemoveAllListeners();
                    row.GetComponent<Button>().onClick.AddListener(delegate
                    {
                        List<QuestDefinition> entries = VisibleQuests();
                        int entryIndex = questPage * 5 + rowIndex;
                        if (entryIndex < 0 || entryIndex >= entries.Count) return;
                        selected = entryIndex;
                        selectedQuestId = entries[entryIndex].id;
                        lastQuestStatus = null;
                        actionUsed = false;
                        UpdateQuestLayout();
                    });
                }
            }

            Transform prevBtn = layout.Find("Quest List/Quest Pages/Previous");
            if (prevBtn != null && prevBtn.GetComponent<Button>() != null)
            {
                prevBtn.GetComponent<Button>().onClick.RemoveAllListeners();
                prevBtn.GetComponent<Button>().onClick.AddListener(delegate
                {
                    if (questPage <= 0) return;
                    questPage--;
                    List<QuestDefinition> entries = VisibleQuests();
                    int firstIdx = questPage * 5;
                    if (firstIdx >= 0 && firstIdx < entries.Count)
                    {
                        selected = firstIdx;
                        selectedQuestId = entries[firstIdx].id;
                    }
                    lastQuestStatus = null;
                    UpdateQuestLayout();
                });
            }

            Transform nextBtn = layout.Find("Quest List/Quest Pages/Next");
            if (nextBtn != null && nextBtn.GetComponent<Button>() != null)
            {
                nextBtn.GetComponent<Button>().onClick.RemoveAllListeners();
                nextBtn.GetComponent<Button>().onClick.AddListener(delegate
                {
                    List<QuestDefinition> entries = VisibleQuests();
                    int totalPages = Mathf.Max(1, Mathf.CeilToInt(entries.Count / 5f));
                    if (questPage + 1 >= totalPages) return;
                    questPage++;
                    int firstIdx = questPage * 5;
                    if (firstIdx >= 0 && firstIdx < entries.Count)
                    {
                        selected = firstIdx;
                        selectedQuestId = entries[firstIdx].id;
                    }
                    lastQuestStatus = null;
                    UpdateQuestLayout();
                });
            }

            Transform action = layout.Find("Quest Details/Accept Action");
            if (action != null && action.GetComponent<Button>() != null)
            {
                action.GetComponent<Button>().onClick.RemoveAllListeners();
                action.GetComponent<Button>().onClick.AddListener(ExecuteQuestPrimaryAction);
            }

            Transform track = layout.Find("Quest Details/Track Action");
            if (track != null && track.GetComponent<Button>() != null)
            {
                track.GetComponent<Button>().onClick.RemoveAllListeners();
                track.GetComponent<Button>().onClick.AddListener(ExecuteQuestTrackAction);
            }
        }

        // Mô tả: Nút chính của nhiệm vụ đang chọn: chưa nhận → nhận (nếu đã mở khóa, không thì báo lý do);
        //   đã hoàn thành → nhận thưởng (TryClaim).
        void ExecuteQuestPrimaryAction()
        {
            List<QuestDefinition> entries = VisibleQuests();
            if (playerQuests == null || selected < 0 || selected >= entries.Count) return;

            QuestDefinition q = entries[selected];
            selectedQuestId = q.id;
            int st = playerQuests.GetState(q.id);

            if (st == 0)
            {
                if (!playerQuests.IsUnlocked(q, out string lockReason))
                {
                    lastQuestStatus = lockReason;
                }
                else if (playerQuests.Accept(q.id))
                {
                    lastQuestStatus = $"Đã nhận nhiệm vụ: {q.title}!";
                }
            }
            else if (st == 2)
            {
                playerQuests.TryClaim(q.id, out string claimMsg);
                lastQuestStatus = claimMsg;
            }

            UpdateQuestLayout();
        }

        // Mô tả: Ghim/bỏ ghim theo dõi nhiệm vụ đang làm hoặc chờ nhận thưởng (hiện trên HUD).
        void ExecuteQuestTrackAction()
        {
            List<QuestDefinition> entries = VisibleQuests();
            if (playerQuests == null || selected < 0 || selected >= entries.Count) return;

            QuestDefinition q = entries[selected];
            int st = playerQuests.GetState(q.id);
            if (st != 1 && st != 2) return;

            selectedQuestId = q.id;
            if (playerQuests.TrackedQuestId == q.id)
            {
                playerQuests.SetTrackedQuest(null);
                lastQuestStatus = "Đã bỏ ghim theo dõi nhiệm vụ.";
            }
            else
            {
                playerQuests.SetTrackedQuest(q.id);
                lastQuestStatus = $"Đang theo dõi trên HUD: {q.title}";
            }
            UpdateQuestLayout();
        }

        // Mô tả: Đổi chỉ số tab sang loại nhiệm vụ: 0=Main, 1=Side, 2=Bounty.
        string QuestCategoryForTab(int tabIndex)
        {
            if (tabIndex == 1) return "Side";
            if (tabIndex == 2) return "Bounty";
            return "Main";
        }

        // Mô tả: Nhóm sắp xếp nhiệm vụ: 0 chờ nhận thưởng, 1 đang làm, 2 có thể nhận, 3 bị khóa, 4 đã xong.
        int QuestSortBucket(QuestDefinition q)
        {
            if (playerQuests == null || q == null) return 9;
            int st = playerQuests.GetState(q.id);
            if (st == 2) return 0; // Ready to claim
            if (st == 1) return 1; // In progress
            if (st == 0) return playerQuests.IsUnlocked(q, out _) ? 2 : 3; // Available vs Locked
            return 4; // Completed
        }

        // Mô tả: Danh sách nhiệm vụ thuộc tab hiện tại, đã sắp xếp theo QuestSortBucket.
        List<QuestDefinition> VisibleQuests()
        {
            var entries = new List<QuestDefinition>();
            if (playerQuests == null) return entries;
            string cat = QuestCategoryForTab(tab);
            for (int i = 0; i < playerQuests.Definitions.Count; i++)
            {
                QuestDefinition q = playerQuests.Definitions[i];
                if (q != null && q.category == cat)
                    entries.Add(q);
            }
            // Stable sort by priority bucket while keeping JSON order inside each bucket
            entries.Sort((a, b) =>
            {
                int ba = QuestSortBucket(a);
                int bb = QuestSortBucket(b);
                if (ba != bb) return ba.CompareTo(bb);
                return 0;
            });
            return entries;
        }

        // Mô tả: Vẽ lại Bia Nhiệm Vụ: dòng nhiệm vụ (trạng thái, màu), phân trang, chi tiết (mô tả, mục tiêu,
        //   tiến độ, phần thưởng, điều kiện mở khóa) và trạng thái nút nhận/nhận thưởng/theo dõi.
        // [TÌM] bảng nhiệm vụ chồng chữ | bố cục chi tiết nhiệm vụ
        // [TIM] bang nhiem vu chong chu | bo cuc chi tiet nhiem vu
        // Mô tả: Xếp khung chi tiết nhiệm vụ thành các dải không chồng nhau (từ trên xuống): tên, gạch ngang, dòng gợi ý
        //   (chỉ khi có), mô tả, MỤC TIÊU, PHẦN THƯỞNG, trạng thái, nút. Chữ dài tự thu nhỏ thay vì tràn sang dải khác.
        void LayoutQuestDetails(Transform details, bool hasMeta)
        {
            void Band(string path, float yMin, float yMax, float fontMax, float fontMin, TextAlignmentOptions? align = null)
            {
                if (!(details.Find(path) is RectTransform rect)) return;
                rect.anchorMin = new Vector2(.07f, yMin); rect.anchorMax = new Vector2(.93f, yMax);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                TMP_Text text = rect.GetComponent<TMP_Text>();
                if (text == null || fontMax <= 0f) return;
                text.enableAutoSizing = true; text.fontSizeMax = fontMax; text.fontSizeMin = fontMin;
                text.textWrappingMode = TextWrappingModes.Normal;
                text.overflowMode = TextOverflowModes.Ellipsis;
                text.margin = Vector4.zero;
                if (align.HasValue) text.alignment = align.Value;
            }
            Band("Quest Meta", .805f, .86f, 13f, 10f, TextAlignmentOptions.Center);
            details.Find("Quest Meta")?.gameObject.SetActive(hasMeta);
            Band("Quest Description", .63f, hasMeta ? .80f : .855f, 15f, 11f, TextAlignmentOptions.TopLeft);
            Band("Objectives Heading", .565f, .62f, 18f, 14f);
            Band("Quest Objectives", .39f, .56f, 15f, 11f, TextAlignmentOptions.TopLeft);
            Band("Rewards Heading", .315f, .375f, 18f, 14f);
        }

        void UpdateQuestLayout()
        {
            Transform layout = body != null ? body.Find("Quest Layout") : null;
            if (layout == null) return;
            EnsureQuestCanvasHierarchy();

            List<QuestDefinition> entries = VisibleQuests();

            // Resolve stable selection by selectedQuestId
            int resolvedIdx = -1;
            if (!string.IsNullOrEmpty(selectedQuestId))
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    if (entries[i].id == selectedQuestId) { resolvedIdx = i; break; }
                }
            }
            if (resolvedIdx < 0 && entries.Count > 0)
            {
                resolvedIdx = Mathf.Clamp(selected < 0 ? 0 : selected, 0, entries.Count - 1);
                selectedQuestId = entries[resolvedIdx].id;
            }
            selected = resolvedIdx;

            int totalPages = Mathf.Max(1, Mathf.CeilToInt(entries.Count / 5f));
            questPage = Mathf.Clamp(questPage, 0, totalPages - 1);

            // Update 3 Tabs + Ready-to-Claim indicator
            string[] tabBaseNames = { "CHÍNH TUYẾN", "NHIỆM VỤ PHỤ", "SĂN THƯỞNG" };
            for (int i = 0; i < 3; i++)
            {
                Transform button = layout.Find("Quest Tabs/Tab " + i);
                if (button == null) continue;
                Image tabImg = button.GetComponent<Image>();
                if (tabImg != null) tabImg.sprite = SpriteFor(i == tab ? "tab_active" : "tab_inactive");
                Transform label = button.Find("Label");
                if (label != null)
                {
                    int readyCount = playerQuests != null ? playerQuests.CountReadyToClaim(QuestCategoryForTab(i)) : 0;
                    label.GetComponent<TMP_Text>().text = readyCount > 0
                        ? $"{tabBaseNames[i]} ({readyCount}!)"
                        : tabBaseNames[i];
                }
            }

            // Update 5 List Rows for current page
            int pageStart = questPage * 5;
            for (int i = 0; i < 5; i++)
            {
                Transform row = layout.Find("Quest List/Quest Row " + i);
                if (row == null) continue;
                int entryIdx = pageStart + i;
                bool visible = entryIdx < entries.Count;
                row.gameObject.SetActive(visible);
                if (!visible) continue;

                QuestDefinition q = entries[entryIdx];
                Image rowImg = row.GetComponent<Image>();
                if (rowImg != null) rowImg.sprite = SpriteFor(entryIdx == selected ? "row_selected" : "row_normal");

                Transform label = row.Find("Quest Name");
                if (label != null && playerQuests != null)
                {
                    int state = playerQuests.GetState(q.id);
                    bool unlocked = playerQuests.IsUnlocked(q, out _);
                    bool isTracked = playerQuests.TrackedQuestId == q.id && (state == 1 || state == 2);
                    int doneCount = playerQuests.GetCompletedCount(q.id);

                    string tag;
                    if (state == 2) tag = "  <color=#FFD25C>★ NHẬN THƯỞNG</color>";
                    else if (state == 1) tag = isTracked ? "  <color=#6EE0FF>★ THEO DÕI</color>" : "  <color=#8BE9FD>• ĐANG LÀM</color>";
                    else if (state == 3) tag = "  <color=#7CE89A>[x] XONG</color>";
                    else if (!unlocked) tag = "  <color=#999999>[KHÓA]</color>";
                    else if (q.repeatable && doneCount > 0) tag = $"  <color=#B8E986>(LẶP LẠI ×{doneCount})</color>"; // "↻" không có trong font LiberationSans
                    else tag = "  <color=#F8D57E>• MỚI</color>";

                    TMP_Text rowTxt = label.GetComponent<TMP_Text>();
                    rowTxt.color = unlocked || state > 0 ? Gold : new Color(.62f, .60f, .58f);
                    rowTxt.text = q.title + tag;
                }
            }

            // Update Pagination Controls (always visible on baked Canvas; buttons disable at bounds)
            Transform pagesBar = layout.Find("Quest List/Quest Pages");
            if (pagesBar != null)
            {
                pagesBar.gameObject.SetActive(true);
                Transform pageLabel = pagesBar.Find("Page Label");
                if (pageLabel != null) pageLabel.GetComponent<TMP_Text>().text = $"{questPage + 1} / {totalPages}";
                Transform prev = pagesBar.Find("Previous");
                if (prev != null && prev.GetComponent<Button>() != null) prev.GetComponent<Button>().interactable = questPage > 0;
                Transform next = pagesBar.Find("Next");
                if (next != null && next.GetComponent<Button>() != null) next.GetComponent<Button>().interactable = questPage + 1 < totalPages;
            }

            // Update Quest Details Panel
            Transform details = layout.Find("Quest Details");
            if (details == null) return;

            QuestDefinition quest = selected >= 0 && selected < entries.Count ? entries[selected] : null;
            int questState = quest != null && playerQuests != null ? playerQuests.GetState(quest.id) : 0;
            string lockReason = string.Empty;
            bool questUnlocked = quest != null && playerQuests != null && playerQuests.IsUnlocked(quest, out lockReason);

            Transform name = details.Find("Quest Name");
            if (name != null) name.GetComponent<TMP_Text>().text = quest != null ? quest.title : "CHƯA CÓ NHIỆM VỤ";

            Transform meta = details.Find("Quest Meta");
            if (meta != null)
            {
                if (quest == null)
                {
                    meta.GetComponent<TMP_Text>().text = "";
                }
                else
                {
                    int done = playerQuests != null ? playerQuests.GetCompletedCount(quest.id) : 0;
                    string hint = !string.IsNullOrEmpty(quest.giverHint) ? quest.giverHint : "";
                    if (quest.repeatable && done > 0)
                        hint = string.IsNullOrEmpty(hint) ? $"Đã hoàn thành: {done} lần" : $"{hint}  ·  Đã xong: {done} lần";
                    meta.GetComponent<TMP_Text>().text = hint;
                }
            }

            Transform description = details.Find("Quest Description");
            if (description != null) description.GetComponent<TMP_Text>().text = quest != null ? quest.description : "";
            LayoutQuestDetails(details, meta != null && !string.IsNullOrEmpty(meta.GetComponent<TMP_Text>().text));

            Transform objectives = details.Find("Quest Objectives");
            if (objectives != null)
            {
                if (quest == null || playerQuests == null)
                {
                    objectives.GetComponent<TMP_Text>().text = "";
                }
                else
                {
                    var sb = new System.Text.StringBuilder();
                    QuestObjectiveDefinition[] objs = quest.GetObjectives();
                    for (int i = 0; i < objs.Length; i++)
                    {
                        if (i > 0) sb.Append('\n');
                        int cur = playerQuests.GetObjectiveProgress(quest.id, i);
                        int target = objs[i].EffectiveTarget;
                        bool done = cur >= target;
                        string prefix = done ? "<color=#1F7A3E>[x]</color> " : "• ";
                        string deliveryTag = objs[i].consumeOnClaim ? " [Giao nộp]" : "";
                        sb.Append(prefix).Append(objs[i].description).Append(deliveryTag)
                          .Append("  (").Append(cur).Append('/').Append(target).Append(')');
                    }
                    objectives.GetComponent<TMP_Text>().text = sb.ToString();
                }
            }

            // Legacy Quest Rewards text (hide if new Quest Reward Bar exists)
            Transform legacyRewards = details.Find("Quest Rewards");
            Transform rewardBar = details.Find("Quest Reward Bar");
            if (legacyRewards != null) legacyRewards.gameObject.SetActive(rewardBar == null);

            if (rewardBar != null)
            {
                Transform summary = rewardBar.Find("Reward Summary");
                if (summary != null)
                {
                    if (quest == null)
                    {
                        summary.GetComponent<TMP_Text>().text = "";
                    }
                    else
                    {
                        var rParts = new List<string>();
                        if (quest.experienceReward > 0) rParts.Add($"<b>+{quest.experienceReward} EXP</b>");
                        if (quest.goldReward > 0) rParts.Add($"<b>+{quest.goldReward:N0} Vàng</b>");
                        summary.GetComponent<TMP_Text>().text = string.Join("\n", rParts);
                    }
                }

                for (int i = 0; i < 2; i++)
                {
                    Transform slot = rewardBar.Find("Reward Slot " + i);
                    if (slot == null) continue;
                    QuestRewardItem rw = quest != null && quest.itemRewards != null && i < quest.itemRewards.Length
                        ? quest.itemRewards[i] : null;
                    ItemData rwItem = rw != null && playerInventory != null && playerInventory.Database != null
                        ? playerInventory.Database.Get(rw.itemId) : null;

                    slot.gameObject.SetActive(rwItem != null);
                    if (rwItem != null)
                    {
                        ShowItemIcon(slot, rwItem, rw.quantity, showBadges: true, isCatalogPreview: true);
                        DungeonMerchant.UI.UIHoverTooltipTrigger.Set(slot, $"{rwItem.ItemName} (×{rw.quantity})", rwItem.Description);
                    }
                    else
                    {
                        DungeonMerchant.UI.UIHoverTooltipTrigger.Set(slot, null);
                    }
                }
            }
            else if (legacyRewards != null)
            {
                legacyRewards.GetComponent<TMP_Text>().text = quest != null
                    ? $"+{quest.experienceReward} EXP  ·  +{quest.goldReward:N0} Vàng"
                    : "";
            }

            // Primary Action button
            Transform action = details.Find("Accept Action");
            if (action != null)
            {
                Transform label = action.Find("Label");
                Button button = action.GetComponent<Button>();
                bool canAct = quest != null && ((questState == 0 && questUnlocked) || questState == 2);
                if (button != null) button.interactable = canAct;
                if (label != null)
                {
                    label.GetComponent<TMP_Text>().text =
                        quest == null ? "KHÔNG CÓ" :
                        questState == 2 ? "NHẬN THƯỞNG" :
                        questState == 1 ? "ĐANG THỰC HIỆN" :
                        questState == 3 ? "ĐÃ HOÀN THÀNH" :
                        !questUnlocked ? "CHƯA MỞ KHÓA" : "NHẬN NHIỆM VỤ";
                }
            }

            // Track Action button
            Transform track = details.Find("Track Action");
            if (track != null)
            {
                bool canTrack = quest != null && (questState == 1 || questState == 2);
                Button trackBtn = track.GetComponent<Button>();
                if (trackBtn != null) trackBtn.interactable = canTrack;
                bool isTracked = canTrack && playerQuests != null && playerQuests.TrackedQuestId == quest.id;
                Image trackImg = track.GetComponent<Image>();
                if (trackImg != null) trackImg.sprite = SpriteFor(isTracked ? "tab_active" : "tab_inactive");
                Transform tLabel = track.Find("Label");
                if (tLabel != null) tLabel.GetComponent<TMP_Text>().text = isTracked ? "★ ĐANG THEO DÕI" : "THEO DÕI";
            }

            // Status footer
            Transform status = details.Find("Quest Status");
            if (status != null)
            {
                string defaultStatus = quest == null ? "Chưa có nhiệm vụ trong mục này." :
                    questState == 2 ? "★ Đã đủ điều kiện — bấm NHẬN THƯỞNG ngay!" :
                    questState == 1 ? "Hãy hoàn thành các mục tiêu phía trên." :
                    questState == 3 ? "Đã hoàn thành và nhận toàn bộ phần thưởng." :
                    !questUnlocked ? lockReason : "Bấm NHẬN NHIỆM VỤ để bắt đầu theo dõi.";
                status.GetComponent<TMP_Text>().text = !string.IsNullOrEmpty(lastQuestStatus) ? lastQuestStatus : defaultStatus;
            }
        }

        // Mô tả: Vẽ lại Bia Phù Thủy: lưới 12 ô phép theo trang (cấp, khóa/mở), chi tiết phép đang chọn
        //   (mô tả, sát thương, hồi chiêu, mana, nguyên liệu yêu cầu), nút học/nâng cấp và thanh gán phím.
        void UpdateMagicLayout(string statusOverride = null)
        {
            Transform layout = body != null ? body.Find("Magic Layout") : null;
            if (layout == null) return;

            BindPlayerSpellbook();
            BindPlayerInventory();
            BindPlayerStats();
            EnsureMagicEquipBar();

            Transform grid = layout.Find("Spell Grid");
            Transform details = layout.Find("Spell Details");
            if (grid == null || details == null) return;

            var spells = SpellCatalog.MagicSpells;
            int totalSpells = spells.Count;
            int pageCount = Mathf.Max(1, Mathf.CeilToInt(totalSpells / 12f));
            magicPage = Mathf.Clamp(magicPage, 0, pageCount - 1);

            // Resolve selection (preserve selectedMagicId across actions)
            int resolvedIndex = -1;
            if (!string.IsNullOrEmpty(selectedMagicId))
            {
                for (int i = 0; i < totalSpells; i++)
                {
                    if (string.Equals(spells[i].id, selectedMagicId, System.StringComparison.OrdinalIgnoreCase))
                    {
                        resolvedIndex = i;
                        break;
                    }
                }
            }
            if (resolvedIndex < 0 && totalSpells > 0)
            {
                resolvedIndex = Mathf.Clamp(selected >= 0 ? selected : 0, 0, totalSpells - 1);
                selectedMagicId = spells[resolvedIndex].id;
            }
            selected = resolvedIndex;

            string[] hotkeyLabels = { "Q", "E", "R", "T" };

            Transform heading = grid.Find("Spell Heading");
            if (heading != null && heading.GetComponent<TMP_Text>() != null)
                heading.GetComponent<TMP_Text>().text = "SÁCH PHÉP THUẬT";

            for (int i = 0; i < 12; i++)
            {
                Transform slot = grid.Find("Spell Slot " + i);
                if (slot == null) continue;
                int idx = magicPage * 12 + i;
                bool hasSpell = idx >= 0 && idx < totalSpells;
                SkillDragSource.Configure(slot, playerSpellbook, hasSpell ? spells[idx].id : null);
                Button btn = slot.GetComponent<Button>();
                Image bg = slot.GetComponent<Image>();

                EnsureMagicSlotChrome(slot, out Image accentBar, out Image iconImg, out TMP_Text nameText, out TMP_Text lvText, out TMP_Text keyText);

                if (!hasSpell)
                {
                    if (btn != null) btn.interactable = false;
                    if (bg != null) { bg.sprite = SpriteFor("slot_locked"); bg.color = new Color(0.65f, 0.65f, 0.7f, 0.75f); }
                    if (accentBar != null) accentBar.gameObject.SetActive(false);
                    if (iconImg != null) iconImg.gameObject.SetActive(false);
                    if (nameText != null) nameText.text = "";
                    if (lvText != null) lvText.text = "";
                    if (keyText != null) keyText.text = "";
                    DungeonMerchant.UI.UIHoverTooltipTrigger.Set(slot, null);
                    continue;
                }

                SpellDefinition def = spells[idx];
                int lv = playerSpellbook != null ? playerSpellbook.GetSpellLevel(def.id) : (def.unlockedByDefault ? 1 : 0);
                bool learned = lv > 0;
                bool isSelected = idx == selected;
                int equippedIdx = playerSpellbook != null ? playerSpellbook.FindEquippedSlot(def.id) : -1;

                DungeonMerchant.UI.UIHoverTooltipTrigger.Set(slot, def.name,
                    learned ? $"Cấp {lv}/{def.GetEffectiveMaxLevel()}" + (equippedIdx >= 0 ? $" • Phím [{hotkeyLabels[equippedIdx]}]" : "") : "Chưa học");

                if (btn != null) btn.interactable = true;
                if (bg != null)
                {
                    bg.sprite = SpriteFor(isSelected ? "slot_selected" : (learned ? "slot_empty" : "slot_locked"));
                    bg.color = learned ? Color.white : new Color(0.72f, 0.72f, 0.80f, 0.92f);
                }
                if (accentBar != null)
                {
                    accentBar.gameObject.SetActive(true);
                    Color c = def.GetAccentColor();
                    accentBar.color = learned ? c : new Color(c.r * 0.55f, c.g * 0.55f, c.b * 0.55f, 0.7f);
                }
                if (iconImg != null)
                {
                    Sprite sp = SpellCatalog.GetIcon(def.id);
                    iconImg.gameObject.SetActive(sp != null);
                    iconImg.sprite = sp;
                    iconImg.color = learned ? Color.white : new Color(0.55f, 0.55f, 0.62f, 0.85f);
                }
                if (nameText != null)
                {
                    nameText.text = def.shortName;
                    nameText.color = learned ? Color.white : new Color(0.75f, 0.78f, 0.85f);
                }
                if (lvText != null)
                {
                    lvText.text = learned ? ("C" + lv) : "KHÓA";
                    lvText.color = learned ? (lv >= def.GetEffectiveMaxLevel() ? Gold : new Color(0.52f, 0.92f, 1f)) : new Color(0.85f, 0.55f, 0.55f);
                }
                if (keyText != null)
                {
                    keyText.text = equippedIdx >= 0 && equippedIdx < hotkeyLabels.Length ? hotkeyLabels[equippedIdx] : "";
                    keyText.color = Gold;
                }
            }

            Transform pageLabel = grid.Find("Page Label");
            if (pageLabel != null && pageLabel.GetComponent<TMP_Text>() != null)
                pageLabel.GetComponent<TMP_Text>().text = $"{magicPage + 1} / {pageCount}";

            Transform prevBtn = grid.Find("Page Previous");
            Transform nextBtn = grid.Find("Page Next");
            if (prevBtn != null && prevBtn.GetComponent<Button>() != null) prevBtn.GetComponent<Button>().interactable = magicPage > 0;
            if (nextBtn != null && nextBtn.GetComponent<Button>() != null) nextBtn.GetComponent<Button>().interactable = magicPage + 1 < pageCount;

            if (selected < 0 || selected >= totalSpells) return;

            SpellDefinition sel = spells[selected];
            int currentLv = playerSpellbook != null ? playerSpellbook.GetSpellLevel(sel.id) : (sel.unlockedByDefault ? 1 : 0);
            int maxLv = sel.GetEffectiveMaxLevel();
            bool isLearned = currentLv > 0;
            bool isMax = currentLv >= maxLv;
            int attack = playerStats != null ? playerStats.Attack : 10;
            int magicPower = playerStats != null ? playerStats.MagicPower : 5;
            int playerLevel = playerStats != null ? playerStats.Level : 1;

            Transform selSlot = details.Find("Selected Spell Slot");
            if (selSlot != null)
            {
                Image selImg = selSlot.GetComponent<Image>();
                Sprite selIcon = SpellCatalog.GetIcon(sel.id);
                if (selImg != null)
                {
                    selImg.sprite = SpriteFor(isLearned ? "slot_selected" : "slot_locked");
                    selImg.color = Color.white;
                }

                Transform selIconT = selSlot.Find("Selected Spell Icon");
                Image selIconImg;
                if (selIconT == null)
                {
                    var go = new GameObject("Selected Spell Icon", typeof(RectTransform), typeof(Image));
                    go.transform.SetParent(selSlot, false);
                    go.transform.SetAsFirstSibling();
                    RectTransform r = (RectTransform)go.transform;
                    r.anchorMin = new Vector2(0.10f, 0.10f);
                    r.anchorMax = new Vector2(0.90f, 0.90f);
                    r.offsetMin = Vector2.zero;
                    r.offsetMax = Vector2.zero;
                    selIconImg = go.GetComponent<Image>();
                    selIconImg.preserveAspect = true;
                    selIconImg.raycastTarget = false;
                }
                else selIconImg = selIconT.GetComponent<Image>();

                if (selIconImg != null)
                {
                    selIconImg.gameObject.SetActive(selIcon != null);
                    selIconImg.sprite = selIcon;
                    selIconImg.color = isLearned ? Color.white : new Color(0.6f, 0.6f, 0.68f, 0.88f);
                }

                TMP_Text badge = selSlot.Find("Selected Level Badge") != null
                    ? selSlot.Find("Selected Level Badge").GetComponent<TMP_Text>()
                    : Txt("Selected Level Badge", selSlot, "", 12, Gold, new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.36f), Vector2.zero, Vector2.zero, TextAlignmentOptions.BottomRight);
                badge.text = isLearned ? $"C{currentLv}" : "KHÓA";
                badge.color = isLearned ? Gold : new Color(0.95f, 0.55f, 0.55f);
                DungeonMerchant.UI.UIHoverTooltipTrigger.Set(selSlot, sel.name, isLearned ? $"Cấp {currentLv}/{maxLv}" : "Chưa học");
            }

            Transform spellTitle = details.Find("Spell Name");
            if (spellTitle != null && spellTitle.GetComponent<TMP_Text>() != null)
            {
                spellTitle.GetComponent<TMP_Text>().text = isLearned
                    ? $"{sel.name.ToUpperInvariant()} - CẤP {currentLv}/{maxLv}"
                    : $"{sel.name.ToUpperInvariant()} - CHƯA HỌC";
            }

            Transform spellDesc = details.Find("Spell Description");
            if (spellDesc != null && spellDesc.GetComponent<TMP_Text>() != null)
                spellDesc.GetComponent<TMP_Text>().text = sel.description;

            Transform spellStats = details.Find("Spell Stats");
            if (spellStats != null && spellStats.GetComponent<TMP_Text>() != null)
                spellStats.GetComponent<TMP_Text>().text = SpellCatalog.BuildStatSummary(sel, currentLv, attack, magicPower);

            Transform upgHeading = details.Find("Upgrade Heading");
            SpellActionCost cost = SpellCatalog.GetLearnOrUpgradeCost(sel, currentLv);
            if (upgHeading != null && upgHeading.GetComponent<TMP_Text>() != null)
            {
                upgHeading.GetComponent<TMP_Text>().text = isMax
                    ? "ĐÃ ĐẠT CẤP TỐI ĐA"
                    : (isLearned ? $"YÊU CẦU NÂNG CẤP (LÊN CẤP {cost.TargetLevel})" : "YÊU CẦU HỌC PHÉP");
            }

            // Requirements 0 & 1 = materials, Requirement 2 = required player level
            UpdateMagicRequirementSlot(details, 0, isMax ? null : cost.Material1Id, isMax ? 0 : cost.Material1Qty);
            UpdateMagicRequirementSlot(details, 1, isMax ? null : cost.Material2Id, isMax ? 0 : cost.Material2Qty);

            Transform req2ImgT = details.Find("Requirement 2");
            Transform req2CntT = details.Find("Requirement Count 2");
            if (req2ImgT != null)
            {
                req2ImgT.gameObject.SetActive(!isMax);
                Image r2 = req2ImgT.GetComponent<Image>();
                if (r2 != null)
                {
                    r2.sprite = SpriteFor("slot_empty");
                    r2.color = playerLevel >= cost.RequiredPlayerLevel ? new Color(0.65f, 0.95f, 0.78f) : new Color(0.95f, 0.55f, 0.55f);
                }
                TMP_Text lvInner = req2ImgT.Find("Req Level Label") != null
                    ? req2ImgT.Find("Req Level Label").GetComponent<TMP_Text>()
                    : Txt("Req Level Label", req2ImgT, "", 13, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
                if (lvInner.transform is RectTransform lvRect)
                {
                    lvRect.anchorMin = Vector2.zero;
                    lvRect.anchorMax = Vector2.one;
                    lvRect.offsetMin = Vector2.zero;
                    lvRect.offsetMax = Vector2.zero;
                }
                lvInner.alignment = TextAlignmentOptions.Center;
                lvInner.text = isMax ? "" : $"Lv.{cost.RequiredPlayerLevel}";
                lvInner.color = playerLevel >= cost.RequiredPlayerLevel ? new Color(0.55f, 0.98f, 0.68f) : new Color(1f, 0.48f, 0.48f);
                DungeonMerchant.UI.UIHoverTooltipTrigger.Set(req2ImgT, isMax ? null : $"Yêu cầu Cấp {cost.RequiredPlayerLevel}", $"Nhân vật hiện tại: Cấp {playerLevel}");
            }
            if (req2CntT != null)
            {
                req2CntT.gameObject.SetActive(!isMax);
                TMP_Text t2 = req2CntT.GetComponent<TMP_Text>();
                if (t2 != null)
                {
                    t2.text = isMax ? "" : $"({playerLevel})";
                    t2.color = playerLevel >= cost.RequiredPlayerLevel ? new Color(0.75f, 0.95f, 0.80f) : new Color(1f, 0.55f, 0.55f);
                    t2.textWrappingMode = TextWrappingModes.NoWrap;
                }
            }

            Transform goldIcon = details.Find("Gold Icon");
            Transform goldReq = details.Find("Gold Requirement");
            if (goldIcon != null)
            {
                goldIcon.gameObject.SetActive(!isMax);
                int playerGoldHover = playerInventory != null ? playerInventory.Gold : 0;
                DungeonMerchant.UI.UIHoverTooltipTrigger.Set(goldIcon, isMax ? null : "Vàng", $"Đang có: {playerGoldHover:N0} / Cần: {cost.GoldCost:N0}");
            }
            if (goldReq != null)
            {
                goldReq.gameObject.SetActive(!isMax);
                TMP_Text gt = goldReq.GetComponent<TMP_Text>();
                if (gt != null)
                {
                    int playerGold = playerInventory != null ? playerInventory.Gold : 0;
                    gt.text = cost.GoldCost > 0 ? $"{cost.GoldCost:N0}\nVÀNG" : "MIỄN\nPHÍ";
                    gt.color = playerGold >= cost.GoldCost ? Gold : new Color(1f, 0.45f, 0.45f);
                }
            }

            string blockReason = "Đang khởi tạo sách phép...";
            bool canAct = playerSpellbook != null && playerSpellbook.CanLearnOrUpgrade(sel.id, playerInventory, playerStats, out blockReason);

            Transform statusT = details.Find("Status");
            if (statusT != null && statusT.GetComponent<TMP_Text>() != null)
            {
                TMP_Text st = statusT.GetComponent<TMP_Text>();
                if (!string.IsNullOrEmpty(statusOverride))
                {
                    st.text = statusOverride;
                    st.color = new Color(0.65f, 0.96f, 0.74f);
                }
                else if (isMax)
                {
                    st.text = "Phép đã đạt cấp tối đa. Chọn phím Q / E / R / T để trang bị.";
                    st.color = Gold;
                }
                else if (!canAct)
                {
                    st.text = blockReason;
                    st.color = new Color(1f, 0.55f, 0.50f);
                }
                else
                {
                    st.text = isLearned
                        ? $"Đủ điều kiện nâng cấp lên Cấp {cost.TargetLevel}."
                        : "Đủ điều kiện học phép thuật mới!";
                    st.color = new Color(0.68f, 0.95f, 0.78f);
                }
            }

            Transform equipBar = FindMagicEquipBar();
            Transform upgradeBtnT = details.Find("Upgrade Action");
            if (upgradeBtnT != null)
            {
                Button upgBtn = upgradeBtnT.GetComponent<Button>();
                TMP_Text upgLbl = upgradeBtnT.Find("Label") != null ? upgradeBtnT.Find("Label").GetComponent<TMP_Text>() : null;
                if (upgBtn != null) upgBtn.interactable = !isMax && canAct;
                if (upgLbl != null)
                {
                    upgLbl.text = !isLearned ? "HỌC PHÉP"
                        : (isMax ? "ĐÃ TỐI ĐA" : $"NÂNG CẤP (CẤP {cost.TargetLevel})");
                }
            }

            // Hide legacy Learn Action when Magic Equip Bar is present (Upgrade Action handles Learn + Upgrade cleanly)
            Transform learnBtnT = details.Find("Learn Action");
            if (learnBtnT != null)
                learnBtnT.gameObject.SetActive(equipBar == null && !isLearned);

            if (equipBar != null)
            {
                equipBar.gameObject.SetActive(true);
                int equippedSlot = playerSpellbook != null ? playerSpellbook.FindEquippedSlot(sel.id) : -1;
                for (int s = 0; s < SpellCatalog.SkillBarSlotCount; s++)
                {
                    Transform btnT = equipBar.Find("Equip Slot " + s);
                    if (btnT == null) continue;
                    bool isHere = isLearned && equippedSlot == s;
                    Button slotBtn = btnT.GetComponent<Button>();
                    if (slotBtn != null) slotBtn.interactable = isLearned;

                    Image btnImg = btnT.GetComponent<Image>();
                    if (btnImg != null)
                    {
                        btnImg.sprite = SpriteFor(isHere ? "slot_selected" : "slot_empty");
                        btnImg.color = isLearned ? Color.white : new Color(0.65f, 0.65f, 0.72f, 0.80f);
                    }

                    SpellDefinition slotSpell = playerSpellbook != null
                        ? playerSpellbook.GetEquippedSpell(s)
                        : (s < PlayerSpellbook.DefaultSlotIds.Length ? SpellCatalog.Get(PlayerSpellbook.DefaultSlotIds[s]) : null);

                    Transform iconT = btnT.Find("Slot Icon");
                    if (iconT != null)
                    {
                        Image iconImg = iconT.GetComponent<Image>();
                        Sprite icon = slotSpell != null ? SpellCatalog.GetIcon(slotSpell.id) : null;
                        if (iconImg != null)
                        {
                            iconImg.gameObject.SetActive(icon != null);
                            iconImg.sprite = icon;
                            iconImg.color = isLearned ? Color.white : new Color(0.65f, 0.65f, 0.72f, 0.78f);
                        }
                    }

                    Transform keyT = btnT.Find("Key Label") ?? btnT.Find("Label");
                    TMP_Text lbl = keyT != null ? keyT.GetComponent<TMP_Text>() : null;
                    if (lbl != null)
                    {
                        lbl.text = hotkeyLabels[s];
                        lbl.color = isHere ? Gold : new Color(0.95f, 0.96f, 1f);
                    }

                    string slotTipTitle = slotSpell != null ? slotSpell.name : $"Ô phím [{hotkeyLabels[s]}] (Trống)";
                    string slotTipSub = isLearned
                        ? $"Click hoặc nhấn [{hotkeyLabels[s]}] để gắn {sel.name}"
                        : "Học phép này để gắn vào thanh chiêu thức";
                    DungeonMerchant.UI.UIHoverTooltipTrigger.Set(btnT, slotTipTitle, slotTipSub);
                }
            }
        }

        // Mô tả: Đảm bảo ô phép có đủ phần trang trí (vạch màu, icon, tên, cấp, khóa) — tạo nếu thiếu — và trả về các tham chiếu.
        void EnsureMagicSlotChrome(Transform slot, out Image accentBar, out Image iconImg, out TMP_Text nameText, out TMP_Text lvText, out TMP_Text keyText)
        {
            Transform iconT = slot.Find("Spell Icon");
            if (iconT == null)
            {
                var go = new GameObject("Spell Icon", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(slot, false);
                go.transform.SetAsFirstSibling();
                RectTransform r = (RectTransform)go.transform;
                r.anchorMin = new Vector2(0.16f, 0.30f);
                r.anchorMax = new Vector2(0.84f, 0.86f);
                r.offsetMin = Vector2.zero;
                r.offsetMax = Vector2.zero;
                iconImg = go.GetComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
            }
            else iconImg = iconT.GetComponent<Image>();

            Transform accentT = slot.Find("Spell Accent");
            if (accentT == null)
            {
                var go = new GameObject("Spell Accent", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(slot, false);
                RectTransform r = (RectTransform)go.transform;
                r.anchorMin = new Vector2(0.08f, 0.88f);
                r.anchorMax = new Vector2(0.92f, 0.95f);
                r.offsetMin = Vector2.zero;
                r.offsetMax = Vector2.zero;
                accentBar = go.GetComponent<Image>();
                accentBar.raycastTarget = false;
            }
            else accentBar = accentT.GetComponent<Image>();

            Transform lblT = slot.Find("Spell Label");
            if (lblT == null)
            {
                nameText = Txt("Spell Label", slot, "", 10, Color.white,
                    new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.36f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            }
            else nameText = lblT.GetComponent<TMP_Text>();

            Transform lvT = slot.Find("Spell Level Badge");
            if (lvT == null)
            {
                lvText = Txt("Spell Level Badge", slot, "", 11, new Color(0.55f, 0.92f, 1f),
                    new Vector2(0.45f, 0.58f), new Vector2(0.94f, 0.86f), Vector2.zero, Vector2.zero, TextAlignmentOptions.TopRight);
            }
            else lvText = lvT.GetComponent<TMP_Text>();

            Transform keyT = slot.Find("Spell Hotkey Badge");
            if (keyT == null)
            {
                keyText = Txt("Spell Hotkey Badge", slot, "", 12, Gold,
                    new Vector2(0.06f, 0.58f), new Vector2(0.45f, 0.86f), Vector2.zero, Vector2.zero, TextAlignmentOptions.TopLeft);
            }
            else keyText = keyT.GetComponent<TMP_Text>();
        }

        // Mô tả: Hiện một ô nguyên liệu yêu cầu của phép: icon vật phẩm và số có/cần (đỏ nếu thiếu); ẩn nếu không dùng.
        void UpdateMagicRequirementSlot(Transform details, int slotIndex, string itemId, int requiredQty)
        {
            Transform imgT = details.Find("Requirement " + slotIndex);
            Transform cntT = details.Find("Requirement Count " + slotIndex);
            bool active = !string.IsNullOrEmpty(itemId) && requiredQty > 0;
            if (imgT != null) imgT.gameObject.SetActive(active);
            if (cntT != null) cntT.gameObject.SetActive(active);
            if (!active) return;

            ItemData item = playerInventory != null && playerInventory.Database != null
                ? playerInventory.Database.Get(itemId)
                : null;
            int owned = playerInventory != null ? playerInventory.CountOf(itemId) : 0;
            bool enough = owned >= requiredQty;

            if (imgT != null)
            {
                Image img = imgT.GetComponent<Image>();
                if (img != null)
                {
                    img.sprite = item != null && item.Icon != null ? item.Icon : SpriteFor("slot_empty");
                    img.color = enough ? Color.white : new Color(0.85f, 0.55f, 0.55f, 0.95f);
                }
                string matName = item != null ? item.ItemName : itemId;
                DungeonMerchant.UI.UIHoverTooltipTrigger.Set(imgT, matName, $"Đang có: {owned} / Cần: {requiredQty}");
            }
            if (cntT != null)
            {
                TMP_Text cnt = cntT.GetComponent<TMP_Text>();
                if (cnt != null)
                {
                    cnt.text = $"{owned}/{requiredQty}";
                    cnt.color = enough ? new Color(0.55f, 0.98f, 0.68f) : new Color(1f, 0.48f, 0.48f);
                    cnt.textWrappingMode = TextWrappingModes.NoWrap;
                }
            }
        }

        // Mô tả: Chuyển trang lưới phép (mỗi trang 12 phép) tới/lui và vẽ lại.
        void UpdateMagicPage(bool forward)
        {
            int pageCount = Mathf.Max(1, Mathf.CeilToInt(SpellCatalog.MagicSpells.Count / 12f));
            magicPage = Mathf.Clamp(magicPage + (forward ? 1 : -1), 0, pageCount - 1);
            lastMagicStatus = null;
            UpdateMagicLayout();
        }

        // Mô tả: Lấy tên ngắn của phép ở vị trí index trong danh mục phép thuật.
        static string SpellName(int index)
        {
            var spells = SpellCatalog.MagicSpells;
            if (spells.Count == 0) return "PHÉP THUẬT";
            return spells[Mathf.Clamp(index, 0, spells.Count - 1)].shortName;
        }

        // Mô tả: Gắn sự kiện Lò Rèn (một lần): 3 tab CHẾ TẠO/CƯỜNG HÓA/SỬA CHỮA, bộ lọc, ô vật phẩm,
        //   phân trang, số lượng chế tạo và nút thực hiện.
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

        // Mô tả: Tiện ích: xóa listener cũ và gắn một hành động click cho nút tại target.
        static void BindSimpleButton(Transform target, UnityEngine.Events.UnityAction action)
        {
            Button btn = target != null ? target.GetComponent<Button>() : null;
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(action);
        }

        // Mô tả: Nâng cấp canvas Lò Rèn cũ: thêm thanh tab, bộ lọc, thanh số lượng, danh sách nguyên liệu nếu còn thiếu.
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

        // Mô tả: Tăng/giảm số lượng chế tạo, kẹp trong [1, số tối đa chế tạo được].
        void AdjustForgeQuantity(int delta)
        {
            int maxQty = GetCurrentMaxForgeQuantity();
            forgeQuantity = Mathf.Clamp(forgeQuantity + delta, 1, Mathf.Max(1, maxQty));
            lastForgeStatus = null;
            UpdateForgeLayout();
        }

        // Mô tả: Đặt số lượng chế tạo bằng mức tối đa có thể.
        void SetForgeQuantityMax()
        {
            forgeQuantity = Mathf.Max(1, GetCurrentMaxForgeQuantity());
            lastForgeStatus = null;
            UpdateForgeLayout();
        }

        // Mô tả: Số lần chế tạo tối đa của công thức đang chọn theo nguyên liệu trong túi (chỉ tab CHẾ TẠO, tối đa 99).
        int GetCurrentMaxForgeQuantity()
        {
            if (tab != 0 || playerInventory == null) return 1;
            if (selected < 0 || selected >= filteredForgeRecipes.Count) return 1;
            return Mathf.Clamp(CraftingRecipeCatalog.GetMaxCraftable(filteredForgeRecipes[selected], playerInventory), 1, 99);
        }

        // Mô tả: Lấy khóa (ItemId đầu ra hoặc ItemId trang bị) của mục ở vị trí index.
        string GetForgeKeyAtIndex(int index)
        {
            if (tab == 0)
                return index >= 0 && index < filteredForgeRecipes.Count ? filteredForgeRecipes[index].outputItemId : null;
            return index >= 0 && index < forgeEquipmentItems.Count && forgeEquipmentItems[index] != null
                ? forgeEquipmentItems[index].ItemId : null;
        }

        // Mô tả: Tìm lại vị trí mục Lò Rèn theo khóa đã lưu; -1 nếu không còn.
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

        // Mô tả: Lập lại danh sách hiển thị: tab CHẾ TẠO = công thức theo bộ lọc;
        //   tab CƯỜNG HÓA/SỬA CHỮA = trang bị đang có trong túi và đang mặc.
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
                    if (tab == 2 && (eq.Durability <= 0 || (eq.Category == ItemCategory.Weapon && playerEquipment.GetDurability(eq) < 1))) continue;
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
                    if (tab == 2 && (item.Durability <= 0 || (item.Category == ItemCategory.Weapon && playerEquipment != null && playerEquipment.GetDurability(item) < 1))) continue;
                    if (seen.Add(item.ItemId))
                        forgeEquipmentItems.Add(item);
                }
            }
        }

        // Mô tả: Kiểm tra vật phẩm khớp bộ lọc Lò Rèn: Tất cả / Vũ khí / Giáp-mũ-phụ kiện / Tiêu hao.
        static bool MatchesForgeFilter(ItemData item, int filter)
        {
            if (filter == 0 || item == null) return true;
            if (filter == 1) return item.Category == ItemCategory.Weapon;
            if (filter == 2) return item.Category == ItemCategory.Armor || item.Category == ItemCategory.Helmet || item.Category == ItemCategory.Accessory;
            return item.Category == ItemCategory.Consumable;
        }

        // Mô tả: Thực hiện theo tab: CHẾ TẠO (CraftingRecipeCatalog.TryCraft × số lượng),
        //   CƯỜNG HÓA (ForgeEnhancementCatalog.TryEnhance), SỬA CHỮA (TryRepair); phát hiệu ứng và báo kết quả.
        void ExecuteForgeAction()
        {
            if (playerInventory == null) return;

            if (tab == 0)
            {
                if (selected < 0 || selected >= filteredForgeRecipes.Count) return;
                CraftingRecipe recipe = filteredForgeRecipes[selected];
                selectedForgeKey = recipe.outputItemId;
                if (CraftingRecipeCatalog.TryCraft(recipe, playerInventory, playerQuests, Mathf.Max(1, forgeQuantity), out string msg)) ServiceFeedback.Play(gameObject, "forge_craft", true);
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
                if (ForgeEnhancementCatalog.TryEnhance(item, playerInventory, playerEquipment, playerQuests, out string msg)) ServiceFeedback.Play(gameObject, "forge_enhance", true);
                lastForgeStatus = msg;
                UpdateForgeLayout(msg);
            }
            else
            {
                if (ForgeEnhancementCatalog.TryRepair(item, playerInventory, playerEquipment, out string msg, playerQuests)) ServiceFeedback.Play(gameObject, "forge_repair", true);
                lastForgeStatus = msg;
                UpdateForgeLayout(msg);
            }
        }

        // Mô tả: Hiện một dòng nguyên liệu/chi phí: icon, chữ số lượng, màu xanh nếu đủ, đỏ nếu thiếu.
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

        // Mô tả: Ẩn các dòng nguyên liệu từ usedCount đến 3 (không dùng).
        void HideUnusedForgeMaterialRows(Transform list, int usedCount)
        {
            if (list == null) return;
            for (int i = usedCount; i < 4; i++)
            {
                Transform row = list.Find("Mat Row " + i);
                if (row != null) row.gameObject.SetActive(false);
            }
        }

        // Mô tả: Tạo chuỗi toàn bộ chỉ số của vật phẩm (đã tính cấp cường hóa): công, phép, thủ, kháng phép,
        //   HP/Mana, chí mạng, tốc đánh, tốc chạy, độ bền; đồ tiêu hao thêm mô tả, hiệu lực, hồi chiêu.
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

        // Mô tả: Tạo chuỗi xem trước chỉ số khi cường hóa từ cấp hiện tại lên cấp kế tiếp.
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

        // Mô tả: Thêm một dòng 'Nhãn: +cũ → +mới' (hoặc '+cũ' nếu đã tối đa); bỏ qua nếu chỉ số gốc ≤ 0.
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

        // Mô tả: Vẽ lại Lò Rèn: tiêu đề theo tab, ô vật phẩm + phân trang, chi tiết vật phẩm, chỉ số,
        //   nguyên liệu/chi phí (chế tạo, cường hóa, sửa độ bền), nhãn và trạng thái nút thực hiện.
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

        static readonly string[] TravelRegions = { "MIỀN XUÂN", "MIỀN HẠ", "MIỀN THU", "MIỀN ĐÔNG" };
        static readonly string[] TravelQuestIds = {
            "bounty_outdoor_spring", "bounty_outdoor_summer",
            "bounty_outdoor_autumn", "bounty_outdoor_winter"
        };
        static readonly Vector2[] TravelPositions = {
            new Vector2(-76.1f, 90.6f), new Vector2(75, 84),
            new Vector2(75.5f, -67), new Vector2(-58, -58)
        };

        // Mô tả: Gắn sự kiện Cổng Dịch Chuyển (một lần): 2 tab HẦM NGỤC/VÙNG ĐẤT, 4 dòng vùng đất và nút dịch chuyển.
        void BindWaystoneLayout()
        {
            Transform layout = body != null ? body.Find("Memorial Layout") : null;
            if (layout == null || !boundPopupRoots.Add(layout.GetInstanceID())) return;
            for (int i = 0; i < 2; i++)
            {
                int index = i;
                Button button = layout.Find("Travel Tabs/Tab " + i).GetComponent<Button>();
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => { tab = index; selected = 0; UpdateWaystoneLayout(); });
            }
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                Button button = layout.Find("Destinations/Region " + i).GetComponent<Button>();
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => { selected = index; UpdateWaystoneLayout(); });
            }
            Button action = layout.Find("Travel Details/Travel Action").GetComponent<Button>();
            action.onClick.RemoveAllListeners();
            action.onClick.AddListener(ExecuteWaystoneTravel);
        }

        // Mô tả: Kiểm tra có được dịch chuyển tới vùng đất index không: nhân vật còn sống, đang ở bản đồ bốn mùa,
        //   và đã hoàn thành nhiệm vụ TUẦN TRA của vùng đó ít nhất một lần; trả về lý do.
        bool CanTravelToRegion(int index, out string reason)
        {
            if (index < 0 || index >= TravelQuestIds.Length)
            { reason = "Hãy chọn một vùng đất."; return false; }
            if (playerStats == null || playerStats.CurrentHealth <= 0)
            { reason = "Nhân vật chưa sẵn sàng dịch chuyển."; return false; }
            if (FindFirstObjectByType<FourSeasonsWorld.SeasonalMinimap>() == null)
            { reason = "Chỉ có thể dịch chuyển vùng đất từ bản đồ bốn mùa."; return false; }
            if (playerQuests == null || !playerQuests.HasCompletedAtLeastOnce(TravelQuestIds[index]))
            {
                reason = "Hoàn thành và nhận thưởng nhiệm vụ TUẦN TRA " + TravelRegions[index] + " lần đầu tại Bia Nhiệm Vụ.";
                return false;
            }
            reason = "Đã mở khóa vĩnh viễn bằng nhiệm vụ tuần tra.";
            return true;
        }

        // Mô tả: Vẽ lại Cổng Dịch Chuyển: tab, dòng vùng đất (đã/chưa mở khóa), thông tin điều kiện
        //   và nhãn/trạng thái nút (DỊCH CHUYỂN hoặc MỞ MINIMAP HẦM NGỤC).
        void UpdateWaystoneLayout(string feedback = null)
        {
            Transform layout = body != null ? body.Find("Memorial Layout") : null;
            if (layout == null) return;
            selected = Mathf.Clamp(selected, 0, 3);
            bool regions = tab == 1;
            for (int i = 0; i < 2; i++)
                layout.Find("Travel Tabs/Tab " + i).GetComponent<Image>().sprite =
                    SpriteFor(tab == i ? "tab_active" : "tab_inactive");
            layout.Find("Destinations/Dungeon").gameObject.SetActive(!regions);
            for (int i = 0; i < 4; i++)
            {
                Transform row = layout.Find("Destinations/Region " + i);
                row.gameObject.SetActive(regions);
                row.GetComponent<Image>().sprite = SpriteFor(i == selected ? "row_selected" : "row_normal");
                bool unlocked = playerQuests != null && playerQuests.HasCompletedAtLeastOnce(TravelQuestIds[i]);
                row.Find("Label").GetComponent<TMP_Text>().text = TravelRegions[i] + (unlocked ? "\nĐÃ MỞ KHÓA" : "\nCHƯA MỞ KHÓA");
            }
            string reason = "";
            bool available = regions ? CanTravelToRegion(selected, out reason) : WorldMapScreen.Instance != null;
            string info = regions
                ? TravelRegions[selected] + "\n\n" + reason
                    + "\n\nĐiều kiện: hoàn thành và nhận thưởng nhiệm vụ TUẦN TRA " + TravelRegions[selected]
                    + ".\n\nSau lần hoàn thành đầu tiên, nhận lại nhiệm vụ không khóa dịch chuyển."
                : "BẢN ĐỒ HẦM NGỤC\n\nMở minimap hầm ngục để chọn điểm đến.\n\nMỗi hầm ngục giữ nguyên điều kiện cấp độ và tiến độ mở khóa."
                    + (available ? "" : "\n\nBản đồ hầm ngục chưa sẵn sàng.");
            if (!string.IsNullOrEmpty(feedback)) info += "\n\n" + feedback;
            layout.Find("Travel Details/Travel Info").GetComponent<TMP_Text>().text = info;
            Button action = layout.Find("Travel Details/Travel Action").GetComponent<Button>();
            action.interactable = available;
            action.transform.Find("Label").GetComponent<TMP_Text>().text = regions ? "DỊCH CHUYỂN" : "MỞ MINIMAP HẦM NGỤC";
        }

        // Mô tả: Tab HẦM NGỤC: mở bản đồ hầm ngục (WorldMapScreen) rồi đóng popup.
        //   Tab VÙNG ĐẤT: kiểm tra lại điều kiện, dịch chuyển nhân vật (PlayerTeleport) tới vị trí vùng rồi đóng popup.
        void ExecuteWaystoneTravel()
        {
            if (tab == 0)
            {
                var map = WorldMapScreen.Instance;
                if (map == null) { UpdateWaystoneLayout("Không tìm thấy bản đồ hầm ngục."); return; }
                map.Open();
                if (map.IsOpen) Close();
                return;
            }
            // Recheck progression on click; the visual state is not authorization.
            BindPlayerStats();
            BindPlayerQuests();
            if (!CanTravelToRegion(selected, out string reason))
            { UpdateWaystoneLayout(reason); return; }
            // Portal landmarks can contain scenery; PlayerTeleport finds a nearby unoccupied landing.
            if (!PlayerTeleport.TryTeleport(playerStats, TravelPositions[selected]))
            { UpdateWaystoneLayout("Điểm đến đang bị chắn. Hãy thử lại sau."); return; }
            Close();
        }

        // Mô tả: Lấy (hoặc tạo mới nếu chưa có) khung popup: root canvas, Popup Frame, tiêu đề, nút đóng và vùng body.
        void BuildShell(string canvasName = "Popup Canvas - Combat")
        {
            if (root != null && frame != null && body != null && title != null) return;
            // Only reuse the canvas that was asked for; taking another service's canvas would rename it away.
            Transform existing = transform.Find(canvasName);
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

        // Mô tả: Ẩn mọi canvas popup, chọn canvas 'Popup Canvas - <dịch vụ>' (tạo nếu thiếu) và gán lại root/frame/body/title.
        void SelectPopupCanvas(Service selectedService)
        {
            foreach (Transform child in transform)
                if (child.name.StartsWith("Popup Canvas - ") || child.name == "Stele Service Popup Canvas")
                    child.gameObject.SetActive(false);

            string canvasName = "Popup Canvas - " + selectedService;
            Transform selectedCanvas = transform.Find(canvasName);
            if (selectedCanvas == null)
            {
                // Ensure a dedicated canvas exists for this service (e.g. Memorial) so it never overlaps another stele's layout.
                root = null;
                frame = null;
                body = null;
                title = null;
                BuildShell(canvasName);
                if (root != null)
                    root.name = canvasName;
                return;
            }
            root = selectedCanvas.gameObject;
            frame = selectedCanvas.Find("Popup Frame") as RectTransform;
            body = frame != null ? frame.Find("Popup Body") as RectTransform : null;
            Transform titleObject = frame != null ? frame.Find("Title") : null;
            title = titleObject != null ? titleObject.GetComponent<TMP_Text>() : null;
        }

        // Mô tả: [Editor] Hiển thị xem trước canvas của một dịch vụ theo tên để chỉnh giao diện.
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

        // Mô tả: [Editor] Ẩn mọi canvas xem trước và đánh dấu scene đã thay đổi.
        public void HidePopupPreviews()
        {
            foreach (Transform child in transform)
                if (child.name.StartsWith("Popup Canvas - ")) child.gameObject.SetActive(false);
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        }

        // Mô tả: Gắn nút 'Close' của canvas hiện tại vào hàm Close (một lần).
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

        // Mô tả: Dựng nội dung body theo dịch vụ: dùng layout có sẵn nếu đã có (chỉ bật hiển thị + cập nhật),
        //   nâng cấp layout cũ của Chiến Lược/Cổng dịch chuyển, nếu không thì xóa body và dựng mới bằng code.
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
            if (service == Service.Combat && body.Find("Combat Layout/Combat Tabs") != null)
            {
                SetStaticLayoutVisibility(Service.Combat);
                UpdateCombatLayout();
                return;
            }
            if (service == Service.Combat && body.Find("Combat Layout") != null)
            {
                // Upgrade legacy single-tab Combat Layout in-place to the new 2-tab Strategy Stele layout
                Transform legacyCombat = body.Find("Combat Layout");
                if (legacyCombat != null)
                {
                    if (Application.isPlaying) Destroy(legacyCombat.gameObject);
                    else DestroyImmediate(legacyCombat.gameObject);
                }
                if (root != null) boundPopupRoots.Remove(root.GetInstanceID());
                Combat();
                SetStaticLayoutVisibility(Service.Combat);
                UpdateCombatLayout();
                return;
            }
            if (service == Service.Memorial)
            {
                Transform legacy = body.Find("Memorial Layout");
                if (legacy != null && legacy.Find("Travel Tabs") == null)
                {
                    boundPopupRoots.Remove(legacy.GetInstanceID());
                    legacy.gameObject.SetActive(false);
                    legacy.name = "Legacy Memorial Layout";
                    if (Application.isPlaying) Destroy(legacy.gameObject);
                    else DestroyImmediate(legacy.gameObject);
                }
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

        // Mô tả: Tạo (nếu chưa có) thanh phân trang ‹ trang › cho lưới vật phẩm và gắn click (Lò Rèn hoặc Giao Thương).
        void MakePageControls(Transform parent, bool forge)
        {
            Transform pagesT = parent.Find("Item Pages");
            if (pagesT == null)
            {
                RectTransform pages = Rect("Item Pages", parent, new Vector2(0, 0), new Vector2(1, 0),
                    new Vector2(12, 4), new Vector2(-12, 38));
                Btn("Previous", pages, "‹", "tab_inactive", new Vector2(0, 0), new Vector2(.24f, 1),
                    Vector2.zero, Vector2.zero, delegate { });
                Txt("Page Label", pages, "1 / 1", 15, Color.white, new Vector2(.25f, 0), new Vector2(.75f, 1),
                    Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
                Btn("Next", pages, "›", "tab_inactive", new Vector2(.76f, 0), new Vector2(1, 1),
                    Vector2.zero, Vector2.zero, delegate { });
                pagesT = pages;
            }

            Transform prevT = pagesT.Find("Previous");
            if (prevT != null && prevT.GetComponent<Button>() != null)
            {
                Button prevBtn = prevT.GetComponent<Button>();
                prevBtn.onClick.RemoveAllListeners();
                prevBtn.onClick.AddListener(delegate
                {
                    if (forge)
                    {
                        forgePage = Mathf.Max(0, forgePage - 1);
                        selected = -1; selectedForgeKey = null; forgeQuantity = 1; lastForgeStatus = null;
                        UpdateForgeLayout();
                    }
                    else
                    {
                        tradePage = Mathf.Max(0, tradePage - 1);
                        selected = -1; selectedTradeKey = null; tradeQuantity = 1; lastTradeStatus = null;
                        UpdateTradeLayout();
                    }
                });
            }

            Transform nextT = pagesT.Find("Next");
            if (nextT != null && nextT.GetComponent<Button>() != null)
            {
                Button nextBtn = nextT.GetComponent<Button>();
                nextBtn.onClick.RemoveAllListeners();
                nextBtn.onClick.AddListener(delegate
                {
                    if (forge)
                    {
                        forgePage++;
                        selected = -1; selectedForgeKey = null; forgeQuantity = 1; lastForgeStatus = null;
                        UpdateForgeLayout();
                    }
                    else
                    {
                        tradePage++;
                        selected = -1; selectedTradeKey = null; tradeQuantity = 1; lastTradeStatus = null;
                        UpdateTradeLayout();
                    }
                });
            }
        }

        // Mô tả: Cập nhật nhãn 'trang / tổng số trang' của thanh phân trang.
        void UpdatePageLabel(Transform parent, int page, int count, int pageSize)
        {
            if (parent == null) return;
            Transform label = parent.Find("Item Pages/Page Label");
            if (label != null) label.GetComponent<TMP_Text>().text = (page + 1) + " / " + Mathf.Max(1, (count + pageSize - 1) / pageSize);
        }

        // Mô tả: Hiện icon vật phẩm trong ô: sprite, số lượng (nếu > 1) và huy hiệu qua ItemSlotBadgeHelper
        //   (đang mặc, dấu đã sở hữu); khi tắt huy hiệu thì chỉ gắn tooltip tên.
        void ShowItemIcon(Transform slot, ItemData item, int count, bool showBadges = true, bool showOwnedCheck = false, bool isCatalogPreview = false)
        {
            if (slot == null) return;
            if (!showBadges)
            {
                DungeonMerchant.UI.UIHoverTooltipTrigger.Set(slot, item != null ? item.ItemName : null);
            }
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

        // Mô tả: Chỉ bật layout của dịch vụ 'show', tắt layout của các dịch vụ khác trong body.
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

        // Mô tả: Dựng bằng code giao diện Bia Chiến Lược: 2 tab VÕ KỸ (KIẾM & CUNG) / CHỈ SỐ MẠNG NHỆN,
        //   danh sách + chi tiết võ kỹ, thanh gán phím, biểu đồ radar và bảng cộng điểm.
        void Combat()
        {
            SetFrame("popup_frame_steel_cyan");
            RectTransform layout = Rect("Combat Layout", body, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Top 2-Tab Bar
            RectTransform tabs = Rect("Combat Tabs", layout, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -44f), Vector2.zero);
            string[] tabLabels = { "VÕ KỸ (KIẾM & CUNG)", "CHỈ SỐ MẠNG NHỆN" };
            for (int i = 0; i < tabLabels.Length; i++)
            {
                int tabIdx = i;
                Btn("Tab " + i, tabs, tabLabels[i], i == tab ? "tab_active" : "tab_inactive",
                    new Vector2(i * 0.5f, 0f), new Vector2((i + 1) * 0.5f, 1f), new Vector2(4f, 1f), new Vector2(-4f, -1f),
                    delegate { tab = tabIdx; lastCombatStatus = null; UpdateCombatLayout(); });
            }

            // =========================================================================
            // TAB 0: VÕ KỸ (KIẾM & CUNG)
            // =========================================================================
            RectTransform skillsTab = Rect("Skills Tab Content", layout, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, -52f));

            // Left: Skill List Panel (above bottom equip bar)
            RectTransform listPanel = Panel("Skill List Panel", skillsTab, "panel_inset_dark",
                new Vector2(0f, 0f), new Vector2(0.49f, 1f), new Vector2(0f, 64f), new Vector2(-6f, 0f));

            RectTransform filters = Rect("Weapon Filters", listPanel, new Vector2(0.03f, 1f), new Vector2(0.97f, 1f), new Vector2(0f, -40f), new Vector2(0f, -8f));
            string[] filterLabels = { "TẤT CẢ", "KIẾM", "CUNG" };
            for (int i = 0; i < filterLabels.Length; i++)
            {
                int fIdx = i;
                float x0 = i / 3f;
                float x1 = (i + 1) / 3f;
                Btn("Filter " + i, filters, filterLabels[i], i == combatWeaponFilter ? "tab_active" : "tab_inactive",
                    new Vector2(x0, 0f), new Vector2(x1, 1f), new Vector2(3f, 0f), new Vector2(-3f, 0f),
                    delegate { combatWeaponFilter = fIdx; selectedCombatSkillId = null; lastCombatStatus = null; UpdateCombatLayout(); });
            }

            // 8 Skill Slots (2 columns x 4 rows or 4 columns x 2 rows -> 2 rows x 4 cols for crisp big icons)
            for (int i = 0; i < 8; i++)
            {
                int slotIdx = i;
                int col = i % 4;
                int row = i / 4;
                float x0 = 0.03f + col * 0.24f;
                float x1 = x0 + 0.22f;
                float y1 = 0.85f - row * 0.42f;
                float y0 = y1 - 0.38f;
                Button slotBtn = Btn("Skill Slot " + i, listPanel, "", "slot_empty",
                    new Vector2(x0, y0), new Vector2(x1, y1), Vector2.zero, Vector2.zero,
                    delegate
                    {
                        var skills = GetFilteredCombatSkills();
                        if (slotIdx < 0 || slotIdx >= skills.Count) return;
                        selectedCombatSkillId = skills[slotIdx].id;
                        lastCombatStatus = null;
                        UpdateCombatLayout();
                    });
                EnsureMagicSlotChrome(slotBtn.transform, out _, out _, out _, out _, out _);
            }

            // Right: Skill Details Panel
            RectTransform detailsPanel = Panel("Skill Details Panel", skillsTab, "panel_inset_dark",
                new Vector2(0.50f, 0f), new Vector2(1f, 1f), new Vector2(6f, 64f), Vector2.zero);

            RectTransform selSlot = Panel("Selected Skill Slot", detailsPanel, "slot_selected",
                new Vector2(0.04f, 0.74f), new Vector2(0.22f, 0.96f), Vector2.zero, Vector2.zero);
            var selIconGo = new GameObject("Selected Skill Icon", typeof(RectTransform), typeof(Image));
            selIconGo.transform.SetParent(selSlot, false);
            RectTransform selIconRect = (RectTransform)selIconGo.transform;
            selIconRect.anchorMin = new Vector2(0.10f, 0.10f);
            selIconRect.anchorMax = new Vector2(0.90f, 0.90f);
            selIconRect.offsetMin = Vector2.zero;
            selIconRect.offsetMax = Vector2.zero;
            Image selIconImg = selIconGo.GetComponent<Image>();
            selIconImg.preserveAspect = true;
            selIconImg.raycastTarget = false;

            Txt("Skill Name", detailsPanel, "CHỌN VÕ KỸ", 18, Gold,
                new Vector2(0.25f, 0.84f), new Vector2(0.96f, 0.96f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);
            Txt("Weapon Req", detailsPanel, "", 13, Color.white,
                new Vector2(0.25f, 0.73f), new Vector2(0.96f, 0.84f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);
            Txt("Skill Description", detailsPanel, "", 13, new Color(0.86f, 0.90f, 0.96f),
                new Vector2(0.04f, 0.54f), new Vector2(0.96f, 0.72f), Vector2.zero, Vector2.zero, TextAlignmentOptions.TopLeft);
            Txt("Skill Stats", detailsPanel, "", 13, new Color(0.56f, 0.90f, 1f),
                new Vector2(0.04f, 0.38f), new Vector2(0.96f, 0.53f), Vector2.zero, Vector2.zero, TextAlignmentOptions.TopLeft);
            Txt("Skill Cost", detailsPanel, "", 13, Color.white,
                new Vector2(0.04f, 0.22f), new Vector2(0.96f, 0.37f), Vector2.zero, Vector2.zero, TextAlignmentOptions.TopLeft);
            Txt("Skill Status", detailsPanel, "", 12, Gold,
                new Vector2(0.04f, 0.15f), new Vector2(0.96f, 0.22f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);

            Btn("Learn Action", detailsPanel, "HỌC VÕ KỸ", "btn_ornate_teal",
                new Vector2(0.06f, 0.03f), new Vector2(0.94f, 0.14f), Vector2.zero, Vector2.zero, ExecuteCombatLearnOrUpgrade);

            // Bottom Full-Width Quick-Equip Bar (Q / E / R / T)
            RectTransform equipBar = Panel("Combat Equip Bar", skillsTab, "panel_inset_dark",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 58f));
            Txt("Equip Title", equipBar, "GẮN PHÍM NHANH (nhấn Q / E / R / T):", 14, new Color(0.88f, 0.92f, 0.98f),
                new Vector2(0.02f, 0f), new Vector2(0.44f, 1f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);

            string[] keys = { "Q", "E", "R", "T" };
            for (int i = 0; i < keys.Length; i++)
            {
                int slotIdx = i;
                float x0 = 0.46f + i * 0.132f;
                float x1 = x0 + 0.120f;
                Button eqBtn = Btn("Equip Slot " + i, equipBar, "", "slot_empty",
                    new Vector2(x0, 0.08f), new Vector2(x1, 0.92f), Vector2.zero, Vector2.zero,
                    delegate { ExecuteCombatEquip(slotIdx); });

                var iconGo = new GameObject("Slot Icon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(eqBtn.transform, false);
                iconGo.transform.SetAsFirstSibling();
                RectTransform ir = (RectTransform)iconGo.transform;
                ir.anchorMin = new Vector2(0.08f, 0.08f);
                ir.anchorMax = new Vector2(0.56f, 0.92f);
                ir.offsetMin = Vector2.zero;
                ir.offsetMax = Vector2.zero;
                Image iconImg = iconGo.GetComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                Txt("Key Label", eqBtn.transform, keys[i], 16, Gold,
                    new Vector2(0.56f, 0f), new Vector2(0.95f, 1f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            }

            // =========================================================================
            // TAB 1: CHỈ SỐ MẠNG NHỆN (HEXAGONAL RADAR CHART)
            // =========================================================================
            RectTransform radarTab = Rect("Radar Tab Content", layout, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, -52f));

            // Left: Spider-Web Radar Chart Panel
            RectTransform radarPanel = Panel("Radar Panel", radarTab, "panel_inset_dark",
                new Vector2(0f, 0f), new Vector2(0.53f, 1f), Vector2.zero, new Vector2(-6f, 0f));

            Txt("Radar Heading", radarPanel, "LƯỚI CHỈ SỐ CHIẾN LƯỢC", 16, Gold,
                new Vector2(0.04f, 1f), new Vector2(0.96f, 1f), new Vector2(0f, -34f), new Vector2(0f, -6f), TextAlignmentOptions.Center);

            var chartGo = new GameObject("Radar Chart", typeof(RectTransform), typeof(DungeonMerchant.UI.RadarChartGraphic));
            chartGo.transform.SetParent(radarPanel, false);
            RectTransform chartRect = (RectTransform)chartGo.transform;
            chartRect.anchorMin = new Vector2(0.16f, 0.18f);
            chartRect.anchorMax = new Vector2(0.84f, 0.84f);
            chartRect.offsetMin = Vector2.zero;
            chartRect.offsetMax = Vector2.zero;
            var chartGraphic = chartGo.GetComponent<DungeonMerchant.UI.RadarChartGraphic>();
            chartGraphic.raycastTarget = false;

            // Axis vertex labels; EnsureStatAxisLayout places them around the N-gon.
            for (int i = 0; i < DungeonMerchant.Player.PlayerStats.StatAxisCount; i++)
                Txt("Axis Label " + i, radarPanel, DungeonMerchant.Player.PlayerStats.StatAxisNames[i], 12, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-65f, -20f), new Vector2(65f, 20f), TextAlignmentOptions.Center);

            Txt("Radar Legend", radarPanel, "<color=#38BDF8>■ Hiện tại</color>     <color=#FBBF24>■ Xem trước</color>", 12, Color.white,
                new Vector2(0.05f, 0.01f), new Vector2(0.95f, 0.06f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);

            // Right: Stat Allocation Controls Panel
            RectTransform allocPanel = Panel("Allocation Panel", radarTab, "panel_inset_dark",
                new Vector2(0.54f, 0f), new Vector2(1f, 1f), new Vector2(6f, 0f), Vector2.zero);

            Txt("Points Header", allocPanel, "ĐIỂM KỸ NĂNG CÒN LẠI: 0", 16, Gold,
                new Vector2(0.04f, 1f), new Vector2(0.96f, 1f), new Vector2(0f, -38f), new Vector2(0f, -8f), TextAlignmentOptions.Center);

            for (int i = 0; i < DungeonMerchant.Player.PlayerStats.StatAxisCount; i++)
            {
                int axisIdx = i;
                float top = -44f - i * 54f;
                RectTransform row = Panel("Stat Row " + i, allocPanel, "row_normal",
                    new Vector2(0.03f, 1f), new Vector2(0.97f, 1f), new Vector2(0f, top - 48f), new Vector2(0f, top));

                Txt("Stat Name", row, DungeonMerchant.Player.PlayerStats.StatAxisNames[i], 14, Gold,
                    new Vector2(0.03f, 0.50f), new Vector2(0.62f, 0.96f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);
                Txt("Stat Preview", row, "—", 12, new Color(0.86f, 0.91f, 0.97f),
                    new Vector2(0.03f, 0.06f), new Vector2(0.64f, 0.50f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);

                Btn("Minus Button", row, "-", "tab_inactive",
                    new Vector2(0.65f, 0.14f), new Vector2(0.75f, 0.86f), Vector2.zero, Vector2.zero,
                    delegate { AdjustPendingStat(axisIdx, -1); });
                Txt("Point Count", row, "0", 14, Color.white,
                    new Vector2(0.75f, 0f), new Vector2(0.87f, 1f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
                Btn("Plus Button", row, "+", "tab_inactive",
                    new Vector2(0.87f, 0.14f), new Vector2(0.97f, 0.86f), Vector2.zero, Vector2.zero,
                    delegate { AdjustPendingStat(axisIdx, 1); });
            }

            Txt("Allocation Status", allocPanel, "", 12, new Color(0.84f, 0.90f, 0.96f),
                new Vector2(0.04f, 0.14f), new Vector2(0.96f, 0.22f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);

            Btn("Confirm Allocation", allocPanel, "XÁC NHẬN", "btn_ornate_teal",
                new Vector2(0.04f, 0.02f), new Vector2(0.56f, 0.13f), Vector2.zero, Vector2.zero, ExecuteConfirmStatAllocations);
            Btn("Reset Allocation", allocPanel, $"TẨY ĐIỂM ({DungeonMerchant.Player.PlayerStats.StatResetGoldCost}V)", "tab_inactive",
                new Vector2(0.59f, 0.02f), new Vector2(0.96f, 0.13f), Vector2.zero, Vector2.zero, ExecuteResetStatAllocations);

            radarTab.gameObject.SetActive(tab == 1);
            skillsTab.gameObject.SetActive(tab == 0);
        }

        // Mô tả: Dựng bằng code giao diện Bia Nhiệm Vụ: 3 tab, danh sách nhiệm vụ, khung chi tiết và các nút.
        void Quest()
        {
            SetFrame("popup_frame_brass");
            RectTransform layout = Rect("Quest Layout", body, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform tabs = Rect("Quest Tabs", layout, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -44), Vector2.zero);
            string[] tabLabels = { "CHÍNH TUYẾN", "NHIỆM VỤ PHỤ", "SĂN THƯỞNG" };
            for (int i = 0; i < tabLabels.Length; i++)
                Btn("Tab " + i, tabs, tabLabels[i], i == tab ? "tab_active" : "tab_inactive",
                    new Vector2(i / 3f, 0), new Vector2((i + 1) / 3f, 1), new Vector2(4, 1), new Vector2(-4, -1), delegate { });

            RectTransform list = Panel("Quest List", layout, "panel_inset_dark",
                new Vector2(0, 0), new Vector2(.44f, 1), Vector2.zero, new Vector2(-10, -56));
            RectTransform detail = Panel("Quest Details", layout, "panel_light",
                new Vector2(.45f, 0), new Vector2(1, 1), new Vector2(8, 0), new Vector2(0, -56));
            Txt("List Heading", list, "DANH SÁCH NHIỆM VỤ", 16, Gold,
                new Vector2(.04f, 1), new Vector2(.96f, 1), new Vector2(0, -34), new Vector2(0, -6), TextAlignmentOptions.Center);

            for (int i = 0; i < 5; i++)
            {
                float top = -44 - i * 64;
                RectTransform row = Rect("Quest Row " + i, list,
                    new Vector2(.035f, 1), new Vector2(.965f, 1), new Vector2(0, top - 56), new Vector2(0, top));
                Image background = row.gameObject.AddComponent<Image>();
                background.sprite = SpriteFor(i == selected ? "row_selected" : "row_normal");
                background.type = Image.Type.Sliced;
                Button button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = background;
                button.transition = Selectable.Transition.None;
                Txt("Quest Name", row, "NHIỆM VỤ " + (i + 1), 14, Gold,
                    new Vector2(.05f, 0), new Vector2(.96f, 1), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);
            }

            RectTransform pages = Rect("Quest Pages", list,
                new Vector2(.05f, 0f), new Vector2(.95f, 0f), new Vector2(0, 8), new Vector2(0, 42));
            Btn("Previous", pages, "‹", "tab_inactive",
                new Vector2(0f, 0f), new Vector2(.26f, 1f), Vector2.zero, Vector2.zero, delegate { });
            Txt("Page Label", pages, "1 / 1", 14, Gold,
                new Vector2(.28f, 0f), new Vector2(.72f, 1f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            Btn("Next", pages, "›", "tab_inactive",
                new Vector2(.74f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, delegate { });

            Txt("Quest Name", detail, "CHỌN NHIỆM VỤ", 21, new Color(.24f, .17f, .11f),
                new Vector2(.05f, 1), new Vector2(.95f, 1), new Vector2(0, -40), new Vector2(0, -8), TextAlignmentOptions.Center);
            Img("Quest Divider", detail, "divider_ornate",
                new Vector2(.06f, .88f), new Vector2(.94f, .905f), Vector2.zero, Vector2.zero);
            Txt("Quest Meta", detail, "", 12, new Color(.44f, .29f, .16f),
                new Vector2(.06f, .81f), new Vector2(.94f, .87f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            Txt("Quest Description", detail, "", 14, new Color(.22f, .17f, .12f),
                new Vector2(.07f, .62f), new Vector2(.93f, .80f), Vector2.zero, Vector2.zero, TextAlignmentOptions.TopLeft);
            Txt("Objectives Heading", detail, "MỤC TIÊU", 17, new Color(.27f, .16f, .10f),
                new Vector2(.07f, .55f), new Vector2(.93f, .61f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);
            Txt("Quest Objectives", detail, "", 14, new Color(.22f, .17f, .12f),
                new Vector2(.07f, .37f), new Vector2(.93f, .55f), Vector2.zero, Vector2.zero, TextAlignmentOptions.TopLeft);
            Txt("Rewards Heading", detail, "PHẦN THƯỞNG", 17, new Color(.27f, .16f, .10f),
                new Vector2(.07f, .31f), new Vector2(.93f, .37f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);

            RectTransform rewardBar = Rect("Quest Reward Bar", detail,
                new Vector2(.06f, .19f), new Vector2(.94f, .31f), Vector2.zero, Vector2.zero);
            Txt("Reward Summary", rewardBar, "", 14, new Color(.22f, .17f, .12f),
                new Vector2(0f, 0f), new Vector2(.62f, 1f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft);
            for (int i = 0; i < 2; i++)
            {
                float xMin = 0.64f + i * 0.18f;
                RectTransform slot = Rect("Reward Slot " + i, rewardBar,
                    new Vector2(xMin, .06f), new Vector2(xMin + 0.16f, .94f), Vector2.zero, Vector2.zero);
                Image bg = slot.gameObject.AddComponent<Image>();
                bg.sprite = SpriteFor("slot_empty");
                bg.type = Image.Type.Sliced;
            }

            Txt("Quest Status", detail, "", 12, new Color(.24f, .40f, .28f),
                new Vector2(.06f, .12f), new Vector2(.94f, .18f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            Btn("Accept Action", detail, "NHẬN NHIỆM VỤ", "btn_ornate_teal",
                new Vector2(.06f, 0f), new Vector2(.62f, 0f), new Vector2(0, 8), new Vector2(-4, 54), delegate { });
            Btn("Track Action", detail, "THEO DÕI", "tab_inactive",
                new Vector2(.64f, 0f), new Vector2(.94f, 0f), new Vector2(4, 8), new Vector2(0, 54), delegate { });
        }

        // Mô tả: Dựng bằng code giao diện Bia Giao Thương: 3 tab MUA/BÁN/TRAO ĐỔI, bộ lọc, lưới vật phẩm, thẻ chi tiết và nút.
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

        // Mô tả: Dựng bằng code giao diện Bia Phù Thủy: lưới 12 ô phép có phân trang và khung chi tiết phép.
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

// Mô tả: Dựng bằng code giao diện Lò Rèn: kho vật phẩm (lưới + phân trang) và khung chi tiết/nguyên liệu/nút.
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

    string[] weapons = { "THANH KIẾM DŨNG SĨ", "KIẾM SẮT", "RÌU CHIẾN", "CUNG GỖ" };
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

        // Mô tả: Dựng bằng code giao diện Cổng Dịch Chuyển: 2 tab HẦM NGỤC/VÙNG ĐẤT, danh sách điểm đến và khung thông tin.
        void Memorial()
        {
            SetFrame("popup_frame_brass");
            RectTransform layout = Rect("Memorial Layout", body, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform tabs = Rect("Travel Tabs", layout, new Vector2(0, 1), Vector2.one, new Vector2(0, -50), Vector2.zero);
            for (int i = 0; i < 2; i++)
                Btn("Tab " + i, tabs, i == 0 ? "HẦM NGỤC" : "VÙNG ĐẤT", "tab_inactive",
                    new Vector2(i * .5f, 0), new Vector2((i + 1) * .5f, 1), new Vector2(4, 2), new Vector2(-4, -2), delegate { });
            RectTransform list = Panel("Destinations", layout, "panel_card", Vector2.zero, new Vector2(.42f, 1), Vector2.zero, new Vector2(-10, -58));
            RectTransform detail = Panel("Travel Details", layout, "panel_light", new Vector2(.42f, 0), Vector2.one, new Vector2(10, 0), new Vector2(0, -58));
            Txt("Dungeon", list, "MINIMAP HẦM NGỤC", 20, Gold, new Vector2(.08f, .7f), new Vector2(.92f, .95f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            for (int i = 0; i < 4; i++)
                Btn("Region " + i, list, TravelRegions[i], "row_normal",
                    new Vector2(.04f, 1 - (i + 1) * .23f), new Vector2(.96f, .98f - i * .23f),
                    Vector2.zero, Vector2.zero, delegate { });
            Txt("Travel Info", detail, "", 18, new Color(.22f, .17f, .12f),
                new Vector2(.08f, .22f), new Vector2(.92f, .94f), Vector2.zero, Vector2.zero, TextAlignmentOptions.TopLeft);
            Btn("Travel Action", detail, "MỞ MINIMAP HẦM NGỤC", "btn_ornate_gold",
                new Vector2(.08f, .04f), new Vector2(.92f, .16f), Vector2.zero, Vector2.zero, delegate { });
        }

        // Mô tả: Tiện ích dựng thanh tab chung từ danh sách nhãn (bấm đổi tab và dựng lại).
        void Tabs(string[] labels)
        {
            RectTransform bar=Rect("Tabs",body,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-47),Vector2.zero);
            for(int i=0;i<labels.Length;i++)
            {
                int ix=i;
                Btn("Tab "+i,bar,labels[i],i==tab?"tab_active":"tab_inactive",new Vector2(i/(float)labels.Length,0),new Vector2((i+1)/(float)labels.Length,1),new Vector2(4,1),new Vector2(-4,-1),delegate{tab=ix;selected=0;Rebuild();});
            }
        }

        // Mô tả: Tiện ích dựng danh sách dòng có icon + tên (bấm để chọn dòng).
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

        // Mô tả: Tiện ích dựng lưới ô vật phẩm cols×rows căn giữa trong panel.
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

        // Mô tả: Tiện ích dựng dòng trạng thái và nút hành động ở cuối panel (dạng minh họa).
        void Action(RectTransform panel,string label,string button)
        {
            string message=actionUsed?"Đã xác nhận demo • không trừ vật phẩm.":"Dữ liệu/công thức hiện là minh họa.";
            Txt("Status",panel,message,14,new Color(.62f,.88f,.72f),new Vector2(.06f,.13f),new Vector2(.94f,.21f),Vector2.zero,Vector2.zero,TextAlignmentOptions.Center);
            Btn("Action",panel,actionUsed?"ĐÃ XÁC NHẬN":label,button,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-132,12),new Vector2(264,52),delegate{actionUsed=true;Rebuild();});
        }

        // Mô tả: Đổi sprite khung popup (kiểu Sliced) theo tên sprite.
        void SetFrame(string name){Image image=frame.GetComponent<Image>();image.sprite=SpriteFor(name);image.type=Image.Type.Sliced;}
        // Mô tả: Trả về phần tử đang chọn trong mảng (kẹp chỉ số selected).
        string Selected(string[] a){return a.Length==0?string.Empty:a[Mathf.Clamp(selected,0,a.Length-1)];}
        // Mô tả: Tra sprite UI theo tên trong bộ kit (spriteNames ↔ kitSprites).
        Sprite SpriteFor(string name){if(spriteNames==null||kitSprites==null)return null;for(int i=0;i<spriteNames.Length&&i<kitSprites.Length;i++)if(spriteNames[i]==name)return kitSprites[i];return null;}
        // Mô tả: Tiện ích tạo GameObject có RectTransform với anchor/offset (hoặc vị trí/kích thước nếu anchor trùng nhau).
        RectTransform Rect(string name,Transform parent,Vector2 amin,Vector2 amax,Vector2 omin,Vector2 omax)
        {
            GameObject go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);RectTransform rt=(RectTransform)go.transform;rt.anchorMin=amin;rt.anchorMax=amax;
            if(amin==amax){rt.anchoredPosition=omin;rt.sizeDelta=omax;}else{rt.offsetMin=omin;rt.offsetMax=omax;}return rt;
        }
        // Mô tả: Tiện ích tạo panel có Image (sprite kit, kiểu Sliced).
        RectTransform Panel(string name,Transform parent,string sprite,Vector2 amin,Vector2 amax,Vector2 omin,Vector2 omax)
        {
            RectTransform rt=Rect(name,parent,amin,amax,omin,omax);Image image=rt.gameObject.AddComponent<Image>();image.sprite=SpriteFor(sprite);image.type=Image.Type.Sliced;return rt;
        }
        // Mô tả: Tiện ích tạo Image hiển thị sprite kit.
        Image Img(string name,Transform parent,string sprite,Vector2 amin,Vector2 amax,Vector2 omin,Vector2 omax)
        {
            RectTransform rt=Rect(name,parent,amin,amax,omin,omax);Image image=rt.gameObject.AddComponent<Image>();image.sprite=SpriteFor(sprite);image.type=Image.Type.Sliced;image.raycastTarget=false;return image;
        }
        // Mô tả: Tiện ích tạo TextMeshProUGUI với cỡ chữ, màu và căn lề.
        TMP_Text Txt(string name,Transform parent,string value,int size,Color color,Vector2 amin,Vector2 amax,Vector2 omin,Vector2 omax,TextAlignmentOptions align)
        {
            RectTransform rt=Rect(name,parent,amin,amax,omin,omax);TMP_Text t=rt.gameObject.AddComponent<TextMeshProUGUI>();t.text=value;t.fontSize=size;t.color=color;t.alignment=align;t.textWrappingMode=TextWrappingModes.Normal;t.raycastTarget=false;return t;
        }
        // Mô tả: Tiện ích tạo Button có nền sprite, nhãn chữ và hành động click.
        Button Btn(string name,Transform parent,string label,string sprite,Vector2 amin,Vector2 amax,Vector2 omin,Vector2 omax,UnityEngine.Events.UnityAction action)
        {
            RectTransform rt=Rect(name,parent,amin,amax,omin,omax);Image image=rt.gameObject.AddComponent<Image>();image.sprite=SpriteFor(sprite);image.type=Image.Type.Sliced;
            Button b=rt.gameObject.AddComponent<Button>();b.targetGraphic=image;b.onClick.AddListener(action);
            if(!string.IsNullOrEmpty(label))Txt("Label",rt,label,16,Color.white,Vector2.zero,Vector2.one,new Vector2(5,2),new Vector2(-5,-2),TextAlignmentOptions.Center);
            return b;
        }
    }
}
