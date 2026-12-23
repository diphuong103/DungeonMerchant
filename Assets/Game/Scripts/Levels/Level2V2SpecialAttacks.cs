using System.Collections;
using DungeonMerchant.Enemies;
using DungeonMerchant.Player;
using UnityEngine;

namespace DungeonMerchant.Levels
{
    // [TÌM] chiêu đặc biệt quái màn 2 | boss màn 2
    // [TIM] chieu dac biet quai man 2 | boss man 2
    // [BC-AI][BC-BOSS] Đòn đặc biệt của quái/boss Level 2 (Cự Thần Đầm Lầy).
    /// <summary>Readable, Level 1-style special attacks for the sprite-only Level 2 V2 enemies.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyBrain))]
    public sealed class Level2V2SpecialAttacks : MonoBehaviour
    {
        private EnemyBrain brain;
        private SpriteRenderer visual;
        private Transform player;
        private PlayerHealth playerHealth;
        private Coroutine attack;
        private CryptTelegraph acidPool;
        private CryptTelegraph activeTell;
        private GameObject activeFx;
        private float nextAttackAt;
        private float acidExpiresAt;
        private float nextAcidTickAt;
        private bool bossSpinNext;

        // Mô tả: Lấy EnemyBrain (máu/AI) và SpriteRenderer của quái màn 2.
        private void Awake()
        {
            brain = GetComponent<EnemyBrain>();
            visual = GetComponent<SpriteRenderer>();
        }

        // Mô tả: Đăng ký sự kiện quái chết; hẹn đòn đặc biệt đầu tiên sau 2.5–4 giây.
        private void OnEnable()
        {
            if (brain == null) brain = GetComponent<EnemyBrain>();
            if (brain != null) brain.Died += OnOwnerDied;
            nextAttackAt = Time.time + Random.Range(2.5f, 4f);
        }

        // Mô tả: Hủy đăng ký sự kiện, hủy đòn đang ra và xóa vũng axit.
        private void OnDisable()
        {
            if (brain != null) brain.Died -= OnOwnerDied;
            CancelAttack();
            ClearAcidPool();
        }

        // Mô tả: Chọn đòn đặc biệt theo loại quái màn 2 khi hết hồi chiêu và khoảng cách phù hợp:
        //   goblin_spearman/shadow_bat → đâm hình quạt; skeleton_warrior/dark_cultist_mage → bắn đường thẳng;
        //   slime → vũng axit; orc_boss → luân phiên dậm đất (Ground Slam) và xoáy lốc (Whirlwind, khi ở gần).
        //   Boss dưới 30% máu hồi chiêu dậm đất nhanh hơn (6.5s thay vì 9s).
        private void Update()
        {
            if (brain == null || brain.IsDead) return;
            FindPlayer();
            if (player == null || playerHealth == null || playerHealth.IsDead) return;

            UpdateAcidPool();
            if (attack != null || Time.time < nextAttackAt || Time.timeScale <= 0f) return;

            float distance = Vector2.Distance(transform.position, player.position);
            switch (brain.EnemyId)
            {
                case "goblin_spearman":
                    if (distance <= 4.2f && distance >= 1.25f)
                        Begin(SpearThrust(new Color(1f, 0.66f, 0.16f, 0.95f), 11), 6.5f);
                    break;
                case "shadow_bat":
                    if (distance <= 4.2f && distance >= 1.25f)
                        Begin(SpearThrust(new Color(0.62f, 0.3f, 1f, 0.95f), 9), 5.5f);
                    break;
                case "skeleton_warrior":
                    if (distance <= 7f && distance >= 2f)
                        Begin(BoneLine(new Color(0.58f, 0.86f, 1f, 0.95f), "PixelFX/arrow_cream", 10), 7.5f);
                    break;
                case "dark_cultist_mage":
                    if (distance <= 7f && distance >= 2f)
                        Begin(BoneLine(new Color(0.75f, 0.28f, 1f, 0.95f), "PixelFX/shadow_bolt", 13), 6.5f);
                    break;
                case "slime":
                    if (distance <= 5.5f && distance >= 1.8f && acidPool == null)
                        Begin(AcidPoolAttack(), 8f);
                    break;
                case "orc_boss":
                    if (distance <= 6.5f)
                    {
                        if (bossSpinNext && distance <= 3.6f) Begin(WhirlwindSpin(), 8f);
                        else Begin(GroundSlam(), brain.CurrentHealth <= brain.MaxHealth * 0.3f ? 6.5f : 9f);
                        bossSpinNext = !bossSpinNext;
                    }
                    break;
            }
        }

