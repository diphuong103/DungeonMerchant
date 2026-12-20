using System.Collections.Generic;
using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.Core;
using DungeonMerchant.Enemies;
using DungeonMerchant.Player;
using DungeonMerchant.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonMerchant.Levels
{
    public enum SwampInteractableKind { Checkpoint, Rune, Chest, BossChest, Exit, ManaMushroom }

    [DisallowMultipleComponent]
    public sealed class SwampInteractable : MonoBehaviour
    {
        [SerializeField] private SwampInteractableKind kind;
        [SerializeField, Range(0, 2)] private int runeIndex;
        [SerializeField] private Sprite openedSprite;
        [SerializeField] private bool used;
        private SpriteRenderer visual;
        public SwampInteractableKind Kind => kind;
        public int RuneIndex => runeIndex;
        public bool Used => used;
        public void Configure(SwampInteractableKind type, int index, Sprite openSprite = null)
        { kind = type; runeIndex = index; openedSprite = openSprite; used = false; visual = GetComponentInChildren<SpriteRenderer>(); }
        public void SetUsed()
        {
            used = true;
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
            if (kind == SwampInteractableKind.Rune && visual != null) visual.color = new Color(.35f, 1f, .58f, 1f);
            if ((kind == SwampInteractableKind.Chest || kind == SwampInteractableKind.BossChest) && openedSprite != null && visual != null)
                visual.sprite = openedSprite;
            if (kind == SwampInteractableKind.ManaMushroom) gameObject.SetActive(false);
        }
        public void ResetRune()
        {
            used = false;
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
            if (visual != null) visual.color = Color.white;
        }
    }

    [DisallowMultipleComponent]
    public sealed class SwampWaterHazard : MonoBehaviour
    {
        [SerializeField, Min(0)] private int damage = 4;
        [SerializeField, Min(.1f)] private float interval = 1f;
        private static readonly Dictionary<PlayerHealth, float> NextHit = new Dictionary<PlayerHealth, float>();
        private void OnTriggerStay2D(Collider2D other)
        {
            PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
            if (health == null || health.IsDead) return;
            if (!NextHit.TryGetValue(health, out float readyAt) || Time.time >= readyAt)
            {
                health.TakeDamage(damage, Vector2.zero);
                NextHit[health] = Time.time + interval;
            }
        }
        private void OnTriggerExit2D(Collider2D other)
        {
            PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
            if (health != null && !health.gameObject.activeInHierarchy) NextHit.Remove(health);
        }
    }

    [DisallowMultipleComponent]
    public sealed class SwampRuinsController : MonoBehaviour
    {
        [SerializeField] private EnemyBrain miniBoss;
        [SerializeField] private EnemyBrain boss;
        [SerializeField] private EnemyBrain smallEnemyPrefab;
        [SerializeField] private GameObject runeGate;
        [SerializeField] private GameObject miniBossGate;
        [SerializeField] private SwampInteractable bossChest;
        [SerializeField] private Transform exitPoint;

        private Transform player;
        private PlayerHealth health;
        private PlayerStats stats;
        private PlayerInventory inventory;
        private SwampInteractable[] interactables;
        private SwampInteractable nearest;
        private int runeStep;
        private bool hasKey, bossDefeated, complete;
        private bool phaseTwo, phaseThree;
        private float nextPoisonAt;
        private string objective = "Tìm đường qua khu đầm lầy.";
        private GUIStyle boxStyle, labelStyle, barStyle;

        private void Start()
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject == null) { Debug.LogError("Level 2 cần Player prefab có tag Player.", this); enabled = false; return; }
            player = playerObject.transform;
            health = playerObject.GetComponent<PlayerHealth>();
            stats = playerObject.GetComponent<PlayerStats>();
            inventory = playerObject.GetComponent<PlayerInventory>();
            interactables = FindObjectsByType<SwampInteractable>(FindObjectsSortMode.None);
            if (miniBoss != null) miniBoss.Died += MiniBossDied;
            if (boss != null) boss.Died += BossDied;
            WorldMapProgress.SetCurrentDungeonId("spider");
            if (string.IsNullOrEmpty(PlayerPrefs.GetString("WorldMap.ReturnScene", string.Empty)))
                WorldMapProgress.SetReturnScene("Gameplay");
            nextPoisonAt = Time.time + 7f;
        }

        private void OnDestroy()
        {
            if (miniBoss != null) miniBoss.Died -= MiniBossDied;
            if (boss != null) boss.Died -= BossDied;
        }

        private void Update()
        {
            if (player == null || complete || Time.timeScale <= 0f) return;
            nearest = FindNearestInteractable();
            UpdateObjective();
            UpdateBossPhases();
            if (nearest != null && GameplayInput.InteractionPressed) Interact(nearest);
        }

        private SwampInteractable FindNearestInteractable()
        {
            SwampInteractable nearestObject = null;
            float best = 2.4f * 2.4f;
            foreach (SwampInteractable candidate in interactables)
            {
                if (candidate == null || !candidate.gameObject.activeInHierarchy || candidate.Used) continue;
                float distance = ((Vector2)candidate.transform.position - (Vector2)player.position).sqrMagnitude;
                if (distance < best) { best = distance; nearestObject = candidate; }
            }
            return nearestObject;
        }

        private void UpdateObjective()
        {
            float x = player.position.x;
            if (x < 29f) objective = "Vượt đầm lầy theo các phiến đá.";
            else if (x < 63f) objective = "Khám phá hang nấm và tìm vật phẩm.";
            else if (x < 97f) objective = "Kích hoạt ba cột rune theo thứ tự.";
            else if (x < 131f) objective = hasKey ? "Hộ vệ đã bị hạ. Cổng phía đông đang mở." : "Đánh bại hộ vệ để lấy chìa khóa.";
            else if (!bossDefeated) objective = "Đánh bại Mẫu Thân Đầm Lầy.";
            else objective = "Mở rương kho báu rồi rời khỏi tàn tích.";
        }

        private void Interact(SwampInteractable target)
        {
            switch (target.Kind)
            {
                case SwampInteractableKind.Checkpoint:
                    stats?.RestoreHealth(stats.MaxHealth); stats?.RestoreMana(stats.MaxMana); stats?.RestoreFullStamina();
                    PlayerSaveAgent.SaveBeforeTransition(); target.SetUsed();
                    break;
                case SwampInteractableKind.Rune:
                    ActivateRune(target); break;
                case SwampInteractableKind.Chest:
                    if (inventory != null) { inventory.AddGold(UnityEngine.Random.Range(10, 26)); inventory.AddItem(UnityEngine.Random.value < .5f ? "I127" : "I130", 1); }
                    target.SetUsed(); break;
                case SwampInteractableKind.BossChest:
                    if (!bossDefeated) return;
                    if (inventory != null) { inventory.AddGold(UnityEngine.Random.Range(50, 101)); inventory.AddItem("I127", 2); }
                    target.SetUsed(); break;
                case SwampInteractableKind.ManaMushroom:
                    stats?.RestoreMana(5); target.SetUsed(); break;
                case SwampInteractableKind.Exit:
                    if (bossDefeated && (bossChest == null || bossChest.Used)) CompleteDungeon();
                    break;
            }
        }

        private void ActivateRune(SwampInteractable rune)
        {
            if (rune.RuneIndex == runeStep)
            {
                rune.SetUsed(); runeStep++;
                if (runeStep >= 3 && runeGate != null) runeGate.SetActive(false);
            }
            else
            {
                runeStep = 0;
                foreach (SwampInteractable item in interactables)
                    if (item != null && item.Kind == SwampInteractableKind.Rune) item.ResetRune();
                SpawnAdds(player.position, 2);
            }
        }

        private void MiniBossDied(EnemyBrain enemy)
        {
            hasKey = true;
            if (miniBossGate != null) miniBossGate.SetActive(false);
            var quests = player != null ? player.GetComponent<PlayerQuestLog>() : null;
            quests?.NotifyEvent("key:swamp_ruins");
        }

        private void BossDied(EnemyBrain enemy)
        {
            bossDefeated = true;
            if (bossChest != null) bossChest.gameObject.SetActive(true);
        }

        private void UpdateBossPhases()
        {
            if (boss == null || boss.IsDead) return;
            float ratio = boss.CurrentHealth / (float)Mathf.Max(1, boss.MaxHealth);
            if (!phaseTwo && ratio <= .60f) { phaseTwo = true; SpawnAdds(boss.transform.position, 2); nextPoisonAt = Time.time + 1.2f; }
            if (phaseTwo && !phaseThree && ratio <= .25f) { phaseThree = true; SpawnAdds(boss.transform.position, 2); nextPoisonAt = Time.time + .5f; }
            if (phaseTwo && Time.time >= nextPoisonAt)
            {
                nextPoisonAt = Time.time + (phaseThree ? 3.5f : 6f);
                if (player != null) CreatePoisonWarning(player.position, phaseThree ? 2.4f : 1.8f);
            }
        }

        private void SpawnAdds(Vector2 center, int count)
        {
            if (smallEnemyPrefab == null) return;
            for (int i = 0; i < count; i++)
            {
                float angle = (i * 360f / count + UnityEngine.Random.Range(-20f, 20f)) * Mathf.Deg2Rad;
                Vector2 pos = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 2.2f;
                Instantiate(smallEnemyPrefab, pos, Quaternion.identity, transform);
            }
        }

        private void CreatePoisonWarning(Vector2 position, float radius)
        {
            var go = new GameObject("Boss spore warning"); go.transform.position = position; go.transform.localScale = Vector3.one * radius * 2f;
            var renderer = go.AddComponent<SpriteRenderer>(); renderer.sprite = CircleSprite(); renderer.color = new Color(.9f, .45f, .12f, .5f); renderer.sortingOrder = 100;
            var collider = go.AddComponent<CircleCollider2D>(); collider.isTrigger = true; collider.enabled = false;
            go.AddComponent<SwampPoisonPatch>().Initialize(collider, renderer, phaseThree ? 3 : 2, .85f, 3.2f);
        }

        private static Sprite cachedCircle;
        private static Sprite CircleSprite()
        {
            if (cachedCircle != null) return cachedCircle;
            const int size = 32; var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "Swamp circle" };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            { float d = Vector2.Distance(new Vector2(x, y), Vector2.one * (size - 1) * .5f); pixels[y * size + x] = d <= 15 ? Color.white : Color.clear; }
            texture.SetPixels(pixels); texture.Apply(); cachedCircle = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, size); return cachedCircle;
        }

        private void CompleteDungeon()
        {
            if (!PlayerSaveAgent.SaveBeforeTransition()) return;
            var quests = player.GetComponent<PlayerQuestLog>();
            quests?.NotifyEvent("dungeon:clear:any"); quests?.NotifyEvent("dungeon:clear:spider");
            WorldMapProgress.MarkDungeonCleared("spider");
            complete = true; Time.timeScale = 1f;
            string returnScene = PlayerPrefs.GetString("WorldMap.ReturnScene", "Gameplay");
            if (Application.CanStreamedLevelBeLoaded(returnScene)) SceneManager.LoadScene(returnScene);
            else Debug.LogError("Không thể quay lại làng: scene Gameplay chưa có trong Build Settings.");
        }

        private void OnGUI()
        {
            if (boxStyle == null)
            {
                boxStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 15, padding = new RectOffset(14, 14, 12, 10) };
                boxStyle.normal.textColor = new Color(.9f, .94f, .82f);
                labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
                labelStyle.normal.textColor = new Color(.88f, .96f, .78f);
                barStyle = new GUIStyle(GUI.skin.box); barStyle.normal.background = Texture2D.whiteTexture;
            }
            GUI.Box(new Rect(18, 18, 320, 72), "LEVEL 2  •  TÀN TÍCH ĐẦM LẦY\n" + objective, boxStyle);
            if (nearest != null)
            {
                string prompt = nearest.Kind == SwampInteractableKind.Rune ? "E  Kích hoạt trụ rune" :
                    nearest.Kind == SwampInteractableKind.Exit ? (bossDefeated && (bossChest == null || bossChest.Used) ? "E  Rời khỏi tàn tích" : "Cần hạ boss và mở rương") :
                    nearest.Kind == SwampInteractableKind.BossChest && !bossDefeated ? "Rương đang bị khóa" : "E  Tương tác";
                GUI.Box(new Rect(Screen.width * .5f - 140, Screen.height - 92, 280, 44), prompt, boxStyle);
            }
            if (boss != null && !boss.IsDead && player != null && Vector2.Distance(player.position, boss.transform.position) < 15f)
            {
                float ratio = Mathf.Clamp01(boss.CurrentHealth / (float)Mathf.Max(1, boss.MaxHealth));
                GUI.Box(new Rect(Screen.width * .25f, 16, Screen.width * .5f, 28), GUIContent.none);
                GUI.color = new Color(.65f, .18f, .15f); GUI.Box(new Rect(Screen.width * .25f + 4, 20, (Screen.width * .5f - 8) * ratio, 20), GUIContent.none);
                GUI.color = Color.white; GUI.Label(new Rect(Screen.width * .25f, 18, Screen.width * .5f, 24), "MẪU THÂN ĐẦM LẦY" + (phaseThree ? "  •  CUỒNG NỘ" : phaseTwo ? "  •  PHÁT TÁN BÀO TỬ" : ""), labelStyle);
            }
        }

        public void Configure(EnemyBrain elite, EnemyBrain matriarch, EnemyBrain small, GameObject puzzleDoor, GameObject eliteDoor, SwampInteractable rewardChest, Transform exit)
        {
            miniBoss = elite; boss = matriarch; smallEnemyPrefab = small; runeGate = puzzleDoor; miniBossGate = eliteDoor; bossChest = rewardChest; exitPoint = exit;
        }
    }

    public sealed class SwampPoisonPatch : MonoBehaviour
    {
        private CircleCollider2D trigger; private SpriteRenderer visual; private int damage; private float warning, life, nextDamage;
        public void Initialize(CircleCollider2D collider, SpriteRenderer renderer, int hitDamage, float warningSeconds, float duration)
        { trigger = collider; visual = renderer; damage = hitDamage; warning = warningSeconds; life = duration; }
        private void Update()
        {
            warning -= Time.deltaTime;
            if (warning > 0f) { visual.color = new Color(.95f, .46f, .12f, .55f); return; }
            if (trigger != null) trigger.enabled = true;
            visual.color = new Color(.28f, .72f, .18f, .50f + Mathf.Sin(Time.time * 6f) * .12f);
            life -= Time.deltaTime; if (life <= 0f) Destroy(gameObject);
        }
        private void OnTriggerStay2D(Collider2D other)
        {
            if (Time.time < nextDamage) return;
            var health = other.GetComponentInParent<PlayerHealth>(); if (health == null) return;
            health.TakeDamage(damage, Vector2.zero); nextDamage = Time.time + 1.1f;
        }
    }
}
