using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.Core;
using DungeonMerchant.Enemies;
using DungeonMerchant.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonMerchant.Levels
{
    /// <summary>Locked northern exit that returns to Gameplay after the Level 2 boss is defeated.</summary>
    [DisallowMultipleComponent]
    public sealed class Level2NorthDungeonEntrance : MonoBehaviour
    {
        [SerializeField] private string returnScene = "Gameplay";
        [SerializeField] private string dungeonId = "spider";
        [SerializeField] private EnemyBrain guardedBoss;
        [SerializeField, Min(0.5f)] private float interactionRadius = 1.7f;

        [SerializeField, Tooltip("Screen prompt saved in the Level 2 HUD canvas.")] private GameObject promptRoot;
        [SerializeField] private TMPro.TMP_Text promptText;

        private Transform player;
        private SpriteRenderer portalGlow;
        private float pulsePhase;
        private string statusMessage;
        private float statusUntil;
        private static Sprite glowSprite;
        private bool bossDefeated;
        private bool clearNotified;

        public void ConfigureBossExit(EnemyBrain boss, string returnToScene, string progressDungeonId)
        {
            guardedBoss = boss;
            returnScene = returnToScene;
            dungeonId = progressDungeonId;
        }

        // The level hotbar (skills + quick items, with its header labels) fills about the bottom 200 px
        // of the 1080p HUD; the prompt must sit above it or the bar hides it.
        private const float PromptBottom = 240f;

        private void Awake()
        {
            CreateGlow();
            if (promptRoot != null && promptRoot.transform is RectTransform rect
                && rect.anchorMax.y < 0.01f && rect.anchoredPosition.y < PromptBottom)
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, PromptBottom);
        }

        private void Update()
        {
            bossDefeated |= guardedBoss != null && guardedBoss.IsDead;
            if (player == null)
            {
                GameObject candidate = GameObject.FindGameObjectWithTag("Player");
                if (candidate != null) player = candidate.transform;
            }

            pulsePhase += Time.deltaTime * 2.2f;
            if (portalGlow != null)
            {
                float pulse = (Mathf.Sin(pulsePhase) + 1f) * 0.5f;
                Color locked = new Color(0.88f, 0.24f, 0.15f, 1f);
                Color open = new Color(0.45f, 0.95f, 0.78f, 1f);
                Color color = bossDefeated ? open : locked;
                portalGlow.color = new Color(color.r, color.g, color.b, Mathf.Lerp(0.32f, 0.72f, pulse));
                portalGlow.transform.localScale = new Vector3(1.2f + pulse * 0.14f, 0.47f + pulse * 0.05f, 1f);
            }

            if (player != null && Vector2.Distance(player.position, transform.position) <= interactionRadius
                && GameplayInput.InteractionPressed)
                LeaveLevel();
            RefreshPrompt();
        }

        /// <summary>Leaves through the north exit from anywhere (victory panel). False if leaving is not allowed yet.</summary>
        public bool CompleteDungeon()
        {
            bossDefeated |= guardedBoss != null && guardedBoss.IsDead;
            if (player == null)
            {
                GameObject candidate = GameObject.FindGameObjectWithTag("Player");
                if (candidate != null) player = candidate.transform;
            }
            return LeaveLevel();
        }

        public bool BossDefeated => bossDefeated || (guardedBoss != null && guardedBoss.IsDead);
        public EnemyBrain GuardedBoss => guardedBoss;

        private bool LeaveLevel()
        {
            if (guardedBoss == null)
            {
                ShowStatus("Lối thoát chưa liên kết với boss. Hãy báo lỗi màn chơi.");
                Debug.LogError("Level 2 exit is fail-closed because its boss reference is missing.", this);
                return false;
            }
            if (!bossDefeated)
            {
                ShowStatus("Cổng bị khóa. Hãy hạ Cự Thần Đầm Lầy trước.");
                return false;
            }
            if (!Application.CanStreamedLevelBeLoaded(returnScene))
            {
                ShowStatus("Không tìm thấy Gameplay trong Build Settings.");
                Debug.LogError("Level 2 exit cannot load scene: " + returnScene, this);
                return false;
            }
            WorldMapProgress.SetCurrentDungeonId(dungeonId);
            WorldMapProgress.SetReturnScene(returnScene);
            // Record the quest first: the scene unloads right after, so a later save could be missed.
            PlayerQuestLog quests = player != null ? player.GetComponent<PlayerQuestLog>() : null;
            if (!clearNotified && quests != null)
            {
                clearNotified = true;
                quests.NotifyEvent("dungeon:clear:any");
                quests.NotifyEvent("dungeon:clear:spider");
            }
            if (!PlayerSaveAgent.SaveBeforeTransition())
            {
                ShowStatus("Không thể lưu nhân vật để rời khu vực.");
                return false;
            }
            WorldMapProgress.MarkDungeonCleared(dungeonId);
            FindFirstObjectByType<Level2DungeonDirector>()?.NotifyDungeonExit();

            Time.timeScale = 1f;
            DungeonMerchant.Core.SceneLoader.Load(returnScene);
            return true;
        }

        private void CreateGlow()
        {
            if (glowSprite == null)
            {
                const int width = 64;
                const int height = 32;
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                {
                    name = "Level2 North Entrance Glow",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                var pixels = new Color[width * height];
                Vector2 center = new Vector2((width - 1) * 0.5f, (height - 1) * 0.5f);
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    Vector2 p = new Vector2((x - center.x) / 30f, (y - center.y) / 13f);
                    float radius = p.magnitude;
                    float ring = 1f - Mathf.Clamp01(Mathf.Abs(radius - 0.74f) / 0.22f);
                    float feather = 1f - Mathf.Clamp01(Mathf.Max(0f, radius - 0.74f) / 0.48f);
                    float alpha = Mathf.Max(ring * 0.9f, feather * 0.2f);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
                texture.SetPixels(pixels);
                texture.Apply();
                glowSprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 64f);
                glowSprite.name = "Level2 North Entrance Glow";
            }

            var glowObject = new GameObject("North Dungeon Entrance Glow");
            glowObject.transform.SetParent(transform, false);
            glowObject.transform.localPosition = new Vector3(0f, -0.42f, 0f);
            glowObject.transform.localScale = new Vector3(1.2f, 0.47f, 1f);
            portalGlow = glowObject.AddComponent<SpriteRenderer>();
            portalGlow.sprite = glowSprite;
            portalGlow.sortingLayerName = "Obstacles";
            portalGlow.sortingOrder = 8;
            portalGlow.color = new Color(0.45f, 0.95f, 0.78f, 0.5f);
        }

        private string PromptMessage()
        {
            if (Time.timeScale <= 0f || DungeonMerchant.Core.WorldInputGate.Blocked) return null;
            if (Time.unscaledTime <= statusUntil) return statusMessage;
            if (player == null || Vector2.Distance(player.position, transform.position) > interactionRadius) return null;
            return bossDefeated ? GameplayInput.InteractionLabel + "  VỀ TRANG CHỦ" : "HẠ CỰ THẦN ĐẦM LẦY ĐỂ MỞ CỔNG";
        }

        private void RefreshPrompt()
        {
            if (promptRoot == null || promptText == null) return;
            string message = PromptMessage();
            promptRoot.SetActive(message != null);
            if (message != null) promptText.text = message;
        }

        private void OnGUI()
        {
            if (promptRoot != null) return;
            string message = PromptMessage();
            if (message == null) return;
            const float width = 360f;
            const float height = 42f;
            GUIStyle style = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            float bottom = PromptBottom * Screen.height / 1080f;
            GUI.Box(new Rect((Screen.width - width) * 0.5f, Screen.height - bottom - height, width, height), message, style);
        }

        private void ShowStatus(string message)
        {
            statusMessage = message;
            statusUntil = Time.unscaledTime + 3f;
        }
    }
}