        // Mô tả: Bắt đầu một đòn đặc biệt: đặt hồi chiêu, phát âm cảnh báo và chạy coroutine của đòn.
        private void Begin(IEnumerator routine, float cooldown)
        {
            nextAttackAt = Time.time + cooldown;
            DungeonMerchant.Core.AudioService.Cue("warning");
            attack = StartCoroutine(routine);
        }

        // Mô tả: Đòn đâm hình quạt (tầm 3.4, góc 62°): báo trước 0.72s rồi gây sát thương người chơi nếu đứng trong vùng
        //   và không bị tường che, kèm đẩy lùi.
        private IEnumerator SpearThrust(Color tint, int damage)
        {
            Vector2 direction = DirectionToPlayer();
            const float range = 3.4f;
            CryptTelegraph tell = activeTell = CryptTelegraph.Create(null, transform.position, direction,
                CryptThreatShape.Arc, range, 62f, 0f, tint);
            tell.HideVisuals();
            yield return new WaitForSeconds(0.72f);
            if (!brain.IsDead && tell != null)
            {
                tell.SetActiveColor(new Color(1f, 0.18f, 0.12f));
                SpawnFx("PixelFX/dash_streak", transform.position + (Vector3)(direction * 0.8f), 18f, 1.5f, direction);
                if (player != null && playerHealth != null && tell.Contains(player.position) && HasSight(player.position))
                    playerHealth.TakeDamage(brain.ScaleDamage(damage), direction, 2f);
            }
            DestroyTell(tell);
            attack = null;
        }

        // Mô tả: Đòn bắn theo đường thẳng (tầm 6.2): báo trước 0.8s rồi gây sát thương người chơi trong đường bắn nếu có tầm nhìn.
        private IEnumerator BoneLine(Color tint, string effect, int damage)
        {
            Vector2 direction = DirectionToPlayer();
            const float range = 6.2f;
            CryptTelegraph tell = activeTell = CryptTelegraph.Create(null, transform.position, direction,
                CryptThreatShape.Line, range, 0f, 0.8f, tint);
            tell.HideVisuals();
            yield return new WaitForSeconds(0.8f);
            if (!brain.IsDead && tell != null)
            {
                tell.SetActiveColor(new Color(0.88f, 0.96f, 1f));
                SpawnFx(effect, transform.position + (Vector3)(direction * 1.2f), 20f, 0.8f, direction);
                if (player != null && playerHealth != null && tell.Contains(player.position) && HasSight(player.position))
                    playerHealth.TakeDamage(brain.ScaleDamage(damage), direction, 1.25f);
            }
            DestroyTell(tell);
            attack = null;
        }

        // Mô tả: Slime phun vũng axit tại vị trí người chơi: báo trước 0.72s rồi tạo vũng tồn tại 3.2 giây.
        private IEnumerator AcidPoolAttack()
        {
            Vector2 point = player != null ? (Vector2)player.position : (Vector2)transform.position;
            CryptTelegraph tell = activeTell = CryptTelegraph.Create(null, point, Vector2.up,
                CryptThreatShape.Circle, 1.45f, 360f, 0f, new Color(0.25f, 1f, 0.34f, 0.95f));
            tell.HideVisuals();
            yield return new WaitForSeconds(0.72f);
            if (brain.IsDead || tell == null)
            {
                DestroyTell(tell);
                attack = null;
                yield break;
            }

            // The landed pool is the hazard itself (not a warning), so it stays visible.
            tell.ShowVisuals();
            tell.SetActiveColor(new Color(0.38f, 1f, 0.22f));
            acidPool = tell;
            activeTell = null;
            acidExpiresAt = Time.time + 3.2f;
            nextAcidTickAt = Time.time + 0.2f;
            SpawnFx("PixelFX/soul_impact", point, 16f, 1.6f, Vector2.up);
            attack = null;
        }

