using System.Collections;
using UnityEngine;
using DungeonMerchant.Enemies;

namespace DungeonMerchant.Levels
{
    // [TÌM] AI quái màn 1 | quái màn 1 đuổi theo người chơi
    // [TIM] ai quai man 1 | quai man 1 duoi theo nguoi choi
    [RequireComponent(typeof(EnemyBrain))]
    public sealed class CryptEnemyCombat : MonoBehaviour
    {
        public CryptEnemyDefinition Definition { get; private set; }
        public EnemyBrain Health { get; private set; }
        public bool BossAdd { get; private set; }
        public bool Busy { get; private set; }
        public int Zone { get; private set; }
        public bool IsResidentGuard { get; private set; }
        public bool IsAlerted { get; private set; }
        [SerializeField, Min(1f)] private float guardDetectionRadius = 7f;
        [SerializeField, Min(0.5f)] private float guardPatrolDistance = 2f;
        [SerializeField, Range(0.1f, 1f)] private float guardPatrolSpeed = 0.45f;
        private CryptLevelController run;
        private EnemySpriteAnimator animationView;
        private Rigidbody2D body;
        private SpriteRenderer visual;
        private Vector2 facing = Vector2.down, lastProgress;
        private float readyAt, specialAt, pathAt, stuckFor, nextFlash, fissureReadyAt;
        private Vector2 waypoint;
        private bool phaseTriggered;
        private int lastHP;
        private CryptTelegraph activeTell;
        private Vector2 patrolHome, patrolA, patrolB, patrolGoal, lastSeenPlayer;
        private float alertUntil, patrolPauseUntil, patrolProgressAt;
        private bool patrolToB;
        private float damageScale = 1f, windupUntil, nextSummonAt;
        private bool firstSummonDone;
        // Mô tả: Quái thuộc cấp MiniBoss trở lên (Đao Phủ Xiềng Xích, Dạ Nữ Vu, Xà Nữ Độc, Ma Vương Bốn Tay, Lãnh Chúa Vực Thẳm).
        private bool IsBoss => Definition.tier >= CryptEnemyTier.MiniBoss;
        // Mô tả: Nhân sát thương gốc với hệ số theo cấp người chơi (ít nhất 1).
        private int Dmg(int value) => Mathf.Max(1, Mathf.RoundToInt(value * damageScale));
        // Mô tả: Hàm công khai trả sát thương đã nhân hệ số (dùng cho vũng độc, đạn...).
        /// <summary>A damage value scaled by this enemy's level multiplier (used by its poison pools).</summary>
        public int ScaledDamage(int value) => Dmg(value);

        // Mô tả: Khởi tạo quái màn 1 (Hầm Mộ) khi được sinh ra: tính máu và sát thương theo tier + cấp người chơi,
        //   cấu hình EnemyBrain (máu, EXP, vàng, boss cuối), đăng ký sự kiện chết, đặt thời điểm đánh/chiêu đặc biệt đầu tiên.
        //   Quái canh gác (residentGuard) chuẩn bị đường tuần tra và chưa báo động.
        public void Initialize(CryptLevelController controller, CryptEnemyDefinition definition, int zone, bool add, bool residentGuard = false)
        {
            run = controller; Definition = definition; Zone = zone; BossAdd = add;
            IsResidentGuard = residentGuard; IsAlerted = !residentGuard;
            Health = GetComponent<EnemyBrain>(); body = GetComponent<Rigidbody2D>();
            animationView = GetComponent<EnemySpriteAnimator>(); visual = GetComponent<SpriteRenderer>();
            // Bosses grow with the player's level so a seasoned hero still meets a real fight (data on the level definition).
            int playerLevel = run.Stats != null ? run.Stats.Level : 1;
            damageScale = run.Definition.DamageScale(definition.tier, playerLevel);
            int health = Mathf.Max(1, Mathf.RoundToInt(definition.health * run.Definition.HealthScale(definition.tier, playerLevel)));
            Health.ConfigureEncounter(definition.id, health, Dmg(definition.damage), definition.experience, definition.gold,
                definition.tier == CryptEnemyTier.FinalBoss);
            Health.Died += Died;
            readyAt = Time.time + 0.8f + (add ? 0.4f : run.AliveCount * 0.2f);
            specialAt = Time.time + (definition.id == "chain_executioner" ? 3f : 4f);
            // [TÌM] boss màn 1 ra chiêu nhanh hơn | [TIM] boss man 1 ra chieu nhanh hon
            // The Final Boss opens with a special after 2.5 s and calls its first servants after 8 s.
            if (definition.tier == CryptEnemyTier.FinalBoss) { specialAt = Time.time + 2.5f; nextSummonAt = Time.time + 8f; }
            lastProgress = body.position; lastHP = Health.CurrentHealth;
            patrolHome = body.position; lastSeenPlayer = run.Player.position;
            if (residentGuard) PreparePatrol();
            GetComponent<CryptReadability>().Radius = definition.tier >= CryptEnemyTier.MiniBoss ? 2f : 1.3f;
            animationView.Play(EnemyMotionState.Idle, facing, true);
        }

