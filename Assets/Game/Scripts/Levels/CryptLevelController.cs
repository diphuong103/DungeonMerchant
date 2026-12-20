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
    [DefaultExecutionOrder(100)]
    public sealed class CryptLevelController : MonoBehaviour
    {
        [SerializeField] private CryptLevelDefinition definition;
        [SerializeField] private Tilemap ground;
        public static CryptLevelController Instance { get; private set; }
        public CryptLevelDefinition Definition => definition;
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
        public int AliveCount => actors.Count;
        public bool CombatActive => InEncounter && !Victory && !Failed && !ritual;
        public bool AttacksBlocked => Time.time < attacksBlockedUntil || ritual || specialOwner != null;
        public bool BeamReady => Time.time >= beamReadyAt;
        public string Objective { get; private set; }
        public string Prompt { get; private set; }
        public string Message { get; private set; }
        public float MessageUntil { get; private set; }
        public IReadOnlyList<bool> Seals => seals;
        public IReadOnlyList<CryptEnemyCombat> Actors => actors;
        public IReadOnlyList<CryptEnemyCombat> ResidentGuards => residentGuards;
        public int PendingGuardPlacements => pendingGuards.Count;
        public Vector2 RitualPosition => World(definition.ritualCell);
        public bool RitualReady => !InEncounter && !Failed && !Victory && !ritual && !SealsOffered && seals.All(s => s);
        public const float RitualInteractionRadius = 3.5f;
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

        private void Awake() { Instance = this; }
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

        private bool CanInteract() => !HubMenuHotkeys.WorldInputBlocked && DungeonMerchant.Core.GameplayInput.InteractionPressed;
        public bool TryBeginRitual()
        {
            if (ritual || InEncounter || Failed || Victory || !seals.All(s => s) || GatesWouldOverlap(5)
                || Player == null || HubMenuHotkeys.WorldInputBlocked || Time.timeScale <= 0f
                || Vector2.Distance(Player.position, RitualPosition) > RitualInteractionRadius) return false;
            StartCoroutine(Ritual()); return true;
        }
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
        public bool TryEngageGuard(CryptEnemyCombat guard)
        {
            if (guard == null || !guard.IsResidentGuard || Victory || Failed || ritual || !IsPlayerInsideZone(guard.Zone)) return false;
            if (!InEncounter && !TryStartZone(guard.Zone)) return false;
            return InEncounter && CurrentZone == guard.Zone;
        }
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
        private void PrepareFirstWaveGuards()
        {
            for (int zone = 1; zone <= 4; zone++)
                foreach (var spawn in definition.zones[zone - 1].waves[0].enemies)
                    pendingGuards.Add(new PendingGuard { zone = zone, spawn = spawn });
            PlacePendingGuards();
        }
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
        private void BeginWave(int wave)
        {
            if (waveRunning || Failed || Victory || wave <= CurrentWave || actors.Count != 0 || PendingSpawns != 0) return;
            CurrentWave = wave; waveRunning = true;
            StartCoroutine(SpawnWave(definition.zones[CurrentZone - 1].waves[wave]));
        }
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
        private IEnumerator Spawn(string id, Vector2Int preferred, int zone, bool add)
        {
            var data = definition.Enemy(id);
            if (data == null || data.prefab == null) { Debug.LogError("Missing crypt enemy prefab: " + id); yield break; }
            float waitSince = Time.time;
            while (!Failed && !Victory)
            {
                if (actors.Count + spawnReservations.Count < 3 && TrySpawnPoint(zone, preferred, data.radius, out Vector2 point))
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
        private static float SpawnWarning(CryptEnemyDefinition data, bool add)
            => data == null ? 0f : add || data.tier >= CryptEnemyTier.MiniBoss ? 1f : data.tier == CryptEnemyTier.Elite ? 0.8f : 0.6f;
        public void EnemyDied(CryptEnemyCombat enemy)
        {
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
                CreatePickup(zone.rewardItem == "I127" ? "Bình HP" : "Bình mana", World(zone.sealCell) + Vector2.right * 1.2f,
                    CryptPickupKind.Item, zone.rewardItem, -1);
                Objective = "Nhận " + zone.sealName + " tại bệ sáng.";
                Cue("seal", false); return;
            }
            Notify("Đợt " + (CurrentWave + 1) + " hoàn tất. Chuẩn bị đợt tiếp theo.", zone.waves[next].delay);
            BeginWave(next);
        }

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
        public void BeginPhaseTwo()
        {
            BossPhaseTwo = true; ClearEffects(); BlockAttacks(1.5f);
            Notify("Ngọn lửa của các ngươi sẽ tắt cùng ngai vàng!", 4f);
            if (darkness != null) { darkness.SetDarkness(0.8f); darkness.SetPlayerRadius(4.5f); }
        }
        public void BeginBossAdds()
        {
            if (addsTriggered || Failed || Victory) return;
            addsTriggered = true; StartCoroutine(SpawnAdds());
        }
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
        public Vector2 NextBeamOrigin() => World(definition.beamCells[beamIndex++ % definition.beamCells.Length]);
        public void BeamUsed() { beamReadyAt = Time.time + 8f; }
        public bool TrySpecial(CryptEnemyCombat enemy)
        {
            if (specialOwner != null || Time.time < largeReadyAt || AttacksBlocked) return false;
            specialOwner = enemy; return true;
        }
        public void ReleaseSpecial(CryptEnemyCombat enemy)
        { if (specialOwner == enemy) { specialOwner = null; largeReadyAt = Time.time + 2f; } }
        public bool TryMelee(CryptEnemyCombat enemy) { if (melee.Count >= 2) return false; return melee.Add(enemy); }
        public void ReleaseMelee(CryptEnemyCombat enemy) => melee.Remove(enemy);
        public void BlockAttacks(float seconds) => attacksBlockedUntil = Mathf.Max(attacksBlockedUntil, Time.time + seconds);

        public CryptTelegraph Tell(Vector2 point, Vector2 heading, CryptThreatShape shape, float radius, float angle, float width, Color tint)
            => CryptTelegraph.Create(Effects, point, heading, shape, radius, angle, width, tint);
        public void Fire(Vector2 point, Vector2 heading, int damage, Color tint)
        {
            if (bolts.Count >= 8 || !CombatActive) return;
            var go = Mark("Enemy bolt", point, tint, 0.22f, Effects);
            var bolt = go.AddComponent<CryptBolt>(); bolt.Run = this; bolt.Direction = heading; bolt.Damage = damage; bolts.Add(bolt);
            go.AddComponent<CryptReadability>().Radius = 0.8f;
        }
        public void RemoveBolt(CryptBolt bolt) => bolts.Remove(bolt);
        public void CreatePoison(CryptTelegraph mark, CryptEnemyCombat owner)
        {
            pools.RemoveAll(p => p == null);
            if (pools.Count >= 2) { Destroy(mark.gameObject); return; }
            var pool = mark.gameObject.AddComponent<CryptPoisonPool>(); pool.Run = this; pool.Owner = owner; pools.Add(pool);
        }
        public void PoisonDamage()
        {
            if (Time.time < lastPoisonHit + 1f) return;
            lastPoisonHit = Time.time; PlayerHealth.TakeDamage(6, Vector2.zero);
        }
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

        private void UpdateLight()
        {
            if (darkness == null) return;
            if (CombatActive && actors.Count > 0 && (CurrentZone == 2 || (CurrentZone == 5 && BossPhaseTwo)))
                darkness.SetPlayerRadius(Mathf.Max(HasCore ? 3.8f : 3.4f, darkness.PlayerRadius - 0.08f * Time.deltaTime));
            if (CurrentZone == 2 && Vector2.Distance(Player.position, World(new Vector2Int(17, -14))) <= 2.5f)
            { brazierTime += Time.deltaTime; if (brazierTime >= 0.5f) darkness.SetPlayerRadius(4.5f); }
            else brazierTime = 0f;
        }
        public void RechargeLight() { if (darkness != null) darkness.SetPlayerRadius(Mathf.Min(4.5f, darkness.PlayerRadius + 1f)); }
        public bool UseRest(int index)
        {
            if (index < 0 || index > 1 || rests[index] || InEncounter || Failed || Victory || !seals[index == 0 ? 1 : 3]) return false;
            rests[index] = true; Stats.RestoreHealth(index == 0 ? 25 : 40); Stats.RestoreMana(index == 0 ? 15 : 20);
            Notify("Đài nghỉ đã hồi phục sinh lực và mana."); return true;
        }
        public bool OpenChest()
        {
            if (chestOpened || !seals[2] || InEncounter || Failed) return false;
            if (!Inventory.AddGold(20)) DropGold(World(definition.chestCell), 20);
            chestOpened = true;
            CreatePickup("Bình mana", World(definition.chestCell) + Vector2.down, CryptPickupKind.Item, "I130", -1);
            Notify("Rương cổ: 20 vàng và một bình mana."); return true;
        }
        public void Notify(string value, float seconds = 4f) { Message = value; MessageUntil = Time.time + seconds; }
        public void Tutorial(string id, string value)
        {
            string key = "Crypt.Tutorial." + id; if (PlayerPrefs.GetInt(key, 0) != 0) return;
            if (MessageUntil > Time.time && !string.IsNullOrEmpty(Message)) return;
            PlayerPrefs.SetInt(key, 1); Notify(value, 5f);
        }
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
        public void Cue(string id, bool strong) { if (sound != null) sound.Cue(id, strong); }

        private float nextSaveAt;
        private void Win()
        {
            if (Victory || Failed) return;
            Victory = true; InEncounter = false; StopAllCoroutines(); PendingSpawns = 0; ClearEffects();
            spawnReservations.Clear();
            pendingGuards.Clear();
            foreach (var actor in actors.Concat(residentGuards).Distinct().ToArray()) if (actor != null) actor.gameObject.SetActive(false);
            actors.Clear(); residentGuards.Clear(); melee.Clear(); specialOwner = null;
            Objective = "Đã đánh bại Lãnh Chúa Vực Thẳm. Nhặt đồ rồi tương tác cổng về Hub.";
            Notify("Đã đánh bại Lãnh Chúa Vực Thẳm!", 7f); Cue("victory", true);
            if (darkness != null) StartCoroutine(FadeDarkness(0.15f));
            SaveVictory();
            CreatePickup("Cổng về Hub", World(definition.ritualCell), CryptPickupKind.Exit, null, -1);
        }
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
        private IEnumerator FadeDarkness(float target, float seconds = 1.5f)
        {
            float from = darkness.Darkness, t = 0f;
            while (t < seconds) { t += Time.deltaTime; darkness.SetDarkness(Mathf.Lerp(from, target, t / seconds)); yield return null; }
        }
        private void PlayerDied()
        {
            if (Victory || Failed) return;
            Failed = true; InEncounter = false; StopAllCoroutines(); PendingSpawns = 0; ClearEffects();
            spawnReservations.Clear();
            pendingGuards.Clear();
            foreach (var actor in actors.Concat(residentGuards).Distinct()) if (actor != null) actor.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            Objective = "Bạn đã gục ngã. Tiến độ hầm mộ sẽ bắt đầu lại.";
        }
        public bool PrepareDeparture()
        {
            if (Victory && !clearSaved) { SaveVictory(); if (!clearSaved) return false; }
            Stats.RestoreHealth(Stats.MaxHealth); Stats.RestoreMana(Stats.MaxMana); Stats.RestoreFullStamina();
            return PlayerSaveAgent.SaveBeforeTransition();
        }
        public void Retry()
        {
            if (!PrepareDeparture()) return;
            Time.timeScale = 1f; SceneManager.LoadScene(gameObject.scene.path);
        }
        public void ReturnToHub()
        {
            if (!PrepareDeparture()) return;
            float previous = Time.timeScale; Time.timeScale = 1f;
            if (!WorldMapProgress.ReturnToVillage()) { Time.timeScale = previous; Notify("Không thể tải Hub. Kiểm tra scene xuất phát."); }
        }
        private void ClearEffects()
        {
            if (Effects == null) return;
            foreach (Transform child in Effects) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            bolts.Clear(); pools.Clear();
        }
        private void OnDestroy()
        {
            if (PlayerHealth != null) PlayerHealth.Died -= PlayerDied;
            if (Instance == this) Instance = null;
        }

        public Vector2 World(Vector2Int cell) => ground.GetCellCenterWorld(new Vector3Int(cell.x, cell.y));
        public Vector2Int Cell(Vector2 point) { var cell = ground.WorldToCell(point); return new Vector2Int(cell.x, cell.y); }
        public bool InCamera(Vector2 point, float padding)
        {
            if (view == null) return false;
            Vector3 p = view.WorldToViewportPoint(point);
            return p.z > 0f && p.x >= padding && p.x <= 1f - padding && p.y >= padding && p.y <= 1f - padding;
        }
        private bool Solid(Collider2D c) => c != null && !c.isTrigger && c.gameObject.scene == gameObject.scene
            && c.GetComponentInParent<EnemyBrain>() == null && c.GetComponentInParent<PlayerHealth>() == null
            && c.GetComponent<CryptStairSurface>() == null;
        public bool HasSight(Vector2 from, Vector2 to)
        {
            Vector2 delta = to - from;
            foreach (var hit in Physics2D.RaycastAll(from, delta.normalized, delta.magnitude)) if (Solid(hit.collider)) return false;
            return true;
        }
        public float SightLength(Vector2 origin, Vector2 heading, float maximum)
        {
            float length = maximum;
            foreach (var hit in Physics2D.RaycastAll(origin, heading, maximum)) if (Solid(hit.collider)) length = Mathf.Min(length, hit.distance);
            return length;
        }
        public float LightSightLength(Vector2 origin, Vector2 heading, float maximum)
        {
            float length = maximum;
            // Magic arena barriers stop movement and attacks, but their translucent plane casts no shadow.
            foreach (var hit in Physics2D.RaycastAll(origin, heading, maximum))
                if (Solid(hit.collider) && !gates.Contains(hit.collider.gameObject)) length = Mathf.Min(length, hit.distance);
            return length;
        }
        public bool Walkable(Vector2 point, float radius, int zone)
        {
            var cell = ground.WorldToCell(point);
            if (!ground.HasTile(cell) || !zoneCells.TryGetValue(cell, out int assigned) || assigned != zone) return false;
            foreach (var c in Physics2D.OverlapCircleAll(point, radius)) if (Solid(c)) return false;
            return true;
        }
        public bool CanStep(Vector2 from, Vector2 step, float radius, int zone)
        {
            if (!Walkable(from + step, radius, zone)) return false;
            foreach (var hit in Physics2D.CircleCastAll(from, radius, step.normalized, step.magnitude)) if (Solid(hit.collider)) return false;
            return true;
        }
        public bool SpawnClear(Vector2 point, float radius, CryptEnemyCombat ignore = null)
        {
            foreach (var c in Physics2D.OverlapCircleAll(point, radius))
                if (Solid(c) || c.GetComponentInParent<PlayerHealth>() != null) return false;
            return actors.Concat(residentGuards).All(a => a == null || a == ignore || Vector2.Distance(a.transform.position, point) >= radius + a.Definition.radius + 0.6f)
                && spawnReservations.All(s => Vector2.Distance(s.point, point) >= radius+s.radius+0.6f)
                && !pools.Any(p => p != null && Vector2.Distance(point, p.transform.position) < radius + 1.5f);
        }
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

        private void BuildGates()
        {
            foreach (var gate in definition.gates)
            {
                var go = Mark(gate.id, gate.center, new Color(0.65f, 0.2f, 0.9f, 0.8f), 1f, stageRoot.transform);
                go.transform.localScale = new Vector3(gate.size.x, gate.size.y, 1f);
                go.AddComponent<BoxCollider2D>(); gates.Add(go);
            }
            UpdateGates();
        }
        private bool GateClosed(CryptGateDefinition gate, int active)
            => (gate.opensAfterZone > 0 && !seals[gate.opensAfterZone - 1]) || (active > 0 && (gate.sideA == active || gate.sideB == active));
        private bool GatesWouldOverlap(int zone)
        {
            if (playerCollider == null) return true;
            foreach (var gate in definition.gates)
                if (GateClosed(gate, zone) && new Bounds(gate.center, gate.size).Intersects(playerCollider.bounds)) return true;
            return false;
        }
        private void UpdateGates()
        {
            for (int i = 0; i < gates.Count; i++) gates[i].SetActive(GateClosed(definition.gates[i], InEncounter ? CurrentZone : 0));
            Physics2D.SyncTransforms();
        }
        private void BuildProps()
        {
            for(int i=0;i<3;i++)
            {
                var flame=Mark("Đài thử thách "+(i+1),World(definition.zones[3].triggerCell)+Vector2.up*1.5f+Vector2.right*(i-1)*1.2f,
                    Color.gray,.4f,stageRoot.transform);
                ApplySprite(flame,definition.brazierSprite,.85f);
                sanctumFlames.Add(flame.GetComponent<SpriteRenderer>());
                flame.AddComponent<CryptReadability>().Radius=.7f;
            }
            foreach(var cell in definition.beamCells)
            {
                var tower=Mark("Đài tia điện thờ",World(cell),Color.cyan,.5f,stageRoot.transform);
                ApplySprite(tower,definition.brazierSprite,1.2f);
                tower.AddComponent<CryptReadability>().Radius=1.5f;
            }
            for (int i = 0; i < 2; i++)
            {
                var rest = CreatePickup("Đài nghỉ", World(definition.restCells[i]), CryptPickupKind.Rest, null, i); rest.AutoPickup = false;
            }
            CreatePickup("Rương cổ", World(definition.chestCell), CryptPickupKind.Chest, null, -1).AutoPickup = false;
            var brazier = Mark("Đài lửa hành lang", World(new Vector2Int(17, -14)), Color.cyan, 0.45f, stageRoot.transform);
            ApplySprite(brazier, definition.brazierSprite, 1.2f);
            brazier.AddComponent<CryptReadability>().Radius = 3f;
            foreach (var cell in definition.bossPillarCells)
            {
                var p = Mark("Cột chắn", World(cell), new Color(0.35f, 0.3f, 0.45f), 1f, stageRoot.transform);
                ApplySprite(p, definition.pillarSprite, 2.8f);
                p.AddComponent<CircleCollider2D>().radius = 0.5f / p.transform.localScale.x;
                p.AddComponent<CryptDepthSorting>();
            }
        }
        private void UpdateSanctumFlames()
        {
            for(int i=0;i<sanctumFlames.Count;i++)
            {
                bool done=cleared[3] || CurrentZone>4 || (CurrentZone==4 && i<CurrentWave);
                bool active=CurrentZone==4 && InEncounter && i==CurrentWave;
                sanctumFlames[i].color=done ? new Color(.3f,1f,.6f) : active ? new Color(.85f,.35f,1f) : new Color(.25f,.25f,.35f);
            }
        }
        private CryptPickup CreatePickup(string label, Vector2 position, CryptPickupKind kind, string item, int index)
        {
            Color color = kind == CryptPickupKind.Seal ? Color.yellow : kind == CryptPickupKind.Light ? Color.cyan : new Color(0.3f, 0.8f, 1f);
            var go = Mark(label, position, color, kind == CryptPickupKind.Exit ? 1.4f : 0.5f, stageRoot.transform);
            if (kind == CryptPickupKind.Rest) ApplySprite(go, definition.brazierSprite, 1.2f);
            if (kind == CryptPickupKind.Chest) ApplySprite(go, definition.chestSprite, 1.2f);
            if (kind == CryptPickupKind.Seal) go.GetComponent<SpriteRenderer>().sprite = CryptMarkerArt.Get(false);
            if (kind == CryptPickupKind.Exit) go.GetComponent<SpriteRenderer>().sprite = CryptMarkerArt.Get(true);
            if (kind == CryptPickupKind.Item && Inventory.Database.TryGet(item, out var itemData) && itemData.Icon != null)
            {
                var renderer = go.GetComponent<SpriteRenderer>(); renderer.sprite = itemData.Icon; renderer.color = Color.white;
                float extent = Mathf.Max(itemData.Icon.bounds.size.x, itemData.Icon.bounds.size.y);
                go.transform.localScale = Vector3.one * (0.65f / extent);
            }
            go.AddComponent<CryptReadability>().Radius = kind == CryptPickupKind.Exit ? 3f : 1.5f;
            var pickup = go.AddComponent<CryptPickup>(); pickup.Initialize(this, kind, item, index); return pickup;
        }
        public void DropGold(Vector2 position, int amount)
        {
            if (amount <= 0) return;
            var pickup = CreatePickup(amount + " vàng", position, CryptPickupKind.Gold, PlayerInventory.GoldItemId, -1);
            pickup.SetAmount(amount);
            Notify("Vàng đang chờ trên sàn.", 2f);
        }
        private static Sprite markerSprite;
        private static void ApplySprite(GameObject go, Sprite sprite, float size)
        {
            if (sprite == null) return;
            var renderer = go.GetComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.color = Color.white;
            go.transform.localScale = Vector3.one * (size / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
        }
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