        // [TÌM] boss màn 2 đập đất
        // [TIM] boss man 2 dap dat
        // Mô tả: Boss dậm đất quanh mình (bán kính 3.5, khi nổi giận dưới 30% máu là 4.35 và báo trước ngắn hơn):
        //   gây 20 sát thương (28 khi nổi giận) và đẩy lùi mạnh người chơi trong vòng.
        private IEnumerator GroundSlam()
        {
            bool enraged = brain.CurrentHealth <= brain.MaxHealth * 0.3f;
            float radius = enraged ? 4.35f : 3.5f;
            Vector2 center = transform.position;
            CryptTelegraph tell = activeTell = CryptTelegraph.Create(null, center, Vector2.up,
                CryptThreatShape.Circle, radius, 360f, 0f,
                enraged ? new Color(1f, 0.2f, 0.1f, 1f) : new Color(1f, 0.58f, 0.14f, 0.95f));
            tell.HideVisuals();
            yield return new WaitForSeconds(enraged ? 0.82f : 1.12f);
            if (!brain.IsDead && tell != null)
            {
                tell.SetActiveColor(new Color(1f, 0.12f, 0.08f));
                SpawnFx("SpellFX/shockwave_burst", center, 16f, radius * 2.7f, Vector2.up);
                if (player != null && playerHealth != null && tell.Contains(player.position))
                    playerHealth.TakeDamage(brain.ScaleDamage(enraged ? 28 : 20),
                        ((Vector2)player.position - center).normalized, 3.5f);
            }
            DestroyTell(tell);
            attack = null;
        }

        // Mô tả: Boss xoáy lốc (bán kính 2.7): báo trước 0.72s, xoay 1.35 giây với hiệu ứng khung hình,
        //   cứ 0.42s gây 8 sát thương người chơi trong vòng.
        private IEnumerator WhirlwindSpin()
        {
            Vector2 center = transform.position;
            const float radius = 2.7f;
            CryptTelegraph tell = activeTell = CryptTelegraph.Create(null, center, Vector2.up,
                CryptThreatShape.Circle, radius, 360f, 0f, new Color(0.78f, 0.26f, 1f, 0.92f));
            tell.HideVisuals();
            yield return new WaitForSeconds(0.72f);
            if (brain.IsDead || tell == null) { DestroyTell(tell); attack = null; yield break; }

            tell.SetActiveColor(new Color(1f, 0.32f, 0.82f));
            Sprite[] frames = Resources.LoadAll<Sprite>("BossSkillsPack/boss/whirlwind_spin");
            System.Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
            GameObject fx = activeFx = new GameObject("Orc Warlord Whirlwind");
            fx.transform.position = transform.position + Vector3.up * 0.45f;
            fx.transform.localScale = Vector3.one * 1.05f;
            SpriteRenderer fxRenderer = fx.AddComponent<SpriteRenderer>();
            fxRenderer.sortingLayerID = visual != null ? visual.sortingLayerID : 0;
            fxRenderer.sortingOrder = SkillVfxLibrary.SortingOrder(visual) + 3;
            float nextHit = Time.time;
            float endAt = Time.time + 1.35f;
            int frameIndex = 0;
            while (Time.time < endAt && !brain.IsDead)
            {
                if (frames.Length > 0) fxRenderer.sprite = frames[frameIndex++ % frames.Length];
                if (Time.time >= nextHit)
                {
                    nextHit = Time.time + 0.42f;
                    if (player != null && playerHealth != null && tell.Contains(player.position))
                        playerHealth.TakeDamage(brain.ScaleDamage(8), ((Vector2)player.position - center).normalized, 1.1f);
                }
                yield return new WaitForSeconds(0.1f);
            }
            Destroy(fx);
            DestroyTell(tell);
            attack = null;
        }