        // Mô tả: AI quái màn 1 mỗi khung hình:
        //   - Nhấp nháy trắng khi bị đánh, đỏ khi gồng đòn, xanh khi bất tử.
        //   - Quái canh gác: phát hiện người chơi (tầm + tầm nhìn) hoặc bị đánh thì báo động 3 giây, không thì tuần tra.
        //   - Boss cuối: xuống 50% máu → chuyển giai đoạn 2; đến hạn thì triệu hồi thuộc hạ.
        //   - Trong camera + thấy người chơi: ưu tiên chiêu đặc biệt (boss), sau đó đánh thường cận chiến/tầm xa.
        //   - Di chuyển theo đường BFS (NextWaypoint mỗi 0.35s); quái tầm xa giữ khoảng cách 4–6.
        //   - Kẹt 5s thì tìm đường lại, kẹt 10s thì dịch chuyển cứu (Recover).
        private void Update()
        {
            if (run == null || Health == null || Health.IsDead) return;
            if (run.Failed || run.Victory || run.PlayerHealth.IsDead || Time.timeScale <= 0f) { body.linearVelocity = Vector2.zero; return; }
            bool injured = Health.CurrentHealth != lastHP;
            if (injured) { lastHP = Health.CurrentHealth; nextFlash = Time.time + 0.12f; }
            visual.color = Health.Invulnerable ? new Color(0.5f, 0.85f, 1f) : Time.time < nextFlash ? Color.white * 1.5f
                : Time.time < windupUntil ? Color.Lerp(Color.white, new Color(1f, 0.35f, 0.35f), 0.5f + 0.5f * Mathf.Sin(Time.time * 30f)) : Color.white;
            if (IsResidentGuard)
            {
                bool detected = Vector2.Distance(body.position, run.Player.position) <= guardDetectionRadius
                    && run.HasSight(body.position, run.Player.position);
                if ((detected || injured) && run.TryEngageGuard(this))
                {
                    if (!IsAlerted) { pathAt = 0f; stuckFor = 0f; }
                    IsAlerted = true; alertUntil = Time.time + 3f; lastSeenPlayer = run.Player.position;
                }
                if (IsAlerted && Time.time >= alertUntil && !Busy) { IsAlerted = false; pathAt = 0f; }
                if (!IsAlerted) { Patrol(); return; }
            }
            if (!run.CombatActive || run.CurrentZone != Zone) { body.linearVelocity = Vector2.zero; return; }
            if (Busy) return;
            if (Definition.tier == CryptEnemyTier.FinalBoss && !phaseTriggered && Health.CurrentHealth <= Health.MaxHealth / 2)
            {
                if (!run.TrySpecial(this)) return;
                phaseTriggered = true; StartCoroutine(Transition()); return;
            }
            // The Final Boss calls its servants: once at 80% health, then on a timer through phase two.
            if (Definition.tier == CryptEnemyTier.FinalBoss && SummonDue() && run.CanSummon() && run.TrySpecial(this))
            { StartCoroutine(Summon()); return; }
            Vector2 target = run.Player.position;
            Vector2 delta = target - body.position;
            bool sight = run.HasSight(body.position, target);
            if (IsResidentGuard && !sight) target = lastSeenPlayer;
            bool onCamera = run.InCamera(body.position, 0.1f);
            if (delta.sqrMagnitude > 0.01f) facing = delta.normalized;
            if (Time.time >= readyAt && onCamera && sight && !run.AttacksBlocked)
            {
                bool specialReady = Time.time >= specialAt && (Definition.tier != CryptEnemyTier.FinalBoss
                    || !run.BossPhaseTwo || run.BeamReady || Time.time >= fissureReadyAt);
                if (Definition.tier >= CryptEnemyTier.MiniBoss && specialReady && run.TrySpecial(this))
                { StartCoroutine(Special()); return; }
                bool ranged = Definition.ranged || (Definition.tier == CryptEnemyTier.FinalBoss && delta.magnitude > 3.2f);
                float range = ranged ? 6f : MeleeRadius();
                if (delta.magnitude <= range && (ranged || run.TryMelee(this)))
                { StartCoroutine(Basic(ranged)); return; }
            }
            if (Definition.ranged && sight && delta.magnitude >= 4f && delta.magnitude <= 6f)
            { body.linearVelocity = Vector2.zero; Play(EnemyMotionState.Idle); return; }
            // [TÌM] quái chạm vào đẩy lùi người chơi | [TIM] quai cham vao day lui nguoi choi
            // Quái cận chiến đã sát người chơi nhưng chưa tới lượt đánh (đòn đang hồi / đủ 2 quái đánh cùng lúc) thì đứng chờ,
            // không tiếp tục đi vào người chơi - trước đây hai Rigidbody cùng khối lượng va nhau nên người chơi bị ủi lùi.
            if (!Definition.ranged && sight && delta.magnitude <= HoldDistance())
            { body.linearVelocity = Vector2.zero; Play(EnemyMotionState.Idle); return; }
            Vector2 goal = Definition.ranged && sight && delta.magnitude < 3.5f ? body.position - facing * 2f : target;
            if (Time.time >= pathAt)
            {
                pathAt = Time.time + 0.35f;
                waypoint = run.NextWaypoint(body.position, goal, Definition.radius, Zone);
            }
            Vector2 move = waypoint - body.position;
            if (move.magnitude < 0.15f) move = Vector2.zero;
            if (move.sqrMagnitude > 0f && run.CanStep(body.position, move.normalized * 0.35f, Definition.radius, Zone))
            { body.linearVelocity = move.normalized * Definition.speed; facing = move.normalized; Play(EnemyMotionState.Chase); }
            else { body.linearVelocity = Vector2.zero; Play(EnemyMotionState.Idle); }
            if (Vector2.Distance(lastProgress, body.position) > 0.25f) { lastProgress = body.position; stuckFor = 0f; }
            else if (delta.magnitude > (Definition.ranged ? 6f : MeleeRadius())) stuckFor += Time.deltaTime;
            if (stuckFor >= 5f) pathAt = 0f;
            if (stuckFor >= 10f) { stuckFor = 0f; StartCoroutine(Recover()); }
        }

