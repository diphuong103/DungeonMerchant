using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DungeonMerchant.Combat;
using DungeonMerchant.Player;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Cainos.PixelArtTopDown_Basic
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Animator))]
    public sealed class TopDownCharacterController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float speed = 3f;
        [SerializeField, Min(0f)] private float unarmedSpeedBonus = 0.45f;
        [SerializeField, Min(1f)] private float sprintSpeedMultiplier = 1.55f;
        [SerializeField, Min(0f)] private float sprintStaminaPerSecond = 14f;
        [SerializeField, Min(0f)] private float sprintMinStaminaToStart = 6f;
        [Tooltip("Max seconds between two presses of the same move direction to start sprinting. 0 disables double-tap sprint.")]
        [SerializeField, Range(0f, 0.6f)] private float doubleTapSprintWindow = 0.3f;
        [SerializeField] private float dodgeSpeedMultiplier = 2.15f;
        [SerializeField, Min(0.1f)] private float dodgeCooldown = 0.8f;
        [SerializeField, Min(0f)] private float dodgeStaminaCost = 20f;
        [SerializeField] private float jumpSpeedMultiplier = 1.15f;
        [SerializeField, Min(0.1f)] private float jumpCooldown = 0.55f;
        [SerializeField, Min(0f)] private float jumpStaminaCost = 12f;

        [Header("Visual Profiles (Base + 4 Swords + 4 Bows)")]
        [SerializeField] private PlayerWeaponVisualDatabase visualDatabase;
        [SerializeField] private Transform weaponSprite;
        [SerializeField] private Sprite[] attackSprites = new Sprite[32];

        [Header("Animation Speeds")]
        [SerializeField, Min(1f)] private float walkFramesPerSecond = 8f;
        [SerializeField, Min(1f)] private float runFramesPerSecond = 12f;
        [SerializeField, Min(1f)] private float idleFramesPerSecond = 6f;
        [SerializeField, Min(1f)] private float attackFramesPerSecond = 14f;
        [SerializeField, Min(1f)] private float bowFramesPerSecond = 12f;
        [SerializeField, Min(1f)] private float dodgeFramesPerSecond = 14f;
        [SerializeField, Min(1f)] private float jumpFramesPerSecond = 13f;
        [SerializeField, Min(1f)] private float hurtFramesPerSecond = 12f;
        [SerializeField, Min(1f)] private float fallFramesPerSecond = 10f;
        [SerializeField, Min(1f)] private float castFramesPerSecond = 10f;

        [Header("Combat")]
        [SerializeField, Min(0)] private int attackDamage = 20;
        [SerializeField, Range(0, 7)] private int attackHitFrame = 4;
        [Tooltip("Frame of the 8-frame sword slash sheet that deals damage (the blade crosses the body on 2-3).")]
        [SerializeField, Range(0, 7)] private int slashHitFrame = 3;
        [SerializeField, Range(0, 7)] private int bowReleaseFrame = 4;
        [SerializeField, Min(0)] private int bowManaCost;
        [SerializeField, Min(1f)] private float punchFramesPerSecond = 18f;
        [SerializeField, Min(0f)] private float punchKnockback = 2.6f;
        [SerializeField, Min(0)] private int punchManaRestoreOnHit = 4;
        [SerializeField, Min(0f)] private float attackHitDistance = 0.48f;
        [SerializeField, Min(0.05f)] private float attackHitRadius = 0.38f;
        [SerializeField, Min(0f)] private float attackKnockback = 1.5f;
        [SerializeField, Min(1f)] private float arrowSpeed = 10f;
        [SerializeField] private PlayerEquipment equipment;

        [Header("3-Hit Combo (Unarmed Cast & Sword Special)")]
        [SerializeField, Min(2)] private int comboHitsRequired = 3;
        [SerializeField, Min(0.2f)] private float comboResetWindow = 1.8f;
        [SerializeField, Range(0, 7)] private int comboCastReleaseFrame = 4;
        [SerializeField, Min(1f)] private float comboCastDamageMultiplier = 1.35f;
        [SerializeField, Min(1f)] private float comboCastProjectileSpeed = 8.5f;
        [SerializeField, Min(0.05f)] private float comboCastLifetime = 0.14f;
        [SerializeField, Min(0f)] private float comboCastKnockback = 1.8f;
        [SerializeField, Min(1)] private int comboCastMaxHits = 2;
        [SerializeField] private Color comboCastTint = new Color(0.35f, 0.85f, 1f, 1f);
        [SerializeField, Min(1f)] private float swordSpecialDamageMultiplier = 1.45f;
        [SerializeField, Min(1f)] private float swordSpecialHitDistanceMultiplier = 1.25f;
        [SerializeField, Min(1f)] private float swordSpecialHitRadiusMultiplier = 1.35f;
        [SerializeField, Min(0f)] private float swordSpecialKnockback = 2.2f;

        private static readonly int WalkDown = Animator.StringToHash("WalkDown");
        private static readonly int WalkUp = Animator.StringToHash("WalkUp");
        private static readonly int WalkLeft = Animator.StringToHash("WalkLeft");
        private static readonly int WalkRight = Animator.StringToHash("WalkRight");

        private Rigidbody2D body;
        private PlayerStats stats;
        private PlayerHealth health;
        private PlayerSkillCaster skillCaster;
        private Animator animator;
        private SpriteRenderer spriteRenderer;
        private Sprite idleSprite;
        private Vector2 movement;
        private Vector2 lastFacing = Vector2.down;
        private WeaponVisualProfile activeProfile;
        private Coroutine actionCoroutine;
        private IEnumerator actionRoutine;
        private bool isSkillMotion;
        private readonly RaycastHit2D[] skillMotionHits = new RaycastHit2D[16];
        // Mô tả: Dãy khung hình thi triển phép của nhân vật gốc.
        public Sprite[] CastFrames => visualDatabase != null ? visualDatabase.baseCast : null;
        // Mô tả: Tốc độ khung hình hoạt ảnh thi triển phép.
        public float CastFps => castFramesPerSecond;
        private bool isAttacking;
        private bool isDodging;
        private bool isJumping;
        private bool isHurting;
        private bool isCasting;
        private bool isSprinting;
        // Double-tap sprint: held directions last frame, last tapped direction and when.
        private MoveTapDirection heldMoveDirections;
        private MoveTapDirection lastTapDirection;
        private float lastTapTime = float.NegativeInfinity;
        private bool tapSprintLatched;
        private bool isDead;
        private Vector2 knockbackVelocity;
        private float knockbackUntil;
        private float knockbackDuration;
        [Header("Knockback")]
        [SerializeField, Min(0f)] private float knockbackVelocityPerForce = 2.5f;
        [SerializeField, Min(0.01f)] private float knockbackSeconds = 0.16f;
        private Vector2 dodgeDirection;
        private Vector2 jumpDirection;
        private float nextDodgeTime;
        private float nextJumpTime;
        // A shared stride phase keeps the planted foot consistent across turns and gait changes.
        private double locomotionPhase = 0.25d;
        private float idleAnimTimer;
        private int normalAttackComboCount;
        private float lastNormalAttackTime;
        private bool warnedAboutAttackSprites;
        private bool hasMapBounds;
        private Bounds mapBounds;
        [SerializeField, Min(0f)] private float mapEdgePadding = 0.45f;
        [SerializeField, Min(0f)] private float mapBottomPadding = 0.45f;
        [Header("Testing")]
        [SerializeField] private bool bypassSkillWeaponRequirementsForTest;
#if UNITY_EDITOR
        // Playtests use the actual movement, collision and attack paths.
        public bool EditorInputEnabled;
        public Vector2 EditorMovement;
        public Vector2 EditorAimPoint;
        public bool EditorAttackHeld;
