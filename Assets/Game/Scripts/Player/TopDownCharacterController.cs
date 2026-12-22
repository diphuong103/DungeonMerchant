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
        public Sprite[] CastFrames => visualDatabase != null ? visualDatabase.baseCast : null;
        public float CastFps => castFramesPerSecond;
        private bool isAttacking;
        private bool isDodging;
        private bool isJumping;
        private bool isHurting;
        private bool isCasting;
        private bool isSprinting;
        private bool isDead;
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

        public Vector2 Facing => lastFacing;
        public bool IsDead => isDead;
        public bool IsSprinting => isSprinting;
        public bool IsBusy => isAttacking || isDodging || isJumping || isHurting || isCasting || isDead;
        private bool UseVisualDatabase => visualDatabase != null;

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

        public bool IsEquippedWeaponBroken
        {
            get
            {
                ItemData w = EquippedWeaponItem;
                return w != null && equipment != null && equipment.IsWeaponBroken(w);
            }
        }

        public PlayerWeaponKind CurrentWeaponKind
        {
            get
            {
                if (IsEquippedWeaponBroken || activeProfile == null)
                    return PlayerWeaponKind.Unarmed;
                return activeProfile.weaponKind;
            }
        }

        public int CurrentWeaponRarity
        {
            get
            {
                ItemData w = EquippedWeaponItem;
                if (w == null || IsEquippedWeaponBroken) return -1;
                return (int)w.Rarity;
            }
        }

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

        private void Awake()
        {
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

        private void OnEnable()
        {
            if (GetComponent<PlayerSkillCaster>() == null) gameObject.AddComponent<PlayerSkillCaster>();
            if (equipment != null)
                equipment.Changed += RefreshActiveWeaponProfile;
            if (health != null)
            {
                health.Damaged += OnPlayerDamaged;
                health.Died += OnPlayerDied;
            }
        }

        private void Start()
        {
            RefreshActiveWeaponProfile();
            CacheSceneMapBounds();
        }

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

        public void PlayCastAnimation()
        {
            if (!UseVisualDatabase || IsBusy || visualDatabase.baseCast == null || visualDatabase.baseCast.Length == 0)
                return;

            StartActionCoroutine(PlayOneShotSequence(visualDatabase.baseCast, castFramesPerSecond, lastFacing.x < 0f, () => isCasting = true, () => isCasting = false));
        }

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

        public void SpawnSkillProjectile(Vector2 direction, float projectileSpeed, int damage, Color tint, int maxHits = 1)
        {
            SpawnAnimatedSkillProjectile(direction, projectileSpeed, damage, attackKnockback, tint, maxHits, null, 12f, null, 14f);
        }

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

        public void SpawnVfxAtPlayer(string resourcePath, float fps, int orderOffset = 2, bool follow = false)
        {
            int layerId = spriteRenderer != null ? spriteRenderer.sortingLayerID : 0;
            int order = SkillVfxLibrary.SortingOrder(spriteRenderer) + orderOffset;
            SkillVfxLibrary.SpawnOneShot(resourcePath, transform.position, fps, layerId, order, 0f, false, follow ? transform : null);
        }

        public void SpawnPhasedAuraAtPlayer(string startPath, float startFps, string loopPath, float loopFps, string endPath, float endFps, float duration, int orderOffset = 2, bool follow = true)
        {
            int layerId = spriteRenderer != null ? spriteRenderer.sortingLayerID : 0;
            int order = SkillVfxLibrary.SortingOrder(spriteRenderer) + orderOffset;
            SkillVfxLibrary.SpawnPhasedAura(startPath, startFps, loopPath, loopFps, endPath, endFps, duration, follow ? transform : null, follow ? Vector3.zero : transform.position, layerId, order);
        }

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

        public int DealAreaSkillDamage(float radius, int damage, float knockback)
        {
            return DealAreaSkillDamageAt(transform.position, radius, damage, knockback);
        }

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

        public void ExecuteSwordArcSlash(Vector2 direction, float radius, int damage, float knockback)
        {
            Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : lastFacing;
            lastFacing = dir;
            Vector2 center = (Vector2)transform.position + dir * (radius * 0.55f);
            DealAreaSkillDamageAt(center, radius, damage, knockback);
            PlaySkillCharacterAnimation("sword_cleave", dir, 13f);
        }

        public void ExecuteSwordDashStrike(Vector2 direction, float dashDistance, float hitRadius, int damage, float knockback, SkillPresentationProfile presentation = null)
        {
            Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : lastFacing;
            lastFacing = dir;
            StartActionCoroutine(PlaySwordDashCoroutine(dir, dashDistance, hitRadius, damage, knockback, presentation));
        }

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

        public void ExecuteSwordWhirlwind(int hitsCount, float radius, int damagePerHit, float knockback, SkillPresentationProfile presentation = null)
        {
            StartActionCoroutine(PlaySwordWhirlwindCoroutine(Mathf.Max(1, hitsCount), radius, damagePerHit, knockback, presentation));
        }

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
                if (spriteRenderer != null && charFrames != null && charFrames.Length >= 32)
                {
                    spriteRenderer.flipX = false;
                    float angle = -elapsed / SwordSkillVfx.RotationDuration * Mathf.PI * 2f;
                    Vector2 facing = new Vector2(castFacing.x * Mathf.Cos(angle) - castFacing.y * Mathf.Sin(angle),
                        castFacing.x * Mathf.Sin(angle) + castFacing.y * Mathf.Cos(angle));
                    int row = GetDirectionIndex(GetCardinalFacing(facing));
                    int frame = Mathf.FloorToInt(elapsed / SwordSkillVfx.RotationDuration * 8f) % 8;
                    spriteRenderer.sprite = charFrames[row * 8 + frame];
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

        public void ExecuteBowArrowRain(Vector2 targetCenter, int waves, float radius, int damagePerWave, float knockback, Color tint, SkillPresentationProfile presentation = null, bool playAnimation = true)
        {
            Vector2 aimDir = targetCenter - (Vector2)transform.position;
            if (playAnimation) PlaySkillCharacterAnimation("bow_soul_rain", aimDir, 13f);
            StartCoroutine(PlayBowArrowRainCoroutine(targetCenter, Mathf.Max(1, waves), radius, damagePerWave, knockback, tint, presentation));
        }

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
                return;
            }

            if (HubMenuHotkeys.WorldInputBlocked)
            {
                movement = Vector2.zero;
                isSprinting = false;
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
                if (RightMousePressedThisFrame() && GetComponent<PlayerSkillCaster>().TryUseWeaponAction())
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

        private void UpdateSprintState(bool isMoving)
        {
            // Active sprint requires holding Ctrl while moving; passive speed buffs from potions never trigger sprint.
            if (!isMoving || !SprintHeld())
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
                return;
            }

            float cost = sprintStaminaPerSecond * Time.deltaTime;
            isSprinting = stats.TrySpendStamina(cost, 0.55f);
        }

        private void FixedUpdate()
        {
            if (isDead || HubMenuHotkeys.WorldInputBlocked)
            {
                movement = Vector2.zero;
                body.linearVelocity = Vector2.zero;
                return;
            }

            float moveSpeed = GetMovementSpeed();
            if (isSkillMotion) { body.linearVelocity = Vector2.zero; return; }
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

        private float GetMovementSpeed()
        {
            float bonusSpeed = stats != null ? Mathf.Max(0f, stats.MoveSpeed - stats.BaseMoveSpeed) : 0f;
            float unarmedBonus = activeProfile == null ? unarmedSpeedBonus : 0f;
            return Mathf.Max(0.1f, speed + bonusSpeed + unarmedBonus);
        }

        private Vector2 GetLocomotionVelocity(float surfaceMultiplier)
        {
            // Enforce Euclidean speed at the physics boundary, regardless of input source:
            // (1, 1) becomes (1/sqrt(2), 1/sqrt(2)), not a sqrt(2) speed bonus.
            // Preserve sub-unit analog input; another diagonal penalty would slow it twice.
            Vector2 input = Vector2.ClampMagnitude(movement, 1f);
            float gaitSpeed = GetMovementSpeed() * (isSprinting ? sprintSpeedMultiplier : 1f);
            return input * (gaitSpeed * Mathf.Max(0f, surfaceMultiplier));
        }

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

        private void ApplyLocomotionSprite(bool isMoving, float speedMultiplier)
        {
            UpdateLocomotionSprite(isMoving, speedMultiplier, Time.deltaTime);
        }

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

        private Sprite[] GetActiveWalk4Dir()
        {
            if (activeProfile != null && HasDirectionalStride(activeProfile.walk4Dir))
                return activeProfile.walk4Dir;
            return visualDatabase != null ? visualDatabase.baseWalk4Dir : null;
        }

        private static bool HasDirectionalStride(Sprite[] sheet)
        {
            return sheet != null && sheet.Length >= 16 && sheet.Length % 4 == 0;
        }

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

        private Sprite[] GetActiveRun4Dir()
        {
            if (activeProfile != null && activeProfile.run4Dir != null && activeProfile.run4Dir.Length >= 8)
                return activeProfile.run4Dir;
            if (activeProfile == null && visualDatabase != null && visualDatabase.baseRun4Dir != null && visualDatabase.baseRun4Dir.Length >= 8)
                return visualDatabase.baseRun4Dir;
            return null;
        }

        private Sprite[] GetActiveRunSprites()
        {
            if (activeProfile != null && activeProfile.runSprites != null && activeProfile.runSprites.Length > 0)
                return activeProfile.runSprites;
            return visualDatabase != null ? visualDatabase.baseRun : null;
        }

        private void HideDetachedWeaponVisual()
        {
            Transform pivot = transform.Find("WeaponPivot_I111");
            if (pivot != null && pivot.gameObject.activeSelf)
                pivot.gameObject.SetActive(false);
            if (weaponSprite != null && weaponSprite.gameObject.activeSelf)
                weaponSprite.gameObject.SetActive(false);
        }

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

        /// <summary>UI counterpart to the primary attack input; uses the same weapon, facing, and cooldown logic.</summary>
        public bool TryPrimaryAttackFromHud()
        {
            if (!isActiveAndEnabled || IsBusy || isDead || Time.timeScale <= 0f || HubMenuHotkeys.WorldInputBlocked)
                return false;
            BeginAttack();
            return IsBusy;
        }

        /// <summary>UI counterpart to the dodge input. The keyboard binding remains Left Shift by default.</summary>
        public bool TryDodgeFromHud()
        {
            if (!UseVisualDatabase || !isActiveAndEnabled || IsBusy || isDead
                || Time.timeScale <= 0f || HubMenuHotkeys.WorldInputBlocked
                || Time.time < nextDodgeTime || visualDatabase == null
                || visualDatabase.baseDodge == null || visualDatabase.baseDodge.Length == 0)
                return false;
            BeginDodge();
            return IsBusy;
        }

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

        private void BeginAttack()
        {
            if (IsBusy || isDead || Time.timeScale <= 0f || HubMenuHotkeys.WorldInputBlocked) return;
            if (UseVisualDatabase)
            {
                lastFacing = GetAimDirection();
                ItemData equippedWeapon = EquippedWeaponItem;
                bool weaponBroken = equippedWeapon != null && equipment.IsWeaponBroken(equippedWeapon);

                if (!weaponBroken && activeProfile != null && activeProfile.weaponKind == PlayerWeaponKind.Bow)
                {
                    if (bowManaCost > 0 && stats != null && !stats.TrySpendMana(bowManaCost))
                        return;
                    StartActionCoroutine(PlayWeaponAttack(PlayBowAttack(), equippedWeapon));
                    return;
                }

                if (!weaponBroken && activeProfile != null && activeProfile.weaponKind == PlayerWeaponKind.Sword)
                {
                    if (activeProfile.specialAttackSprites != null && activeProfile.specialAttackSprites.Length > 0 && TryAdvanceCombo())
                    {
                        StartActionCoroutine(PlayWeaponAttack(PlaySwordSpecialAttack(activeProfile.specialAttackSprites), equippedWeapon));
                        return;
                    }
                    Sprite[] swordFrames = (activeProfile.attackSprites != null && activeProfile.attackSprites.Length >= 32)
                        ? activeProfile.attackSprites
                        : attackSprites;
                    StartActionCoroutine(PlayWeaponAttack(PlayMelee4DirAttack(swordFrames), equippedWeapon));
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

        private IEnumerator PlayWeaponAttack(IEnumerator action, ItemData weapon)
        {
            DungeonMerchant.Core.AudioService.Cue("attack");
            // A last-durability hit still resolves with its weapon before it breaks.
            try { while (action.MoveNext()) yield return action.Current; }
            finally
            {
                (action as System.IDisposable)?.Dispose();
                if (weapon != null && equipment != null) equipment.ConsumeWeaponDurability(weapon, 1);
            }
        }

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
                if (frame == attackHitFrame && !HubMenuHotkeys.WorldInputBlocked)
                    ApplyAttackDamage(attackFacing);

                yield return new WaitForSeconds(frameDuration);
            }

            isAttacking = false;
            isSkillMotion = false;
            ApplyLocomotionSprite(false, 1f);
        }

        private IEnumerator PlayUnarmedPunch(Sprite[] punchFrames)
        {
            if (punchFrames == null || punchFrames.Length == 0 || spriteRenderer == null)
                yield break;
            DungeonMerchant.Core.AudioService.Cue("attack");

            isAttacking = true;
            Vector2 attackFacing = lastFacing;
            float speedMul = stats != null ? Mathf.Max(0.2f, stats.AttackSpeed) : 1f;
            float frameDuration = 1f / (punchFramesPerSecond * speedMul);
            int hitIdx = Mathf.Clamp(attackHitFrame, 0, punchFrames.Length - 1);
            spriteRenderer.flipX = attackFacing.x < 0f;

            for (int frame = 0; frame < punchFrames.Length; frame++)
            {
                SetAttackFrame(punchFrames[frame]);
                if (frame == hitIdx && !HubMenuHotkeys.WorldInputBlocked)
                {
                    int hits = ApplyAttackDamage(attackFacing, punchKnockback);
                    if (hits > 0 && punchManaRestoreOnHit > 0 && stats != null)
                        stats.RestoreMana(punchManaRestoreOnHit);
                }

                yield return new WaitForSeconds(frameDuration);
            }

            spriteRenderer.flipX = false;
            isAttacking = false;
            isSkillMotion = false;
            ApplyLocomotionSprite(false, 1f);
        }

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

        private IEnumerator PlaySwordSpecialAttack(Sprite[] specialFrames)
        {
            if (spriteRenderer == null)
                yield break;

            isAttacking = true;
            isSprinting = false;

            Vector2 attackFacing = lastFacing;
            float speedMul = stats != null ? Mathf.Max(0.2f, stats.AttackSpeed) : 1f;
            float frameDuration = 1f / (attackFramesPerSecond * speedMul);

            bool has4DirSpecial = specialFrames != null && specialFrames.Length >= 32;
            bool facingVertical = Mathf.Abs(attackFacing.y) > Mathf.Abs(attackFacing.x);
            Sprite[] sword4Dir = (activeProfile != null && activeProfile.attackSprites != null && activeProfile.attackSprites.Length >= 32)
                ? activeProfile.attackSprites
                : attackSprites;

            bool use4DirVerticalWithVfx = !has4DirSpecial && facingVertical && sword4Dir != null && sword4Dir.Length >= 32;

            Sprite[] framesToPlay;
            int frameOffset;
            int frameCount;
            if (has4DirSpecial)
            {
                framesToPlay = specialFrames;
                frameOffset = GetDirectionIndex(attackFacing) * 8;
                frameCount = 8;
                spriteRenderer.flipX = false;
            }
            else if (use4DirVerticalWithVfx)
            {
                framesToPlay = sword4Dir;
                frameOffset = GetDirectionIndex(attackFacing) * 8;
                frameCount = 8;
                spriteRenderer.flipX = false;
            }
            else
            {
                if (specialFrames == null || specialFrames.Length == 0)
                {
                    isAttacking = false;
                    yield break;
                }
                framesToPlay = specialFrames;
                frameOffset = 0;
                frameCount = specialFrames.Length;
                spriteRenderer.flipX = attackFacing.x < -0.01f;
            }

            int hitIdx = Mathf.Clamp(attackHitFrame, 0, frameCount - 1);
            int vfxIdx = Mathf.Max(0, hitIdx - 1);

            for (int frame = 0; frame < frameCount; frame++)
            {
                SetAttackFrame(framesToPlay[frameOffset + frame]);
                if (use4DirVerticalWithVfx && frame == vfxIdx && !HubMenuHotkeys.WorldInputBlocked)
                {
                    StartCoroutine(PlaySlashArcVfx(attackFacing, GetSwordSpecialColor()));
                }

                if (frame == hitIdx && !HubMenuHotkeys.WorldInputBlocked)
                {
                    ApplyAttackDamage(
                        attackFacing,
                        swordSpecialKnockback,
                        swordSpecialDamageMultiplier,
                        attackHitDistance * swordSpecialHitDistanceMultiplier,
                        attackHitRadius * swordSpecialHitRadiusMultiplier);
                }

                yield return new WaitForSeconds(frameDuration);
            }

            spriteRenderer.flipX = false;
            isAttacking = false;
            isSkillMotion = false;
            ApplyLocomotionSprite(false, 1f);
        }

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

        private IEnumerator PlaySlashArcVfx(Vector2 direction, Color tint)
        {
            Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.down;
            GameObject go = new GameObject("SwordSpecialSlashArc");
            go.transform.position = transform.position + (Vector3)(dir * (attackHitDistance * 0.95f));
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
                float scale = Mathf.Lerp(0.85f, 1.35f, t);
                go.transform.localScale = new Vector3(scale, scale, 1f);
                go.transform.position = startPos + (Vector3)(dir * (0.24f * t));
                Color c = tint;
                c.a = tint.a * (1f - t * t);
                sr.color = c;
                yield return null;
            }

            Destroy(go);
        }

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
            spriteRenderer.flipX = castDir.x < -0.01f || (Mathf.Abs(castDir.x) <= 0.01f && lastFacing.x < 0f);

            for (int frame = 0; frame < castFrames.Length; frame++)
            {
                SetAttackFrame(castFrames[frame]);
                if (frame == releaseIdx && !HubMenuHotkeys.WorldInputBlocked)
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

            spriteRenderer.flipX = false;
            isAttacking = false;
            isCasting = false;
            ApplyLocomotionSprite(false, 1f);
        }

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
                if (frame == releaseIdx && !HubMenuHotkeys.WorldInputBlocked)
                    SpawnBowArrow(aimDir);

                yield return new WaitForSeconds(frameDuration);
            }

            spriteRenderer.flipX = false;
            isAttacking = false;
            isSkillMotion = false;
            ApplyLocomotionSprite(false, 1f);
        }

        private void SpawnBowArrow(Vector2 aimDirection)
        {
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
                if (frame == attackHitFrame && !HubMenuHotkeys.WorldInputBlocked)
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

        private void OnPlayerDamaged(Vector2 hitDirection)
        {
            if (!UseVisualDatabase || isDead || isDodging || isAttacking || isJumping)
                return;

            if (visualDatabase.baseHurt == null || visualDatabase.baseHurt.Length == 0)
                return;

            bool flipLeft = lastFacing.x < 0f;
            StartActionCoroutine(PlayOneShotSequence(visualDatabase.baseHurt, hurtFramesPerSecond, flipLeft, () => isHurting = true, () => isHurting = false));
        }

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

        /// <summary>Resets the death animation and input lock after a checkpoint revive.</summary>
        public void OnPlayerRevived()
        {
            if (!isDead) return;
            StopAllCoroutines();
            actionCoroutine = null;
            actionRoutine = null;
            RestoreSkillMaterial();
            isDead = false;
            isAttacking = isDodging = isJumping = isHurting = isCasting = isSprinting = false;
            normalAttackComboCount = 0;
            if (body != null) body.linearVelocity = Vector2.zero;
            if (spriteRenderer != null) spriteRenderer.flipX = false;
            ApplyLocomotionSprite(false, 1f);
        }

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

        private void StopWhirlwindVfx(bool fade)
        {
            if (whirlwindBack != null && whirlwindBack.Lease == whirlwindBackLease) whirlwindBack.Stop(fade);
            if (whirlwindFront != null && whirlwindFront.Lease == whirlwindFrontLease) whirlwindFront.Stop(fade);
            whirlwindBack = whirlwindFront = null;
        }

        private Sprite[] GetSwordSkillFrames()
        {
            if (activeProfile != null && activeProfile.weaponKind == PlayerWeaponKind.Sword
                && activeProfile.attackSprites != null && activeProfile.attackSprites.Length >= 32)
                return activeProfile.attackSprites;
            // Skill testing can bypass equipment requirements; use a complete sword sheet in that case.
            if (visualDatabase != null && visualDatabase.weaponProfiles != null)
                foreach (var profile in visualDatabase.weaponProfiles)
                    if (profile != null && profile.weaponKind == PlayerWeaponKind.Sword
                        && profile.attackSprites != null && profile.attackSprites.Length >= 32)
                        return profile.attackSprites;
            return null;
        }

        private static Vector2 GetCardinalFacing(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f) return Vector2.down;
            return Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
                ? new Vector2(Mathf.Sign(direction.x), 0f) : new Vector2(0f, Mathf.Sign(direction.y));
        }

        public void PlaySwordSkillSlash(Vector2 direction)
        {
            StartCoroutine(PlaySlashArcVfx(direction, GetSwordSpecialColor()));
        }

        private void RestoreSkillMaterial()
        {
            if (skillMaterialApplied && spriteRenderer != null) spriteRenderer.sharedMaterial = skillOriginalMaterial;
            skillMaterialApplied = false;
            skillOriginalMaterial = null;
        }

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
            isAttacking = isCasting = isDodging = isJumping = isHurting = isSkillMotion = false;
            if (spriteRenderer != null) spriteRenderer.flipX = false;
            if (body != null) body.linearVelocity = Vector2.zero;
        }

        public void PlaySkillPresentation(Sprite[] frames, float fps, int releaseFrame, bool magic, Vector2 aim, System.Action release, Material characterMaterial = null, bool directionalSword = false)
        {
            lastFacing = aim.sqrMagnitude > 0.0001f ? aim.normalized : lastFacing;
            int offset = 0, count = frames != null ? frames.Length : 0;
            if (directionalSword)
            {
                var swordFrames = GetSwordSkillFrames();
                if (swordFrames != null)
                {
                    frames = swordFrames;
                    offset = GetDirectionIndex(GetCardinalFacing(lastFacing)) * 8;
                    count = 8;
                }
            }
            StartActionCoroutine(PlaySkillTimeline(frames, Mathf.Max(1f, fps), releaseFrame, magic,
                !directionalSword && aim.x < -0.01f, release, characterMaterial, offset, count));
        }

        private IEnumerator PlaySkillTimeline(Sprite[] frames, float fps, int releaseFrame, bool magic, bool flip, System.Action release, Material characterMaterial, int offset, int count)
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

        private void SetAttackFrame(Sprite attackSprite)
        {
            if (attackSprite == null || spriteRenderer == null)
                return;

            spriteRenderer.sprite = attackSprite;
        }

        private int ComputeAttackDamage()
        {
            int damage = stats != null ? stats.Attack : attackDamage;
            if (stats != null && Random.value < stats.CritRate)
                damage = Mathf.RoundToInt(damage * stats.CritDamage);
            return damage;
        }

        private int ApplyAttackDamage(
            Vector2 facing,
            float knockbackOverride = -1f,
            float damageMultiplier = 1f,
            float hitDistanceOverride = -1f,
            float hitRadiusOverride = -1f)
        {
            float dist = hitDistanceOverride >= 0f ? hitDistanceOverride : attackHitDistance;
            float radius = hitRadiusOverride > 0f ? hitRadiusOverride : attackHitRadius;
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
                        damageable.TakeDamage(dmg, facing, kb);
                    }
                    break;
                }
            }

            if (damagedTargets.Count > 0)
                StartCoroutine(PlaySlashArcVfx(facing, new Color(0.78f, 0.94f, 1f, 0.9f)));

            return damagedTargets.Count;
        }

        private static Vector3 GetMouseScreenPosition()
        {
            return DungeonMerchant.Core.GameInputService.Pointer;
        }

        private static bool LeftMousePressedThisFrame()
        {
            return DungeonMerchant.Core.GameInputService.Pressed("Attack");
        }

        private static bool RightMousePressedThisFrame()
        {
            return DungeonMerchant.Core.GameInputService.Pressed("WeaponSkill");
        }

        private static bool SprintHeld()
        {
            return DungeonMerchant.Core.GameInputService.Held("Sprint");
        }

        private static bool DodgePressedThisFrame()
        {
            return DungeonMerchant.Core.GameInputService.Pressed("Dodge");
        }

        private static bool JumpPressedThisFrame()
        {
            return DungeonMerchant.Core.GameInputService.Pressed("Jump");
        }

        private static bool WeaponSwapPressedThisFrame()
        {
            return DungeonMerchant.Core.GameInputService.Pressed("SwapWeapon");
        }

        private static int GetFacingState(Vector2 facing)
        {
            if (facing.x < 0f) return WalkLeft;
            if (facing.x > 0f) return WalkRight;
            return facing.y > 0f ? WalkUp : WalkDown;
        }

        private void UpdateWeaponFacing(Vector2 facing)
        {
            if (weaponSprite == null) return;

            float angle = facing.y > 0f ? 90f
                : facing.y < 0f ? -90f
                : facing.x < 0f ? 180f
                : 0f;

            weaponSprite.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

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
