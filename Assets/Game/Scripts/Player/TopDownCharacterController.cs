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
        [SerializeField] private float dodgeSpeedMultiplier = 2.15f;
        [SerializeField, Min(0.1f)] private float dodgeCooldown = 0.8f;
        [SerializeField, Min(0f)] private float dodgeStaminaCost = 25f;
        [SerializeField] private float jumpSpeedMultiplier = 1.15f;
        [SerializeField, Min(0.1f)] private float jumpCooldown = 0.55f;
        [SerializeField, Min(0f)] private float jumpStaminaCost = 15f;

        [Header("Visual Profiles (Base + 4 Swords + 4 Bows)")]
        [SerializeField] private PlayerWeaponVisualDatabase visualDatabase;
        [SerializeField] private Transform weaponSprite;
        [SerializeField] private Sprite[] attackSprites = new Sprite[32];

        [Header("Animation Speeds")]
        [SerializeField, Min(1f)] private float walkFramesPerSecond = 8f;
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
        [SerializeField, Min(0)] private int bowManaCost = 3;
        [SerializeField, Min(1f)] private float punchFramesPerSecond = 18f;
        [SerializeField, Min(0f)] private float punchKnockback = 2.6f;
        [SerializeField, Min(0)] private int punchManaRestoreOnHit = 4;
        [SerializeField, Min(0f)] private float attackHitDistance = 0.48f;
        [SerializeField, Min(0.05f)] private float attackHitRadius = 0.38f;
        [SerializeField, Min(0f)] private float attackKnockback = 1.5f;
        [SerializeField, Min(1f)] private float arrowSpeed = 10f;
        [SerializeField] private PlayerEquipment equipment;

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
        private bool isAttacking;
        private bool isDodging;
        private bool isJumping;
        private bool isHurting;
        private bool isCasting;
        private bool isDead;
        private Vector2 dodgeDirection;
        private Vector2 jumpDirection;
        private float nextDodgeTime;
        private float nextJumpTime;
        private float walkAnimTimer;
        private float idleAnimTimer;
        private bool warnedAboutAttackSprites;
        private bool hasMapBounds;
        private Bounds mapBounds;
        [SerializeField, Min(0f)] private float mapEdgePadding = 0.45f;
        [SerializeField, Min(0f)] private float mapBottomPadding = 0.45f;

        public Vector2 Facing => lastFacing;
        public bool IsDead => isDead;
        public bool IsBusy => isAttacking || isDodging || isJumping || isHurting || isCasting || isDead;
        private bool UseVisualDatabase => visualDatabase != null;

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
        }

        private void OnDisable()
        {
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

            activeProfile = mainHand != null ? visualDatabase.FindProfile(mainHand.ItemId) : null;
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
            Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : lastFacing;
            Vector3 spawnPos = transform.position + (Vector3)(dir * 0.4f);
            int layerId = spriteRenderer != null ? spriteRenderer.sortingLayerID : 0;
            int order = spriteRenderer != null ? spriteRenderer.sortingOrder : 0;

            PlayerArrowProjectile.Spawn(
                spawnPos,
                dir,
                projectileSpeed,
                damage,
                attackKnockback,
                transform,
                null,
                tint,
                layerId,
                order,
                maxHits);
        }

        public void DealAreaSkillDamage(float radius, int damage, float knockback)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, radius);
            HashSet<int> damagedTargets = new HashSet<int>();
            foreach (Collider2D hit in hits)
            {
                if (hit == null || hit.transform == transform || hit.transform.IsChildOf(transform))
                    continue;

                MonoBehaviour[] behaviours = hit.GetComponentsInParent<MonoBehaviour>();
                foreach (MonoBehaviour behaviour in behaviours)
                {
                    if (!(behaviour is IDamageable damageable))
                        continue;

                    if (damagedTargets.Add(behaviour.GetInstanceID()))
                    {
                        Vector2 push = ((Vector2)(hit.transform.position - transform.position)).normalized;
                        if (push.sqrMagnitude < 0.001f) push = lastFacing;
                        damageable.TakeDamage(damage, push, knockback);
                    }
                    break;
                }
            }
        }

        private void Update()
        {
            if (isDead || !Application.isFocused)
            {
                movement = Vector2.zero;
                return;
            }

            if (HubMenuHotkeys.WorldInputBlocked)
            {
                movement = Vector2.zero;
                if (!UseVisualDatabase && !isAttacking && animator != null)
                    animator.speed = 0f;
                else if (UseVisualDatabase && !IsBusy)
                    ApplyLocomotionSprite(false, 1f);
                return;
            }

            movement = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            movement = Vector2.ClampMagnitude(movement, 1f);

            if (!IsBusy)
            {
                bool isMoving = movement.sqrMagnitude > 0.0001f;
                if (isMoving)
                {
                    Vector2 facing = Mathf.Abs(movement.x) > Mathf.Abs(movement.y)
                        ? new Vector2(Mathf.Sign(movement.x), 0f)
                        : new Vector2(0f, Mathf.Sign(movement.y));

                    if (facing != lastFacing)
                    {
                        lastFacing = facing;
                        walkAnimTimer = 0f;
                        if (!UseVisualDatabase && animator != null)
                        {
                            animator.Play(GetFacingState(facing), 0, 0f);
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
                    animator.speed = isMoving ? stairSpeed : 0f;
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

                // Left Click = Attack (Sword slash / Bow shoot / Unarmed punch)
                if (LeftMousePressedThisFrame() &&
                    (UnityEngine.EventSystems.EventSystem.current == null ||
                     !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()))
                {
                    BeginAttack();
                }
            }
        }

        private void FixedUpdate()
        {
            if (isDead || HubMenuHotkeys.WorldInputBlocked)
            {
                movement = Vector2.zero;
                body.linearVelocity = Vector2.zero;
                return;
            }

            float bonusSpeed = stats != null ? Mathf.Max(0f, stats.MoveSpeed - stats.BaseMoveSpeed) : 0f;
            float unarmedBonus = activeProfile == null ? unarmedSpeedBonus : 0f;
            float moveSpeed = Mathf.Max(0.1f, speed + bonusSpeed + unarmedBonus);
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
            body.linearVelocity = movement * (moveSpeed * stairSpeed);
            ClampInsideMapBounds();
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
            if (spriteRenderer == null || visualDatabase == null)
                return;

            spriteRenderer.flipX = false;

            Sprite[] walkSheet = GetActiveWalk4Dir();
            if (isMoving)
            {
                idleAnimTimer = 0f;
                if (walkSheet != null && walkSheet.Length >= 16)
                {
                    walkAnimTimer += Time.deltaTime * walkFramesPerSecond * Mathf.Max(0.25f, speedMultiplier);
                    int frameInRow = Mathf.FloorToInt(walkAnimTimer) % 4;
                    int dirIndex = GetDirectionIndex(lastFacing);
                    Sprite frame = walkSheet[dirIndex * 4 + frameInRow];
                    if (frame != null)
                        spriteRenderer.sprite = frame;
                }
                return;
            }

            walkAnimTimer = 0f;

            if (activeProfile == null && lastFacing.y < 0f &&
                visualDatabase.baseIdle != null && visualDatabase.baseIdle.Length > 0)
            {
                idleAnimTimer += Time.deltaTime * idleFramesPerSecond;
                int idleIndex = Mathf.FloorToInt(idleAnimTimer) % visualDatabase.baseIdle.Length;
                Sprite frame = visualDatabase.baseIdle[idleIndex];
                if (frame != null)
                    spriteRenderer.sprite = frame;
                return;
            }

            if (walkSheet != null && walkSheet.Length >= 16)
            {
                int dirIndex = GetDirectionIndex(lastFacing);
                Sprite standFrame = walkSheet[dirIndex * 4 + 1];
                if (standFrame == null)
                    standFrame = walkSheet[dirIndex * 4];
                if (standFrame != null)
                    spriteRenderer.sprite = standFrame;
            }
        }

        private Sprite[] GetActiveWalk4Dir()
        {
            if (activeProfile != null && activeProfile.walk4Dir != null && activeProfile.walk4Dir.Length >= 16)
                return activeProfile.walk4Dir;
            return visualDatabase != null ? visualDatabase.baseWalk4Dir : null;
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

        private void BeginJump()
        {
            if (stats != null && !stats.TrySpendStamina(jumpStaminaCost))
                return;

            jumpDirection = movement.sqrMagnitude > 0.0001f ? movement.normalized : Vector2.zero;
            nextJumpTime = Time.time + jumpCooldown;

            Sprite[] jumpFrames = activeProfile != null ? activeProfile.jumpSprites : null;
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
            if (UseVisualDatabase)
            {
                ItemData equippedWeapon = equipment != null ? equipment.GetEquipped(EquipmentSlot.MainHand) : null;
                bool weaponBroken = equippedWeapon != null && equipment.IsWeaponBroken(equippedWeapon);

                if (!weaponBroken && activeProfile != null && activeProfile.weaponKind == PlayerWeaponKind.Bow)
                {
                    if (bowManaCost > 0 && stats != null && !stats.TrySpendMana(bowManaCost))
                        return;
                    if (equippedWeapon != null)
                        equipment.ConsumeWeaponDurability(equippedWeapon, 1);
                    StartActionCoroutine(PlayBowAttack());
                    return;
                }

                if (!weaponBroken && activeProfile != null && activeProfile.weaponKind == PlayerWeaponKind.Sword)
                {
                    if (equippedWeapon != null)
                        equipment.ConsumeWeaponDurability(equippedWeapon, 1);
                    Sprite[] swordFrames = (activeProfile.attackSprites != null && activeProfile.attackSprites.Length >= 32)
                        ? activeProfile.attackSprites
                        : attackSprites;
                    StartActionCoroutine(PlayMelee4DirAttack(swordFrames));
                    return;
                }

                if (visualDatabase.basePunch != null && visualDatabase.basePunch.Length > 0)
                {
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
            ApplyLocomotionSprite(false, 1f);
        }

        private IEnumerator PlayUnarmedPunch(Sprite[] punchFrames)
        {
            if (punchFrames == null || punchFrames.Length == 0 || spriteRenderer == null)
                yield break;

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
            int order = spriteRenderer != null ? spriteRenderer.sortingOrder : 0;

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

            isDead = true;
            isAttacking = false;
            isDodging = false;
            isJumping = false;
            isHurting = false;
            isCasting = false;
            body.linearVelocity = Vector2.zero;

            Sprite[] fallFrames = (activeProfile != null && activeProfile.fallSprites != null && activeProfile.fallSprites.Length > 0)
                ? activeProfile.fallSprites
                : visualDatabase.baseFall;

            if (fallFrames != null && fallFrames.Length > 0)
                StartActionCoroutine(PlayOneShotSequence(fallFrames, fallFramesPerSecond, lastFacing.x < 0f, null, null, holdLastFrame: true));
        }

        private void StartActionCoroutine(IEnumerator routine)
        {
            if (actionCoroutine != null)
                StopCoroutine(actionCoroutine);
            actionCoroutine = StartCoroutine(routine);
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

        private int ApplyAttackDamage(Vector2 facing, float knockbackOverride = -1f)
        {
            Vector2 hitCenter = (Vector2)transform.position + facing * attackHitDistance;
            Collider2D[] hits = Physics2D.OverlapCircleAll(hitCenter, attackHitRadius);
            HashSet<int> damagedTargets = new HashSet<int>();
            float kb = knockbackOverride >= 0f ? knockbackOverride : attackKnockback;

            foreach (Collider2D hit in hits)
            {
                if (hit == null || hit.transform == transform || hit.transform.IsChildOf(transform))
                    continue;

                MonoBehaviour[] behaviours = hit.GetComponentsInParent<MonoBehaviour>();
                foreach (MonoBehaviour behaviour in behaviours)
                {
                    if (!(behaviour is IDamageable damageable))
                        continue;

                    if (damagedTargets.Add(behaviour.GetInstanceID()))
                        damageable.TakeDamage(ComputeAttackDamage(), facing, kb);
                    break;
                }
            }

            return damagedTargets.Count;
        }

        private static Vector3 GetMouseScreenPosition()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                Vector2 pos = Mouse.current.position.ReadValue();
                return new Vector3(pos.x, pos.y, 0f);
            }
#endif
            return Input.mousePosition;
        }

        private static bool LeftMousePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown(0);
#endif
        }

        private static bool DodgePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current == null) return false;
            if (Keyboard.current.leftMetaKey.isPressed || Keyboard.current.rightMetaKey.isPressed ||
                Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed ||
                Keyboard.current.leftAltKey.isPressed || Keyboard.current.rightAltKey.isPressed ||
                Keyboard.current.printScreenKey.isPressed || Keyboard.current.printScreenKey.wasPressedThisFrame)
                return false;
            return Keyboard.current.leftShiftKey.wasPressedThisFrame;
#else
            if (Input.GetKey(KeyCode.LeftWindows) || Input.GetKey(KeyCode.RightWindows) ||
                Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
                Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt) ||
                Input.GetKey(KeyCode.Print) || Input.GetKeyDown(KeyCode.Print))
                return false;
            return Input.GetKeyDown(KeyCode.LeftShift);
#endif
        }

        private static bool JumpPressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Space);
#endif
        }

        private static bool WeaponSwapPressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            bool key = Keyboard.current != null && Keyboard.current.xKey.wasPressedThisFrame;
            bool scroll = Mouse.current != null && Mathf.Abs(Mouse.current.scroll.ReadValue().y) > 0.01f;
            return key || scroll;
#else
            return Input.GetKeyDown(KeyCode.X) || Mathf.Abs(Input.mouseScrollDelta.y) > 0.01f;
#endif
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
            if (facing.y < 0f) return 0; // down
            if (facing.x < 0f) return 1; // left
            if (facing.x > 0f) return 2; // right
            return 3; // up
        }
    }
}
