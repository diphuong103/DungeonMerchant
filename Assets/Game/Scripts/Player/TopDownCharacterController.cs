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
        [SerializeField] private float dodgeSpeedMultiplier = 2.15f;
        [SerializeField, Min(0.1f)] private float dodgeCooldown = 0.8f;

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
        [SerializeField, Min(1f)] private float hurtFramesPerSecond = 12f;
        [SerializeField, Min(1f)] private float fallFramesPerSecond = 10f;
        [SerializeField, Min(1f)] private float castFramesPerSecond = 10f;

        [Header("Combat")]
        [SerializeField, Min(0)] private int attackDamage = 20;
        [SerializeField, Range(0, 7)] private int attackHitFrame = 4;
        [SerializeField, Range(0, 7)] private int bowReleaseFrame = 4;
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
        private bool isHurting;
        private bool isCasting;
        private bool isDead;
        private Vector2 dodgeDirection;
        private float nextDodgeTime;
        private float walkAnimTimer;
        private float idleAnimTimer;
        private bool warnedAboutAttackSprites;

        public Vector2 Facing => lastFacing;

        private bool UseVisualDatabase => visualDatabase != null;
        private bool IsBusy => isAttacking || isDodging || isHurting || isCasting || isDead;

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

        private void Update()
        {
            if (isDead)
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

                if (UseVisualDatabase && DodgePressedThisFrame() && Time.time >= nextDodgeTime &&
                    visualDatabase.baseDodge != null && visualDatabase.baseDodge.Length > 0)
                {
                    BeginDodge();
                    return;
                }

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

            float moveSpeed = stats != null ? stats.MoveSpeed : speed;
            if (isDodging)
            {
                body.linearVelocity = dodgeDirection * (moveSpeed * dodgeSpeedMultiplier);
                return;
            }

            if (isAttacking || isCasting)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            float stairSpeed = DungeonMerchant.World.CryptStairSurface.SpeedMultiplier(body.position, movement, gameObject.scene);
            body.linearVelocity = movement * (moveSpeed * stairSpeed);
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

            // Unarmed facing down uses dedicated breathing idle animation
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

            // Equipped weapons (or other facings) hold the neutral standing pose of walk-4dir
            // so the equipped sword/bow stays visible on the player's back in all 4 directions.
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
            dodgeDirection = movement.sqrMagnitude > 0.0001f ? movement.normalized : lastFacing;
            if (dodgeDirection.sqrMagnitude < 0.0001f)
                dodgeDirection = Vector2.down;

            nextDodgeTime = Time.time + dodgeCooldown;
            bool flipLeft = dodgeDirection.x < -0.01f || (Mathf.Abs(dodgeDirection.x) <= 0.01f && lastFacing.x < 0f);
            StartActionCoroutine(PlayOneShotSequence(visualDatabase.baseDodge, dodgeFramesPerSecond, flipLeft, () => isDodging = true, () => isDodging = false));
        }

        private void BeginAttack()
        {
            if (UseVisualDatabase)
            {
                if (activeProfile != null && activeProfile.weaponKind == PlayerWeaponKind.Bow)
                {
                    StartActionCoroutine(PlayBowAttack());
                    return;
                }

                if (activeProfile != null && activeProfile.weaponKind == PlayerWeaponKind.Sword)
                {
                    Sprite[] swordFrames = (activeProfile.attackSprites != null && activeProfile.attackSprites.Length >= 32)
                        ? activeProfile.attackSprites
                        : attackSprites;
                    StartActionCoroutine(PlayMelee4DirAttack(swordFrames));
                    return;
                }

                // Unarmed punch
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
            float frameDuration = 1f / (attackFramesPerSecond * speedMul);
            int hitIdx = Mathf.Clamp(attackHitFrame, 0, punchFrames.Length - 1);
            spriteRenderer.flipX = attackFacing.x < 0f;

            for (int frame = 0; frame < punchFrames.Length; frame++)
            {
                SetAttackFrame(punchFrames[frame]);
                if (frame == hitIdx && !HubMenuHotkeys.WorldInputBlocked)
                    ApplyAttackDamage(attackFacing);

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
            Vector2 attackFacing = lastFacing;
            float speedMul = stats != null ? Mathf.Max(0.2f, stats.AttackSpeed) : 1f;
            float frameDuration = 1f / (bowFramesPerSecond * speedMul);

            bool is4DirSheet = frames.Length >= 32;
            int frameCount = is4DirSheet ? 8 : frames.Length;
            int frameOffset = is4DirSheet ? GetDirectionIndex(attackFacing) * 8 : 0;
            int releaseIdx = Mathf.Clamp(bowReleaseFrame, 0, frameCount - 1);
            spriteRenderer.flipX = !is4DirSheet && attackFacing.x < 0f;

            for (int frame = 0; frame < frameCount; frame++)
            {
                SetAttackFrame(frames[frameOffset + frame]);
                if (frame == releaseIdx && !HubMenuHotkeys.WorldInputBlocked)
                    SpawnBowArrow(attackFacing);

                yield return new WaitForSeconds(frameDuration);
            }

            spriteRenderer.flipX = false;
            isAttacking = false;
            ApplyLocomotionSprite(false, 1f);
        }

        private void SpawnBowArrow(Vector2 facing)
        {
            int damage = ComputeAttackDamage();
            Vector3 spawnPos = transform.position + (Vector3)(facing.normalized * 0.35f);
            Color tint = activeProfile != null ? activeProfile.arrowTint : Color.white;
            Sprite customArrow = activeProfile != null ? activeProfile.customArrowSprite : null;
            int layerId = spriteRenderer != null ? spriteRenderer.sortingLayerID : 0;
            int order = spriteRenderer != null ? spriteRenderer.sortingOrder : 0;

            PlayerArrowProjectile.Spawn(
                spawnPos,
                facing,
                arrowSpeed,
                damage,
                attackKnockback,
                transform,
                customArrow,
                tint,
                layerId,
                order);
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
                // The game-over UI pauses time immediately. Death must still finish.
                if (holdLastFrame)
                    yield return new WaitForSecondsRealtime(frameDuration);
                else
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
            if (!UseVisualDatabase || isDead || isDodging || isAttacking)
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
            // Interrupted actions do not reach their normal completion callbacks.
            isAttacking = false;
            isDodging = false;
            isHurting = false;
            isCasting = false;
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

        private void ApplyAttackDamage(Vector2 facing)
        {
            Vector2 hitCenter = (Vector2)transform.position + facing * attackHitDistance;
            Collider2D[] hits = Physics2D.OverlapCircleAll(hitCenter, attackHitRadius);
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
                        damageable.TakeDamage(ComputeAttackDamage(), facing, attackKnockback);
                    break;
                }
            }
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
            return Keyboard.current != null &&
                   (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.leftShiftKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftShift);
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