#endif

        // Mô tả: Hướng nhân vật đang nhìn (dùng để ra đòn, bắn tên).
        public Vector2 Facing => lastFacing;
        // Mô tả: Nhân vật đã chết.
        public bool IsDead => isDead;
        // Mô tả: Đang chạy nhanh (giữ Shift hoặc nhấn đúp phím hướng).
        public bool IsSprinting => isSprinting;
        // Mô tả: Đang lăn né.
        /// <summary>True while the dodge roll runs; PlayerHealth ignores damage during it (dodge i-frames).</summary>
        public bool IsDodging => isDodging;
        // Mô tả: Hệ số tầm đánh theo kích thước nhân vật (scale 2 = 1).
        /// <summary>
        /// Melee reach is authored for the player at scale 2 (Hub and Crypt). Scenes that draw the
        /// player larger (level2_v2 uses scale 4) scale offsets and radii by the same ratio.
        /// </summary>
        public float ReachScale => Mathf.Max(0.25f, Mathf.Abs(transform.lossyScale.x) / 2f);

        // Mô tả: Đẩy lùi người chơi khi bị đánh: vận tốc theo lực/khối lượng (tối đa 9), giảm dần trong knockbackSeconds.
        /// <summary>Pushes the player away from a hit. Movement input is ignored while the push lasts.</summary>
        public void ApplyKnockback(Vector2 direction, float force)
        {
            if (isDead || force <= 0f || direction.sqrMagnitude < 0.0001f || isSkillMotion) return;
            float mass = body != null ? Mathf.Max(0.1f, body.mass) : 1f;
            float speedValue = Mathf.Min(9f, force * knockbackVelocityPerForce * ReachScale / mass);
            knockbackVelocity = direction.normalized * speedValue;
            knockbackDuration = knockbackSeconds;
            knockbackUntil = Time.time + knockbackSeconds;
        }
        // Mô tả: Đang bận hành động (đánh, lăn, nhảy, bị đau, thi triển hoặc đã chết) nên không nhận lệnh mới.
        public bool IsBusy => isAttacking || isDodging || isJumping || isHurting || isCasting || isDead;
        // Mô tả: Có dùng bộ sprite PlayerVisualDatabase (thay cho Animator kiểu cũ) không.
        private bool UseVisualDatabase => visualDatabase != null;

        // Mô tả: Vũ khí đang cầm: ô chính, nếu trống thì lấy vũ khí ở ô phụ.
        public ItemData EquippedWeaponItem
        {
            get
            {
                if (equipment == null) return null;
                ItemData mainHand = equipment.GetEquipped(EquipmentSlot.MainHand);
                if (mainHand == null)
                {
                    ItemData offHand = equipment.GetEquipped(EquipmentSlot.OffHand);
                    if (offHand != null && offHand.Category == ItemCategory.Weapon)
                        mainHand = offHand;
                }
                return mainHand;
            }
        }

        // Mô tả: Vũ khí đang cầm đã hết độ bền.
        public bool IsEquippedWeaponBroken
        {
            get
            {
                ItemData w = EquippedWeaponItem;
                return w != null && equipment != null && equipment.IsWeaponBroken(w);
            }
        }

        // Mô tả: Loại vũ khí hiện tại (Kiếm/Cung/Tay không); vũ khí hỏng coi như tay không.
        public PlayerWeaponKind CurrentWeaponKind
        {
            get
            {
                if (IsEquippedWeaponBroken || activeProfile == null)
                    return PlayerWeaponKind.Unarmed;
                return activeProfile.weaponKind;
            }
        }

        // Mô tả: Bậc độ hiếm của vũ khí đang cầm (-1 nếu không có hoặc đã hỏng).
        public int CurrentWeaponRarity
        {
            get
            {
                ItemData w = EquippedWeaponItem;
                if (w == null || IsEquippedWeaponBroken) return -1;
                return (int)w.Rarity;
            }
        }

        // Mô tả: Kiểm tra kỹ năng dùng được với vũ khí hiện tại không: đủ cấp nhân vật, đúng loại vũ khí (kiếm/cung)
        //   và đủ bậc vũ khí. Trả lý do tiếng Việt nếu không dùng được.
        public bool CanUseSkillWithCurrentWeapon(SpellDefinition def, out string reason)
        {
            reason = string.Empty;
#if UNITY_EDITOR
            if (bypassSkillWeaponRequirementsForTest && (def == null || !def.IsWeaponDefault))
                return true;
#endif
            if (def != null && !def.IsWeaponDefault && stats != null && stats.Level < def.requiredLevel)
            {
                reason = "Cần nhân vật cấp " + def.requiredLevel + ".";
                return false;
            }
            if (def == null || (!def.RequiresSword && !def.RequiresBow))
                return true;

            if (IsEquippedWeaponBroken)
            {
                reason = "Vũ khí đã hỏng, cần sửa tại Lò Rèn.";
                return false;
            }

            if (def.RequiresSword && CurrentWeaponKind != PlayerWeaponKind.Sword)
            {
                reason = $"Cần trang bị {SpellCatalog.GetWeaponRequirementLabel(def)}.";
                return false;
            }

            if (def.RequiresBow && CurrentWeaponKind != PlayerWeaponKind.Bow)
            {
                reason = $"Cần trang bị {SpellCatalog.GetWeaponRequirementLabel(def)}.";
                return false;
            }

            if (!def.IsWeaponDefault && CurrentWeaponRarity < def.minWeaponRarity)
            {
                reason = $"Vũ khí hiện tại chưa đủ bậc. Cần: {SpellCatalog.GetWeaponRequirementLabel(def)}.";
                return false;
            }

            return true;
        }

        // Mô tả: Lấy Rigidbody2D, Animator, SpriteRenderer, chỉ số, trang bị, máu; cấu hình Rigidbody2D top-down
        //   (không trọng lực, khóa xoay) và chuẩn bị sprite ban đầu.
        private void Awake()
        {
            // [TÌM] lấy component người chơi | getcomponent
            // [TIM] lay component nguoi choi | getcomponent
            // [BC-COMPONENT] Lấy tham chiếu các component trên cùng GameObject (GetComponent) một lần trong Awake rồi dùng lại.
            body = GetComponent<Rigidbody2D>();
            animator = GetComponent<Animator>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            idleSprite = spriteRenderer != null ? spriteRenderer.sprite : null;
            stats = GetComponent<PlayerStats>();
            if (stats == null) stats = gameObject.AddComponent<PlayerStats>();
            stats.Initialize();
            if (equipment == null)
                equipment = GetComponent<PlayerEquipment>();
            health = GetComponent<PlayerHealth>();

            if (visualDatabase == null)
                visualDatabase = Resources.Load<PlayerWeaponVisualDatabase>("PlayerWeaponVisualDatabase");

            // [TÌM] rigidbody người chơi | trọng lực bằng 0
            // [TIM] rigidbody nguoi choi | trong luc bang 0
            // [BC-PHYSICS] Game top-down: Rigidbody2D không trọng lực (gravityScale = 0) và khóa xoay trục Z.
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            if (animator != null)
                animator.applyRootMotion = false;

            if (weaponSprite == null)
                weaponSprite = transform.Find("WeaponPivot_I111/WeaponSprite_I111");

            if (UseVisualDatabase)
            {
                if (animator != null)
                    animator.enabled = false;
                HideDetachedWeaponVisual();
            }
            else if (animator != null)
            {
                animator.Play(WalkDown, 0, 0f);
                animator.speed = 0f;
                UpdateWeaponFacing(lastFacing);
            }
        }

        // Mô tả: Gắn PlayerSkillCaster và đăng ký sự kiện: đổi trang bị → đổi bộ sprite vũ khí, bị đánh → hoạt ảnh đau, chết.
        private void OnEnable()
        {
            skillCaster = GetComponent<PlayerSkillCaster>();
            if (skillCaster == null) skillCaster = gameObject.AddComponent<PlayerSkillCaster>();
            if (equipment != null)
                equipment.Changed += RefreshActiveWeaponProfile;
            if (health != null)
            {
                health.Damaged += OnPlayerDamaged;
                health.Died += OnPlayerDied;
            }
        }

        // Mô tả: Áp dụng bộ sprite theo vũ khí đang cầm và tính giới hạn bản đồ.
        private void Start()
        {
            RefreshActiveWeaponProfile();
            CacheSceneMapBounds();
        }

        // Mô tả: Tính khung giới hạn bản đồ từ các Tilemap cỏ/sàn (hoặc sprite bản đồ) để người chơi không đi ra ngoài.
        private void CacheSceneMapBounds()
        {
            hasMapBounds = false;
            var tilemaps = FindObjectsByType<UnityEngine.Tilemaps.Tilemap>(FindObjectsSortMode.None);
            Bounds grassBounds = default;
            bool foundGrass = false;
            Bounds floorBounds = default;
            bool foundFloor = false;
            Bounds mapSpriteBounds = default;
            bool foundMapSprite = false;

            for (int i = 0; i < tilemaps.Length; i++)
            {
                var tm = tilemaps[i];
                if (tm == null || !tm.gameObject.activeInHierarchy || tm.gameObject.scene != gameObject.scene)
                    continue;

                tm.CompressBounds();
                Bounds local = tm.localBounds;
                if (local.size.x < 1f || local.size.y < 1f)
                    continue;

                Vector3 worldMin = tm.transform.TransformPoint(local.min);
                Vector3 worldMax = tm.transform.TransformPoint(local.max);
                Bounds b = new Bounds((worldMin + worldMax) * 0.5f, new Vector3(Mathf.Abs(worldMax.x - worldMin.x), Mathf.Abs(worldMax.y - worldMin.y), 1f));

                string n = tm.gameObject.name;
                bool isWallLike = n.IndexOf("Wall", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                  n.IndexOf("Cliff", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                  n.IndexOf("Border", System.StringComparison.OrdinalIgnoreCase) >= 0;
                if (isWallLike)
                    continue;

                // Priority 1: Exact playable Grass layer (e.g. "Layer 1 - Grass" in Hub, excluding "Stone Ground" cliff below)
                if (n.IndexOf("Grass", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (!foundGrass) { grassBounds = b; foundGrass = true; }
                    else grassBounds.Encapsulate(b);
                    continue;
                }

                // Priority 2: Floor/Ground layers for dungeons without Grass
                if (n.IndexOf("Floor", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Ground", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (!foundFloor) { floorBounds = b; foundFloor = true; }
                    else floorBounds.Encapsulate(b);
                }
            }

            // Image-based maps (such as Level 2) have no floor Tilemap, so use the map
            // background's world bounds as the playable rectangle.
            var spriteRenderers = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                SpriteRenderer renderer = spriteRenderers[i];
                if (renderer == null || !renderer.gameObject.activeInHierarchy || renderer.gameObject.scene != gameObject.scene || renderer.sprite == null)
                    continue;

                string objectName = renderer.gameObject.name;
                if (objectName.IndexOf("Map", System.StringComparison.OrdinalIgnoreCase) < 0 ||
                    renderer.bounds.size.x < 10f || renderer.bounds.size.y < 8f)
                    continue;

                if (!foundMapSprite) { mapSpriteBounds = renderer.bounds; foundMapSprite = true; }
                else mapSpriteBounds.Encapsulate(renderer.bounds);
            }

            if (foundGrass)
            {
                mapBounds = grassBounds;
                hasMapBounds = true;
            }
            else if (foundFloor)
            {
                mapBounds = floorBounds;
                hasMapBounds = true;
            }
            else if (foundMapSprite)
            {
                mapBounds = mapSpriteBounds;
                hasMapBounds = true;
            }
        }

        // Mô tả: Hủy hành động đang làm, dừng coroutine, xóa hiệu ứng và hủy đăng ký sự kiện.
        private void OnDisable()
        {
            CancelCurrentAction();
            StopAllCoroutines();
            SkillVfxLibrary.ReleaseOwned(transform);
            if (equipment != null)
                equipment.Changed -= RefreshActiveWeaponProfile;
            if (health != null)
            {
                health.Damaged -= OnPlayerDamaged;
                health.Died -= OnPlayerDied;
            }
        }

        // Mô tả: Chọn bộ sprite (WeaponVisualProfile) theo vũ khí đang cầm để nhân vật hiện đúng kiếm/cung khi đi, đánh.
        public void RefreshActiveWeaponProfile()
        {
            if (!UseVisualDatabase)
                return;

            ItemData mainHand = equipment != null ? equipment.GetEquipped(EquipmentSlot.MainHand) : null;
            if (mainHand == null && equipment != null)
            {
                // Fallback for legacy saves that still had a Bow in OffHand
                ItemData offHand = equipment.GetEquipped(EquipmentSlot.OffHand);
                if (offHand != null && offHand.Category == ItemCategory.Weapon)
                    mainHand = offHand;
            }

            var nextProfile = mainHand != null ? visualDatabase.FindProfile(mainHand.ItemId) : null;
            if (activeProfile == nextProfile) return;
            if (IsBusy && !isDead) CancelCurrentAction();
            activeProfile = nextProfile;
            normalAttackComboCount = 0;
            HideDetachedWeaponVisual();

            if (!IsBusy)
                ApplyLocomotionSprite(false, 1f);
        }

        // Mô tả: Phát hoạt ảnh thi triển phép một lần (khi không bận).
        public void PlayCastAnimation()
        {
            if (!UseVisualDatabase || IsBusy || visualDatabase.baseCast == null || visualDatabase.baseCast.Length == 0)
                return;

            StartActionCoroutine(PlayOneShotSequence(visualDatabase.baseCast, castFramesPerSecond, lastFacing.x < 0f, () => isCasting = true, () => isCasting = false));
        }

        // Mô tả: Hướng ngắm từ nhân vật tới con trỏ chuột trong thế giới (không có camera thì dùng hướng đang nhìn).
        public Vector2 GetAimDirection()
        {
#if UNITY_EDITOR
            if (EditorInputEnabled) return (EditorAimPoint - (Vector2)transform.position).normalized;
#endif
            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 mouseScreen = GetMouseScreenPosition();
                Vector3 mouseWorld = cam.ScreenToWorldPoint(mouseScreen);
                Vector2 delta = (Vector2)(mouseWorld - transform.position);
                if (delta.sqrMagnitude > 0.04f)
                    return delta.normalized;
            }

            return lastFacing.sqrMagnitude > 0.0001f ? lastFacing.normalized : Vector2.down;
        }

        // Mô tả: Bắn đạn kỹ năng đơn giản (gọi SpawnAnimatedSkillProjectile không có hoạt ảnh riêng).
        public void SpawnSkillProjectile(Vector2 direction, float projectileSpeed, int damage, Color tint, int maxHits = 1)
        {
            SpawnAnimatedSkillProjectile(direction, projectileSpeed, damage, attackKnockback, tint, maxHits, null, 12f, null, 14f);
        }

        // Mô tả: Bắn đạn kỹ năng kiểu cũ có hoạt ảnh và hiệu ứng trúng (PlayerArrowProjectile).
        public void SpawnAnimatedSkillProjectile(
            Vector2 direction,
            float projectileSpeed,
            int damage,
            float knockback,
            Color tint,
            int maxHits,
            string animResourcePath,
            float animFps,
            string impactResourcePath,
            float impactFps)
        {
            Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : lastFacing;
            Vector3 spawnPos = transform.position + (Vector3)(dir * 0.4f);
            int layerId = spriteRenderer != null ? spriteRenderer.sortingLayerID : 0;
            // Detached effects need the character's world order, not its order inside a SortingGroup.
            int order = SkillVfxLibrary.SortingOrder(spriteRenderer);

            PlayerArrowProjectile proj = PlayerArrowProjectile.Spawn(
                spawnPos,
                dir,
                projectileSpeed,
                damage,
                knockback,
                transform,
                null,
                tint,
                layerId,
                order,
                Mathf.Max(1, maxHits));

            Sprite[] frames = SkillVfxLibrary.GetFrames(animResourcePath);
            if (proj != null && (frames != null && frames.Length > 0 || !string.IsNullOrEmpty(impactResourcePath)))
                proj.ConfigureAnimation(frames, animFps, impactResourcePath, impactFps);
        }

        // Mô tả: Tạo hiệu ứng một lần tại vị trí nhân vật (có thể bám theo).
        public void SpawnVfxAtPlayer(string resourcePath, float fps, int orderOffset = 2, bool follow = false)
        {
            int layerId = spriteRenderer != null ? spriteRenderer.sortingLayerID : 0;
            int order = SkillVfxLibrary.SortingOrder(spriteRenderer) + orderOffset;
            SkillVfxLibrary.SpawnOneShot(resourcePath, transform.position, fps, layerId, order, 0f, false, follow ? transform : null);
        }

        // Mô tả: Tạo hiệu ứng hào quang 3 pha (bắt đầu/lặp/kết thúc) quanh nhân vật.
        public void SpawnPhasedAuraAtPlayer(string startPath, float startFps, string loopPath, float loopFps, string endPath, float endFps, float duration, int orderOffset = 2, bool follow = true)
        {
            int layerId = spriteRenderer != null ? spriteRenderer.sortingLayerID : 0;
            int order = SkillVfxLibrary.SortingOrder(spriteRenderer) + orderOffset;
            SkillVfxLibrary.SpawnPhasedAura(startPath, startFps, loopPath, loopFps, endPath, endFps, duration, follow ? transform : null, follow ? Vector3.zero : transform.position, layerId, order);
        }

        // Mô tả: Phát hoạt ảnh nhân vật khi dùng kỹ năng (SkillFX/Character/<id>_char); chém kiếm dùng hoạt ảnh kiếm theo hướng.
        public void PlaySkillCharacterAnimation(string skillId, Vector2 aimDir, float fps = 12f)
        {
            if (skillId == "sword_cleave")
            {
                PlaySkillPresentation(null, fps, 0, false, aimDir, null, directionalSword: true);
                return;
            }
            Sprite[] frames = SkillVfxLibrary.GetFrames("SkillFX/Character/" + skillId + "_char");
            if (frames != null && frames.Length > 0)
            {
                bool flipLeft = aimDir.x < -0.01f || (Mathf.Abs(aimDir.x) <= 0.01f && lastFacing.x < 0f);
                StartActionCoroutine(PlayOneShotSequence(frames, fps, flipLeft, () => isAttacking = true, () => isAttacking = false));
            }
            else
            {
                PlayCastAnimation();
            }
        }

        // Mô tả: Gây sát thương vùng quanh nhân vật.
        public int DealAreaSkillDamage(float radius, int damage, float knockback)
        {
            return DealAreaSkillDamageAt(transform.position, radius, damage, knockback);
        }

        // Mô tả: Kiểm tra đòn có trúng mục tiêu không bị tường chắn ở giữa (bỏ qua trigger, quái, bậc thang).
        private bool CanHitThroughWorld(Vector2 from, Vector2 to, Collider2D target)
        {
            foreach (var hit in Physics2D.LinecastAll(from, to))
            {
                var obstacle = hit.collider;
                if (obstacle == null || obstacle.isTrigger || obstacle == target
                    || obstacle.transform == transform || obstacle.transform.IsChildOf(transform)
                    || obstacle.GetComponentInParent<DungeonMerchant.Enemies.EnemyBrain>() != null
                    || obstacle.GetComponent<DungeonMerchant.World.CryptStairSurface>() != null) continue;
                if (obstacle.GetComponentInParent<PlayerHealth>() == null) return false;
            }
            return true;
        }

        // [TÌM] kỹ năng gây sát thương vùng
        // [TIM] ky nang gay sat thuong vung
        // [BC-SKILL][BC-COMBAT] Sát thương diện rộng của kỹ năng quanh một điểm.
        // Mô tả: Gây sát thương vùng tròn tại một điểm cho mọi đối tượng IDamageable (mỗi mục tiêu một lần),
        //   không xuyên tường; tạo hiệu ứng trúng theo profile. Trả về số mục tiêu trúng.
        public int DealAreaSkillDamageAt(Vector2 center, float radius, int damage, float knockback, SkillPresentationProfile presentation = null)
        {
            if (isDead || !isActiveAndEnabled) return 0;
            Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius);
            HashSet<int> damagedTargets = new HashSet<int>();
            foreach (Collider2D hit in hits)
            {
                if (hit == null || hit.transform == transform || hit.transform.IsChildOf(transform)
                    || !CanHitThroughWorld(center, hit.ClosestPoint(center), hit))
                    continue;

                MonoBehaviour[] behaviours = hit.GetComponentsInParent<MonoBehaviour>();
                foreach (MonoBehaviour behaviour in behaviours)
                {
                    if (!(behaviour is IDamageable damageable))
                        continue;

                    if (damagedTargets.Add(behaviour.GetInstanceID()))
                    {
                        Vector2 push = ((Vector2)hit.transform.position - center).normalized;
                        if (push.sqrMagnitude < 0.001f) push = lastFacing;
                        damageable.TakeDamage(damage, push, knockback);
                        presentation?.Impact(hit.ClosestPoint(center), spriteRenderer, transform);
                    }
                    break;
                }
            }
            return damagedTargets.Count;
        }

        // Mô tả: Điểm ngắm trên mặt đất theo chuột, giới hạn trong tầm maxRange quanh nhân vật.
        public Vector2 GetAimWorldPoint(float maxRange = 6.5f)
        {
#if UNITY_EDITOR
            if (EditorInputEnabled) return (Vector2)transform.position + Vector2.ClampMagnitude(EditorAimPoint - (Vector2)transform.position, maxRange);
#endif
            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 mouseWorld = cam.ScreenToWorldPoint(GetMouseScreenPosition());
                Vector2 delta = (Vector2)mouseWorld - (Vector2)transform.position;
                if (delta.sqrMagnitude > 0.01f)
                {
                    if (delta.magnitude > maxRange)
                        delta = delta.normalized * maxRange;
                    return (Vector2)transform.position + delta;
                }
            }
            Vector2 dir = lastFacing.sqrMagnitude > 0.0001f ? lastFacing.normalized : Vector2.down;
            return (Vector2)transform.position + dir * Mathf.Min(3.5f, maxRange);
        }

        // Mô tả: Bắn mũi tên vũ khí theo hướng với sprite tên của cung đang cầm.
        public void SpawnWeaponArrowProjectile(Vector2 direction, float projectileSpeed, int damage, float knockback, Color tint, int maxHits = 1)
        {
            Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : lastFacing;
            Vector3 spawnPos = transform.position + (Vector3)(dir * 0.4f);
            int layerId = spriteRenderer != null ? spriteRenderer.sortingLayerID : 0;
            int order = SkillVfxLibrary.SortingOrder(spriteRenderer);
            Sprite arrowSprite = activeProfile != null ? activeProfile.customArrowSprite : null;

            PlayerArrowProjectile.Spawn(
                spawnPos,
                dir,
                projectileSpeed,
                damage,
                knockback,
                transform,
                arrowSprite,
                tint,
                layerId,
                order,
                Mathf.Max(1, maxHits));
        }

        // Mô tả: Chém vòng cung bằng kiếm: gây sát thương vùng phía trước và phát hoạt ảnh chém.
        public void ExecuteSwordArcSlash(Vector2 direction, float radius, int damage, float knockback)
        {
            Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : lastFacing;
            lastFacing = dir;
            Vector2 center = (Vector2)transform.position + dir * (radius * 0.55f);
            DealAreaSkillDamageAt(center, radius, damage, knockback);
            PlaySkillCharacterAnimation("sword_cleave", dir, 13f);
        }

        // Mô tả: Kỹ năng lướt chém kiếm: bắt đầu coroutine lướt tới trước và chém.
        public void ExecuteSwordDashStrike(Vector2 direction, float dashDistance, float hitRadius, int damage, float knockback, SkillPresentationProfile presentation = null)
        {
            Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : lastFacing;
            lastFacing = dir;
            StartActionCoroutine(PlaySwordDashCoroutine(dir, dashDistance, hitRadius, damage, knockback, presentation));
        }

        // Mô tả: Lướt chém: nhân vật lao theo hướng một đoạn (dừng khi chạm tường), để lại bóng mờ,
        //   gây sát thương các mục tiêu dọc đường lướt (mỗi mục tiêu một lần).
        private IEnumerator PlaySwordDashCoroutine(Vector2 dir, float dashDistance, float hitRadius, int damage, float knockback, SkillPresentationProfile presentation)
        {
            isAttacking = true;
            isSprinting = false;
            bool flipLeft = dir.x < -0.01f;
            Sprite[] charFrames = SkillVfxLibrary.GetFrames("SkillFX/Character/sword_dash_char");
            int layerId = spriteRenderer != null ? spriteRenderer.sortingLayerID : 0;
            int order = SkillVfxLibrary.SortingOrder(spriteRenderer);

            isSkillMotion = true;
            const float duration = 0.28f;
            float elapsed = 0f;
            float stepSpeed = dashDistance / duration;
            var hitIds = new HashSet<int>();
            int ghostStep = 0;

            float streakAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            if (presentation != null) SkillVfxLibrary.SpawnClip(presentation.cast, transform.position, spriteRenderer, transform, transform, streakAngle, duration: duration);
            else SkillVfxLibrary.SpawnOneShot("SkillFX/FX/fx_sword_dash_streak", transform.position, 14f, layerId, order + 1, streakAngle, false, transform, (Vector3)(-dir * 0.25f));

            while (elapsed < duration)
            {
                float dt = Mathf.Min(Time.deltaTime, duration - elapsed);
                if (dt <= 0f) { yield return null; continue; }
                elapsed += dt;
                float t = Mathf.Clamp01(elapsed / duration);

                if (spriteRenderer != null && charFrames != null && charFrames.Length > 0)
                {
                    spriteRenderer.flipX = flipLeft;
                    int fIdx = Mathf.Clamp(Mathf.FloorToInt(t * charFrames.Length), 0, charFrames.Length - 1);
                    spriteRenderer.sprite = charFrames[fIdx];
                }

                while (ghostStep < 3 && t >= (ghostStep + 1) * 0.24f)
                {
                    var ghost = SkillVfxLibrary.SpawnGhostFrame("SkillFX/FX/fx_sword_dash_afterimage", ghostStep, transform.position, 0.24f, layerId, order - 1, flipLeft);
                    if (ghost != null) ghost.Owner = transform;
                    ghostStep++;
                }

                Vector2 nextPos = (Vector2)transform.position + dir * (stepSpeed * dt);
                if (hasMapBounds)
                {
                    nextPos.x = Mathf.Clamp(nextPos.x, mapBounds.min.x + mapEdgePadding, mapBounds.max.x - mapEdgePadding);
                    nextPos.y = Mathf.Clamp(nextPos.y, mapBounds.min.y + mapBottomPadding, mapBounds.max.y - mapEdgePadding);
                }
                MoveSkillPosition(nextPos);
                nextPos = body != null ? body.position : (Vector2)transform.position;

                Collider2D[] hits = Physics2D.OverlapCircleAll(nextPos, hitRadius);
                foreach (Collider2D hit in hits)
                {
                    if (hit == null || hit.transform == transform || hit.transform.IsChildOf(transform)
                        || !CanHitThroughWorld(nextPos, hit.ClosestPoint(nextPos), hit))
                        continue;
                    MonoBehaviour[] behaviours = hit.GetComponentsInParent<MonoBehaviour>();
                    foreach (MonoBehaviour behaviour in behaviours)
                    {
                        if (!(behaviour is IDamageable damageable)) continue;
                        if (hitIds.Add(behaviour.GetInstanceID()))
                        {
                            damageable.TakeDamage(damage, dir, knockback);
                            presentation?.Impact(hit.ClosestPoint(nextPos), spriteRenderer, transform);
                        }
                        break;
                    }
                }
                yield return null;
            }

            if (spriteRenderer != null) spriteRenderer.flipX = false;
            isAttacking = false;
            isSkillMotion = false;
            ApplyLocomotionSprite(false, 1f);
        }

        // Mô tả: Kỹ năng xoáy kiếm: bắt đầu coroutine xoay nhiều nhịp.
        public void ExecuteSwordWhirlwind(int hitsCount, float radius, int damagePerHit, float knockback, SkillPresentationProfile presentation = null)
        {
            StartActionCoroutine(PlaySwordWhirlwindCoroutine(Mathf.Max(1, hitsCount), radius, damagePerHit, knockback, presentation));
        }

        // Mô tả: Xoáy kiếm: xoay tại chỗ hitsCount nhịp (0.16s/nhịp), mỗi nhịp gây sát thương vùng tròn quanh nhân vật, kèm hiệu ứng lốc.
        private IEnumerator PlaySwordWhirlwindCoroutine(int hitsCount, float radius, int damagePerHit, float knockback, SkillPresentationProfile presentation)
        {
            isAttacking = true;
            isSprinting = false;
            Vector2 castFacing = lastFacing.sqrMagnitude > 0.0001f ? lastFacing.normalized : Vector2.down;
            Sprite[] charFrames = GetSwordSkillFrames();
            float tickInterval = 0.16f;
            float totalDuration = hitsCount * tickInterval;
            float elapsed = 0f;
            int ticksDone = 0;

            whirlwindBack = SwordSkillVfx.SpawnWhirlwind(spriteRenderer, transform, radius, totalDuration, castFacing, false);
            whirlwindFront = SwordSkillVfx.SpawnWhirlwind(spriteRenderer, transform, radius, totalDuration, castFacing, true);
            whirlwindBackLease = whirlwindBack.Lease;
            whirlwindFrontLease = whirlwindFront.Lease;
            if (presentation != null) SkillVfxLibrary.SpawnClip(presentation.ground, transform.position, spriteRenderer, transform, transform, width: radius * 2f, duration: totalDuration);
            while (elapsed < totalDuration || ticksDone < hitsCount)
            {
                if (spriteRenderer != null && charFrames != null && charFrames.Length > 0)
                {
                    // Spin: the slash plays once per turn and the body turns to face each side.
                    float angle = -elapsed / SwordSkillVfx.RotationDuration * Mathf.PI * 2f;
                    Vector2 facing = new Vector2(castFacing.x * Mathf.Cos(angle) - castFacing.y * Mathf.Sin(angle),
                        castFacing.x * Mathf.Sin(angle) + castFacing.y * Mathf.Cos(angle));
                    spriteRenderer.flipX = SlashFacesLeft(facing);
                    int frame = Mathf.FloorToInt(elapsed / SwordSkillVfx.RotationDuration * charFrames.Length) % charFrames.Length;
                    spriteRenderer.sprite = charFrames[frame];
                }
                while (elapsed >= ticksDone * tickInterval && ticksDone < hitsCount && Time.deltaTime > 0f)
                {
                    DealAreaSkillDamageAt(transform.position, radius, damagePerHit, knockback, presentation);
                    ticksDone++;
                }
                elapsed += Time.deltaTime;
                yield return null;
            }
            if (spriteRenderer != null)
                spriteRenderer.flipX = false;
            StopWhirlwindVfx(true);
            lastFacing = castFacing;
            isAttacking = false;
            isSkillMotion = false;
            ApplyLocomotionSprite(false, 1f);
        }

        // Mô tả: Chiêu chuột phải của cung: lùi nhanh về sau (có bóng mờ) và bắn một mũi tên về hướng ngắm.
        public void ExecuteBowBackstepShot(Vector2 aimDir, float projectileSpeed, int damage, float knockback, Color tint, SkillPresentationProfile presentation = null)
        {
            Vector2 dir = aimDir.sqrMagnitude > 0.0001f ? aimDir.normalized : lastFacing;
            lastFacing = dir;
            int layerId = spriteRenderer != null ? spriteRenderer.sortingLayerID : 0;
            int order = SkillVfxLibrary.SortingOrder(spriteRenderer);
            bool flipLeft = dir.x < -0.01f;

            if (presentation == null) SkillVfxLibrary.SpawnOneShot("SkillFX/FX/fx_bow_backstep_chevron", transform.position, 14f, layerId, order + 1, 0f, flipLeft);
            var ghost = SkillVfxLibrary.SpawnGhostFrame("SkillFX/FX/fx_bow_backstep_afterimage", 0, transform.position, 0.28f, layerId, order - 1, flipLeft);
            if (ghost != null) ghost.Owner = transform;
            if (presentation != null && presentation.projectile != null && presentation.projectile.IsValid)
            {
                var arrow = PlayerArrowProjectile.Spawn(transform.position + (Vector3)(dir * 0.4f), dir, projectileSpeed, damage, knockback, transform, null, tint, layerId, order, 1);
                arrow.ConfigurePresentation(presentation);
                SkillVfxLibrary.SpawnClip(presentation.cast, transform.position, spriteRenderer, transform);
            }
            else SpawnAnimatedSkillProjectile(dir, projectileSpeed, damage, knockback, tint, 1, "SkillFX/FX/fx_bow_backstep_arrow", 12f, null, 14f);
            StartActionCoroutine(PlayBackstepCoroutine(-dir, 1.85f, flipLeft));
        }

        // Mô tả: Di chuyển lùi trong 0.26 giây với hoạt ảnh lùi bắn (không xuyên tường).
        private IEnumerator PlayBackstepCoroutine(Vector2 backDir, float distance, bool flipLeft)
        {
            isDodging = true;
            isSkillMotion = true;
            Sprite[] charFrames = SkillVfxLibrary.GetFrames("SkillFX/Character/bow_backstep_char");
            const float duration = 0.26f;
            float elapsed = 0f;
            float moveSpeed = distance / duration;
            while (elapsed < duration)
            {
                float dt = Mathf.Min(Time.deltaTime, duration - elapsed);
                if (dt <= 0f) { yield return null; continue; }
                elapsed += dt;
                if (spriteRenderer != null && charFrames != null && charFrames.Length > 0)
                {
                    spriteRenderer.flipX = flipLeft;
                    int fIdx = Mathf.Clamp(Mathf.FloorToInt((elapsed / duration) * charFrames.Length), 0, charFrames.Length - 1);
                    spriteRenderer.sprite = charFrames[fIdx];
                }
                Vector2 nextPos = (Vector2)transform.position + backDir * (moveSpeed * dt);
                if (hasMapBounds)
                {
                    nextPos.x = Mathf.Clamp(nextPos.x, mapBounds.min.x + mapEdgePadding, mapBounds.max.x - mapEdgePadding);
                    nextPos.y = Mathf.Clamp(nextPos.y, mapBounds.min.y + mapBottomPadding, mapBounds.max.y - mapEdgePadding);
                }
                MoveSkillPosition(nextPos);
                yield return null;
            }
            if (spriteRenderer != null) spriteRenderer.flipX = false;
            isDodging = false;
            isSkillMotion = false;
            ApplyLocomotionSprite(false, 1f);
        }

        // Mô tả: Kỹ năng mưa tên: phát hoạt ảnh bắn lên trời rồi cho tên rơi nhiều đợt xuống vùng mục tiêu.
        public void ExecuteBowArrowRain(Vector2 targetCenter, int waves, float radius, int damagePerWave, float knockback, Color tint, SkillPresentationProfile presentation = null, bool playAnimation = true)
        {
            Vector2 aimDir = targetCenter - (Vector2)transform.position;
            if (playAnimation) PlaySkillCharacterAnimation("bow_soul_rain", aimDir, 13f);
            StartCoroutine(PlayBowArrowRainCoroutine(targetCenter, Mathf.Max(1, waves), radius, damagePerWave, knockback, tint, presentation));
        }

        // Mô tả: Di chuyển nhân vật trong kỹ năng bằng Rigidbody2D.Cast để dừng trước vật cản.
        private void MoveSkillPosition(Vector2 next)
        {
            if (body == null) { transform.position = new Vector3(next.x,next.y,transform.position.z); return; }
            Vector2 delta=next-body.position;
            float distance=delta.magnitude;
            if(distance>0.0001f)
            {
                var filter=new ContactFilter2D { useTriggers=false };
                filter.SetLayerMask(Physics2D.GetLayerCollisionMask(gameObject.layer));
                int count=body.Cast(delta/distance,filter,skillMotionHits,distance);
                for(int i=0;i<count;i++)
                    if(skillMotionHits[i].collider!=null && skillMotionHits[i].normal.sqrMagnitude>0f)
                        distance=Mathf.Min(distance,Mathf.Max(0f,skillMotionHits[i].distance-0.01f));
                next=body.position+delta.normalized*distance;
            }
            body.position=next;
        }

        // Mô tả: Mưa tên: bắn một mũi tên trang trí bay lên, hiện vòng vùng rơi,
        //   sau đó từng đợt tên rơi gây sát thương vùng (cách nhau 0.26 giây).
        private IEnumerator PlayBowArrowRainCoroutine(Vector2 targetCenter, int waves, float radius, int damagePerWave, float knockback, Color tint, SkillPresentationProfile presentation)
        {
            int layerId = spriteRenderer != null ? spriteRenderer.sortingLayerID : 0;
            int order = SkillVfxLibrary.SortingOrder(spriteRenderer) + 2;
            var rising = PlayerArrowProjectile.Spawn(transform.position + new Vector3(0f, 0.35f), Vector2.up, 7.5f, 0, 0f, transform, null, tint, layerId, order, 1, 0.24f);
            rising.ConfigureAnimation(SkillVfxLibrary.GetFrames("SkillFX/FX/fx_bow_soul_rain_rising_arrow"), 12f, "SkillFX/FX/fx_bow_soul_rain_sky_burst", 14f, true, true);
            rising.MakeDecorative();
            float total = 0.18f + (waves - 1) * 0.26f + 0.20f;
            var ring = presentation != null ? SkillVfxLibrary.SpawnClip(presentation.ground, targetCenter, spriteRenderer, transform, width: radius * 2f, duration: total)
                : SkillVfxLibrary.SpawnPhasedAura(null, 8f, "SkillFX/FX/fx_bow_soul_rain_ground_ring", 8f, null, 8f, total, null, targetCenter, layerId, order - 2);
            if (ring != null) ring.Owner = transform;
            Sprite[] cyan = SkillVfxLibrary.GetFrames("SkillFX/FX/fx_bow_soul_rain_falling_arrow_cyan");
            Sprite[] violet = SkillVfxLibrary.GetFrames("SkillFX/FX/fx_bow_soul_rain_falling_arrow_violet");
            Vector2 dir = new Vector2(-0.41f, -0.91f).normalized;
            float elapsed = 0f;
            int spawned = 0, landed = 0;
            while (landed < waves)
            {
                if (isDead || !isActiveAndEnabled) yield break;
                if (Time.deltaTime > 0f)
                {
                    while (spawned < waves && elapsed >= 0.18f + spawned * 0.26f)
                    {
                        float late = elapsed - (0.18f + spawned * 0.26f);
                        for (int a = 0; a < 5; a++)
                        {
                            Vector2 impact = targetCenter + UnityEngine.Random.insideUnitCircle * (radius * 0.78f);
                            float flight = Mathf.Max(0.001f, 0.20f - late);
                            var arrow = PlayerArrowProjectile.Spawn((Vector3)(impact - dir * (13f * flight)), dir, 13f, 0, 0f, transform, null, tint, layerId, order, 1, flight);
                            if (presentation != null && presentation.projectile != null && presentation.projectile.IsValid)
                                arrow.ConfigurePresentation(presentation, (spawned + a) % 2 != 0);
                            else arrow.ConfigureAnimation((spawned + a) % 2 == 0 ? cyan : violet, 12f, "SkillFX/FX/fx_bow_soul_rain_impact", 16f, true, true);
                            arrow.MakeDecorative(true);
                        }
                        spawned++;
                    }
                    while (landed < waves && elapsed >= 0.38f + landed * 0.26f)
                    {
                        DealAreaSkillDamageAt(targetCenter, radius, damagePerWave, knockback, presentation);
                        landed++;
                    }
                    elapsed += Time.deltaTime;
                }
                yield return null;
            }
        }

        // [TÌM] đọc input người chơi | xử lý phím bấm
        // [TIM] doc input nguoi choi | xu ly phim bam
        // [BC-INPUT][BC-MOVE] Update: ĐỌC input mỗi frame (di chuyển, đổi vũ khí, né, nhảy, đánh). Không di chuyển ở đây - phần vật lý chạy trong FixedUpdate.
        // Mô tả: Đọc input mỗi khung hình (Input System qua GameInputService): bị khóa khi chết, mất focus hoặc đang mở UI.
        //   Cập nhật hướng nhìn, chạy nhanh, hoạt ảnh đi; xử lý đổi vũ khí, lăn né, nhảy,
        //   chiêu chuột phải (TryUseWeaponAction) và đánh thường chuột trái (không khi chuột trên UI/đang ngắm kỹ năng).
        private void Update()
        {
            bool acceptsInput = Application.isFocused;
#if UNITY_EDITOR
            acceptsInput |= EditorInputEnabled;
#endif
            if (isDead || !acceptsInput)
            {
                movement = Vector2.zero;
                isSprinting = false;
                TrackDoubleTapSprint(Vector2.zero);
                return;
            }

            if (DungeonMerchant.Core.WorldInputGate.Blocked)
            {
                movement = Vector2.zero;
                isSprinting = false;
                TrackDoubleTapSprint(Vector2.zero);
                if (!UseVisualDatabase && !isAttacking && animator != null)
                    animator.speed = 0f;
                else if (UseVisualDatabase && !IsBusy)
                    ApplyLocomotionSprite(false, 1f);
                return;
            }

            movement = DungeonMerchant.Core.GameInputService.Movement;
#if UNITY_EDITOR
            if (EditorInputEnabled) movement = EditorMovement;
#endif
            movement = Vector2.ClampMagnitude(movement, 1f);
            // Track taps every frame, even while busy, so a tap during an attack still counts.
            TrackDoubleTapSprint(movement);

            if (!IsBusy)
            {
                bool isMoving = movement.sqrMagnitude > 0.0001f;
                UpdateSprintState(isMoving);

                if (isMoving)
                {
                    Vector2 facing = ResolveLocomotionFacing(movement, lastFacing);

                    if (facing != lastFacing)
                    {
                        lastFacing = facing;
                        if (!UseVisualDatabase && animator != null)
                        {
                            float phase = Mathf.Repeat(animator.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f);
                            animator.Play(GetFacingState(facing), 0, phase);
                            UpdateWeaponFacing(facing);
                        }
                    }
                }

                float stairSpeed = DungeonMerchant.World.CryptStairSurface.SpeedMultiplier(body.position, movement, gameObject.scene);
                if (UseVisualDatabase)
                {
                    ApplyLocomotionSprite(isMoving, stairSpeed);
                }
                else if (animator != null)
                {
                    animator.speed = isMoving ? stairSpeed * (isSprinting ? sprintSpeedMultiplier : 1f) : 0f;
                }

                // X or Mouse Wheel = Instant Weapon Swap (Vũ khí 1 <-> Vũ khí 2)
                if (equipment != null && WeaponSwapPressedThisFrame())
                {
                    equipment.SwapWeapons();
                }

                // Left Shift = Dodge / Roll
                if (UseVisualDatabase && DodgePressedThisFrame() && Time.time >= nextDodgeTime &&
                    visualDatabase.baseDodge != null && visualDatabase.baseDodge.Length > 0)
                {
                    BeginDodge();
                    return;
                }

                // Space = Jump
                if (UseVisualDatabase && JumpPressedThisFrame() && Time.time >= nextJumpTime)
                {
                    BeginJump();
                    return;
                }

                // Right click uses the held weapon's innate action; targeting consumes cancellation first.
                if (RightMousePressedThisFrame() && skillCaster != null && skillCaster.TryUseWeaponAction())
                    return;

                // Left Click = Attack (Sword slash / Bow shoot / Unarmed punch)
                bool attackPressed = LeftMousePressedThisFrame();
#if UNITY_EDITOR
                if (EditorInputEnabled) attackPressed = EditorAttackHeld;
#endif
                if (attackPressed && !PlayerGroundTargeting.BlocksPrimaryAttack &&
                    (UnityEngine.EventSystems.EventSystem.current == null ||
                     !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()))
                {
                    BeginAttack();
                }
            }
            else
            {
                isSprinting = false;
            }
        }

        // [TÌM] chạy nhanh người chơi
        // [TIM] chay nhanh nguoi choi
        // [BC-MOVE][BC-STATS] Chạy nhanh (giữ Ctrl hoặc nhấn đúp hướng) tiêu hao Thể lực theo thời gian.
        // Mô tả: Bật/tắt chạy nhanh: cần giữ phím chạy (hoặc nhấn đúp) và đủ thể lực; trừ thể lực theo thời gian khi chạy.
        private void UpdateSprintState(bool isMoving)
        {
            // Active sprint: hold the Sprint key (Ctrl) while moving, or double-tap a move direction
            // and keep holding it. Passive speed buffs from potions never trigger sprint.
            if (!isMoving || !(SprintHeld() || tapSprintLatched))
            {
                isSprinting = false;
                return;
            }

            if (stats == null || sprintStaminaPerSecond <= 0f)
            {
                isSprinting = true;
                return;
            }

            if (!isSprinting && !stats.HasStamina(sprintMinStaminaToStart))
            {
                isSprinting = false;
                // Out of stamina ends a double-tap sprint; the player taps again once recovered.
                tapSprintLatched = false;
                return;
            }

            float cost = sprintStaminaPerSecond * Time.deltaTime;
            isSprinting = stats.TrySpendStamina(cost, 0.55f);
            if (!isSprinting) tapSprintLatched = false;
        }

        [System.Flags]
        private enum MoveTapDirection { None = 0, Up = 1, Down = 2, Left = 4, Right = 8 }

        // Mô tả: Phát hiện nhấn đúp phím hướng để bật chạy nhanh không cần giữ Shift.
        /// <summary>
        /// Latches sprint when the same move direction is pressed twice within
        /// <see cref="doubleTapSprintWindow"/>. The latch lasts until all movement is released.
        /// Reads the Move vector, so rebinds and gamepad sticks work too.
        /// </summary>
        private void TrackDoubleTapSprint(Vector2 move)
        {
            const float pressThreshold = 0.5f;
            MoveTapDirection held = MoveTapDirection.None;
            if (move.y > pressThreshold) held |= MoveTapDirection.Up;
            if (move.y < -pressThreshold) held |= MoveTapDirection.Down;
            if (move.x < -pressThreshold) held |= MoveTapDirection.Left;
            if (move.x > pressThreshold) held |= MoveTapDirection.Right;

            if (held == MoveTapDirection.None)
                tapSprintLatched = false;

            MoveTapDirection pressedNow = held & ~heldMoveDirections;
            if (pressedNow != MoveTapDirection.None && doubleTapSprintWindow > 0f)
            {
                float now = Time.unscaledTime;
                if ((pressedNow & lastTapDirection) != 0 && now - lastTapTime <= doubleTapSprintWindow)
                {
                    tapSprintLatched = true;
                    lastTapDirection = MoveTapDirection.None; // a third tap must not chain from this one
                }
                else
                {
                    lastTapDirection = pressedNow;
                    lastTapTime = now;
                }
            }

            heldMoveDirections = held;
        }

        // [TÌM] di chuyển nhân vật | di chuyển người chơi
        // [TIM] di chuyen nhan vat | di chuyen nguoi choi
        // [BC-MOVE][BC-PHYSICS] FixedUpdate: DI CHUYỂN bằng Rigidbody2D.linearVelocity. Thứ tự ưu tiên: bị đẩy lùi > lướt né > nhảy > đứng yên khi đánh > đi/chạy.
        // Mô tả: Di chuyển vật lý trong FixedUpdate bằng Rigidbody2D.linearVelocity:
        //   ưu tiên đẩy lùi → lăn né → nhảy → đứng yên khi đánh/thi triển → đi/chạy (nhân hệ số bậc thang).
        //   Luôn kẹp trong giới hạn bản đồ.
        private void FixedUpdate()
        {
            if (isDead || DungeonMerchant.Core.WorldInputGate.Blocked)
            {
                movement = Vector2.zero;
                body.linearVelocity = Vector2.zero;
                return;
            }

            float moveSpeed = GetMovementSpeed();
            if (isSkillMotion) { body.linearVelocity = Vector2.zero; return; }
            if (!isDodging && Time.time < knockbackUntil)
            {
                float remaining = Mathf.Clamp01((knockbackUntil - Time.time) / Mathf.Max(0.01f, knockbackDuration));
                body.linearVelocity = knockbackVelocity * remaining;
                ClampInsideMapBounds();
                return;
            }
            if (isDodging)
            {
                body.linearVelocity = dodgeDirection * (moveSpeed * dodgeSpeedMultiplier);
                ClampInsideMapBounds();
                return;
            }

            if (isJumping)
            {
                body.linearVelocity = jumpDirection * (moveSpeed * jumpSpeedMultiplier);
                ClampInsideMapBounds();
                return;
            }

            if (isAttacking || isCasting)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            float stairSpeed = DungeonMerchant.World.CryptStairSurface.SpeedMultiplier(body.position, movement, gameObject.scene);
            body.linearVelocity = GetLocomotionVelocity(stairSpeed);
            ClampInsideMapBounds();
        }

        // Mô tả: Tốc độ đi = tốc độ gốc + phần tốc chạy cộng thêm từ chỉ số + thưởng khi tay không.
        private float GetMovementSpeed()
        {
            float bonusSpeed = stats != null ? Mathf.Max(0f, stats.MoveSpeed - stats.BaseMoveSpeed) : 0f;
            float unarmedBonus = activeProfile == null ? unarmedSpeedBonus : 0f;
            return Mathf.Max(0.1f, speed + bonusSpeed + unarmedBonus);
        }

        // [TÌM] tốc độ di chuyển | tính vận tốc nhân vật
        // [TIM] toc do di chuyen | tinh van toc nhan vat
        // [BC-MOVE] Vận tốc = hướng input (giới hạn độ dài 1 để đi chéo không nhanh hơn) x tốc độ x hệ số chạy nhanh x hệ số bề mặt (cầu thang).
        // Mô tả: Vận tốc di chuyển từ input (đã chuẩn hóa) × tốc độ (× hệ số chạy nhanh) × hệ số mặt đường.
        private Vector2 GetLocomotionVelocity(float surfaceMultiplier)
        {
            // Enforce Euclidean speed at the physics boundary, regardless of input source:
            // (1, 1) becomes (1/sqrt(2), 1/sqrt(2)), not a sqrt(2) speed bonus.
            // Preserve sub-unit analog input; another diagonal penalty would slow it twice.
            Vector2 input = Vector2.ClampMagnitude(movement, 1f);
            float gaitSpeed = GetMovementSpeed() * (isSprinting ? sprintSpeedMultiplier : 1f);
            return input * (gaitSpeed * Mathf.Max(0f, surfaceMultiplier));
        }

        // [TÌM] giới hạn biên bản đồ
        // [TIM] gioi han bien ban do
        // [BC-PHYSICS] Giữ nhân vật luôn nằm trong biên bản đồ.
        // Mô tả: Giữ nhân vật trong khung giới hạn bản đồ (có lề).
        private void ClampInsideMapBounds()
        {
            if (!hasMapBounds || body == null)
                return;

            float minX = mapBounds.min.x + mapEdgePadding;
            float maxX = mapBounds.max.x - mapEdgePadding;
            float minY = mapBounds.min.y + mapBottomPadding;
            float maxY = mapBounds.max.y - mapEdgePadding;
            if (minX >= maxX || minY >= maxY)
                return;

            Vector2 pos = body.position;
            float clampedX = Mathf.Clamp(pos.x, minX, maxX);
            float clampedY = Mathf.Clamp(pos.y, minY, maxY);
            if (!Mathf.Approximately(pos.x, clampedX) || !Mathf.Approximately(pos.y, clampedY))
            {
                body.position = new Vector2(clampedX, clampedY);
                Vector2 vel = body.linearVelocity;
                if ((clampedX <= minX && vel.x < 0f) || (clampedX >= maxX && vel.x > 0f)) vel.x = 0f;
                if ((clampedY <= minY && vel.y < 0f) || (clampedY >= maxY && vel.y > 0f)) vel.y = 0f;
                body.linearVelocity = vel;
            }
        }

        // Mô tả: Cập nhật sprite đi/đứng theo thời gian khung hình.
        private void ApplyLocomotionSprite(bool isMoving, float speedMultiplier)
        {
            UpdateLocomotionSprite(isMoving, speedMultiplier, Time.deltaTime);
        }

        // [TÌM] animation người chơi | hoạt ảnh nhân vật
        // [TIM] animation nguoi choi | hoat anh nhan vat
        // [BC-ANIMATION] Animation đi/chạy 4 hướng bằng sprite sheet của vũ khí đang cầm (PlayerWeaponVisualDatabase), tự đổi frame theo thời gian.
        // Mô tả: Chọn khung hình đi/chạy/đứng 4 hướng theo vũ khí và tốc độ; đứng yên thì phát hoạt ảnh nghỉ.
        private void UpdateLocomotionSprite(bool isMoving, float speedMultiplier, float deltaTime)
        {
            if (spriteRenderer == null || visualDatabase == null)
                return;

            spriteRenderer.flipX = false;

            Sprite[] walkSheet = GetActiveWalk4Dir();
            if (isMoving)
            {
                idleAnimTimer = 0f;
                // FPS is authored for a four-frame stride. Longer sheets get more samples,
                // rather than a slower stride. Buffs, analog input and stairs follow movement speed.
                float unarmedBonus = activeProfile == null ? unarmedSpeedBonus : 0f;
                float referenceSpeed = Mathf.Max(0.1f, speed + unarmedBonus);
                float referenceGaitSpeed = referenceSpeed * (isSprinting ? sprintSpeedMultiplier : 1f);
                float pace = GetLocomotionVelocity(speedMultiplier).magnitude / referenceGaitSpeed;
                float cyclesPerSecond = (isSprinting ? runFramesPerSecond : walkFramesPerSecond) / 4f;
                locomotionPhase = (locomotionPhase + Mathf.Max(0f, deltaTime) * cyclesPerSecond * pace) % 1d;
                Vector2 facing = GetCardinalFacing(lastFacing);
                Sprite[] sheet = walkSheet;
                bool directional = true;
                if (isSprinting)
                {
                    Sprite[] run4DirSheet = GetActiveRun4Dir();
                    if (HasDirectionalStride(run4DirSheet))
                    {
                        sheet = run4DirSheet;
                    }
                    else if (facing.x != 0f)
                    {
                        Sprite[] runSheet = GetActiveRunSprites();
                        if (runSheet != null && runSheet.Length > 0)
                        {
                            sheet = runSheet;
                            directional = false;
                            spriteRenderer.flipX = facing.x < 0f;
                        }
                    }
                }
                // Two-pose directional run sheets pop between extremes. Prefer the complete
                // four-pose walk stride at sprint cadence until full run artwork is available.
                if (sheet != null && (!directional || HasDirectionalStride(sheet)))
                {
                    int framesPerDirection = directional ? sheet.Length / 4 : sheet.Length;
                    int offset = directional ? GetDirectionIndex(facing) * framesPerDirection : 0;
                    int frameIndex = (int)(locomotionPhase * framesPerDirection + 0.00001d) % framesPerDirection;
                    Sprite frame = sheet[offset + frameIndex];
                    if (frame != null)
                        spriteRenderer.sprite = frame;
                }
                return;
            }

            if (activeProfile == null && GetCardinalFacing(lastFacing) == Vector2.down &&
                visualDatabase.baseIdle != null && visualDatabase.baseIdle.Length > 0)
            {
                idleAnimTimer += Mathf.Max(0f, deltaTime) * idleFramesPerSecond;
                int idleIndex = Mathf.FloorToInt(idleAnimTimer) % visualDatabase.baseIdle.Length;
                Sprite frame = visualDatabase.baseIdle[idleIndex];
                if (frame != null)
                    spriteRenderer.sprite = frame;
                return;
            }

            if (HasDirectionalStride(walkSheet))
            {
                int framesPerDirection = walkSheet.Length / 4;
                int dirIndex = GetDirectionIndex(GetCardinalFacing(lastFacing));
                Sprite standFrame = walkSheet[dirIndex * framesPerDirection + framesPerDirection / 4];
                if (standFrame == null)
                    standFrame = walkSheet[dirIndex * framesPerDirection];
                if (standFrame != null)
                    spriteRenderer.sprite = standFrame;
            }
        }

        // Mô tả: Bảng sprite đi 4 hướng của vũ khí hiện tại (không có thì dùng của nhân vật gốc).
        private Sprite[] GetActiveWalk4Dir()
        {
            if (activeProfile != null && HasDirectionalStride(activeProfile.walk4Dir))
                return activeProfile.walk4Dir;
            return visualDatabase != null ? visualDatabase.baseWalk4Dir : null;
        }

        // Mô tả: Bảng sprite đi có đủ 4 hướng (≥16 khung, chia hết cho 4) không.
        private static bool HasDirectionalStride(Sprite[] sheet)
        {
            return sheet != null && sheet.Length >= 16 && sheet.Length % 4 == 0;
        }

        // Mô tả: Đổi input di chuyển thành 1 trong 4 hướng, có độ trễ chuyển trục để không giật khi đi chéo.
        private static Vector2 ResolveLocomotionFacing(Vector2 input, Vector2 previous)
        {
            if (input.sqrMagnitude < 0.0001f) return GetCardinalFacing(previous);
            float x = Mathf.Abs(input.x), y = Mathf.Abs(input.y);
            // Keep the previous axis near the diagonal, including exact keyboard diagonals.
            // A clear turn still responds immediately; analog noise cannot alternate the rows.
            const float axisHysteresis = 0.15f;
            bool wasHorizontal = Mathf.Abs(previous.x) > Mathf.Abs(previous.y);
            bool horizontal = y <= 0.0001f || (x > 0.0001f && (wasHorizontal ? x >= y - axisHysteresis : x > y + axisHysteresis));
            return horizontal ? new Vector2(Mathf.Sign(input.x), 0f) : new Vector2(0f, Mathf.Sign(input.y));
        }

        // Mô tả: Bảng sprite chạy nhanh 4 hướng (nếu có).
        private Sprite[] GetActiveRun4Dir()
        {
            if (activeProfile != null && activeProfile.run4Dir != null && activeProfile.run4Dir.Length >= 8)
                return activeProfile.run4Dir;
            if (activeProfile == null && visualDatabase != null && visualDatabase.baseRun4Dir != null && visualDatabase.baseRun4Dir.Length >= 8)
                return visualDatabase.baseRun4Dir;
            return null;
        }

        // Mô tả: Dãy sprite chạy (kiểu cũ) của vũ khí hoặc nhân vật gốc.
        private Sprite[] GetActiveRunSprites()
        {
            if (activeProfile != null && activeProfile.runSprites != null && activeProfile.runSprites.Length > 0)
                return activeProfile.runSprites;
            return visualDatabase != null ? visualDatabase.baseRun : null;
        }

        // Mô tả: Ẩn sprite vũ khí rời (kiểu cũ) vì vũ khí đã vẽ sẵn trong sprite nhân vật.
        private void HideDetachedWeaponVisual()
        {
            Transform pivot = transform.Find("WeaponPivot_I111");
            if (pivot != null && pivot.gameObject.activeSelf)
                pivot.gameObject.SetActive(false);
            if (weaponSprite != null && weaponSprite.gameObject.activeSelf)
                weaponSprite.gameObject.SetActive(false);
        }

        // [TÌM] lướt né người chơi
        // [TIM] luot ne nguoi choi
        // [BC-MOVE] Lướt né (Shift): tốn Thể lực, có thời gian hồi, lướt theo hướng đang di chuyển.
        // Mô tả: Bắt đầu lăn né: trừ thể lực, lăn theo hướng đang đi (hoặc hướng nhìn), đặt hồi chiêu và phát hoạt ảnh lăn.
        private void BeginDodge()
        {
            if (stats != null && !stats.TrySpendStamina(dodgeStaminaCost))
                return;

            dodgeDirection = movement.sqrMagnitude > 0.0001f ? movement.normalized : lastFacing;
            if (dodgeDirection.sqrMagnitude < 0.0001f)
                dodgeDirection = Vector2.down;

            nextDodgeTime = Time.time + dodgeCooldown;
            bool flipLeft = dodgeDirection.x < -0.01f || (Mathf.Abs(dodgeDirection.x) <= 0.01f && lastFacing.x < 0f);
            StartActionCoroutine(PlayOneShotSequence(visualDatabase.baseDodge, dodgeFramesPerSecond, flipLeft, () => isDodging = true, () => isDodging = false));
        }

        // Mô tả: Đánh thường khi bấm nút trên HUD (cảm ứng).
        /// <summary>UI counterpart to the primary attack input; uses the same weapon, facing, and cooldown logic.</summary>
        public bool TryPrimaryAttackFromHud()
        {
            if (!isActiveAndEnabled || IsBusy || isDead || Time.timeScale <= 0f || DungeonMerchant.Core.WorldInputGate.Blocked)
                return false;
            BeginAttack();
            return IsBusy;
        }

        // Mô tả: Lăn né khi bấm nút trên HUD.
        /// <summary>UI counterpart to the dodge input. The keyboard binding remains Left Shift by default.</summary>
        public bool TryDodgeFromHud()
        {
            if (!UseVisualDatabase || !isActiveAndEnabled || IsBusy || isDead
                || Time.timeScale <= 0f || DungeonMerchant.Core.WorldInputGate.Blocked
                || Time.time < nextDodgeTime || visualDatabase == null
                || visualDatabase.baseDodge == null || visualDatabase.baseDodge.Length == 0)
                return false;
            BeginDodge();
            return IsBusy;
        }

        // [TÌM] nhảy người chơi
        // [TIM] nhay nguoi choi
        // Mô tả: Bắt đầu nhảy: trừ thể lực, nhảy theo hướng đang đi, phát hoạt ảnh nhảy (không có thì nhảy giả lập).
        private void BeginJump()
        {
            if (stats != null && !stats.TrySpendStamina(jumpStaminaCost))
                return;

            jumpDirection = movement.sqrMagnitude > 0.0001f ? movement.normalized : Vector2.zero;
            nextJumpTime = Time.time + jumpCooldown;

            Sprite[] jumpFrames = activeProfile != null && activeProfile.jumpSprites != null && activeProfile.jumpSprites.Length > 0
                ? activeProfile.jumpSprites
                : (visualDatabase != null ? visualDatabase.baseJump : null);
            if (jumpFrames != null && jumpFrames.Length > 0)
            {
                bool flipLeft = (jumpDirection.x < -0.01f) || (Mathf.Abs(jumpDirection.x) <= 0.01f && lastFacing.x < 0f);
                StartActionCoroutine(PlayOneShotSequence(jumpFrames, jumpFramesPerSecond, flipLeft, () => isJumping = true, () => isJumping = false));
            }
            else
            {
                StartActionCoroutine(PlayFallbackHop());
            }
        }

        // Mô tả: Nhảy giả lập khi thiếu sprite: nâng/hạ sprite theo đường cong trong 0.36 giây.
        private IEnumerator PlayFallbackHop()
        {
            isJumping = true;
            const float duration = 0.36f;
            const float hopHeight = 0.45f;
            float elapsed = 0f;
            float prevOffset = 0f;
            Vector3 baseScale = transform.localScale;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float arc = Mathf.Sin(t * Mathf.PI);
                float nextOffset = arc * hopHeight;
                float deltaY = nextOffset - prevOffset;
                prevOffset = nextOffset;

                if (body != null)
                    body.position += new Vector2(0f, deltaY);
                else
                    transform.position += new Vector3(0f, deltaY, 0f);

                transform.localScale = new Vector3(baseScale.x * (1f - arc * 0.08f), baseScale.y * (1f + arc * 0.1f), baseScale.z);
                yield return null;
            }

            if (prevOffset > 0.0001f)
            {
                if (body != null) body.position -= new Vector2(0f, prevOffset);
                else transform.position -= new Vector3(0f, prevOffset, 0f);
            }
            transform.localScale = baseScale;
            isJumping = false;
            ApplyLocomotionSprite(false, 1f);
        }

        // [TÌM] đánh thường người chơi | người chơi tấn công
        // [TIM] danh thuong nguoi choi | nguoi choi tan cong
        // [BC-COMBAT] Bắt đầu đòn đánh thường theo vũ khí: Cung (tốn mana, bắn tên), Kiếm (chém, có combo), tay không (đấm).
        // Mô tả: Đánh thường (chuột trái) theo vũ khí:
        //   - Cung: tốn mana (nếu có) và bắn tên.
        //   - Kiếm: chém, đòn thứ N trong chuỗi combo là đòn mạnh.
        //   - Tay không: đấm, combo đủ thì tung phép thường.
        //   Sau đòn trừ 1 độ bền vũ khí.
        private void BeginAttack()
        {
            if (IsBusy || isDead || Time.timeScale <= 0f || DungeonMerchant.Core.WorldInputGate.Blocked) return;
            if (UseVisualDatabase)
            {
                lastFacing = GetAimDirection();
                ItemData equippedWeapon = EquippedWeaponItem;
                bool weaponBroken = equippedWeapon != null && equipment.IsWeaponBroken(equippedWeapon);

                if (!weaponBroken && activeProfile != null && activeProfile.weaponKind == PlayerWeaponKind.Bow)
                {
                    if (bowManaCost > 0 && stats != null && !stats.TrySpendMana(bowManaCost))
                        return;
                    StartActionCoroutine(PlayWeaponAttack(PlayBowAttack(), equippedWeapon, null)); // "bow" plays at release.
                    return;
                }

                if (!weaponBroken && activeProfile != null && activeProfile.weaponKind == PlayerWeaponKind.Sword)
                {
                    // Every sword swing uses the slash sheet drawn with the walk/run art, so the
                    // character keeps its size and proportions; the 3rd combo hit is the empowered one.
                    Sprite[] slashFrames = GetSwordSlashFrames(activeProfile);
                    if (slashFrames != null)
                    {
                        bool empowered = TryAdvanceCombo();
                        StartActionCoroutine(PlayWeaponAttack(PlaySwordSlash(slashFrames, empowered), equippedWeapon,
                            empowered ? "attack-heavy" : "attack"));
                        return;
                    }
                    Sprite[] swordFrames = (activeProfile.attackSprites != null && activeProfile.attackSprites.Length >= 32)
                        ? activeProfile.attackSprites
                        : attackSprites;
                    StartActionCoroutine(PlayWeaponAttack(PlayMelee4DirAttack(swordFrames), equippedWeapon, "attack"));
                    return;
                }

                if (visualDatabase.basePunch != null && visualDatabase.basePunch.Length > 0)
                {
                    if (visualDatabase.baseCast != null && visualDatabase.baseCast.Length > 0 && TryAdvanceCombo())
                    {
                        StartActionCoroutine(PlayComboCastAttack());
                        return;
                    }
                    StartActionCoroutine(PlayUnarmedPunch(visualDatabase.basePunch));
                    return;
                }
            }

            if (attackSprites == null || attackSprites.Length < 32 || spriteRenderer == null)
            {
                if (!warnedAboutAttackSprites)
                {
                    Debug.LogWarning("Player attack needs 32 directional sprites assigned to Attack Sprites.", this);
                    warnedAboutAttackSprites = true;
                }
                return;
            }

            StartActionCoroutine(PlayLegacyAttack());
        }

        // Mô tả: Bọc hoạt ảnh đòn đánh: phát âm thanh, chạy hết hoạt ảnh rồi trừ 1 độ bền vũ khí.
        private IEnumerator PlayWeaponAttack(IEnumerator action, ItemData weapon, string cue)
        {
            if (!string.IsNullOrEmpty(cue)) DungeonMerchant.Core.AudioService.Cue(cue);
            // A last-durability hit still resolves with its weapon before it breaks.
            try { while (action.MoveNext()) yield return action.Current; }
            finally
            {
                (action as System.IDisposable)?.Dispose();
                if (weapon != null && equipment != null) equipment.ConsumeWeaponDurability(weapon, 1);
            }
        }

        // Mô tả: Hoạt ảnh đánh cận chiến 4 hướng (8 khung mỗi hướng) theo tốc đánh, gây sát thương ở khung ra đòn (attackHitFrame).
        private IEnumerator PlayMelee4DirAttack(Sprite[] frames32)
        {
            if (frames32 == null || frames32.Length < 32 || spriteRenderer == null)
                yield break;

            isAttacking = true;
            Vector2 attackFacing = lastFacing;
            int frameOffset = GetDirectionIndex(attackFacing) * 8;
            float speedMul = stats != null ? Mathf.Max(0.2f, stats.AttackSpeed) : 1f;
            float frameDuration = 1f / (attackFramesPerSecond * speedMul);
            spriteRenderer.flipX = false;

            for (int frame = 0; frame < 8; frame++)
            {
                SetAttackFrame(frames32[frameOffset + frame]);
                if (frame == attackHitFrame && !DungeonMerchant.Core.WorldInputGate.Blocked)
                    ApplyAttackDamage(attackFacing);

                yield return new WaitForSeconds(frameDuration);
            }

            isAttacking = false;
            isSkillMotion = false;
            ApplyLocomotionSprite(false, 1f);
        }

        // Mô tả: Đấm tay không: phát hoạt ảnh đấm theo tốc đánh, gây sát thương ở khung ra đòn và hiện hiệu ứng va chạm.
        private IEnumerator PlayUnarmedPunch(Sprite[] punchFrames)
        {
            if (punchFrames == null || punchFrames.Length == 0 || spriteRenderer == null)
                yield break;
            DungeonMerchant.Core.AudioService.Cue("punch");

            isAttacking = true;
            Vector2 attackFacing = lastFacing;
            float speedMul = stats != null ? Mathf.Max(0.2f, stats.AttackSpeed) : 1f;
            float frameDuration = 1f / (punchFramesPerSecond * speedMul);
            int hitIdx = Mathf.Clamp(attackHitFrame, 0, punchFrames.Length - 1);
            bool verticalPose = IsVerticalAim(attackFacing) && HasVerticalPoseFrames;
            spriteRenderer.flipX = !verticalPose && attackFacing.x < 0f;

            for (int frame = 0; frame < punchFrames.Length; frame++)
            {
                if (verticalPose) PoseVerticalAttack(attackFacing, (frame + 0.5f) / punchFrames.Length, 1.3f, null, true);
                else SetAttackFrame(punchFrames[frame]);
                if (frame == hitIdx && !DungeonMerchant.Core.WorldInputGate.Blocked)
                {
                    if (verticalPose) StartCoroutine(PlayPunchImpactVfx(attackFacing));
                    int hits = ApplyAttackDamage(attackFacing, punchKnockback);
                    if (hits > 0 && punchManaRestoreOnHit > 0 && stats != null)
                        stats.RestoreMana(punchManaRestoreOnHit);
                }

                yield return new WaitForSeconds(frameDuration);
            }

            HideSwingWeapon();
            spriteRenderer.flipX = false;
            isAttacking = false;
            isSkillMotion = false;
            ApplyLocomotionSprite(false, 1f);
        }

        // Mô tả: Đếm chuỗi đòn thường: quá thời gian thì reset; đủ số đòn yêu cầu thì trả true (đòn mạnh) và reset.
        private bool TryAdvanceCombo()
        {
            if (Time.time - lastNormalAttackTime > comboResetWindow)
                normalAttackComboCount = 0;

            normalAttackComboCount++;
            lastNormalAttackTime = Time.time;

            if (normalAttackComboCount >= comboHitsRequired)
            {
                normalAttackComboCount = 0;
                return true;
            }

            return false;
        }

        private static Sprite slashArcVfxSprite;
        private readonly Dictionary<WeaponVisualProfile, Sprite[]> groundedSlashCache = new Dictionary<WeaponVisualProfile, Sprite[]>();
        private bool slashFacingLeft;

        // Mô tả: Chém kiếm: phát hoạt ảnh chém (hướng lên/xuống có tư thế riêng), gây sát thương ở khung chém;
        //   đòn mạnh có tầm rộng hơn, sát thương cao hơn và vệt chém màu theo loại kiếm.
        /// <summary>
        /// One sword swing from the side-view slash sheet. Left/right flip the sheet; for up/down
        /// aims the body keeps its last side and a slash arc shows the real direction of the cut.
        /// </summary>
        private IEnumerator PlaySwordSlash(Sprite[] slashFrames, bool special)
        {
            if (spriteRenderer == null || slashFrames == null || slashFrames.Length == 0)
                yield break;

            isAttacking = true;
            isSprinting = false;

            Vector2 attackFacing = lastFacing;
            float speedMul = stats != null ? Mathf.Max(0.2f, stats.AttackSpeed) : 1f;
            float frameDuration = 1f / (attackFramesPerSecond * speedMul);
            bool vertical = IsVerticalAim(attackFacing);
            // Up/down: front/back body pose + the equipped sword swinging around the aim (see VerticalPoseSprite).
            bool verticalPose = vertical && HasVerticalPoseFrames;
            Sprite swordIcon = verticalPose ? EquippedWeaponItem?.Icon : null;
            spriteRenderer.flipX = !verticalPose && SlashFacesLeft(attackFacing);

            int frameCount = slashFrames.Length;
            int hitIdx = Mathf.Clamp(slashHitFrame, 0, frameCount - 1);
            int vfxIdx = Mathf.Max(0, hitIdx - 1);
            float total = frameCount * frameDuration;
            float elapsed = 0f;

            try
            {
            for (int frame = 0; frame < frameCount; frame++)
            {
                if (verticalPose) PoseVerticalAttack(attackFacing, elapsed / total, 1f, swordIcon);
                else SetAttackFrame(slashFrames[frame]);
                bool blocked = DungeonMerchant.Core.WorldInputGate.Blocked;
                if (frame == vfxIdx && !blocked && (special || vertical))
                {
                    Color tint = GetSwordSpecialColor();
                    if (!special) tint.a *= 0.6f;
                    StartCoroutine(PlaySlashArcVfx(attackFacing, tint));
                }
                if (frame == hitIdx && !blocked)
                {
                    if (special)
                        ApplyAttackDamage(
                            attackFacing,
                            swordSpecialKnockback,
                            swordSpecialDamageMultiplier,
                            attackHitDistance * swordSpecialHitDistanceMultiplier,
                            attackHitRadius * swordSpecialHitRadiusMultiplier);
                    else
                        ApplyAttackDamage(attackFacing);
                }

                // Per-frame wait so the vertical sword swing rotates smoothly between sheet frames.
                float frameEnd = (frame + 1) * frameDuration;
                while (elapsed < frameEnd)
                {
                    if (verticalPose) PoseVerticalAttack(attackFacing, elapsed / total, 1f, swordIcon);
                    yield return null;
                    elapsed += Time.deltaTime;
                }
            }
            }
            finally { HideSwingWeapon(); }

            spriteRenderer.flipX = false;
            isAttacking = false;
            isSkillMotion = false;
            ApplyLocomotionSprite(false, 1f);
        }

        // Mô tả: Nhớ hướng trái/phải của đòn chém (giữ hướng cũ khi chém thẳng lên/xuống).
        /// <summary>The slash sheet faces right. Up/down keeps whichever side the player last faced.</summary>
        private bool SlashFacesLeft(Vector2 facing)
        {
            if (Mathf.Abs(facing.x) > 0.01f)
                slashFacingLeft = facing.x < 0f;
            return slashFacingLeft;
        }

        // ---- Vertical (up/down) melee presentation ---------------------------------------------
        // The punch, slash and cast sheets are side views only. For up/down aims the body uses the
        // base front/back walk frames (no sword on the back) with a wind-up and a lunge toward the
        // aim, and a sword attack swings the equipped sword's own sprite across the aim direction.

        [Header("Vertical Melee (up/down)")]
        [Tooltip("Lunge toward an up/down target, in local units (scaled with the player).")]
        [SerializeField, Min(0f)] private float verticalLungeDistance = 0.045f;
        [Tooltip("Grip-to-tip length of the swung sword, in local units (the body is ~0.55 tall).")]
        [SerializeField, Min(0.05f)] private float verticalSwordLength = 0.27f;
        [Tooltip("Half of the swing arc around the aim direction, in degrees.")]
        [SerializeField, Range(30f, 140f)] private float verticalSwingHalfArc = 100f;

        // Grip (hand) and tip of the 32x32 sword item icons: hilt bottom-left, blade toward top-right.
        private static readonly Vector2 SwordIconGrip = new Vector2(0.22f, 0.22f);
        private static readonly Vector2 SwordIconTip = new Vector2(0.92f, 0.95f);
        private const float SwordIconBladeAngle = 45f;

        private SpriteRenderer verticalSwingWeapon;
        private readonly Dictionary<(Sprite, int), Sprite> lungeSpriteCache = new Dictionary<(Sprite, int), Sprite>();
        private readonly Dictionary<Sprite, Sprite> gripSpriteCache = new Dictionary<Sprite, Sprite>();

        // Mô tả: Hướng ngắm thiên về dọc (lên/xuống) hơn ngang.
        private static bool IsVerticalAim(Vector2 aim) => Mathf.Abs(aim.y) > Mathf.Abs(aim.x);

        // Mô tả: Có đủ sprite đi hướng lên/xuống để dựng tư thế chém dọc không.
        private bool HasVerticalPoseFrames =>
            visualDatabase != null && visualDatabase.baseWalk4Dir != null && visualDatabase.baseWalk4Dir.Length >= 16
            && visualDatabase.baseWalk4Dir[0] != null && visualDatabase.baseWalk4Dir[12] != null;

        // Mô tả: Đường cong lao người khi chém dọc: lùi nhẹ, lao tới, giữ, rồi về chỗ.
        /// <summary>Wind-up (lean back), strike (lunge), hold, settle; 1 = full lunge.</summary>
        private static float LungeCurve(float t)
        {
            if (t < 0.25f) return -0.45f * (t / 0.25f);
            if (t < 0.42f) return Mathf.Lerp(-0.45f, 1f, (t - 0.25f) / 0.17f);
            if (t < 0.65f) return 1f;
            return Mathf.Lerp(1f, 0f, (t - 0.65f) / 0.35f);
        }

        // Mô tả: Dựng tư thế chém/đấm hướng lên hoặc xuống bằng sprite đi + dịch người theo LungeCurve + vung kiếm/tay.
        /// <summary>Sets the up/down attack body frame for normalized time t and poses the sword or jab arm.</summary>
        private void PoseVerticalAttack(Vector2 aim, float t, float lungeScale, Sprite swordIcon, bool jabArm = false)
        {
            t = Mathf.Clamp01(t);
            Sprite[] walk = visualDatabase.baseWalk4Dir;
            bool up = aim.y > 0f;
            bool striking = t >= 0.25f && t < 0.65f;
            // Planted stance for wind-up/recovery, the stride frame while stepping into the strike.
            Sprite source = walk[(up ? 12 : 0) + (striking && walk[(up ? 12 : 0) + 1] != null ? 1 : 0)];
            float lunge = LungeCurve(t) * verticalLungeDistance * lungeScale * (up ? 1f : -1f);
            spriteRenderer.flipX = false;
            SetAttackFrame(OffsetSprite(source, lunge));
            if (swordIcon != null) PoseSwingWeapon(swordIcon, up, t);
            else if (jabArm) PoseJabArm(up, t);
        }

        private Sprite jabArmSprite;
        private bool jabArmSpriteResolved;

        // Mô tả: Cắt (một lần) phần cánh tay đang đấm từ sprite đấm để ghép vào tư thế đấm dọc.
        /// <summary>
        /// Forearm + fist cut from the fully extended side punch frame (punch-05), pointing +X,
        /// pivot at the elbow end. Same sheet and pixels-per-unit as the body, so it matches exactly.
        /// </summary>
        private Sprite JabArmSprite()
        {
            if (jabArmSpriteResolved) return jabArmSprite;
            jabArmSpriteResolved = true;
            Sprite[] punch = visualDatabase != null ? visualDatabase.basePunch : null;
            Sprite extended = punch != null && punch.Length > 4 ? punch[4] : null;
            if (extended == null || extended.texture == null) return null;
            Rect frame = extended.rect;
            // Frame-local pixels (origin bottom-left) of the forearm in the 288x277 punch-05 frame.
            const float armX = 200f, armY = 101f, armW = 66f, armH = 30f;
            if (frame.width < armX + armW || frame.height < armY + armH) return null;
            jabArmSprite = Sprite.Create(extended.texture, new Rect(frame.x + armX, frame.y + armY, armW, armH),
                new Vector2(0f, 0.5f), extended.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            jabArmSprite.name = "punch-05 (jab arm)";
            return jabArmSprite;
        }

        // Mô tả: Hiện cánh tay đấm vươn ra/thu về theo thời gian khi đấm hướng lên/xuống.
        private void PoseJabArm(bool up, float t)
        {
            Sprite arm = JabArmSprite();
            if (arm == null) return;
            // 0 = tucked, 1 = fully extended: snaps out on the strike, holds, pulls back.
            float extend = t < 0.25f ? 0f
                : t < 0.4f ? (t - 0.25f) / 0.15f
                : t < 0.6f ? 1f
                : Mathf.Clamp01(1f - (t - 0.6f) / 0.12f);
            if (extend <= 0.01f) { HideSwingWeapon(); return; }

            SpriteRenderer sr = EnsureSwingRenderer();
            sr.sprite = arm;
            sr.sortingOrder = spriteRenderer.sortingOrder + (up ? -1 : 1);
            // Down: angled out from the chest so sleeve and fist leave the dark cloak's silhouette.
            // Up (from behind): straight up from the shoulder, beside the head.
            float armAngle = up ? 90f : -115f;
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, armAngle);
            sr.transform.localScale = Vector3.one;
            Bounds body = spriteRenderer.sprite.bounds;
            Vector2 shoulder = new Vector2(body.center.x + (up ? 0.27f : -0.14f) * body.size.x,
                body.center.y + (up ? 0.12f : -0.02f) * body.size.y);
            Vector2 armDir = new Vector2(Mathf.Cos(armAngle * Mathf.Deg2Rad), Mathf.Sin(armAngle * Mathf.Deg2Rad));
            Vector2 at = shoulder + armDir * Mathf.Lerp(-0.07f, 0.06f, extend);
            sr.transform.localPosition = new Vector3(at.x, at.y, 0f);
            sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(extend * 3f));
            sr.enabled = true;
        }

        // Mô tả: Tạo (một lần) SpriteRenderer con để vẽ kiếm/tay khi vung theo hướng dọc.
        private SpriteRenderer EnsureSwingRenderer()
        {
            if (verticalSwingWeapon == null)
            {
                var go = new GameObject("Vertical Swing Weapon");
                go.transform.SetParent(transform, false);
                verticalSwingWeapon = go.AddComponent<SpriteRenderer>();
            }
            verticalSwingWeapon.sharedMaterial = spriteRenderer.sharedMaterial;
            verticalSwingWeapon.sortingLayerID = spriteRenderer.sortingLayerID;
            return verticalSwingWeapon;
        }

        // Mô tả: Tạo bản sao sprite dịch pivot theo trục Y (có cache) để làm hiệu ứng lao người.
        /// <summary>The same frame drawn shifted along Y, without moving the physics body.</summary>
        private Sprite OffsetSprite(Sprite source, float yOffsetLocal)
        {
            int step = Mathf.RoundToInt(yOffsetLocal * 400f); // 2.5 mm buckets keep the cache small
            if (step == 0 || source == null) return source;
            if (lungeSpriteCache.TryGetValue((source, step), out Sprite cached) && cached != null) return cached;
            Rect rect = source.rect;
            Vector2 pivot = source.pivot;
            pivot.y -= step / 400f * source.pixelsPerUnit;
            Sprite shifted = Sprite.Create(source.texture, rect, new Vector2(pivot.x / rect.width, pivot.y / rect.height),
                source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            shifted.name = source.name + " (lunge)";
            lungeSpriteCache[(source, step)] = shifted;
            return shifted;
        }

        // Mô tả: Tạo sprite kiếm có pivot ở chuôi (có cache) để xoay quanh tay khi vung.
        private Sprite GripSprite(Sprite icon)
        {
            if (gripSpriteCache.TryGetValue(icon, out Sprite cached) && cached != null) return cached;
            Sprite grip = Sprite.Create(icon.texture, icon.rect, SwordIconGrip, icon.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            grip.name = icon.name + " (swing)";
            gripSpriteCache[icon] = grip;
            return grip;
        }

        // Mô tả: Xoay kiếm theo cung vung (giơ lên, chém xuống, thu về) khi chém hướng lên/xuống.
        private void PoseSwingWeapon(Sprite icon, bool up, float t)
        {
            SpriteRenderer sr = EnsureSwingRenderer();
            sr.sprite = GripSprite(icon);
            // Up: the blade is beyond the character (drawn behind); down: in front of the body.
            sr.sortingOrder = spriteRenderer.sortingOrder + (up ? -1 : 1);

            // Swing from the character's screen-right side, across the aim, to its left side.
            float aimAngle = up ? 90f : -90f;
            float start = up ? -verticalSwingHalfArc : verticalSwingHalfArc;
            float rel;
            if (t < 0.25f) rel = Mathf.Lerp(start, start * 1.3f, t / 0.25f);              // raise
            else if (t < 0.5f)
            {
                float k = (t - 0.25f) / 0.25f;
                rel = Mathf.Lerp(start * 1.3f, -start, 1f - (1f - k) * (1f - k));          // fast cut, ease-out
            }
            else rel = Mathf.Lerp(-start, -start * 0.85f, (t - 0.5f) / 0.5f);             // follow-through
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, aimAngle + rel - SwordIconBladeAngle);

            float reach = (SwordIconTip - SwordIconGrip).magnitude * icon.rect.width / icon.pixelsPerUnit;
            float scale = verticalSwordLength / Mathf.Max(0.01f, reach);
            sr.transform.localScale = new Vector3(scale, scale, 1f);

            // Down: hands in front of the waist. Up (seen from behind): arms raised to the shoulders,
            // so the blade sweeps over the head instead of hiding behind the back.
            Bounds body = spriteRenderer.sprite.bounds;
            float gripY = body.center.y + (up ? 0.26f : -0.18f) * body.size.y;
            sr.transform.localPosition = new Vector3(body.center.x, gripY, 0f);

            Color c = Color.white;
            c.a = t > 0.8f ? Mathf.Clamp01((1f - t) / 0.2f) : 1f;
            sr.color = c;
            sr.enabled = true;
        }

        // Mô tả: Ẩn kiếm/tay vung dọc.
        private void HideSwingWeapon()
        {
            if (verticalSwingWeapon != null) verticalSwingWeapon.enabled = false;
        }

        private static Sprite punchImpactSprite;

        // Mô tả: Hiệu ứng va chạm khi đấm: vòng sáng nở ra rồi mờ dần phía trước nhân vật.
        /// <summary>Short white burst where an up/down punch lands.</summary>
        private IEnumerator PlayPunchImpactVfx(Vector2 direction)
        {
            Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.down;
            float reachScale = ReachScale;
            GameObject go = new GameObject("PunchImpact");
            go.transform.position = transform.position + (Vector3)(dir * (attackHitDistance * reachScale));
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetOrCreatePunchImpactSprite();
            if (spriteRenderer != null)
            {
                sr.sortingLayerID = spriteRenderer.sortingLayerID;
                sr.sortingOrder = SkillVfxLibrary.SortingOrder(spriteRenderer) + (dir.y > 0f ? -1 : 2);
            }
            const float duration = 0.16f;
            float elapsed = 0f;
            while (elapsed < duration && go != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float s = Mathf.Lerp(0.45f, 1.1f, t) * reachScale;
                go.transform.localScale = new Vector3(s, s, 1f);
                sr.color = new Color(1f, 0.97f, 0.88f, 0.95f * (1f - t));
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        // Mô tả: Vẽ (một lần) sprite vòng sáng 24x24 cho hiệu ứng đấm.
        private static Sprite GetOrCreatePunchImpactSprite()
        {
            if (punchImpactSprite != null) return punchImpactSprite;
            const int size = 24;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - center;
                    float d = p.magnitude;
                    float ang = Mathf.Repeat(Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg, 45f);
                    bool ring = d >= 6.5f && d <= 8.5f;
                    bool spike = d > 8.5f && d <= 11.5f && (ang < 6f || ang > 39f);
                    pixels[y * size + x] = ring || spike ? Color.white : Color.clear;
                }
            tex.SetPixels(pixels);
            tex.Apply();
            punchImpactSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 48f);
            punchImpactSprite.name = "PunchImpactSprite";
            return punchImpactSprite;
        }

        // Mô tả: Lấy dãy khung chém của kiếm, căn chân cho khớp với sprite đứng (có cache).
        /// <summary>
        /// Slash frames for a sword profile, re-pivoted so the feet sit on the same line as the
        /// walk frames (the slash sheet is taller, so a centred pivot drops the character).
        /// </summary>
        private Sprite[] GetSwordSlashFrames(WeaponVisualProfile profile)
        {
            if (profile == null || profile.weaponKind != PlayerWeaponKind.Sword
                || profile.specialAttackSprites == null || profile.specialAttackSprites.Length == 0)
                return null;
            foreach (Sprite frame in profile.specialAttackSprites)
                if (frame == null) return null;

            if (groundedSlashCache.TryGetValue(profile, out Sprite[] cached))
                return cached;

            Sprite[] walk = profile.walk4Dir != null && profile.walk4Dir.Length >= 12 ? profile.walk4Dir
                : visualDatabase != null ? visualDatabase.baseWalk4Dir : null;
            // Right-facing walk row (8..11) matches the right-facing slash sheet.
            Sprite reference = walk != null && walk.Length >= 12 ? walk[8] : null;
            var grounded = new Sprite[profile.specialAttackSprites.Length];
            for (int i = 0; i < grounded.Length; i++)
                grounded[i] = reference != null ? AlignFeet(profile.specialAttackSprites[i], reference) : profile.specialAttackSprites[i];
            groundedSlashCache[profile] = grounded;
            return grounded;
        }

        // Mô tả: Tọa độ Y thấp nhất của sprite (đường chân).
        private static float FeetLine(Sprite sprite)
        {
            // The tight sprite mesh hugs the opaque pixels, so its lowest vertex is the feet.
            float min = float.MaxValue;
            foreach (Vector2 v in sprite.vertices) min = Mathf.Min(min, v.y);
            return min == float.MaxValue ? sprite.bounds.min.y : min;
        }

        // Mô tả: Tạo sprite mới dịch pivot để đường chân trùng với sprite tham chiếu (không bị nhảy khi đổi khung).
        private static Sprite AlignFeet(Sprite source, Sprite reference)
        {
            float offset = FeetLine(source) - FeetLine(reference);
            if (Mathf.Abs(offset) < 0.002f) return source;
            Rect rect = source.rect;
            Vector2 pivotPixels = source.pivot;
            pivotPixels.y += offset * source.pixelsPerUnit;
            var aligned = Sprite.Create(source.texture, rect,
                new Vector2(pivotPixels.x / rect.width, pivotPixels.y / rect.height),
                source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            aligned.name = source.name + " (grounded)";
            return aligned;
        }

        // Mô tả: Màu vệt chém đòn mạnh theo loại kiếm: Linh Mộc xanh lam, Huyền Thạch tím, Hắc Thiết bạc, Hồn Tinh xanh ngọc.
        private Color GetSwordSpecialColor()
        {
            string id = activeProfile != null ? activeProfile.itemId : string.Empty;
            if (string.Equals(id, "I111", System.StringComparison.OrdinalIgnoreCase))
                return new Color(0.32f, 0.86f, 1f, 0.95f);   // Kiếm Linh Mộc - xanh lam
            if (string.Equals(id, "I112", System.StringComparison.OrdinalIgnoreCase))
                return new Color(0.75f, 0.45f, 1f, 0.95f);   // Kiếm Huyền Thạch - tím
            if (string.Equals(id, "I113", System.StringComparison.OrdinalIgnoreCase))
                return new Color(0.88f, 0.92f, 0.98f, 0.95f); // Kiếm Hắc Thiết - bạc thép
            if (string.Equals(id, "I114", System.StringComparison.OrdinalIgnoreCase))
                return new Color(0.22f, 1f, 0.68f, 0.95f);   // Kiếm Hồn Tinh - xanh ngọc
            return new Color(0.45f, 0.9f, 1f, 0.95f);
        }

        // Mô tả: Hiệu ứng vệt chém hình vòng cung phía trước nhân vật, phóng to và mờ dần.
        private IEnumerator PlaySlashArcVfx(Vector2 direction, Color tint)
        {
            Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.down;
            GameObject go = new GameObject("SwordSpecialSlashArc");
            // Same scaling as the hit circle (ApplyAttackDamage), so the arc sits on what it hits.
            float reachScale = ReachScale;
            go.transform.position = transform.position + (Vector3)(dir * (attackHitDistance * 0.95f * reachScale));
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetOrCreateSlashArcSprite();
            sr.color = tint;
            DungeonMerchant.World.SkillLightEmitter.Attach(sr);
            if (spriteRenderer != null)
            {
                sr.sortingLayerID = spriteRenderer.sortingLayerID;
                sr.sortingOrder = SkillVfxLibrary.SortingOrder(spriteRenderer) + (dir.y > 0f ? -1 : 2);
            }

            const float duration = 0.2f;
            float elapsed = 0f;
            Vector3 startPos = go.transform.position;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float scale = Mathf.Lerp(0.85f, 1.35f, t) * reachScale;
                go.transform.localScale = new Vector3(scale, scale, 1f);
                go.transform.position = startPos + (Vector3)(dir * (0.24f * t * reachScale));
                Color c = tint;
                c.a = tint.a * (1f - t * t);
                sr.color = c;
                yield return null;
            }

            Destroy(go);
        }

        // Mô tả: Vẽ (một lần) sprite vệt chém vòng cung 32x32.
        private static Sprite GetOrCreateSlashArcSprite()
        {
            if (slashArcVfxSprite != null)
                return slashArcVfxSprite;

            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            Vector2 center = new Vector2(size * 0.35f, size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - center;
                    float dist = p.magnitude;
                    float ang = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
                    // Crescent arc facing +X (angle between -75 and +75 degrees)
                    if (Mathf.Abs(ang) <= 78f && dist >= 7.5f && dist <= 15.5f)
                    {
                        float angleFactor = 1f - Mathf.Clamp01(Mathf.Abs(ang) / 78f);
                        float thickness = Mathf.Lerp(1.2f, 5.2f, angleFactor);
                        float radialDist = Mathf.Abs(dist - 12.2f);
                        if (radialDist <= thickness * 0.5f)
                        {
                            float core = 1f - (radialDist / (thickness * 0.5f));
                            float alpha = Mathf.Clamp01(core * 1.4f) * Mathf.Clamp01(angleFactor * 1.6f);
                            float bright = Mathf.Lerp(0.85f, 1.2f, core);
                            pixels[y * size + x] = new Color(bright, bright, bright, alpha);
                            continue;
                        }
                    }
                    pixels[y * size + x] = Color.clear;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            slashArcVfxSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 32f);
            slashArcVfxSprite.name = "SwordSpecialSlashArcSprite";
            return slashArcVfxSprite;
        }

        // Mô tả: Đòn combo khi tay không: phát hoạt ảnh thi triển, tới khung nhả thì bắn sóng phép (sát thương = đòn thường × hệ số combo + bonus phép) về hướng ngắm.
        private IEnumerator PlayComboCastAttack()
        {
            Sprite[] castFrames = visualDatabase != null ? visualDatabase.baseCast : null;
            if (castFrames == null || castFrames.Length == 0 || spriteRenderer == null)
                yield break;

            DungeonMerchant.Core.AudioService.Cue("magic-skill");
            isAttacking = true;
            isCasting = true;
            isSprinting = false;

            Vector2 castDir = GetAimDirection();
            if (Mathf.Abs(castDir.x) > Mathf.Abs(castDir.y))
                lastFacing = new Vector2(Mathf.Sign(castDir.x), 0f);
            else if (Mathf.Abs(castDir.y) > 0.001f)
                lastFacing = new Vector2(0f, Mathf.Sign(castDir.y));

            float speedMul = stats != null ? Mathf.Max(0.2f, stats.AttackSpeed) : 1f;
            float frameDuration = 1f / (castFramesPerSecond * speedMul);
            int releaseIdx = Mathf.Clamp(comboCastReleaseFrame, 0, castFrames.Length - 1);
            bool verticalPose = IsVerticalAim(castDir) && HasVerticalPoseFrames;
            spriteRenderer.flipX = !verticalPose && (castDir.x < -0.01f || (Mathf.Abs(castDir.x) <= 0.01f && lastFacing.x < 0f));

            for (int frame = 0; frame < castFrames.Length; frame++)
            {
                if (verticalPose) PoseVerticalAttack(castDir, (frame + 0.5f) / castFrames.Length, 0.8f, null, true);
                else SetAttackFrame(castFrames[frame]);
                if (frame == releaseIdx && !DungeonMerchant.Core.WorldInputGate.Blocked)
                {
                    int magicBonus = stats != null ? stats.MagicPower : 0;
                    int blastDamage = Mathf.Max(1, Mathf.RoundToInt(ComputeAttackDamage() * comboCastDamageMultiplier) + magicBonus);
                    Vector3 spawnPos = transform.position + (Vector3)(castDir * 0.42f);
                    int layerId = spriteRenderer.sortingLayerID;
                    int order = SkillVfxLibrary.SortingOrder(spriteRenderer);

                    PlayerArrowProjectile wave = PlayerArrowProjectile.Spawn(
                        spawnPos,
                        castDir,
                        comboCastProjectileSpeed,
                        blastDamage,
                        comboCastKnockback,
                        transform,
                        null,
                        comboCastTint,
                        layerId,
                        order,
                        comboCastMaxHits,
                        comboCastLifetime);

                    if (wave != null)
                        wave.transform.localScale = new Vector3(1.35f, 1.35f, 1f);

                    StartCoroutine(PlaySlashArcVfx(castDir, comboCastTint));

                    int meleeHits = ApplyAttackDamage(castDir, comboCastKnockback, comboCastDamageMultiplier);
                    if (meleeHits > 0 && activeProfile == null && punchManaRestoreOnHit > 0 && stats != null)
                        stats.RestoreMana(punchManaRestoreOnHit);
                }

                yield return new WaitForSeconds(frameDuration);
            }

            HideSwingWeapon();
            spriteRenderer.flipX = false;
            isAttacking = false;
            isCasting = false;
            ApplyLocomotionSprite(false, 1f);
        }

        // Mô tả: Bắn cung: phát hoạt ảnh kéo cung theo hướng ngắm, tới khung nhả dây thì bắn tên (SpawnBowArrow).
        private IEnumerator PlayBowAttack()
        {
            if (activeProfile == null || spriteRenderer == null)
                yield break;

            Sprite[] frames = activeProfile.attackSprites;
            if (frames == null || frames.Length == 0)
                yield break;

            isAttacking = true;
            Vector2 aimDir = GetAimDirection();
            if (Mathf.Abs(aimDir.x) > Mathf.Abs(aimDir.y))
                lastFacing = new Vector2(Mathf.Sign(aimDir.x), 0f);
            else
                lastFacing = new Vector2(0f, Mathf.Sign(aimDir.y));

            float speedMul = stats != null ? Mathf.Max(0.2f, stats.AttackSpeed) : 1f;
            float frameDuration = 1f / (bowFramesPerSecond * speedMul);

            bool is4DirSheet = frames.Length >= 32;
            int frameCount = is4DirSheet ? 8 : frames.Length;
            int frameOffset = is4DirSheet ? GetDirectionIndex(lastFacing) * 8 : 0;
            int releaseIdx = Mathf.Clamp(bowReleaseFrame, 0, frameCount - 1);
            spriteRenderer.flipX = !is4DirSheet && aimDir.x < 0f;

            for (int frame = 0; frame < frameCount; frame++)
            {
                SetAttackFrame(frames[frameOffset + frame]);
                if (frame == releaseIdx && !DungeonMerchant.Core.WorldInputGate.Blocked)
                {
                    // Fire toward the pointer at release time, not where it was when the button went down.
                    Vector2 releaseAim = GetAimDirection();
                    SpawnBowArrow(releaseAim.sqrMagnitude > 0.0001f ? releaseAim : aimDir);
                }

                yield return new WaitForSeconds(frameDuration);
            }

            spriteRenderer.flipX = false;
            isAttacking = false;
            isSkillMotion = false;
            ApplyLocomotionSprite(false, 1f);
        }

        // Mô tả: Bắn một mũi tên: sát thương theo Tấn công (có chí mạng), màu/sprite và số mục tiêu xuyên theo cung đang cầm.
        private void SpawnBowArrow(Vector2 aimDirection)
        {
            DungeonMerchant.Core.AudioService.Cue("bow");
            int damage = ComputeAttackDamage();
            Vector2 dir = aimDirection.sqrMagnitude > 0.0001f ? aimDirection.normalized : lastFacing;
            Vector3 spawnPos = transform.position + (Vector3)(dir * 0.35f);
            Color tint = activeProfile != null ? activeProfile.arrowTint : Color.white;
            Sprite customArrow = activeProfile != null ? activeProfile.customArrowSprite : null;
            int pierce = activeProfile != null ? Mathf.Max(1, activeProfile.arrowPierceCount) : 1;
            int layerId = spriteRenderer != null ? spriteRenderer.sortingLayerID : 0;
            int order = SkillVfxLibrary.SortingOrder(spriteRenderer);

            PlayerArrowProjectile.Spawn(
                spawnPos,
                dir,
                arrowSpeed,
                damage,
                attackKnockback,
                transform,
                customArrow,
                tint,
                layerId,
                order,
                pierce);
        }

        // Mô tả: Hoạt ảnh đánh kiểu cũ (32 sprite 4 hướng) khi không có PlayerVisualDatabase.
        private IEnumerator PlayLegacyAttack()
        {
            isAttacking = true;
            Vector2 attackFacing = lastFacing;
            int frameOffset = GetDirectionIndex(attackFacing) * 8;
            float frameDuration = 1f / (attackFramesPerSecond * (stats != null ? stats.AttackSpeed : 1f));

            if (animator != null) animator.enabled = false;
            if (weaponSprite != null) weaponSprite.gameObject.SetActive(false);

            for (int frame = 0; frame < 8; frame++)
            {
                SetAttackFrame(attackSprites[frameOffset + frame]);
                if (frame == attackHitFrame && !DungeonMerchant.Core.WorldInputGate.Blocked)
                    ApplyAttackDamage(attackFacing);

                yield return new WaitForSeconds(frameDuration);
            }

            if (weaponSprite != null) weaponSprite.gameObject.SetActive(true);
            spriteRenderer.sprite = idleSprite;
            if (animator != null)
            {
                animator.enabled = true;
                animator.Play(GetFacingState(lastFacing), 0, 0f);
                animator.speed = 1f;
            }
            isAttacking = false;
        }

        // Mô tả: Phát một dãy khung hình một lần (có lật trái/phải), gọi onStart/onEnd; tùy chọn giữ khung cuối.
        private IEnumerator PlayOneShotSequence(
            Sprite[] frames,
            float fps,
            bool flipX,
            System.Action onStart,
            System.Action onEnd,
            bool holdLastFrame = false)
        {
            if (frames == null || frames.Length == 0 || spriteRenderer == null)
                yield break;

            onStart?.Invoke();
            spriteRenderer.flipX = flipX;
            float frameDuration = 1f / Mathf.Max(1f, fps);

            for (int i = 0; i < frames.Length; i++)
            {
                if (frames[i] != null)
                    spriteRenderer.sprite = frames[i];
                yield return new WaitForSeconds(frameDuration);
            }

            if (!holdLastFrame)
            {
                spriteRenderer.flipX = false;
                onEnd?.Invoke();
                if (!isDead)
                    ApplyLocomotionSprite(false, 1f);
            }
            else
            {
                onEnd?.Invoke();
            }
        }

        // Mô tả: Bị đánh: phát hoạt ảnh đau nếu không đang lăn/đánh/nhảy.
        private void OnPlayerDamaged(Vector2 hitDirection)
        {
            if (!UseVisualDatabase || isDead || isDodging || isAttacking || isJumping)
                return;

            if (visualDatabase.baseHurt == null || visualDatabase.baseHurt.Length == 0)
                return;

            bool flipLeft = lastFacing.x < 0f;
            StartActionCoroutine(PlayOneShotSequence(visualDatabase.baseHurt, hurtFramesPerSecond, flipLeft, () => isHurting = true, () => isHurting = false));
        }

        // Mô tả: Chết: hủy mọi hành động, xóa hiệu ứng và đạn, dừng di chuyển và phát hoạt ảnh chết.
        private void OnPlayerDied()
        {
            if (!UseVisualDatabase || isDead)
                return;

            CancelCurrentAction();
            StopAllCoroutines();
            SkillVfxLibrary.ReleaseOwned(transform);
            PlayerArrowProjectile.ClearOwned(transform);

            isDead = true;
            isAttacking = false;
            isDodging = false;
            isJumping = false;
            isHurting = false;
            isCasting = false;
            isSprinting = false;
            normalAttackComboCount = 0;
            body.linearVelocity = Vector2.zero;

            Sprite[] fallFrames = (activeProfile != null && activeProfile.fallSprites != null && activeProfile.fallSprites.Length > 0)
                ? activeProfile.fallSprites
                : visualDatabase.baseFall;

            if (fallFrames != null && fallFrames.Length > 0)
                StartActionCoroutine(PlayOneShotSequence(fallFrames, fallFramesPerSecond, lastFacing.x < 0f, null, null, holdLastFrame: true));
        }

        // Mô tả: Hồi sinh: dừng hoạt ảnh chết, khôi phục vật liệu, cho phép điều khiển lại và về tư thế đứng.
        /// <summary>Resets the death animation and input lock after a checkpoint revive.</summary>
        public void OnPlayerRevived()
        {
            if (!isDead) return;
            StopAllCoroutines();
            actionCoroutine = null;
            actionRoutine = null;
            RestoreSkillMaterial();
            HideSwingWeapon();
            isDead = false;
            isAttacking = isDodging = isJumping = isHurting = isCasting = isSprinting = false;
            normalAttackComboCount = 0;
            if (body != null) body.linearVelocity = Vector2.zero;
            if (spriteRenderer != null) spriteRenderer.flipX = false;
            ApplyLocomotionSprite(false, 1f);
        }

        // Mô tả: Hủy hành động đang chạy rồi bắt đầu coroutine hành động mới (đánh, lăn, nhảy...).
        private void StartActionCoroutine(IEnumerator routine)
        {
            CancelCurrentAction();
            actionRoutine = routine;
            actionCoroutine = StartCoroutine(routine);
        }

        private Material skillOriginalMaterial;
        private bool skillMaterialApplied;
        private SpriteEffectRunner whirlwindBack, whirlwindFront;
        private uint whirlwindBackLease, whirlwindFrontLease;

        // Mô tả: Dừng hiệu ứng lốc của kỹ năng xoáy kiếm (có thể mờ dần).
        private void StopWhirlwindVfx(bool fade)
        {
            if (whirlwindBack != null && whirlwindBack.Lease == whirlwindBackLease) whirlwindBack.Stop(fade);
            if (whirlwindFront != null && whirlwindFront.Lease == whirlwindFrontLease) whirlwindFront.Stop(fade);
            whirlwindBack = whirlwindFront = null;
        }

        // Mô tả: Dãy khung chém dùng cho kỹ năng kiếm (lấy từ kiếm đang cầm hoặc kiếm bất kỳ trong dữ liệu).
        /// <summary>Grounded slash frames (right-facing) for sword skills; same art as the basic swing.</summary>
        private Sprite[] GetSwordSkillFrames()
        {
            Sprite[] frames = GetSwordSlashFrames(activeProfile);
            if (frames != null) return frames;
            // Skill testing can bypass equipment requirements; use a complete sword sheet in that case.
            if (visualDatabase != null && visualDatabase.weaponProfiles != null)
                foreach (var profile in visualDatabase.weaponProfiles)
                    if ((frames = GetSwordSlashFrames(profile)) != null)
                        return frames;
            return null;
        }

        // Mô tả: Làm tròn hướng về 1 trong 4 hướng chính (mặc định xuống).
        private static Vector2 GetCardinalFacing(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f) return Vector2.down;
            return Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
                ? new Vector2(Mathf.Sign(direction.x), 0f) : new Vector2(0f, Mathf.Sign(direction.y));
        }

        // Mô tả: Hiện vệt chém màu theo loại kiếm cho kỹ năng chém.
        public void PlaySwordSkillSlash(Vector2 direction)
        {
            StartCoroutine(PlaySlashArcVfx(direction, GetSwordSpecialColor()));
        }

        // Mô tả: Trả lại vật liệu gốc của sprite sau khi kỹ năng đổi vật liệu.
        private void RestoreSkillMaterial()
        {
            if (skillMaterialApplied && spriteRenderer != null) spriteRenderer.sharedMaterial = skillOriginalMaterial;
            skillMaterialApplied = false;
            skillOriginalMaterial = null;
        }

        // Mô tả: Hủy hành động đang chạy: dừng coroutine, tắt hiệu ứng lốc, ẩn kiếm vung, reset cờ bận và tư thế.
        public void CancelCurrentAction()
        {
            var stoppedRoutine = actionRoutine;
            var stoppedCoroutine = actionCoroutine;
            actionRoutine = null;
            actionCoroutine = null;
            if (stoppedCoroutine != null) StopCoroutine(stoppedCoroutine);
            // StopCoroutine does not guarantee iterator disposal. Clear references first:
            // disposing an attack can break its weapon and re-enter through equipment.Changed.
            (stoppedRoutine as System.IDisposable)?.Dispose();
            StopWhirlwindVfx(false);
            RestoreSkillMaterial();
            HideSwingWeapon();
            isAttacking = isCasting = isDodging = isJumping = isHurting = isSkillMotion = false;
            if (spriteRenderer != null) spriteRenderer.flipX = false;
            if (body != null) body.linearVelocity = Vector2.zero;
        }

        // Mô tả: Phát hoạt ảnh nhân vật cho kỹ năng (theo hướng ngắm) và gọi 'release' ở khung ra chiêu.
        public void PlaySkillPresentation(Sprite[] frames, float fps, int releaseFrame, bool magic, Vector2 aim, System.Action release, Material characterMaterial = null, bool directionalSword = false, bool trackAim = false)
        {
            lastFacing = aim.sqrMagnitude > 0.0001f ? aim.normalized : lastFacing;
            int offset = 0, count = frames != null ? frames.Length : 0;
            bool flip = aim.x < -0.01f;
            if (directionalSword)
            {
                var swordFrames = GetSwordSkillFrames();
                if (swordFrames != null)
                {
                    frames = swordFrames;
                    count = swordFrames.Length;
                }
                flip = SlashFacesLeft(lastFacing);
            }
            StartActionCoroutine(PlaySkillTimeline(frames, Mathf.Max(1f, fps), releaseFrame, magic,
                flip, release, characterMaterial, offset, count, trackAim && !directionalSword));
        }

        // Mô tả: Dòng thời gian kỹ năng: đổi vật liệu (nếu có), chạy khung hình, tới khung releaseFrame thì tung chiêu
        //   (có thể bám hướng chuột), xong thì trả trạng thái bình thường.
        private IEnumerator PlaySkillTimeline(Sprite[] frames, float fps, int releaseFrame, bool magic, bool flip, System.Action release, Material characterMaterial, int offset, int count, bool trackAim = false)
        {
            if (characterMaterial != null && spriteRenderer != null)
            {
                skillOriginalMaterial = spriteRenderer.sharedMaterial;
                skillMaterialApplied = true;
                spriteRenderer.sharedMaterial = characterMaterial;
            }
            isCasting = magic; isAttacking = !magic; isSprinting = false;
            int length = count;
            float fireAt = length > 0 ? Mathf.Clamp(releaseFrame, 0, length - 1) / fps : 0f;
            float endAt = Mathf.Max(fireAt + 1f / fps, length / fps);
            float elapsed = 0f;
            bool fired = false;
            while (elapsed < endAt || !fired)
            {
                if (Time.deltaTime > 0f)
                {
                    if (trackAim && !fired)
                    {
                        // Keep facing the pointer while winding up; the release re-reads the aim too.
                        Vector2 liveAim = GetAimDirection();
                        if (liveAim.sqrMagnitude > 0.0001f)
                        {
                            lastFacing = liveAim.normalized;
                            if (Mathf.Abs(liveAim.x) > 0.01f) flip = liveAim.x < 0f;
                        }
                    }
                    if (length > 0 && spriteRenderer != null)
                    {
                        spriteRenderer.flipX = flip;
                        spriteRenderer.sprite = frames[offset + Mathf.Min(length - 1, Mathf.FloorToInt(elapsed * fps))];
                    }
                    if (!fired && elapsed >= fireAt) { fired = true; release?.Invoke(); }
                    elapsed += Time.deltaTime;
                }
                yield return null;
            }
            isAttacking = isCasting = false;
            RestoreSkillMaterial();
            if (spriteRenderer != null) spriteRenderer.flipX = false;
            if (!isDead) ApplyLocomotionSprite(false, 1f);
        }

        // Mô tả: Đặt sprite khung đánh hiện tại.
        private void SetAttackFrame(Sprite attackSprite)
        {
            if (attackSprite == null || spriteRenderer == null)
                return;

            spriteRenderer.sprite = attackSprite;
        }

        private bool lastAttackWasCrit;

        // [TÌM] tính sát thương người chơi | tính chí mạng
        // [TIM] tinh sat thuong nguoi choi | tinh chi mang
        // Mô tả: Tính sát thương đòn đánh: Tấn công của nhân vật, ngẫu nhiên chí mạng theo CritRate thì nhân CritDamage.
        private int ComputeAttackDamage()
        {
            int damage = stats != null ? stats.Attack : attackDamage;
            lastAttackWasCrit = stats != null && Random.value < stats.CritRate;
            if (lastAttackWasCrit)
                damage = Mathf.RoundToInt(damage * stats.CritDamage);
            return damage;
        }

        // [TÌM] người chơi gây sát thương quái màn 1 / màn 2 / ngoài trời | kiểm tra trúng đòn cận chiến
        // [TIM] nguoi choi gay sat thuong quai man 1 / man 2 / ngoai troi | kiem tra trung don can chien
        // [BC-COMBAT][BC-PHYSICS] Xác định trúng đòn cận chiến: Physics2D.OverlapCircleAll tại điểm trước mặt -> bỏ mục tiêu bị tường che (Linecast) -> IDamageable.TakeDamage; có chí mạng, hit-stop, rung camera.
        // Mô tả: Gây sát thương đòn đánh thường: quét vùng tròn phía trước theo tầm vũ khí, mỗi đối tượng IDamageable
        //   (quái màn 1, màn 2, thùng...) nhận sát thương một lần (không xuyên tường).
        //   Trúng thì hiện vệt chém, khựng hình (hit-stop) và rung camera. Trả về số mục tiêu trúng.
        private int ApplyAttackDamage(
            Vector2 facing,
            float knockbackOverride = -1f,
            float damageMultiplier = 1f,
            float hitDistanceOverride = -1f,
            float hitRadiusOverride = -1f)
        {
            float reach = ReachScale;
            float dist = (hitDistanceOverride >= 0f ? hitDistanceOverride : attackHitDistance) * reach;
            float radius = (hitRadiusOverride > 0f ? hitRadiusOverride : attackHitRadius) * reach;
            Vector2 hitCenter = (Vector2)transform.position + facing * dist;
            Collider2D[] hits = Physics2D.OverlapCircleAll(hitCenter, radius);
            HashSet<int> damagedTargets = new HashSet<int>();
            float kb = knockbackOverride >= 0f ? knockbackOverride : attackKnockback;

            foreach (Collider2D hit in hits)
            {
                if (hit == null || hit.transform == transform || hit.transform.IsChildOf(transform)
                    || !CanHitThroughWorld(transform.position, hit.ClosestPoint(transform.position), hit))
                    continue;

                MonoBehaviour[] behaviours = hit.GetComponentsInParent<MonoBehaviour>();
                foreach (MonoBehaviour behaviour in behaviours)
                {
                    if (!(behaviour is IDamageable damageable))
                        continue;

                    if (damagedTargets.Add(behaviour.GetInstanceID()))
                    {
                        int dmg = Mathf.Max(1, Mathf.RoundToInt(ComputeAttackDamage() * Mathf.Max(0.1f, damageMultiplier)));
                        DungeonMerchant.Combat.CombatFeedback.PendingCrit = lastAttackWasCrit;
                        damageable.TakeDamage(dmg, facing, kb);
                        DungeonMerchant.Combat.CombatFeedback.PendingCrit = false;
                    }
                    break;
                }
            }

            if (damagedTargets.Count > 0)
            {
                StartCoroutine(PlaySlashArcVfx(facing, new Color(0.78f, 0.94f, 1f, 0.9f)));
                DungeonMerchant.Combat.CombatFeedback.HitStop(0.045f);
                DungeonMerchant.Combat.CombatFeedback.Shake(1.2f, 0.07f);
            }

            return damagedTargets.Count;
        }

        // Mô tả: Vị trí chuột trên màn hình (Input System).
        private static Vector3 GetMouseScreenPosition()
        {
            return DungeonMerchant.Core.GameInputService.Pointer;
        }

        // Mô tả: Phím Tấn công (mặc định chuột trái) vừa được bấm.
        private static bool LeftMousePressedThisFrame()
        {
            return DungeonMerchant.Core.GameInputService.Pressed("Attack");
        }

        // Mô tả: Phím chiêu vũ khí (mặc định chuột phải) vừa được bấm.
        private static bool RightMousePressedThisFrame()
        {
            return DungeonMerchant.Core.GameInputService.Pressed("WeaponSkill");
        }

        // Mô tả: Đang giữ phím chạy nhanh.
        private static bool SprintHeld()
        {
            return DungeonMerchant.Core.GameInputService.Held("Sprint");
        }

        // Mô tả: Phím lăn né vừa được bấm.
        private static bool DodgePressedThisFrame()
        {
            return DungeonMerchant.Core.GameInputService.Pressed("Dodge");
        }

        // Mô tả: Phím nhảy vừa được bấm.
        private static bool JumpPressedThisFrame()
        {
            return DungeonMerchant.Core.GameInputService.Pressed("Jump");
        }

        // Mô tả: Phím đổi vũ khí vừa được bấm.
        private static bool WeaponSwapPressedThisFrame()
        {
            return DungeonMerchant.Core.GameInputService.Pressed("SwapWeapon");
        }

        // Mô tả: Đổi hướng nhìn thành trạng thái Animator đi trái/phải/lên/xuống (kiểu cũ).
        private static int GetFacingState(Vector2 facing)
        {
            if (facing.x < 0f) return WalkLeft;
            if (facing.x > 0f) return WalkRight;
            return facing.y > 0f ? WalkUp : WalkDown;
        }

        // Mô tả: Xoay sprite vũ khí rời theo hướng nhìn (kiểu cũ).
        private void UpdateWeaponFacing(Vector2 facing)
        {
            if (weaponSprite == null) return;

            float angle = facing.y > 0f ? 90f
                : facing.y < 0f ? -90f
                : facing.x < 0f ? 180f
                : 0f;

            weaponSprite.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        // Mô tả: Chỉ số hướng trong bảng sprite: 0 xuống, 1 trái, 2 phải, 3 lên.
        private static int GetDirectionIndex(Vector2 facing)
        {
            // Aiming gives diagonals; use the dominant axis so the art matches the swing.
            facing = GetCardinalFacing(facing);
            if (facing.y < 0f) return 0; // down
            if (facing.x < 0f) return 1; // left
            if (facing.x > 0f) return 2; // right
            return 3; // up
        }
    }
}