        // Mô tả: Chọn 2 điểm tuần tra đối xứng quanh vị trí gốc theo trục ngang hoặc dọc (giảm dần khoảng cách nếu bị tường chặn).
        private void PreparePatrol()
        {
            patrolA = patrolB = patrolHome;
            foreach (Vector2 axis in new[] { Vector2.right, Vector2.up })
            {
                for (float distance = guardPatrolDistance; distance >= 0.5f; distance *= 0.5f)
                {
                    Vector2 a = patrolHome - axis * distance, b = patrolHome + axis * distance;
                    if (!run.CanStep(patrolHome, a - patrolHome, Definition.radius, Zone)
                        || !run.CanStep(patrolHome, b - patrolHome, Definition.radius, Zone)) continue;
                    patrolA = a; patrolB = b; break;
                }
                if (patrolA != patrolB) break;
            }
            patrolToB = (GetInstanceID() & 1) == 0; patrolGoal = patrolToB ? patrolB : patrolA;
            patrolProgressAt = Time.time; lastProgress = body.position;
        }

        // [TÌM] quái màn 1 tuần tra
        // [TIM] quai man 1 tuan tra
        // Mô tả: Quái canh gác đi qua lại giữa 2 điểm tuần tra với tốc độ chậm, dừng 0.6s ở mỗi đầu; đi không tiến triển 4s thì quay đầu.
        private void Patrol()
        {
            if (Time.time < patrolPauseUntil || patrolA == patrolB)
            { body.linearVelocity = Vector2.zero; Play(EnemyMotionState.Idle); return; }
            if (Vector2.Distance(body.position, patrolGoal) < 0.2f || Time.time - patrolProgressAt > 4f)
            {
                patrolToB = !patrolToB; patrolGoal = patrolToB ? patrolB : patrolA;
                patrolPauseUntil = Time.time + 0.6f; patrolProgressAt = Time.time; pathAt = 0f;
                body.linearVelocity = Vector2.zero; Play(EnemyMotionState.Idle); return;
            }
            if (Time.time >= pathAt)
            { waypoint = run.NextWaypoint(body.position, patrolGoal, Definition.radius, Zone); pathAt = Time.time + 0.5f; }
            Vector2 move = waypoint - body.position;
            if (move.magnitude > 0.1f && run.CanStep(body.position, move.normalized * 0.25f, Definition.radius, Zone))
            { body.linearVelocity = move.normalized * Definition.speed * guardPatrolSpeed; facing = move.normalized; Play(EnemyMotionState.Chase); }
            else { body.linearVelocity = Vector2.zero; Play(EnemyMotionState.Idle); }
            if (Vector2.Distance(lastProgress, body.position) > 0.2f)
            { patrolProgressAt = Time.time; lastProgress = body.position; }
        }