        // Mô tả: Vũng axit: hết hạn thì xóa; người chơi đứng trong vũng mất 5 máu mỗi 0.85 giây.
        private void UpdateAcidPool()
        {
            if (acidPool == null) return;
            if (Time.time >= acidExpiresAt)
            {
                ClearAcidPool();
                return;
            }
            if (player != null && playerHealth != null && Time.time >= nextAcidTickAt
                && acidPool.Contains(player.position))
            {
                nextAcidTickAt = Time.time + 0.85f;
                playerHealth.TakeDamage(brain.ScaleDamage(5), ((Vector2)player.position - (Vector2)acidPool.transform.position).normalized, 0.4f);
            }
        }

        // Mô tả: Tìm người chơi theo tag và lấy PlayerHealth (chỉ khi chưa có).
        private void FindPlayer()
        {
            if (player != null && playerHealth != null) return;
            GameObject candidate = GameObject.FindGameObjectWithTag("Player");
            if (candidate == null) return;
            player = candidate.transform;
            playerHealth = candidate.GetComponent<PlayerHealth>();
        }

        // Mô tả: Hướng chuẩn hóa từ quái tới người chơi (mặc định hướng xuống).
        private Vector2 DirectionToPlayer()
        {
            if (player == null) return Vector2.down;
            Vector2 direction = (Vector2)player.position - (Vector2)transform.position;
            return direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.down;
        }

        // Mô tả: Kiểm tra có tầm nhìn tới điểm: tia từ quái không bị collider rắn nào chặn (bỏ qua trigger, quái, người chơi).
        private bool HasSight(Vector2 point)
        {
            Vector2 origin = transform.position;
            Vector2 delta = point - origin;
            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, delta.normalized, delta.magnitude);
            foreach (RaycastHit2D hit in hits)
            {
                if (hit.collider == null || hit.collider.isTrigger
                    || hit.collider.GetComponentInParent<EnemyBrain>() != null
                    || hit.collider.CompareTag("Player")) continue;
                return false;
            }
            return true;
        }

        // Mô tả: Tạo hiệu ứng một lần (SkillVfxLibrary) xoay theo hướng đòn, vẽ trên sprite quái.
        private void SpawnFx(string path, Vector3 position, float fps, float width, Vector2 direction)
        {
            int layer = visual != null ? visual.sortingLayerID : 0;
            int order = SkillVfxLibrary.SortingOrder(visual) + 2;
            var fx = SkillVfxLibrary.SpawnOneShot(path, position, fps, layer, order,
                Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            if (fx != null) fx.SetWidth(width);
        }

        // Mô tả: Khi quái chết: hủy đòn đang ra, xóa vũng axit và hiệu ứng thuộc quái.
        private void OnOwnerDied(EnemyBrain owner)
        {
            CancelAttack();
            ClearAcidPool();
            SkillVfxLibrary.ReleaseOwned(transform);
        }

        // Mô tả: Dừng mọi coroutine đòn đánh, xóa vùng báo trước và hiệu ứng đang chạy.
        /// <summary>Stopping the coroutine skips its own cleanup, so remove its warning and effect here.</summary>
        private void CancelAttack()
        {
            StopAllCoroutines();
            attack = null;
            DestroyTell(activeTell);
            activeTell = null;
            if (activeFx != null) Destroy(activeFx);
            activeFx = null;
        }

        // Mô tả: Xóa vũng axit đang tồn tại.
        private void ClearAcidPool()
        {
            if (acidPool == null) return;
            Destroy(acidPool.gameObject);
            acidPool = null;
        }

        // Mô tả: Xóa vùng báo trước (telegraph) nếu còn.
        private static void DestroyTell(CryptTelegraph tell)
        {
            if (tell != null) Destroy(tell.gameObject);
        }
    }
}
