using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.Enemies;
using DungeonMerchant.Player;
using DungeonMerchant.UI;
using DungeonMerchant.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace DungeonMerchant.Levels
{
    // [TÌM] quản lý màn 1 | màn 1 hầm mộ
    // [TIM] quan ly man 1 | man 1 ham mo
    // [BC-LEVEL] Điều khiển màn Hầm Mộ Vong Hồn: khu vực + cổng, đợt quái, 4 Ấn, nghi thức gọi boss, ánh sáng, thắng/thua.
    [DefaultExecutionOrder(100)]
    public sealed class CryptLevelController : MonoBehaviour
    {
        [SerializeField] private CryptLevelDefinition definition;
        [SerializeField] private Tilemap ground;
        public static CryptLevelController Instance { get; private set; }
        public CryptLevelDefinition Definition => definition;
        public Tilemap Ground => ground;
        public Transform Player { get; private set; }
        public PlayerHealth PlayerHealth { get; private set; }
        public PlayerStats Stats { get; private set; }
        public PlayerInventory Inventory { get; private set; }
        public int CurrentZone { get; private set; }
        public int CurrentWave { get; private set; } = -1;
        public bool Victory { get; private set; }
        public bool Failed { get; private set; }
        public bool InEncounter { get; private set; }
        public bool BossPhaseTwo { get; private set; }
        public bool HasCore { get; private set; }
        public bool SealsOffered { get; private set; }
        public int PendingSpawns { get; private set; }
        public int TotalSpawned { get; private set; }
        // Mô tả: Số quái đang tham chiến trong khu hiện tại.
        public int AliveCount => actors.Count;
        // Mô tả: Số cổng phép đang đóng.
        public int ClosedGateCount => gates.Count(g => g != null && g.activeSelf);
        // Mô tả: Đang giao tranh: trong trận, chưa thắng/thua và không đang làm nghi thức triệu hồi boss.
        public bool CombatActive => InEncounter && !Victory && !Failed && !ritual;
        // Mô tả: Tạm cấm quái ra đòn (sau chuyển giai đoạn, đang nghi thức hoặc có quái khác đang dùng chiêu lớn).
        public bool AttacksBlocked => Time.time < attacksBlockedUntil || ritual || specialOwner != null;
        // Mô tả: Tia điện thờ của boss cuối đã hồi xong chưa.
        public bool BeamReady => Time.time >= beamReadyAt;
        public string Objective { get; private set; }
        public string Prompt { get; private set; }
        public string Message { get; private set; }
        public float MessageUntil { get; private set; }
        public IReadOnlyList<bool> Seals => seals;
        public IReadOnlyList<CryptEnemyCombat> Actors => actors;
        public IReadOnlyList<CryptEnemyCombat> ResidentGuards => residentGuards;
        public int PendingGuardPlacements => pendingGuards.Count;
        // Mô tả: Vị trí vòng phép dâng 4 Ấn để triệu hồi boss cuối.
        public Vector2 RitualPosition => World(definition.ritualCell);
        // Mô tả: Có thể làm nghi thức: đã nhận đủ 4 Ấn, không trong trận và chưa dâng Ấn.
        public bool RitualReady => !InEncounter && !Failed && !Victory && !ritual && !SealsOffered && AllSealsTaken();
        // Mô tả: Đã nhận đủ 4 Ấn chưa.
        private bool AllSealsTaken()
        {
            for (int i = 0; i < seals.Length; i++) if (!seals[i]) return false;
            return true;
        }
        public const float RitualInteractionRadius = 3.5f;
        // Mô tả: Vị trí Ấn đã mở khóa nhưng chưa nhặt (để hiện mục tiêu trên minimap).
        public Vector2? PendingSealPosition
        {
            get { for (int i = 0; i < 4; i++) if (cleared[i] && !seals[i]) return World(definition.zones[i].sealCell); return null; }
        }
        public Transform Effects { get; private set; }
        private readonly bool[] seals = new bool[4];
        private readonly bool[] cleared = new bool[4];
        private readonly bool[] rests = new bool[2];
        private readonly List<CryptEnemyCombat> actors = new List<CryptEnemyCombat>();
        private readonly List<CryptEnemyCombat> residentGuards = new List<CryptEnemyCombat>();
        private sealed class PendingGuard { public int zone; public CryptSpawn spawn; }
        private readonly List<PendingGuard> pendingGuards = new List<PendingGuard>();
        private float nextGuardPlacementAt;
        private readonly HashSet<CryptEnemyCombat> melee = new HashSet<CryptEnemyCombat>();
        private readonly List<CryptBolt> bolts = new List<CryptBolt>();
        private readonly List<CryptPoisonPool> pools = new List<CryptPoisonPool>();
        private readonly List<GameObject> gates = new List<GameObject>();
        private readonly List<SpriteRenderer> sanctumFlames = new List<SpriteRenderer>();
        private sealed class SpawnReservation { public Vector2 point; public float radius; }
        private readonly List<SpawnReservation> spawnReservations = new List<SpawnReservation>();
        private readonly Dictionary<Vector3Int, int> zoneCells = new Dictionary<Vector3Int, int>();
        private readonly Dictionary<int, CryptPickup> sealPickups = new Dictionary<int, CryptPickup>();
        private CryptEnemyCombat specialOwner;
        private CryptDarkness darkness;
        private Camera view;
        private Collider2D playerCollider;
        private TopDownCharacterController controller;
        private float attacksBlockedUntil, largeReadyAt, beamReadyAt, lastPoisonHit, brazierTime;
        private bool waveRunning, ritual, addsTriggered, chestOpened, clearSaved, victoryQuestSent;
        private int beamIndex;
        private CryptRunUI ui;
        private CryptSound sound;
        private GameObject stageRoot;

        private int startGold, experienceEarned, kills;
        private float startedAt;
        // [BC-PATTERN] Singleton theo scene: quái, vật phẩm trong Hầm mộ truy cập controller qua CryptLevelController.Instance.
        // Mô tả: Đặt singleton của màn 1.
        private void Awake() { Instance = this; }
        // Mô tả: Khởi tạo màn 1 (Hầm Mộ): tìm người chơi và các component, hồi đầy máu/mana/thể lực, ghi nhớ hầm hiện tại
        //   và scene quay về, chia ô sàn theo 4 khu, dựng cổng và đạo cụ, đặt quái canh gác đợt đầu,
        //   tạo UI/âm thanh, đặt mục tiêu 'Thu thập bốn Ấn' và bóng tối ban đầu.
        private void Start()
        {
            PlayerHealth = FindFirstObjectByType<PlayerHealth>();
            if (definition == null || ground == null || PlayerHealth == null)
            { Debug.LogError("Crypt level requires its definition, Ground and PlayerHealth.", this); enabled = false; return; }
            Player = PlayerHealth.transform; playerCollider = Player.GetComponent<Collider2D>();
            Stats = Player.GetComponent<PlayerStats>(); Inventory = Player.GetComponent<PlayerInventory>();
            controller = Player.GetComponent<TopDownCharacterController>();
            view = Camera.main; darkness = view != null ? view.GetComponent<CryptDarkness>() : null;
            PlayerHealth.Died += PlayerDied;
            Stats.ExperienceGained += CountExperience;
            startGold = Inventory != null ? Inventory.Gold : 0; startedAt = Time.time;
            Stats.RestoreHealth(Stats.MaxHealth); Stats.RestoreMana(Stats.MaxMana); Stats.RestoreFullStamina();
            if (string.IsNullOrWhiteSpace(WorldMapProgress.GetCurrentDungeonId())) WorldMapProgress.SetCurrentDungeonId("crypt");
            // Direct editor play has no world-map origin. Gameplay is the project's Hub scene.
            if (!PlayerPrefs.HasKey("WorldMap.ReturnScene")) WorldMapProgress.SetReturnScene("Gameplay");
            stageRoot = new GameObject("Crypt runtime"); stageRoot.transform.SetParent(transform, false);
            Effects = new GameObject("Combat effects").transform; Effects.SetParent(stageRoot.transform, false);
            foreach (var zone in definition.zones.Select((z, i) => new { z, i }))
                foreach (Vector2Int cell in zone.z.floorCells) zoneCells[new Vector3Int(cell.x, cell.y)] = zone.i + 1;
            BuildGates(); BuildProps();
            PrepareFirstWaveGuards();
            ui = GetComponent<CryptRunUI>(); if (ui == null) ui = gameObject.AddComponent<CryptRunUI>(); ui.Initialize(this);
            sound = gameObject.AddComponent<CryptSound>();
            gameObject.AddComponent<CryptMenuPause>();
            Objective = "Thu thập bốn Ấn và phá bỏ ngai vàng.\nTiến xuống chân cầu thang.";
            Notify("Bốn kẻ giữ Ấn còn sống, ngai vàng vẫn bất khả xâm phạm. Hãy đoạt lấy Ấn của chúng.", 7f);
            Tutorial("move", "Di chuyển: WASD / phím mũi tên. Đánh thường: chuột trái.");
            if (darkness != null) { darkness.SetDarkness(0.85f); darkness.SetPlayerRadius(4.5f); }
        }

        // Mô tả: Mỗi khung hình: thắng rồi thì thử lưu lại chiến thắng mỗi 5 giây nếu chưa lưu được.
        //   Đặt quái canh gác còn chờ; người chơi bước vào khu kế tiếp chưa phá thì bắt đầu trận khu đó.
        //   Gần vòng phép khi đủ 4 Ấn thì hiện nhắc và cho làm nghi thức. Cập nhật ánh sáng, hướng dẫn, đài lửa.
        private void Update()
        {
            if (Player == null || Failed || Time.timeScale <= 0f) return;
            if (Victory)
            {
                if (!clearSaved && Time.unscaledTime >= nextSaveAt) { nextSaveAt = Time.unscaledTime + 5f; SaveVictory(); }
                return;
            }
            if (pendingGuards.Count > 0 && Time.time >= nextGuardPlacementAt)
            { nextGuardPlacementAt = Time.time + 0.25f; PlacePendingGuards(); }
            if (!InEncounter)
            {
                int next = Array.FindIndex(seals, s => !s);
                // If the last guard was killed from range, entering its cleared patrol still advances the encounter.
                if (next >= 0 && !cleared[next] && IsPlayerInsideZone(next + 1)
                    && !residentGuards.Any(g => g.Zone == next + 1) && !pendingGuards.Any(g => g.zone == next + 1))
                    TryStartZone(next + 1);
            }
            Prompt = null;
            if (RitualReady && Vector2.Distance(Player.position, RitualPosition) <= RitualInteractionRadius)
            {
                Prompt = DungeonMerchant.Core.GameplayInput.InteractionLabel + " Dâng bốn Ấn — đánh thức Lãnh Chúa";
                if (CanInteract()) TryBeginRitual();
            }
            UpdateLight(); UpdateTutorials(); UpdateSanctumFlames();
        }

        // Mô tả: Người chơi bấm phím tương tác và không đang mở UI.
        private bool CanInteract() => !DungeonMerchant.Core.WorldInputGate.Blocked && DungeonMerchant.Core.GameplayInput.InteractionPressed;
        // Mô tả: Bắt đầu nghi thức dâng 4 Ấn nếu đủ điều kiện (đủ Ấn, đứng trong vòng phép, cổng không kẹt người chơi).
        public bool TryBeginRitual()
        {
            if (ritual || InEncounter || Failed || Victory || !seals.All(s => s) || GatesWouldOverlap(5)
                || Player == null || DungeonMerchant.Core.WorldInputGate.Blocked || Time.timeScale <= 0f
                || Vector2.Distance(Player.position, RitualPosition) > RitualInteractionRadius) return false;
            StartCoroutine(Ritual()); return true;
        }
        // Mô tả: Bắt đầu trận ở khu 1–4: khu trước phải đã lấy Ấn, người chơi ở trong khu; đóng cổng,
        //   đưa quái canh gác vào trận, đặt mục tiêu 'Tiêu diệt toàn bộ kẻ địch'. Khu 2 thu nhỏ vùng sáng.
        public bool TryStartZone(int zone)
        {
            if (zone < 1 || zone > 4 || Failed || Victory || InEncounter || cleared[zone - 1]
                || (zone > 1 && !seals[zone - 2]) || !IsPlayerInsideZone(zone) || GatesWouldOverlap(zone)) return false;
            CurrentZone = zone; CurrentWave = 0; InEncounter = true; UpdateGates();
            actors.AddRange(residentGuards.Where(g => g.Zone == zone && !g.Health.IsDead));
            PendingSpawns = pendingGuards.Count(g => g.zone == zone);
            Objective = definition.zones[zone - 1].displayName + " — Tiêu diệt toàn bộ kẻ địch.";
            if (zone == 2) { Notify("Ánh sáng suy yếu trong vùng nguyền. Đài lửa giúp mở rộng tầm nhìn."); if (darkness != null) darkness.SetPlayerRadius(4.5f); }
            Cue("battle", false); EvaluateWave(); return true;
        }
        // Mô tả: Quái canh gác phát hiện người chơi: bắt đầu trận ở khu của nó (nếu chưa) và cho phép giao chiến.
        public bool TryEngageGuard(CryptEnemyCombat guard)
        {
            if (guard == null || !guard.IsResidentGuard || Victory || Failed || ritual || !IsPlayerInsideZone(guard.Zone)) return false;
            if (!InEncounter && !TryStartZone(guard.Zone)) return false;
            return InEncounter && CurrentZone == guard.Zone;
        }
        // Mô tả: Người chơi có đang đứng trong khu này không (theo ô sàn; khu 1 phải qua hẳn cổng vào).
        private bool IsPlayerInsideZone(int zone)
        {
            var cell = ground.WorldToCell(Player.position);
            if (!zoneCells.TryGetValue(cell, out int assigned) || assigned != zone) return false;
            // Zone 1 also contains the entry staircase. Never close the arena with the player still above it.
            if (zone == 1 && definition.gates.Length > 0)
            {
                var entry = definition.gates[0];
                if (playerCollider.bounds.max.y >= entry.center.y - entry.size.y * 0.5f) return false;
            }
            return true;
        }
        // Mô tả: Xếp hàng quái đợt đầu của cả 4 khu làm quái canh gác đứng sẵn.
        private void PrepareFirstWaveGuards()
        {
            for (int zone = 1; zone <= 4; zone++)
                foreach (var spawn in definition.zones[zone - 1].waves[0].enemies)
                    pendingGuards.Add(new PendingGuard { zone = zone, spawn = spawn });
            PlacePendingGuards();
        }
        // Mô tả: Đặt quái canh gác đang chờ vào ô trống gần vị trí định sẵn; nếu khu đó đang giao tranh thì đưa luôn vào trận.
        private void PlacePendingGuards()
        {
            foreach (var entry in pendingGuards.ToArray())
            {
                var data = definition.Enemy(entry.spawn.enemyId);
                if (data == null || data.prefab == null) continue;
                var candidates = new[] { entry.spawn.cell }.Concat(definition.zones[entry.zone - 1].markers)
                    .Concat(definition.zones[entry.zone - 1].floorCells.OrderBy(c => (World(c) - World(entry.spawn.cell)).sqrMagnitude));
                foreach (var cell in candidates)
                {
                    Vector2 point = World(cell);
                    if (!Walkable(point, data.radius, entry.zone) || !SpawnClear(point, data.radius)) continue;
                    var brain = Instantiate(data.prefab, point, Quaternion.identity, stageRoot.transform);
                    var guard = brain.GetComponent<CryptEnemyCombat>(); guard.Initialize(this, data, entry.zone, false, true);
                    residentGuards.Add(guard); TotalSpawned++; pendingGuards.Remove(entry);
                    if (InEncounter && CurrentZone == entry.zone) { actors.Add(guard); PendingSpawns--; }
                    break;
                }
            }
            EvaluateWave();
        }
        // [TÌM] sinh quái màn 1 | đợt quái màn 1
        // [TIM] sinh quai man 1 | dot quai man 1
        // [BC-LEVEL] Bắt đầu một đợt quái của khu vực hiện tại.
        // Mô tả: Bắt đầu đợt quái tiếp theo của khu khi đợt trước đã sạch.
        private void BeginWave(int wave)
        {
            if (waveRunning || Failed || Victory || wave <= CurrentWave || actors.Count != 0 || PendingSpawns != 0) return;
            CurrentWave = wave; waveRunning = true;
            StartCoroutine(SpawnWave(definition.zones[CurrentZone - 1].waves[wave]));
        }
        // Mô tả: Sinh từng quái trong đợt: đợi nghỉ giữa đợt, boss nhỏ sinh trước và chờ xong, quái khác sinh song song cách nhau 0.25s.
        private IEnumerator SpawnWave(CryptWave wave)
        {
            PendingSpawns = wave.enemies.Length;
            // The configured gap includes the first enemy's spawn warning, so a 2s gap means arrival at 2s.
            float warning = wave.enemies.Length > 0 ? SpawnWarning(definition.Enemy(wave.enemies[0].enemyId), false) : 0f;
            float rest = Mathf.Max(0f, wave.delay - warning);
            if (rest > 0f) yield return new WaitForSeconds(rest);
            for (int i = 0; i < wave.enemies.Length; i++)
            {
                var entry = wave.enemies[i];
                // Introduce the Mini-Boss before telegraphing its guards. Other arrivals overlap their warnings.
                if (i == 0 && definition.Enemy(entry.enemyId).tier >= CryptEnemyTier.MiniBoss)
                    yield return Spawn(entry.enemyId, entry.cell, CurrentZone, false);
                else StartCoroutine(Spawn(entry.enemyId, entry.cell, CurrentZone, false));
                if (Failed || Victory) break;
                yield return new WaitForSeconds(wave.enemies.Length == 3 && CurrentWave == 2 ? 0.4f : 0.25f);
            }
            waveRunning = false;
            EvaluateWave();
        }
        // Mô tả: Sinh một quái: tối đa 3 quái cùng lúc (khu boss theo giới hạn triệu hồi), chọn điểm trống người chơi đi tới được,
        //   hiện vòng báo trước rồi tạo quái, khởi tạo CryptEnemyCombat. Không tìm được chỗ quá 2s thì nhắc người chơi tiến vào.
        private IEnumerator Spawn(string id, Vector2Int preferred, int zone, bool add)
        {
            var data = definition.Enemy(id);
            if (data == null || data.prefab == null) { Debug.LogError("Missing crypt enemy prefab: " + id); yield break; }
            float waitSince = Time.time;
            while (!Failed && !Victory)
            {
                int cap = zone == 5 ? 1 + definition.bossSummonCap : 3;
            if (actors.Count + spawnReservations.Count < cap && TrySpawnPoint(zone, preferred, data.radius, out Vector2 point))
                {
                    var reservation = new SpawnReservation { point=point, radius=data.radius }; spawnReservations.Add(reservation);
                    float warning = SpawnWarning(data, add);
                    var mark = Tell(point, Vector2.up, CryptThreatShape.Circle, data.radius + 0.45f, 360f, 0f, data.tint);
                    yield return new WaitForSeconds(warning);
                    spawnReservations.Remove(reservation);
                    if (mark != null) Destroy(mark.gameObject);
                    if (Failed || Victory) break;
                    if (!SpawnClear(point, data.radius) || Vector2.Distance(point, Player.position) < 3f || !InCamera(point, 0.08f)) continue;
                    var brain = Instantiate(data.prefab, point, Quaternion.identity, stageRoot.transform);
                    var actor = brain.GetComponent<CryptEnemyCombat>(); actor.Initialize(this, data, zone, add);
                    actors.Add(actor); TotalSpawned++; PendingSpawns--;
                    if (data.tier >= CryptEnemyTier.MiniBoss) Notify(data.displayName);
                    yield break;
                }
                if (Time.time - waitSince > 2f) { Notify("Tiến vào vùng giao tranh và nhường khoảng trống cho địch xuất hiện.", 2f); waitSince = Time.time; }
                yield return new WaitForSeconds(0.25f);
            }
            PendingSpawns = Mathf.Max(0, PendingSpawns - 1);
        }
        // Mô tả: Thời gian báo trước khi quái xuất hiện: boss/thuộc hạ 1s, tinh anh 0.8s, thường 0.6s.
        private static float SpawnWarning(CryptEnemyDefinition data, bool add)
            => data == null ? 0f : add || data.tier >= CryptEnemyTier.MiniBoss ? 1f : data.tier == CryptEnemyTier.Elite ? 0.8f : 0.6f;
        // [TÌM] quái màn 1 chết | rơi đồ màn 1
        // [TIM] quai man 1 chet | roi do man 1
        // Mô tả: Quái màn 1 chết: đếm số hạ gục; quái canh gác chết ngoài trận thì mở trận khu đó;
        //   thuộc hạ của boss rơi 'Hạt Sáng' và hồi 5 mana; boss cuối chết thì thắng (Win), còn lại kiểm tra hết đợt.
        public void EnemyDied(CryptEnemyCombat enemy)
        {
            kills++;
            bool resident = residentGuards.Remove(enemy);
            if (!actors.Remove(enemy))
            {
                if (resident && !InEncounter && !Victory && !Failed) TryStartZone(enemy.Zone);
                return;
            }
            if (enemy.BossAdd)
            {
                Stats.RestoreMana(5); CreatePickup("Hạt Sáng", enemy.transform.position, CryptPickupKind.Light, null, -1);
            }
            if (enemy.Definition.tier == CryptEnemyTier.FinalBoss) { Win(); return; }
            EvaluateWave();
        }
        // Mô tả: Kiểm tra đợt: hết quái và hết đợt thì khu được phá — mở cổng, sinh Ấn và 2 bình thưởng tại bệ;
        //   chưa hết đợt thì báo và bắt đầu đợt tiếp theo.
        private void EvaluateWave()
        {
            if (!CombatActive || CurrentZone > 4 || waveRunning || actors.Count != 0 || PendingSpawns != 0) return;
            ClearEffects();
            var zone = definition.zones[CurrentZone - 1]; int next = CurrentWave + 1;
            if (next >= zone.waves.Length)
            {
                int index = CurrentZone - 1; cleared[index] = true; InEncounter = false; UpdateGates();
                var seal = CreatePickup(zone.sealName, World(zone.sealCell), CryptPickupKind.Seal, null, index);
                sealPickups[index] = seal;
                CreatePickup(zone.rewardItem == "I127" ? "2 Bình HP" : "2 Bình mana", World(zone.sealCell) + Vector2.right * 1.2f,
                    CryptPickupKind.Item, zone.rewardItem, -1, 2);
                Objective = "Nhận " + zone.sealName + " tại bệ sáng.";
                Cue("seal", false); return;
            }
            Notify("Đợt " + (CurrentWave + 1) + " hoàn tất. Chuẩn bị đợt tiếp theo.", zone.waves[next].delay);
            BeginWave(next);
        }

        // [TÌM] nhặt ấn màn 1
        // [TIM] nhat an man 1
        // [BC-LEVEL] Nhặt Ấn của hộ vệ - đủ 4 Ấn mới dâng lên ngai được.
        // Mô tả: Nhặt Ấn của khu: Ấn thứ 2 cho Lõi Lửa Xanh (giữ ánh sáng), làm sáng hầm, mở cổng, cập nhật mục tiêu.
        public bool TakeSeal(int index)
        {
            if (index < 0 || index >= 4 || seals[index] || !cleared[index] || PendingSpawns != 0 || actors.Count != 0 || Failed) return false;
            seals[index] = true;
            if (index == 1) { HasCore = true; Tutorial("core", "Lõi Lửa Xanh giữ ánh sáng không tắt."); }
            if (darkness != null) { StartCoroutine(FadeDarkness(0.45f, 1f)); darkness.SetPlayerRadius(4.5f); }
            UpdateGates();
            int count = seals.Count(s => s);
            Notify("Đã nhận " + definition.zones[index].sealName + " — " + count + "/4.");
            Objective = index < 3 ? "Tiến tới " + definition.zones[index + 1].displayName + "." : "Đủ 4 Ấn. Đến vòng phép xanh ở phòng phía đông, nhấn " + DungeonMerchant.Core.GameplayInput.InteractionLabel + " triệu hồi boss.";
            return true;
        }

        // [TÌM] triệu hồi boss màn 1 | dâng ấn
        // [TIM] trieu hoi boss man 1 | dang an
        // [BC-LEVEL][BC-BOSS] Nghi thức dâng Ấn -> triệu hồi boss Lãnh Chúa Vực Thẳm (2 giai đoạn).
        // Mô tả: Nghi thức dâng 4 Ấn: đóng cổng khu boss, khóa điều khiển, 4 Ấn bay vào ngai trong 1.5s,
        //   rồi triệu hồi boss cuối Lãnh Chúa Vực Thẳm (abyss_overlord).
        private IEnumerator Ritual()
        {
            if (ritual || InEncounter || !seals.All(s => s) || GatesWouldOverlap(5)) yield break;
            ritual = true; CurrentZone = 5; InEncounter = true; CurrentWave = 0; UpdateGates();
            controller.enabled = false; Player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            Objective = "Đánh bại Lãnh Chúa Vực Thẳm.";
            Notify("Ngươi mang bốn Ấn đến đây… để tự chọn nơi chôn mình?", 5f); Cue("ritual", true);
            var offerings = new GameObject[4]; var origins = new Vector2[4];
            for (int i=0;i<4;i++)
            {
                float angle=i*Mathf.PI*.5f;
                origins[i]=(Vector2)Player.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*1.5f;
                offerings[i]=Mark("Ấn dâng ngai",origins[i],Color.yellow,.6f,Effects);
                offerings[i].GetComponent<SpriteRenderer>().sprite=CryptMarkerArt.Get(false);
                ApplySprite(offerings[i],definition.SealIcon(i),.85f);
                offerings[i].AddComponent<CryptReadability>().Radius=1f;
            }
            float elapsed=0f;
            while(elapsed<1.5f)
            {
                elapsed+=Time.deltaTime;
                for(int i=0;i<4;i++) offerings[i].transform.position=Vector2.Lerp(origins[i],World(definition.bossCell),Mathf.SmoothStep(0f,1f,elapsed/1.5f));
                yield return null;
            }
            foreach(var offering in offerings) Destroy(offering);
            SealsOffered=true;
            PendingSpawns = 1;
            // The entrance is safely closed already. Restore movement during the spawn warning.
            controller.enabled = true;
            yield return Spawn("abyss_overlord", definition.bossCell, 5, false);
            ritual = false;
        }
        // Mô tả: Boss cuối vào giai đoạn 2: xóa hiệu ứng, tạm cấm đòn 1.5s, thông báo và làm hầm tối hơn.
        public void BeginPhaseTwo()
        {
            BossPhaseTwo = true; ClearEffects(); BlockAttacks(1.5f);
            Notify("Ngọn lửa của các ngươi sẽ tắt cùng ngai vàng!", 4f);
            if (darkness != null) { darkness.SetDarkness(0.8f); darkness.SetPlayerRadius(4.5f); }
        }
        // Mô tả: Bắt đầu sinh thuộc hạ lần đầu của giai đoạn 2 (một lần).
        public void BeginBossAdds()
        {
            if (addsTriggered || Failed || Victory) return;
            addsTriggered = true; StartCoroutine(SpawnAdds());
        }
        // Mô tả: Sinh 2 tín đồ hầm mộ (crypt_acolyte) tại các đài tia điện thờ.
        private IEnumerator SpawnAdds()
        {
            PendingSpawns += 2;
            for (int i = 0; i < 2; i++)
            {
                StartCoroutine(Spawn("crypt_acolyte", definition.beamCells[i], 5, true));
                if (Victory || Failed) break;
                yield return new WaitForSeconds(0.4f);
            }
        }
        // Mô tả: Boss còn được triệu hồi không (số thuộc hạ đang có + đang chờ < giới hạn).
        /// <summary>True while the boss fight can take more summoned minions.</summary>
        public bool CanSummon()
            => CombatActive && CurrentZone == 5 && actors.Count(a => a != null && a.BossAdd) + PendingSpawns < definition.bossSummonCap;
        // Mô tả: Boss triệu hồi thuộc hạ quanh mình theo danh sách id, không vượt giới hạn.
        /// <summary>Calls minions around the Final Boss, up to the definition's cap.</summary>
        public void SummonMinions(Vector2 around, int count)
        {
            if (!CanSummon()) return;
            int room = definition.bossSummonCap - actors.Count(a => a != null && a.BossAdd) - PendingSpawns;
            count = Mathf.Min(count, room);
            // [TÌM] boss triệu hồi quái các khu trước | [TIM] boss trieu hoi quai cac khu truoc
            // Random regular/elite enemies from the four zones already cleared (fallback: bossSummonIds).
            var ids = SummonPool();
            for (int i = 0; i < count; i++)
            {
                string id = ids[UnityEngine.Random.Range(0, ids.Count)]; summonIndex++;
                if (definition.Enemy(id) == null) continue;
                float angle = (summonIndex * 137f) * Mathf.Deg2Rad;
                PendingSpawns++;
                StartCoroutine(Spawn(id, Cell(around + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 2.5f), 5, true));
            }
        }
        private int summonIndex;
        private List<string> summonPool;
        // Mô tả: Danh sách quái thường/tinh anh xuất hiện ở 4 khu trước (khu 1–4), dùng để boss triệu hồi ngẫu nhiên.
        private List<string> SummonPool()
        {
            if (summonPool != null && summonPool.Count > 0) return summonPool;
            summonPool = new List<string>();
            for (int z = 0; z < definition.zones.Length && z < 4; z++)
            {
                var waves = definition.zones[z].waves;
                if (waves == null) continue;
                foreach (var wave in waves)
                {
                    if (wave == null || wave.enemies == null) continue;
                    foreach (var spawn in wave.enemies)
                    {
                        var data = spawn != null ? definition.Enemy(spawn.enemyId) : null;
                        if (data != null && data.prefab != null && data.tier <= CryptEnemyTier.Elite && !summonPool.Contains(data.id))
                            summonPool.Add(data.id);
                    }
                }
            }
            if (summonPool.Count == 0)
                summonPool.AddRange(definition.bossSummonIds != null && definition.bossSummonIds.Length > 0 ? definition.bossSummonIds : new[] { "crypt_acolyte" });
            return summonPool;
        }
        // Mô tả: Vị trí đài điện thờ tiếp theo để bắn tia hư không (xoay vòng).
        public Vector2 NextBeamOrigin() => World(definition.beamCells[beamIndex++ % definition.beamCells.Length]);
        // Mô tả: Đặt hồi chiêu tia điện thờ 8 giây.
        public void BeamUsed() { beamReadyAt = Time.time + 8f; }
        // Mô tả: Xin lượt dùng chiêu lớn: mỗi lúc chỉ một quái được dùng, cách nhau ít nhất 2 giây.
        public bool TrySpecial(CryptEnemyCombat enemy)
        {
            if (specialOwner != null || Time.time < largeReadyAt || AttacksBlocked) return false;
            specialOwner = enemy; return true;
        }
        // Mô tả: Trả lượt chiêu lớn và đặt thời gian nghỉ 2 giây.
        public void ReleaseSpecial(CryptEnemyCombat enemy)
        { if (specialOwner == enemy) { specialOwner = null; largeReadyAt = Time.time + 2f; } }
        // [TÌM] giới hạn số quái tấn công cùng lúc
        // [TIM] gioi han so quai tan cong cung luc
        // [BC-AI] Điều phối đám đông: tối đa 2 quái cận chiến được tấn công cùng lúc để người chơi không bị vây đánh.
        // Mô tả: Xin lượt đánh cận chiến: tối đa 2 quái cùng đánh người chơi một lúc (tránh bị vây đánh dồn).
        public bool TryMelee(CryptEnemyCombat enemy) { if (melee.Count >= 2) return false; return melee.Add(enemy); }
        // Mô tả: Trả lượt đánh cận chiến.
        public void ReleaseMelee(CryptEnemyCombat enemy) => melee.Remove(enemy);
        // Mô tả: Cấm quái ra đòn trong số giây cho trước.
        public void BlockAttacks(float seconds) => attacksBlockedUntil = Mathf.Max(attacksBlockedUntil, Time.time + seconds);

        // Mô tả: Tạo vùng báo trước (telegraph) hình cung/vòng/đường thẳng.
        public CryptTelegraph Tell(Vector2 point, Vector2 heading, CryptThreatShape shape, float radius, float angle, float width, Color tint)
            => CryptTelegraph.Create(Effects, point, heading, shape, radius, angle, width, tint);
        // [TÌM] quái màn 1 bắn đạn
        // [TIM] quai man 1 ban dan
        // Mô tả: Quái màn 1 bắn đạn năng lượng về phía người chơi (tối đa 8 viên cùng lúc).
        public void Fire(Vector2 point, Vector2 heading, int damage, Color tint)
        {
            if (bolts.Count >= 8 || !CombatActive) return;
            var go = Mark("Enemy bolt", point, tint, 0.22f, Effects);
            var bolt = go.AddComponent<CryptBolt>(); bolt.Run = this; bolt.Direction = heading; bolt.Damage = damage; bolts.Add(bolt);
            go.AddComponent<CryptReadability>().Radius = 0.8f;
        }
        // Mô tả: Bỏ đạn khỏi danh sách khi nó biến mất.
        public void RemoveBolt(CryptBolt bolt) => bolts.Remove(bolt);
        // Mô tả: Biến vùng báo trước thành vũng độc (tối đa 2 vũng cùng lúc).
        public void CreatePoison(CryptTelegraph mark, CryptEnemyCombat owner)
        {
            pools.RemoveAll(p => p == null);
            if (pools.Count >= 2) { Destroy(mark.gameObject); return; }
            var pool = mark.gameObject.AddComponent<CryptPoisonPool>(); pool.Run = this; pool.Owner = owner; pools.Add(pool);
        }
        // Mô tả: Gây sát thương độc cho người chơi, tối đa 1 lần mỗi giây.
        public void PoisonDamage(int amount = 6)
        {
            if (Time.time < lastPoisonHit + 1f) return;
            lastPoisonHit = Time.time; PlayerHealth.TakePoisonDamage(amount);
        }
        // Mô tả: Tìm điểm đặt vũng độc gần người chơi nhưng vẫn còn đường thoát 2 phía và cách vũng khác ≥ 3;
        //   không tìm được trả NaN.
        public Vector2 SafePoisonPoint(Vector2 desired, int zone)
        {
            pools.RemoveAll(p => p == null); if (pools.Count >= 2) return new Vector2(float.NaN, 0f);
            // Place only where two opposite escape points are walkable and outside existing pools.
            foreach (Vector2 offset in new[] { Vector2.zero, Vector2.left, Vector2.right, Vector2.up, Vector2.down })
            {
                Vector2 p = desired + offset;
                if (!Walkable(p, 0.25f, zone) || pools.Any(x => Vector2.Distance(x.transform.position, p) < 3f)) continue;
                for (int i = 0; i < 4; i++)
                {
                    Vector2 escape = new Vector2(Mathf.Cos(i * Mathf.PI / 4f), Mathf.Sin(i * Mathf.PI / 4f)) * 2.2f;
                    if (Walkable(p + escape, 0.4f, zone) && Walkable(p - escape, 0.4f, zone)
                        && HasSight(p, p + escape) && HasSight(p, p - escape)) return p;
                }
            }
            return new Vector2(float.NaN, 0f);
        }

        // Mô tả: Ánh sáng màn 1: khi giao tranh ở khu 2 hoặc boss giai đoạn 2, vùng sáng quanh người chơi giảm 0.08/giây
        //   (tối thiểu 3.8 nếu có Lõi Lửa Xanh, 3.4 nếu không). Đứng gần đài lửa hành lang 0.5s thì sáng lại 4.5.
        private void UpdateLight()
        {
            if (darkness == null) return;
            if (CombatActive && actors.Count > 0 && (CurrentZone == 2 || (CurrentZone == 5 && BossPhaseTwo)))
                darkness.SetPlayerRadius(Mathf.Max(HasCore ? 3.8f : 3.4f, darkness.PlayerRadius - 0.08f * Time.deltaTime));
            if (CurrentZone == 2 && Vector2.Distance(Player.position, World(new Vector2Int(17, -14))) <= 2.5f)
            { brazierTime += Time.deltaTime; if (brazierTime >= 0.5f) darkness.SetPlayerRadius(4.5f); }
            else brazierTime = 0f;
        }
        // [TÌM] hồi ánh sáng màn 1 | nhặt hạt sáng
        // [TIM] hoi anh sang man 1 | nhat hat sang
        // Mô tả: Nhặt Hạt Sáng: tăng vùng sáng thêm 1 (tối đa 4.5).
        public void RechargeLight() { if (darkness != null) darkness.SetPlayerRadius(Mathf.Min(4.5f, darkness.PlayerRadius + 1f)); }
        // Mô tả: Dùng đài nghỉ (mỗi đài một lần, ngoài trận): hồi 25%/40% máu và 30%/40% mana.
        public bool UseRest(int index)
        {
            if (index < 0 || index > 1 || rests[index] || InEncounter || Failed || Victory || !seals[index == 0 ? 1 : 3]) return false;
            // A share of the maximum, so rests keep pace with enemy damage that scales by level
            // (level 1: 25/40 HP and 15/20 mana, as before).
            int health = Mathf.CeilToInt(Stats.MaxHealth * (index == 0 ? 0.25f : 0.40f));
            int mana = Mathf.CeilToInt(Stats.MaxMana * (index == 0 ? 0.30f : 0.40f));
            rests[index] = true; Stats.RestoreHealth(health); Stats.RestoreMana(mana);
            Notify("Đài nghỉ hồi phục " + health + " máu và " + mana + " mana."); return true;
        }
        // Mô tả: Mở rương cổ (sau khi có Ấn thứ 3): nhận 20 vàng và 2 bình mana.
        public bool OpenChest()
        {
            if (chestOpened || !seals[2] || InEncounter || Failed) return false;
            if (!Inventory.AddGold(20)) DropGold(World(definition.chestCell), 20);
            chestOpened = true;
            CreatePickup("2 Bình mana", World(definition.chestCell) + Vector2.down, CryptPickupKind.Item, "I130", -1, 2);
            Notify("Rương cổ: 20 vàng và hai bình mana."); return true;
        }
        // Mô tả: Hiện thông báo giữa màn hình trong số giây cho trước.
        public void Notify(string value, float seconds = 4f) { Message = value; MessageUntil = Time.time + seconds; }
        // [TÌM] hướng dẫn màn 1
        // [TIM] huong dan man 1
        // [BC-GUIDE] Gợi ý ngắn trong Hầm mộ (mỗi gợi ý chỉ hiện 1 lần, nhớ bằng PlayerPrefs).
        // Mô tả: Hiện gợi ý hướng dẫn một lần duy nhất (lưu cờ trong PlayerPrefs).
        public void Tutorial(string id, string value)
        {
            string key = "Crypt.Tutorial." + id; if (PlayerPrefs.GetInt(key, 0) != 0) return;
            if (MessageUntil > Time.time && !string.IsNullOrEmpty(Message)) return;
            PlayerPrefs.SetInt(key, 1); Notify(value, 5f);
        }
        // Mô tả: Gợi ý theo tình huống: di chuyển ở khu 1, dùng bình máu khi mất máu, dùng kỹ năng khi sẵn sàng.
        private void UpdateTutorials()
        {
            if (MessageUntil > Time.time) return;
            if (CurrentZone == 1) Tutorial("move", "Di chuyển: WASD / phím mũi tên. Đánh thường: chuột trái.");
            if (PlayerHealth.CurrentHealth < PlayerHealth.MaxHealth && Inventory.CountOf("I127") > 0)
                Tutorial("potion", "Dùng bình HP từ thanh vật phẩm nhanh để hồi phục.");
            var caster = Player.GetComponent<DungeonMerchant.Player.PlayerSkillCaster>();
            if (caster != null)
                for (int slot = 0; slot < SpellCatalog.SkillBarSlotCount; slot++)
                    if (caster.CanPrepareSkill(slot, out _, out _))
                    { Tutorial("skill", "Kỹ năng đã sẵn sàng. Dùng phím tương ứng trên thanh kỹ năng để thi triển."); break; }
        }
        // Mô tả: Phát âm thanh của màn (CryptSound).
        public void Cue(string id, bool strong) { if (sound != null) sound.Cue(id, strong); }

        private float nextSaveAt;
        // [TÌM] thắng màn 1
        // [TIM] thang man 1
        // [BC-LEVEL] Điều kiện THẮNG: hạ boss -> lưu tiến trình, mở khóa màn tiếp theo, hiện bảng kết quả.
        // Mô tả: Thắng màn 1: dừng mọi thứ, ẩn quái, mở lại cổng, báo đã đánh bại Lãnh Chúa Vực Thẳm,
        //   làm sáng hầm, lưu chiến thắng, tạo cổng về trang chủ và hiện bảng kết quả.
        private void Win()
        {
            if (Victory || Failed) return;
            Victory = true; InEncounter = false; StopAllCoroutines(); PendingSpawns = 0; ClearEffects();
            spawnReservations.Clear();
            pendingGuards.Clear();
            foreach (var actor in actors.Concat(residentGuards).Distinct().ToArray()) if (actor != null) actor.gameObject.SetActive(false);
            actors.Clear(); residentGuards.Clear(); melee.Clear(); specialOwner = null;
            UpdateGates(); // the boss arena closed for the fight; reopen it so "Quay lại map" lets the player explore
            Objective = "Đã đánh bại Lãnh Chúa Vực Thẳm. Nhặt đồ rồi tới cổng dịch chuyển để về trang chủ.";
            Notify("Đã đánh bại Lãnh Chúa Vực Thẳm!", 7f); Cue("victory", true);
            if (darkness != null) StartCoroutine(FadeDarkness(0.15f));
            SaveVictory();
            CreatePickup("Cổng về trang chủ", World(definition.ritualCell), CryptPickupKind.Exit, null, -1);
            StartCoroutine(ShowResult(true, 2.5f));
        }
        // Mô tả: Cộng dồn EXP nhận được trong lượt chơi để hiện ở bảng kết quả.
        private void CountExperience(int amount) { if (!Victory && !Failed) experienceEarned += Mathf.Max(0, amount); }
        // Mô tả: Chuỗi tổng kết lượt chơi: số Ấn, số kẻ địch hạ gục, EXP, vàng nhận được và thời gian.
        /// <summary>Summary shown on the victory and defeat panels.</summary>
        public string RunSummary()
        {
            int gold = Inventory != null ? Mathf.Max(0, Inventory.Gold - startGold) : 0;
            int seconds = Mathf.FloorToInt(Time.time - startedAt);
            var text = new System.Text.StringBuilder();
            text.Append("Ấn đã thu: ").Append(seals.Count(s => s)).Append("/4\n");
            text.Append("Kẻ địch hạ gục: ").Append(kills).Append('\n');
            text.Append("EXP nhận được: +").Append(experienceEarned).Append('\n');
            text.Append("Vàng nhận được: +").Append(gold).Append('\n');
            text.Append("Thời gian: ").Append(seconds / 60).Append(':').Append((seconds % 60).ToString("00"));
            return text.ToString();
        }
        // Mô tả: Sau độ trễ, hiện bảng chiến thắng hoặc thua (DungeonOverlayUI) kèm tổng kết.
        private IEnumerator ShowResult(bool victory, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            var overlay = DungeonOverlayUI.Instance;
            if (overlay == null) yield break;
            if (victory)
                overlay.ShowVictory("Đã đánh bại Lãnh Chúa Vực Thẳm! Hầm mộ đã được khai thông.",
                    RunSummary() + (clearSaved ? "" : "\n<color=#F28C7C>Chưa lưu được chiến thắng — đang thử lại.</color>"), true);
            else overlay.ShowGameOver("Bạn đã gục ngã trong hầm mộ.\n\n" + RunSummary());
        }
        // Mô tả: Lưu chiến thắng: báo nhiệm vụ dungeon:clear:any / dungeon:clear:crypt và ghi save (SaveCryptVictory).
        private void SaveVictory()
        {
            if (clearSaved) return;
            var quests = Player.GetComponent<PlayerQuestLog>();
            if (quests != null && !victoryQuestSent)
            { victoryQuestSent = true; quests.NotifyEvent("dungeon:clear:any"); quests.NotifyEvent("dungeon:clear:crypt"); }
            var save = Player.GetComponent<PlayerSaveAgent>();
            clearSaved = save != null && save.SaveCryptVictory();
            if (!clearSaved) Notify("Chưa lưu được chiến thắng. Hệ thống sẽ thử lại; hãy giữ màn đang mở.");
        }
        // Mô tả: Chuyển dần độ tối của hầm tới giá trị mới trong số giây cho trước.
        private IEnumerator FadeDarkness(float target, float seconds = 1.5f)
        {
            float from = darkness.Darkness, t = 0f;
            while (t < seconds) { t += Time.deltaTime; darkness.SetDarkness(Mathf.Lerp(from, target, t / seconds)); yield return null; }
        }
        // [TÌM] thua màn 1 | người chơi chết màn 1
        // [TIM] thua man 1 | nguoi choi chet man 1
        // [BC-LEVEL] Điều kiện THUA: hết máu -> bảng thua (Chơi lại / Về trang chủ).
        // Mô tả: Người chơi chết ở màn 1: đánh dấu thua, dừng sinh quái, đứng yên quái và hiện bảng thua.
        private void PlayerDied()
        {
            if (Victory || Failed) return;
            Failed = true; InEncounter = false; StopAllCoroutines(); PendingSpawns = 0; ClearEffects();
            spawnReservations.Clear();
            pendingGuards.Clear();
            foreach (var actor in actors.Concat(residentGuards).Distinct()) if (actor != null) actor.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            Objective = "Bạn đã gục ngã. Tiến độ hầm mộ sẽ bắt đầu lại.";
            StartCoroutine(ShowResult(false, 1.2f));
        }
        // Mô tả: Chuẩn bị rời màn: đảm bảo đã lưu chiến thắng, hồi đầy máu/mana/thể lực và lưu game.
        public bool PrepareDeparture()
        {
            if (Victory && !clearSaved) { SaveVictory(); if (!clearSaved) return false; }
            Stats.RestoreHealth(Stats.MaxHealth); Stats.RestoreMana(Stats.MaxMana); Stats.RestoreFullStamina();
            return PlayerSaveAgent.SaveBeforeTransition();
        }
        // Mô tả: Chơi lại màn 1: lưu rồi nạp lại scene.
        public void Retry()
        {
            if (!PrepareDeparture()) return;
            Time.timeScale = 1f; DungeonMerchant.Core.SceneLoader.Load(gameObject.scene.path);
        }
        // [TÌM] về sảnh từ màn 1
        // [TIM] ve sanh tu man 1
        // [BC-SCENE] Kết thúc màn Hầm mộ -> lưu rồi quay về scene Sảnh (Gameplay).
        // Mô tả: Về sảnh/trang chủ: lưu rồi chuyển về scene xuất phát (WorldMapProgress.ReturnToVillage).
        public void ReturnToHub()
        {
            if (!PrepareDeparture()) return;
            float previous = Time.timeScale; Time.timeScale = 1f;
            if (!WorldMapProgress.ReturnToVillage()) { Time.timeScale = previous; Notify("Không thể về trang chủ. Kiểm tra scene xuất phát."); }
        }
        // Mô tả: Xóa toàn bộ hiệu ứng chiến đấu, đạn và vũng độc.
        private void ClearEffects()
        {
            if (Effects == null) return;
            foreach (Transform child in Effects) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            bolts.Clear(); pools.Clear();
        }
        // Mô tả: Hủy đăng ký sự kiện và xóa singleton.
        private void OnDestroy()
        {
            if (PlayerHealth != null) PlayerHealth.Died -= PlayerDied;
            if (Stats != null) Stats.ExperienceGained -= CountExperience;
            if (Instance == this) Instance = null;
        }

        // Mô tả: Đổi ô tilemap sang tọa độ thế giới (tâm ô).
        public Vector2 World(Vector2Int cell) => ground.GetCellCenterWorld(new Vector3Int(cell.x, cell.y));
        // Mô tả: Đổi tọa độ thế giới sang ô tilemap.
        public Vector2Int Cell(Vector2 point) { var cell = ground.WorldToCell(point); return new Vector2Int(cell.x, cell.y); }
        // Mô tả: Điểm có nằm trong khung hình camera (có chừa lề) không.
        public bool InCamera(Vector2 point, float padding)
        {
            if (view == null) return false;
            Vector3 p = view.WorldToViewportPoint(point);
            return p.z > 0f && p.x >= padding && p.x <= 1f - padding && p.y >= padding && p.y <= 1f - padding;
        }
        // Mô tả: Collider có tính là vật cản rắn không (bỏ trigger, quái, người chơi, bậc cầu thang).
        private bool Solid(Collider2D c) => c != null && !c.isTrigger && c.gameObject.scene == gameObject.scene
            && c.GetComponentInParent<EnemyBrain>() == null && c.GetComponentInParent<PlayerHealth>() == null
            && c.GetComponent<CryptStairSurface>() == null;
        // Mô tả: Collider có chặn tầm nhìn không (vật cản rắn trừ đồ thấp như rương, đài).
        // Low props block walking but not sight, so beams and bolts pass over braziers and altars.
        private bool BlocksSight(Collider2D c) => Solid(c) && c.GetComponent<CryptLowProp>() == null;
        // Mô tả: Có tầm nhìn thẳng giữa hai điểm không (không bị tường chặn).
        public bool HasSight(Vector2 from, Vector2 to)
        {
            Vector2 delta = to - from;
            foreach (var hit in Physics2D.RaycastAll(from, delta.normalized, delta.magnitude)) if (BlocksSight(hit.collider)) return false;
            return true;
        }
        // Mô tả: Khoảng cách tia nhìn đi được theo hướng trước khi chạm vật chặn (tối đa 'maximum').
        public float SightLength(Vector2 origin, Vector2 heading, float maximum)
        {
            float length = maximum;
            foreach (var hit in Physics2D.RaycastAll(origin, heading, maximum)) if (BlocksSight(hit.collider)) length = Mathf.Min(length, hit.distance);
            return length;
        }
        // Mô tả: Giống SightLength nhưng cổng phép không chặn ánh sáng (dùng cho mặt nạ bóng tối).
        public float LightSightLength(Vector2 origin, Vector2 heading, float maximum)
        {
            float length = maximum;
            // Magic arena barriers stop movement and attacks, but their translucent plane casts no shadow.
            foreach (var hit in Physics2D.RaycastAll(origin, heading, maximum))
                if (BlocksSight(hit.collider) && !gates.Contains(hit.collider.gameObject)) length = Mathf.Min(length, hit.distance);
            return length;
        }
        // Mô tả: Điểm có đi được không: có ô sàn thuộc đúng khu và không đè vật cản.
        public bool Walkable(Vector2 point, float radius, int zone)
        {
            var cell = ground.WorldToCell(point);
            if (!ground.HasTile(cell) || !zoneCells.TryGetValue(cell, out int assigned) || assigned != zone) return false;
            foreach (var c in Physics2D.OverlapCircleAll(point, radius)) if (Solid(c)) return false;
            return true;
        }
        // Mô tả: Có bước được từ điểm này theo vector step không (CircleCast không chạm vật cản).
        public bool CanStep(Vector2 from, Vector2 step, float radius, int zone)
        {
            if (!Walkable(from + step, radius, zone)) return false;
            foreach (var hit in Physics2D.CircleCastAll(from, radius, step.normalized, step.magnitude)) if (Solid(hit.collider)) return false;
            return true;
        }
        // Mô tả: Điểm có trống để sinh quái không: không đè vật cản/người chơi, cách quái khác, chỗ đã giữ và vũng độc.
        public bool SpawnClear(Vector2 point, float radius, CryptEnemyCombat ignore = null)
        {
            foreach (var c in Physics2D.OverlapCircleAll(point, radius))
                if (Solid(c) || c.GetComponentInParent<PlayerHealth>() != null) return false;
            return actors.Concat(residentGuards).All(a => a == null || a == ignore || Vector2.Distance(a.transform.position, point) >= radius + a.Definition.radius + 0.6f)
                && spawnReservations.All(s => Vector2.Distance(s.point, point) >= radius+s.radius+0.6f)
                && !pools.Any(p => p != null && Vector2.Distance(point, p.transform.position) < radius + 1.5f);
        }
        // Mô tả: Chọn điểm sinh quái: ưu tiên ô định sẵn, rồi các mốc, rồi ô gần người chơi;
        //   phải cách người chơi ≥ 3, trong camera, người chơi đi tới được và trống.
        public bool TrySpawnPoint(int zone, Vector2Int preferred, float radius, out Vector2 point, CryptEnemyCombat ignore = null)
        {
            var reachable = ReachableCells(Player.position, radius, zone);
            IEnumerable<Vector2Int> candidates = new[] { preferred }.Concat(definition.zones[zone - 1].markers)
                .Concat(definition.zones[zone - 1].floorCells.OrderBy(c => (World(c) - (Vector2)Player.position).sqrMagnitude));
            foreach (var cell in candidates)
            {
                point = World(cell);
                if (Vector2.Distance(Player.position, point) >= 3f && InCamera(point, 0.08f)
                    && reachable.Contains(new Vector3Int(cell.x, cell.y))
                    && Walkable(point, radius, zone) && SpawnClear(point, radius, ignore)) return true;
            }
            point = default; return false;
        }
        // [TÌM] tìm đường quái màn 1 | thuật toán BFS
        // [TIM] tim duong quai man 1 | thuat toan bfs
        // [BC-AI] Tìm đường trong Hầm mộ: BFS (duyệt theo chiều rộng) trên lưới ô Tilemap để biết ô nào đi tới được.
        // Mô tả: BFS loang các ô trong khu mà người chơi đi tới được (dùng để không sinh quái ở chỗ bị kẹt).
        private HashSet<Vector3Int> ReachableCells(Vector2 startPoint, float radius, int zone)
        {
            var reached = new HashSet<Vector3Int>(); var queue = new Queue<Vector3Int>();
            var start = ground.WorldToCell(startPoint); reached.Add(start); queue.Enqueue(start);
            Vector3Int[] steps = { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var step in steps)
                {
                    var next = current + step;
                    Vector2 from = current == start ? startPoint : (Vector2)ground.GetCellCenterWorld(current);
                    Vector2 to = ground.GetCellCenterWorld(next);
                    // A large enemy need not fit exactly where the player stands beside a pillar.
                    // Escape the player's cell using the player's footprint, then require the
                    // enemy's full clearance at every destination and subsequent step.
                    float stepRadius = current == start && playerCollider != null
                        ? Mathf.Min(radius, Mathf.Min(playerCollider.bounds.extents.x, playerCollider.bounds.extents.y)) : radius;
                    if (reached.Contains(next) || !Walkable(to, radius, zone)
                        || !CanStep(from, to - from, stepRadius, zone)) continue;
                    reached.Add(next); queue.Enqueue(next);
                }
            }
            return reached;
        }
        // [BC-AI] Trả về điểm kế tiếp trên đường đi tới mục tiêu (quái đi vòng qua tường thay vì đâm vào).
        // Mô tả: Tìm đường cho quái: thấy thẳng mục tiêu thì đi thẳng; không thì BFS trên lưới ô (tối đa 800 ô)
        //   tới ô gần mục tiêu nhất và trả về ô kế tiếp trên đường đi.
        public Vector2 NextWaypoint(Vector2 from, Vector2 target, float radius, int zone)
        {
            Vector2 delta = target - from;
            if (CanStep(from, Vector2.ClampMagnitude(delta, 0.5f), radius, zone) && HasSight(from, target)) return target;
            var start = ground.WorldToCell(from); var goal = ground.WorldToCell(target);
            var queue = new Queue<Vector3Int>(); var parents = new Dictionary<Vector3Int, Vector3Int>();
            queue.Enqueue(start); parents[start] = start; Vector3Int best = start;
            float bestDistance = ((Vector2)ground.GetCellCenterWorld(start) - target).sqrMagnitude;
            Vector3Int[] steps = { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };
            while (queue.Count > 0 && parents.Count < 800)
            {
                var current = queue.Dequeue();
                float distance = ((Vector2)ground.GetCellCenterWorld(current) - target).sqrMagnitude;
                if (distance < bestDistance) { best = current; bestDistance = distance; }
                if (current == goal) { best = current; break; }
                foreach (var step in steps)
                {
                    var next = current + step;
                    if (parents.ContainsKey(next)) continue;
                    Vector2 p = ground.GetCellCenterWorld(next);
                    if (!Walkable(p, radius, zone) || !CanStep(ground.GetCellCenterWorld(current), p - (Vector2)ground.GetCellCenterWorld(current), radius, zone)) continue;
                    parents[next] = current; queue.Enqueue(next);
                }
            }
            if (best == start) return from;
            while (parents[best] != start) best = parents[best];
            return ground.GetCellCenterWorld(best);
        }

        // Mô tả: Tạo các cổng phép (BoxCollider2D) giữa các khu theo dữ liệu màn.
        //   Ô màu cũ được ẩn; hình ảnh do CryptGateBarrier vẽ (kết giới tím có hoạt ảnh đóng/mở).
        private void BuildGates()
        {
            foreach (var gate in definition.gates)
            {
                var go = Mark(gate.id, gate.center, new Color(0.65f, 0.2f, 0.9f, 0.8f), 1f, stageRoot.transform);
                go.transform.localScale = new Vector3(gate.size.x, gate.size.y, 1f);
                go.AddComponent<BoxCollider2D>(); gates.Add(go);
                go.GetComponent<SpriteRenderer>().enabled = false;
                CryptGateBarrier.Create(go, gate.center, gate.size, stageRoot.transform);
            }
            UpdateGates();
        }
        // Mô tả: Cổng có đóng không: khu cần mở chưa lấy Ấn, hoặc cổng giáp khu đang giao tranh.
        private bool GateClosed(CryptGateDefinition gate, int active)
            => (gate.opensAfterZone > 0 && !seals[gate.opensAfterZone - 1]) || (active > 0 && (gate.sideA == active || gate.sideB == active));
        // Mô tả: Đóng cổng lúc này có kẹt người chơi bên trong cổng không.
        private bool GatesWouldOverlap(int zone)
        {
            if (playerCollider == null) return true;
            foreach (var gate in definition.gates)
                if (GateClosed(gate, zone) && new Bounds(gate.center, gate.size).Intersects(playerCollider.bounds)) return true;
            return false;
        }
        // Mô tả: Bật/tắt các cổng theo trạng thái khu và Ấn, đồng bộ vật lý.
        private void UpdateGates()
        {
            for (int i = 0; i < gates.Count; i++) gates[i].SetActive(GateClosed(definition.gates[i], InEncounter ? CurrentZone : 0));
            Physics2D.SyncTransforms();
        }
        // Mô tả: Tạo đạo cụ của màn: 3 đài thử thách khu 4, đài tia điện thờ, 2 đài nghỉ, rương cổ, đài lửa hành lang, cột chắn khu boss.
        private void BuildProps()
        {
            for(int i=0;i<3;i++)
            {
                var flame=Mark("Đài thử thách "+(i+1),World(definition.zones[3].triggerCell)+Vector2.up*1.5f+Vector2.right*(i-1)*1.2f,
                    Color.gray,.4f,stageRoot.transform);
                ApplySprite(flame,definition.brazierSprite,.85f);
                sanctumFlames.Add(flame.GetComponent<SpriteRenderer>());
                flame.AddComponent<CryptReadability>().Radius=.7f;
                CryptLowProp.AddFootprint(flame,.55f,.35f);
            }
            foreach(var cell in definition.beamCells)
            {
                var tower=Mark("Đài tia điện thờ",World(cell),Color.cyan,.5f,stageRoot.transform);
                ApplySprite(tower,definition.brazierSprite,1.2f);
                tower.AddComponent<CryptReadability>().Radius=1.5f;
                CryptLowProp.AddFootprint(tower,.8f,.45f);
            }
            for (int i = 0; i < 2; i++)
            {
                var rest = CreatePickup("Đài nghỉ", World(definition.restCells[i]), CryptPickupKind.Rest, null, i); rest.AutoPickup = false;
                CryptLowProp.AddFootprint(rest.gameObject, .8f, .45f);
            }
            var chest = CreatePickup("Rương cổ", World(definition.chestCell), CryptPickupKind.Chest, null, -1); chest.AutoPickup = false;
            CryptLowProp.AddFootprint(chest.gameObject, .9f, .5f);
            var brazier = Mark("Đài lửa hành lang", World(new Vector2Int(17, -14)), Color.cyan, 0.45f, stageRoot.transform);
            ApplySprite(brazier, definition.brazierSprite, 1.2f);
            brazier.AddComponent<CryptReadability>().Radius = 3f;
            CryptLowProp.AddFootprint(brazier, .8f, .45f);
            foreach (var cell in definition.bossPillarCells)
            {
                var p = Mark("Cột chắn", World(cell), new Color(0.35f, 0.3f, 0.45f), 1f, stageRoot.transform);
                ApplySprite(p, definition.pillarSprite, 2.8f);
                p.AddComponent<CircleCollider2D>().radius = 0.5f / p.transform.localScale.x;
                p.AddComponent<CryptDepthSorting>();
            }
        }
        // Mô tả: Đổi màu 3 đài thử thách khu 4 theo đợt: xanh lá đã xong, tím đang đánh, xám chưa tới.
        private void UpdateSanctumFlames()
        {
            for(int i=0;i<sanctumFlames.Count;i++)
            {
                bool done=cleared[3] || CurrentZone>4 || (CurrentZone==4 && i<CurrentWave);
                bool active=CurrentZone==4 && InEncounter && i==CurrentWave;
                sanctumFlames[i].color=done ? new Color(.3f,1f,.6f) : active ? new Color(.85f,.35f,1f) : new Color(.25f,.25f,.35f);
            }
        }
        // Mô tả: Tạo vật nhặt trên sàn (Ấn, Hạt Sáng, vật phẩm, vàng, đài nghỉ, rương, cổng thoát) với sprite và vùng sáng phù hợp.
        private CryptPickup CreatePickup(string label, Vector2 position, CryptPickupKind kind, string item, int index, int amount = 1)
        {
            Color color = kind == CryptPickupKind.Seal ? Color.yellow : kind == CryptPickupKind.Light ? Color.cyan : new Color(0.3f, 0.8f, 1f);
            var go = Mark(label, position, color, kind == CryptPickupKind.Exit ? 1.4f : 0.5f, stageRoot.transform);
            if (kind == CryptPickupKind.Rest) ApplySprite(go, definition.brazierSprite, 1.2f);
            if (kind == CryptPickupKind.Chest) ApplySprite(go, definition.chestSprite, 1.2f);
            if (kind == CryptPickupKind.Seal)
            {
                go.GetComponent<SpriteRenderer>().sprite = CryptMarkerArt.Get(false);
                ApplySprite(go, definition.SealIcon(index), 0.9f); // seal icon (Cổng / Bóng / Nguyền / Điện) when assigned
            }
            // [TÌM] hình Hạt Sáng rơi khi đánh boss | [TIM] hinh hat sang roi khi danh boss
            if (kind == CryptPickupKind.Light && definition.lightShardSprite != null)
                DungeonMerchant.World.GroundLootVisual.Apply(go, definition.lightShardSprite, new Color(0.45f, 0.9f, 1f), 1);
            if (kind == CryptPickupKind.Exit) go.GetComponent<SpriteRenderer>().sprite = CryptMarkerArt.Get(true);
            if ((kind == CryptPickupKind.Item || kind == CryptPickupKind.Gold)
                && Inventory.Database.TryGet(item, out var itemData) && itemData.Icon != null)
                DungeonMerchant.World.GroundLootVisual.Apply(go, itemData, amount);
            go.AddComponent<CryptReadability>().Radius = kind == CryptPickupKind.Exit ? 3f : 1.5f;
            var pickup = go.AddComponent<CryptPickup>(); pickup.Initialize(this, kind, item, index); pickup.SetAmount(amount); return pickup;
        }
        // Mô tả: Rơi vàng xuống sàn khi túi không nhận được.
        public void DropGold(Vector2 position, int amount)
        {
            if (amount <= 0) return;
            CreatePickup(amount + " vàng", position, CryptPickupKind.Gold, PlayerInventory.GoldItemId, -1, amount);
            Notify("Vàng đang chờ trên sàn.", 2f);
        }
        private static Sprite markerSprite;
        // Mô tả: Gán sprite cho đạo cụ và co giãn theo kích thước mong muốn.
        private static void ApplySprite(GameObject go, Sprite sprite, float size)
        {
            if (sprite == null) return;
            var renderer = go.GetComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.color = Color.white;
            go.transform.localScale = Vector3.one * (size / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
        }
        // Mô tả: Tạo GameObject có SpriteRenderer ô vuông trắng (màu, kích thước cho trước) dùng làm dấu/đạo cụ/đạn.
        public static GameObject Mark(string name, Vector2 point, Color color, float size, Transform parent)
        {
            if (markerSprite == null)
            {
                var texture = new Texture2D(8, 8) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
                var pixels = Enumerable.Repeat(Color.white, 64).ToArray(); texture.SetPixels(pixels); texture.Apply();
                markerSprite = Sprite.Create(texture, new Rect(0, 0, 8, 8), Vector2.one * 0.5f, 8f);
            }
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = point; go.transform.localScale = Vector3.one * size;
            var sprite = go.AddComponent<SpriteRenderer>(); sprite.sprite = markerSprite; sprite.color = color; sprite.sortingOrder = 20000;
            return go;
        }
    }
}