        // Mô tả: Tầm đánh cận chiến theo loại quái: boss 2.2–2.8, quái thường 1.3.
        // Mô tả: Khoảng cách quái đứng chờ trước người chơi: bán kính quái + bán kính thân người chơi + khe hở 0.2
        //   (luôn nhỏ hơn tầm đánh cận chiến nên quái vẫn ra đòn được).
        private float HoldDistance()
        {
            if (playerBodyRadius < 0f)
            {
                var playerCollider = run.Player != null ? run.Player.GetComponent<Collider2D>() : null;
                playerBodyRadius = playerCollider != null ? Mathf.Max(playerCollider.bounds.extents.x, playerCollider.bounds.extents.y) : 0.42f;
            }
            return Mathf.Min(Definition.radius + playerBodyRadius + 0.2f, MeleeRadius() * 0.85f);
        }
        private float playerBodyRadius = -1f;

        private float MeleeRadius()
        {
            switch (Definition.id)
            {
                case "chain_executioner": return 2.2f;
                case "venom_serpent_priestess": return 2.3f;
                case "four_armed_demon": return 2.5f;
                case "abyss_overlord": return 2.8f;
                default: return 1.3f;
            }
        }
        // Mô tả: Phát hoạt ảnh theo trạng thái và hướng mặt (Idle/Chase lặp lại).
        private void Play(EnemyMotionState state, float duration = 0f) => animationView.Play(state, facing,
            state == EnemyMotionState.Idle || state == EnemyMotionState.Chase, duration);
        // Mô tả: Đến lúc boss cuối triệu hồi chưa: lần đầu khi máu ≤ 80%, sau đó định kỳ trong giai đoạn 2.
        private bool SummonDue()
        {
            // First call after 8 s of fighting or at 90% health; then on a timer in both phases.
            if (!firstSummonDone) return Time.time >= nextSummonAt || Health.CurrentHealth <= Health.MaxHealth * 9 / 10;
            return Time.time >= nextSummonAt;
        }

