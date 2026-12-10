using System.Collections;
using UnityEngine;
using DungeonMerchant.Enemies;

namespace DungeonMerchant.Levels
{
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

        public void Initialize(CryptLevelController controller, CryptEnemyDefinition definition, int zone, bool add, bool residentGuard = false)
        {
            run = controller; Definition = definition; Zone = zone; BossAdd = add;
            IsResidentGuard = residentGuard; IsAlerted = !residentGuard;
            Health = GetComponent<EnemyBrain>(); body = GetComponent<Rigidbody2D>();
            animationView = GetComponent<EnemySpriteAnimator>(); visual = GetComponent<SpriteRenderer>();
            Health.ConfigureEncounter(definition.id, definition.health, definition.damage, definition.experience, definition.gold,
                definition.tier == CryptEnemyTier.FinalBoss);
            Health.Died += Died;
            readyAt = Time.time + 0.8f + (add ? 0.4f : run.AliveCount * 0.2f);
            specialAt = Time.time + (definition.id == "chain_executioner" ? 3f : 4f);
            lastProgress = body.position; lastHP = Health.CurrentHealth;
            patrolHome = body.position; lastSeenPlayer = run.Player.position;
            if (residentGuard) PreparePatrol();
            GetComponent<CryptReadability>().Radius = definition.tier >= CryptEnemyTier.MiniBoss ? 2f : 1.3f;
            animationView.Play(EnemyMotionState.Idle, facing, true);
        }

        private void Update()
        {
            if (run == null || Health == null || Health.IsDead) return;
            if (run.Failed || run.Victory || run.PlayerHealth.IsDead || Time.timeScale <= 0f) { body.linearVelocity = Vector2.zero; return; }
            bool injured = Health.CurrentHealth != lastHP;
            if (injured) { lastHP = Health.CurrentHealth; nextFlash = Time.time + 0.12f; }
            visual.color = Health.Invulnerable ? new Color(0.5f, 0.85f, 1f) : Time.time < nextFlash ? Color.white * 1.5f : Color.white;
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
        private void Play(EnemyMotionState state) => animationView.Play(state, facing,
            state == EnemyMotionState.Idle || state == EnemyMotionState.Chase);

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
            Play(EnemyMotionState.Attack);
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
                    int damage = Definition.id == "abyss_overlord" ? 14 : Definition.damage;
                    Vector2 muzzle = body.position + facing * 0.6f + Vector2.up * 0.2f;
                    if (!run.HasSight(body.position, muzzle)) muzzle = body.position;
                    run.Fire(muzzle, facing, damage, Definition.tint);
                }
                else
                {
                    Hit(mark, Definition.damage, true);
                    if (Definition.id == "venom_serpent_priestess")
                    {
                        yield return new WaitForSeconds(0.45f);
                        if (CanAct()) Hit(mark, Definition.damage, true);
                    }
                }
            }
            if (mark != null) Destroy(mark.gameObject);
            yield return new WaitForSeconds(recovery);
            run.ReleaseMelee(this); readyAt = Time.time + Mathf.Max(0f, Definition.cooldown - tell - recovery);
            Busy = false;
        }

        private IEnumerator Special()
        {
            Busy = true; body.linearVelocity = Vector2.zero; Play(EnemyMotionState.Special);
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
                        yield return Beam(run.NextBeamOrigin(), 1.3f, 0.6f, 20, 0.5f);
                        run.BeamUsed();
                    }
                    else
                    {
                        yield return Threat(CryptThreatShape.Line, body.position, facing, 8f, 0f, 1.2f, 1.2f, 24, false, 0.1f);
                        yield return new WaitForSeconds(1.3f);
                        fissureReadyAt = Time.time + 7f;
                    }
                    specialAt = Time.time + (run.BossPhaseTwo ? 0.15f : 7f); break;
            }
            run.ReleaseSpecial(this); readyAt = Time.time + 0.15f; Busy = false;
        }

        private IEnumerator Threat(CryptThreatShape shape, Vector2 origin, Vector2 direction, float radius,
            float angle, float width, float warning, int damage, bool sight, float duration)
        {
            var mark = OwnTell(origin, direction, shape, radius, angle, width, new Color(1f, 0.25f, 0.5f));
            run.Cue(Definition.id, true);
            yield return new WaitForSeconds(warning);
            while (CanAct() && Time.timeScale <= 0f) yield return null;
            if (CanAct() && mark != null)
            {
                mark.SetActiveColor(Color.red); Hit(mark, damage, sight);
                yield return new WaitForSeconds(duration);
            }
            if (mark != null) Destroy(mark.gameObject);
        }

        private IEnumerator Beam(Vector2 origin, float warning, float duration, int damage, float recovery)
        {
            run.Cue("beam-warning", false);
            Vector2 heading = ((Vector2)run.Player.position - origin).normalized;
            var mark = OwnTell(origin, heading, CryptThreatShape.Line, run.SightLength(origin, heading, 10f), 0f, 1f, Color.cyan);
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
                { run.PlayerHealth.TakeDamage(damage, heading); hit = true; }
                yield return null;
            }
            if (mark != null) Destroy(mark.gameObject);
            yield return new WaitForSeconds(recovery);
        }

        private IEnumerator Transition()
        {
            Busy = true; body.linearVelocity = Vector2.zero; Health.Invulnerable = true;
            Play(EnemyMotionState.Special); run.BeginPhaseTwo();
            yield return new WaitForSeconds(1.5f);
            if (CanAct())
            {
                Health.Invulnerable = false;
                run.BeginBossAdds(); specialAt = Time.time + 2f; readyAt = Time.time + 0.8f;
            }
            run.ReleaseSpecial(this); Busy = false;
        }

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

        private void Hit(CryptTelegraph mark, int damage, bool sight)
        {
            if (CanAct() && mark != null && mark.Contains(run.Player.position)
                && (!sight || run.HasSight(body.position, run.Player.position)))
                run.PlayerHealth.TakeDamage(damage, facing);
        }
        private bool CanAct() => run != null && run.CombatActive && Health != null && !Health.IsDead && !run.PlayerHealth.IsDead;
        private CryptTelegraph OwnTell(Vector2 point, Vector2 direction, CryptThreatShape shape, float radius, float angle, float width, Color color, bool showIndicator = false)
        {
            activeTell = run.Tell(point, direction, shape, radius, angle, width, color);
            // Keep damage geometry and poison updates active while hiding attack guides.
            if (!showIndicator) activeTell.HideVisuals();
            return activeTell;
        }
        private void Died(EnemyBrain brain)
        {
            StopAllCoroutines(); Busy = false; run.ReleaseMelee(this); run.ReleaseSpecial(this);
            if (activeTell != null) Destroy(activeTell.gameObject);
            run.EnemyDied(this);
        }
        private void OnDestroy() { if (Health != null) Health.Died -= Died; }
    }
}
