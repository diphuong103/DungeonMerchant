using DungeonMerchant.Enemies;
using DungeonMerchant.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonMerchant.UI
{
    /// <summary>Live combat HUD for the first dungeon: player health and boss objective.</summary>
    [DisallowMultipleComponent]
    public sealed class DungeonHUDController : MonoBehaviour
    {
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private TMP_Text healthText;
        [SerializeField] private TMP_Text objectiveText;
        [SerializeField] private GameObject bossHealthRoot;
        [SerializeField] private TMP_Text bossHealthText;
        [SerializeField] private Image bossHealthFill;
        [SerializeField, Min(0.1f)] private float bossRevealDistance = 12f;

        private EnemyBrain boss;
        private Transform player;
        private RectTransform hudRoot;
        private bool objectiveCreated;
        private int lastBossHealth = -1;
        private float nextBossSearchAt;
        private const float BossSearchInterval = 1f;
        private PlayerQuestLog quests;

        private void Awake()
        {
            hudRoot = transform as RectTransform;
            if (playerHealth == null) playerHealth = FindFirstObjectByType<PlayerHealth>();
            if (playerHealth != null)
            {
                player = playerHealth.transform;
                playerHealth.HealthChanged += UpdateHealth;
                UpdateHealth(playerHealth.CurrentHealth, playerHealth.MaxHealth);
            }

        }

        private void OnDestroy()
        {
            if (playerHealth != null) playerHealth.HealthChanged -= UpdateHealth;
            if (quests != null) quests.Changed -= UpdateObjective;
        }

        private void Start()
        {
            quests = FindFirstObjectByType<PlayerQuestLog>();
            if (quests != null) quests.Changed += UpdateObjective;
            if (objectiveText == null && hudRoot != null)
                objectiveText = CreateText("Dungeon Objective", "", 18, new Color(0.95f, 0.77f, 0.43f, 1f), hudRoot, new Vector2(40f, -222f), new Vector2(440f, 70f));
            UpdateObjective();
        }

        private void UpdateObjective()
        {
            if (objectiveText != null) objectiveText.text = quests != null ? quests.TrackerText() : "Chưa có nhiệm vụ.";
        }

        private void Update()
        {
            if (DungeonMerchant.Levels.CryptLevelController.Instance != null) return;
            if (boss == null && Time.unscaledTime >= nextBossSearchAt)
            {
                // Bosses can be summoned mid-run, so keep looking, but not every frame.
                nextBossSearchAt = Time.unscaledTime + BossSearchInterval;
                EnemyBrain[] enemies = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None);
                foreach (EnemyBrain enemy in enemies)
                {
                    if (enemy != null && enemy.IsBoss)
                    {
                        boss = enemy;
                        if (!objectiveCreated)
                        {
                            CreateBossBar();
                            objectiveCreated = true;
                        }
                        break;
                    }
                }
            }

            bool showBoss = boss != null && player != null &&
                Vector2.Distance(player.position, boss.transform.position) <= bossRevealDistance && boss.CurrentHealth > 0;
            if (bossHealthRoot != null && bossHealthRoot.activeSelf != showBoss)
                bossHealthRoot.SetActive(showBoss);
            if (!showBoss) return;

            float ratio = boss.MaxHealth > 0 ? Mathf.Clamp01((float)boss.CurrentHealth / boss.MaxHealth) : 0f;
            if (bossHealthFill != null) bossHealthFill.fillAmount = ratio;
            if (bossHealthText != null && lastBossHealth != boss.CurrentHealth)
            {
                bossHealthText.text = $"BOSS  {boss.CurrentHealth} / {boss.MaxHealth}";
                lastBossHealth = boss.CurrentHealth;
            }
        }

        private void UpdateHealth(int current, int maximum)
        {
            if (healthText != null) healthText.text = $"MAU  {current} / {maximum}";
        }

        private void CreateBossBar()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            RectTransform root = CreatePanel("Boss Health Panel", canvas.transform as RectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(520f, 76f), new Color(0.07f, 0.06f, 0.08f, 0.92f));
            bossHealthText = CreateText("Boss Name and Health", "BOSS", 18, new Color(0.96f, 0.79f, 0.55f, 1f), root, new Vector2(0f, -4f), new Vector2(490f, 28f));
            RectTransform bar = CreatePanel("Boss Health Fill", root, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 12f), new Vector2(-30f, 18f), new Color(0.18f, 0.08f, 0.09f, 1f));
            bossHealthFill = CreatePanel("Boss Health Remaining", bar, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.78f, 0.12f, 0.15f, 1f)).GetComponent<Image>();
            bossHealthFill.type = Image.Type.Filled;
            bossHealthFill.fillMethod = Image.FillMethod.Horizontal;
            bossHealthFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            bossHealthRoot = root.gameObject;
        }

        private static TMP_Text CreateText(string objectName, string value, float size, Color color, RectTransform parent, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
            TMP_Text text = textObject.GetComponent<TMP_Text>();
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        private static RectTransform CreatePanel(string objectName, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 sizeDelta, Color color)
        {
            GameObject panel = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
            Image image = panel.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }
    }
}