        // [TÌM] quái màn 1 tấn công người chơi | đòn đánh thường quái màn 1
        // [TIM] quai man 1 tan cong nguoi choi | don danh thuong quai man 1
        // Mô tả: Đòn đánh thường: hiện vùng báo trước (cung trước mặt hoặc đường thẳng), thời gian gồng/hồi theo từng boss.
        //   Hết gồng: tầm xa → bắn đạn (run.Fire); cận chiến → boss lao tới và gây sát thương người chơi trong vùng
        //   (Xà Nữ Độc đánh 2 lần). Sau đó nhả lượt cận chiến và đặt hồi chiêu.
        private IEnumerator Basic(bool ranged)
        {
            Busy = true; body.linearVelocity = Vector2.zero;
            float tell = ranged ? 0.45f : 0.35f, recovery = 0.45f, angle = 90f;
            switch (Definition.id)
            {
                case "chain_executioner": tell = 0.6f; recovery = 0.7f; angle = 70f; break;
                case "night_witch": tell = 0.55f; recovery = 0.6f; break;
                case "venom_serpent_priestess": tell = 0.65f; recovery = 0.9f; break;
                case "four_armed_demon": tell = 0.7f; recovery = 0.9f; angle = 100f; break;
                case "abyss_overlord": tell = ranged ? 0.6f : 0.7f; recovery = ranged ? 0.7f : 0.9f; angle = 100f; break;
            }
            // The swing lands on the strike frame instead of finishing early and freezing on its last pose.
            Play(EnemyMotionState.Attack, tell + 0.12f);
            if (IsBoss) windupUntil = Time.time + tell;
            run.Cue("warning-" + Definition.id, false);
            var shape = ranged ? CryptThreatShape.Line : CryptThreatShape.Arc;
            var mark = OwnTell(body.position, facing, shape, ranged ? 6f : MeleeRadius(), angle, 0.16f, new Color(1f, 0.65f, 0.15f));
            float elapsed = 0f;
            while (elapsed < tell && CanAct())
            {
                elapsed += Time.deltaTime;
                if (run.Player != null) facing = ((Vector2)run.Player.position - body.position).normalized;
                mark.Set(body.position, facing); animationView.SetFacing(facing);
                yield return null;
            }
            while (CanAct() && Time.timeScale <= 0f) yield return null;
            if (CanAct() && mark != null)
            {
                mark.SetActiveColor(Color.red);
                if (ranged)
                {
                    int damage = Dmg(Definition.id == "abyss_overlord" ? 14 : Definition.damage);
                    Vector2 muzzle = body.position + facing * 0.6f + Vector2.up * 0.2f;
                    if (!run.HasSight(body.position, muzzle)) muzzle = body.position;
                    run.Fire(muzzle, facing, damage, Definition.tint);
                }
                else
                {
                    if (IsBoss) StartCoroutine(Lunge(facing, 0.45f));
                    Hit(mark, Dmg(Definition.damage), true);
                    if (Definition.id == "venom_serpent_priestess")
                    {
                        yield return new WaitForSeconds(0.45f);
                        if (CanAct()) Hit(mark, Dmg(Definition.damage), true);
                    }
                }
            }
            if (mark != null) Destroy(mark.gameObject);
            yield return new WaitForSeconds(recovery);
            run.ReleaseMelee(this); readyAt = Time.time + Mathf.Max(0f, Definition.cooldown - tell - recovery);
            Busy = false;
        }

        // [TÌM] chiêu đặc biệt boss màn 1 | chiêu hộ vệ màn 1
        // [TIM] chieu dac biet boss man 1 | chieu ho ve man 1
        // Mô tả: Chiêu đặc biệt của boss màn 1:
        //   - Đao Phủ Xiềng Xích: chém vòng cung 180° tầm 3.
        //   - Dạ Nữ Vu: nổ vòng tròn dưới chân người chơi.
        //   - Xà Nữ Độc: tạo vũng độc ở điểm an toàn gần người chơi.
        //   - Ma Vương Bốn Tay: tia năng lượng (Beam).
        //   - Lãnh Chúa Vực Thẳm: giai đoạn 2 gọi tia hư không từ điện thờ; nếu không thì xé đất thành vệt nứt + sóng vòng.
        private IEnumerator Special()
        {
            Busy = true; body.linearVelocity = Vector2.zero; Play(EnemyMotionState.Special, 1.1f);
            windupUntil = Time.time + 1f;
            switch (Definition.id)
            {
                case "chain_executioner":
                    run.Tutorial("chain", "Lùi khỏi tầm đao khi Đao Phủ vung xiềng.");
                    yield return Threat(CryptThreatShape.Arc, body.position, facing, 3f, 180f, 0f, 1f, 18, true, 0.1f);
                    yield return new WaitForSeconds(1.2f); specialAt = Time.time + 7f; break;
                case "night_witch":
                    yield return Threat(CryptThreatShape.Circle, run.Player.position, Vector2.up, 1.8f, 360f, 0f, 1.1f, 18, false, 0.15f);
                    yield return new WaitForSeconds(1.2f); specialAt = Time.time + 6f; break;
                case "venom_serpent_priestess":
                    Vector2 poison = run.SafePoisonPoint(run.Player.position, Zone);
                    if (!float.IsNaN(poison.x))
                    {
                        run.Cue("poison-warning", false);
                        var warning = OwnTell(poison, Vector2.up, CryptThreatShape.Circle, 1.5f, 360f, 0f, Color.green);
                        yield return new WaitForSeconds(1f);
                        if (CanAct() && warning != null) { run.CreatePoison(warning, this); activeTell = null; }
                        else if (warning != null) Destroy(warning.gameObject);
                    }
                    yield return new WaitForSeconds(1f); specialAt = Time.time + 5f; break;
                case "four_armed_demon":
                    yield return Beam(body.position, 1.2f, 0.5f, 22, 1.4f);
                    specialAt = Time.time + 7f; break;
                case "abyss_overlord":
                    if (run.BossPhaseTwo && run.BeamReady)
                    {
                        run.BlockAttacks(2.4f);
                        run.Notify("Lãnh Chúa gọi tia hư không từ điện thờ!", 2f);
                        yield return Beam(run.NextBeamOrigin(), 1.3f, 0.6f, 20, 0.5f);
                        run.BeamUsed();
                    }
                    else if (bossSpecialIndex++ % 2 == 1)
                    {
                        yield return VoidRain();
                        fissureReadyAt = Time.time + 6f;
                    }
                    else
                    {
                        run.Notify("Lãnh Chúa xé toạc mặt đất — tránh khỏi vệt nứt!", 2f);
                        yield return Threat(CryptThreatShape.Line, body.position, facing, 8f, 0f, 1.2f, 1.2f, 24, false, 0.1f);
                        if (run.BossPhaseTwo && CanAct())
                        {
                            // Phase two answers the fissure with a shockwave around the throne.
                            yield return Threat(CryptThreatShape.Circle, body.position, Vector2.up, 3.2f, 360f, 0f, 0.9f, 20, false, 0.1f);
                        }
                        yield return new WaitForSeconds(1.3f);
                        fissureReadyAt = Time.time + 7f;
                    }
                    specialAt = Time.time + (run.BossPhaseTwo ? 0.15f : 4.5f); break;
            }
            run.ReleaseSpecial(this); readyAt = Time.time + 0.15f; Busy = false;
        }

        // Mô tả: Đòn có báo trước chung: hiện vùng (cung/vòng/đường), đợi 'warning' giây rồi gây sát thương người chơi trong vùng
        //   (có thể yêu cầu tầm nhìn), giữ vùng thêm 'duration' giây.
        private IEnumerator Threat(CryptThreatShape shape, Vector2 origin, Vector2 direction, float radius,
            float angle, float width, float warning, int damage, bool sight, float duration)
        {
            // Final Boss specials show their danger zone (circle / arc) so the player can read and dodge them.
            // [TÌM] ô vuông định hướng chiêu boss | [TIM] o vuong dinh huong chieu boss
            // Vùng dạng đường thẳng (ô chữ nhật chỉ hướng) không hiện - chỉ còn tính sát thương.
            var mark = OwnTell(origin, direction, shape, radius, angle, width, new Color(1f, 0.25f, 0.5f),
                Definition.tier == CryptEnemyTier.FinalBoss && shape != CryptThreatShape.Line);
            run.Cue(Definition.id, true);
            yield return new WaitForSeconds(warning);
            while (CanAct() && Time.timeScale <= 0f) yield return null;
            if (CanAct() && mark != null)
            {
                mark.SetActiveColor(Color.red); Hit(mark, Dmg(damage), sight);
                yield return new WaitForSeconds(duration);
            }
            if (mark != null) Destroy(mark.gameObject);
        }

        // Mô tả: Tia năng lượng: vùng đường thẳng bám theo người chơi tới 0.6s cuối thì khóa hướng,
        //   sau đó bắn trong 'duration' giây, trúng tối đa 1 lần nếu người chơi trong tia và có tầm nhìn.
        private IEnumerator Beam(Vector2 origin, float warning, float duration, int damage, float recovery)
        {
            run.Cue("beam-warning", false);
            Vector2 heading = ((Vector2)run.Player.position - origin).normalized;
            var mark = OwnTell(origin, heading, CryptThreatShape.Line, run.SightLength(origin, heading, 10f), 0f, 1f, Color.cyan); // ô chữ nhật chỉ hướng tia: ẩn
            float elapsed = 0f;
            while (elapsed < warning && CanAct() && mark != null)
            {
                if (elapsed < warning - 0.6f)
                {
                    heading = ((Vector2)run.Player.position - origin).normalized;
                    mark.Set(origin, heading, run.SightLength(origin, heading, 10f));
                }
                elapsed += Time.deltaTime; yield return null;
            }
            run.Cue("beam", true);
            float end = Time.time + duration; bool hit = false;
            if (mark != null) mark.SetActiveColor(Color.white);
            while (Time.time < end && CanAct() && mark != null)
            {
                if (Time.timeScale <= 0f) { yield return null; continue; }
                if (!hit && mark.Contains(run.Player.position) && run.HasSight(origin, run.Player.position))
                { run.PlayerHealth.TakeDamage(Dmg(damage), heading); hit = true; }
                yield return null;
            }
            if (mark != null) Destroy(mark.gameObject);
            yield return new WaitForSeconds(recovery);
        }

        // [TÌM] boss màn 1 chuyển giai đoạn 2
        // [TIM] boss man 1 chuyen giai doan 2
        // Mô tả: Boss cuối chuyển giai đoạn 2: bất tử 1.5 giây, bật giai đoạn 2 của màn, rồi bắt đầu gọi thuộc hạ theo chu kỳ.
        private IEnumerator Transition()
        {
            Busy = true; body.linearVelocity = Vector2.zero; Health.Invulnerable = true;
            Play(EnemyMotionState.Special, 1.5f); run.BeginPhaseTwo();
            yield return new WaitForSeconds(1.5f);
            if (CanAct())
            {
                Health.Invulnerable = false;
                run.BeginBossAdds(); firstSummonDone = true; nextSummonAt = Time.time + SummonInterval();
                specialAt = Time.time + 2f; readyAt = Time.time + 0.8f;
            }
            run.ReleaseSpecial(this); Busy = false;
        }

        // [TÌM] boss màn 1 triệu hồi quái
        // [TIM] boss man 1 trieu hoi quai
        // Mô tả: Chu kỳ triệu hồi: giai đoạn 1 ~13 giây, giai đoạn 2 ~9 giây (theo bossSummonInterval = 16).
        private float SummonInterval() => run.Definition.bossSummonInterval * (run.BossPhaseTwo ? 0.55f : 0.8f);
        private int bossSpecialIndex;

        // [TÌM] chiêu đặc biệt Mưa Hư Không | [TIM] chieu dac biet mua hu khong
        // Mô tả: Mưa Hư Không: rải 5 (giai đoạn 2: 7) vòng tím hiện rõ quanh người chơi, mỗi vòng nổ sau 1.1 giây.
        private IEnumerator VoidRain()
        {
            run.Notify("Lãnh Chúa gọi Mưa Hư Không — tránh khỏi các vòng tím!", 2.5f);
            run.Cue("ritual", false);
            int count = run.BossPhaseTwo ? 7 : 5;
            for (int i = 0; i < count && CanAct(); i++)
            {
                Vector2 center = (Vector2)run.Player.position + (i == 0 ? Vector2.zero : Random.insideUnitCircle * 2.8f);
                StartCoroutine(VoidDrop(center));
                yield return new WaitForSeconds(0.22f);
            }
            yield return new WaitForSeconds(1.4f);
        }

        // Mô tả: Một vòng của Mưa Hư Không: hiện vòng cảnh báo 1.1 giây rồi gây sát thương nếu người chơi đứng trong vòng.
        private IEnumerator VoidDrop(Vector2 center)
        {
            var mark = run.Tell(center, Vector2.up, CryptThreatShape.Circle, 1.25f, 360f, 0f, new Color(0.85f, 0.2f, 1f));
            yield return new WaitForSeconds(1.1f);
            while (CanAct() && Time.timeScale <= 0f) yield return null;
            if (CanAct() && mark != null)
            {
                mark.SetActiveColor(Color.red);
                if (mark.Contains(run.Player.position)) run.PlayerHealth.TakeDamage(Dmg(16), Vector2.up);
                yield return new WaitForSeconds(0.15f);
            }
            if (mark != null) Destroy(mark.gameObject);
        }

        // Mô tả: Boss cuối làm nghi thức 1.2 giây rồi triệu hồi thuộc hạ (quái ngẫu nhiên từ các khu trước) quanh mình.
        private IEnumerator Summon()
        {
            Busy = true; body.linearVelocity = Vector2.zero;
            Play(EnemyMotionState.Special, 1.2f); windupUntil = Time.time + 1.2f;
            run.Notify("Lãnh Chúa Vực Thẳm triệu hồi thuộc hạ!", 3f); run.Cue("ritual", false);
            yield return new WaitForSeconds(1.2f);
            if (CanAct()) run.SummonMinions(body.position, run.BossPhaseTwo ? 3 : 2);
            firstSummonDone = true; nextSummonAt = Time.time + SummonInterval();
            run.ReleaseSpecial(this); readyAt = Time.time + 0.6f; Busy = false;
        }

        // Mô tả: Boss lao tới một đoạn ngắn theo hướng (0.12 giây), chỉ đi nếu không đụng tường.
        private IEnumerator Lunge(Vector2 heading, float distance)
        {
            // A short step into the swing sells the hit; walls and the player stop it through physics.
            float time = 0f, duration = 0.12f;
            while (time < duration && CanAct())
            {
                time += Time.deltaTime;
                Vector2 step = heading * (distance / duration) * Time.deltaTime;
                // Không lao vào thân người chơi (tránh ủi người chơi lùi lại).
                if (run.Player != null && Vector2.Distance(body.position + step, run.Player.position) < Definition.radius + Mathf.Max(playerBodyRadius, 0.42f)) break;
                if (run.CanStep(body.position, step, Definition.radius, Zone)) body.MovePosition(body.position + step);
                yield return null;
            }
        }

        // Mô tả: Quái bị kẹt lâu: tìm điểm trống gần đó, hiện vòng báo 0.8s rồi dịch chuyển quái tới đó.
        private IEnumerator Recover()
        {
            Busy = true; body.linearVelocity = Vector2.zero;
            if (run.TrySpawnPoint(Zone, run.Cell(body.position), Definition.radius, out Vector2 point, this))
            {
                var mark = OwnTell(point, Vector2.up, CryptThreatShape.Circle, Definition.radius + 0.4f, 360f, 0f, Color.cyan, true);
                yield return new WaitForSeconds(0.8f);
                if (CanAct() && run.SpawnClear(point, Definition.radius, this)) body.position = point;
                if (mark != null) Destroy(mark.gameObject);
            }
            readyAt = Time.time + 0.8f; Busy = false;
        }

        // [TÌM] gây sát thương quái màn 1 lên người chơi | quái màn 1 gây sát thương người chơi
        // [TIM] gay sat thuong quai man 1 len nguoi choi | quai man 1 gay sat thuong nguoi choi
        // Mô tả: Gây sát thương lên người chơi nếu đứng trong vùng báo trước (và có tầm nhìn nếu yêu cầu).
        private void Hit(CryptTelegraph mark, int damage, bool sight)
        {
            if (CanAct() && mark != null && mark.Contains(run.Player.position)
                && (!sight || run.HasSight(body.position, run.Player.position)))
                run.PlayerHealth.TakeDamage(damage, facing);
        }
        // Mô tả: Quái còn được hành động: màn đang chiến đấu, quái và người chơi đều còn sống.
        private bool CanAct() => run != null && run.CombatActive && Health != null && !Health.IsDead && !run.PlayerHealth.IsDead;
        // Mô tả: Tạo vùng báo trước (telegraph) thuộc quái này; mặc định ẩn hình chỉ thị.
        private CryptTelegraph OwnTell(Vector2 point, Vector2 direction, CryptThreatShape shape, float radius, float angle, float width, Color color, bool showIndicator = false)
        {
            activeTell = run.Tell(point, direction, shape, radius, angle, width, color);
            // Keep damage geometry and poison updates active while hiding attack guides.
            if (!showIndicator) activeTell.HideVisuals();
            return activeTell;
        }
        // Mô tả: Khi quái chết: dừng mọi đòn, nhả lượt cận chiến/chiêu đặc biệt, xóa vùng báo trước và báo CryptLevelController.EnemyDied.
        private void Died(EnemyBrain brain)
        {
            StopAllCoroutines(); Busy = false; run.ReleaseMelee(this); run.ReleaseSpecial(this);
            if (activeTell != null) Destroy(activeTell.gameObject);
            run.EnemyDied(this);
        }
        // Mô tả: Hủy đăng ký sự kiện chết.
        private void OnDestroy() { if (Health != null) Health.Died -= Died; }
    }
}
