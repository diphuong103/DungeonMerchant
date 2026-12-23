using System;
using System.Collections.Generic;
using Cainos.PixelArtTopDown_Basic;
using UnityEngine;

namespace DungeonMerchant.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TopDownCharacterController))]
    public sealed class PlayerSkillCaster : MonoBehaviour
    {
        private readonly Dictionary<string, float> readyAt = new Dictionary<string, float>();
        private readonly Dictionary<string, float> weaponReadyAt = new Dictionary<string, float>();
        private readonly Dictionary<string, Aura> auras = new Dictionary<string, Aura>();
        private TopDownCharacterController controller;
        private PlayerStats stats;
        private PlayerSpellbook book;
        private PlayerHealth health;
        private SpriteRenderer view;
        private PlayerGroundTargeting targeting;
        // Mô tả: Ô kỹ năng đang ở chế độ ngắm mặt đất (-1 nếu không ngắm).
        public int TargetingSlot => targeting != null ? targeting.SelectedSlot : -1;
        // Mô tả: Bật để dùng hiệu ứng kỹ năng kiểu cũ thay cho SkillPresentationCatalog.
        public bool UseLegacyVisuals { get; set; }
        public event Action<string> Released;
        private sealed class Aura { public SpriteEffectRunner runner, back; public uint lease, backLease; }

        // Mô tả: Lấy các component liên quan và gắn PlayerGroundTargeting (tạo mới nếu chưa có).
        private void Awake()
        {
            ResolveReferences();
            targeting = GetComponent<PlayerGroundTargeting>() ?? gameObject.AddComponent<PlayerGroundTargeting>();
        }
        // Mô tả: Lấy lại tham chiếu controller, chỉ số, sách phép, sprite, máu; đăng ký lại sự kiện Died khi đổi PlayerHealth.
        private void ResolveReferences()
        {
            controller = GetComponent<TopDownCharacterController>(); stats = GetComponent<PlayerStats>();
            book = GetComponent<PlayerSpellbook>(); view = GetComponent<SpriteRenderer>();
            var currentHealth = GetComponent<PlayerHealth>();
            if (currentHealth != health)
            {
                if (health != null) health.Died -= Cleanup;
                health = currentHealth;
                if (health != null && isActiveAndEnabled) health.Died += Cleanup;
            }
        }
        // Mô tả: Lấy lại tham chiếu và đăng ký dọn dẹp khi người chơi chết.
        private void OnEnable()
        {
            ResolveReferences();
            if (health != null) { health.Died -= Cleanup; health.Died += Cleanup; }
        }
        // Mô tả: Hủy đăng ký sự kiện chết và dọn dẹp hiệu ứng/đạn.
        private void OnDisable() { if (health != null) health.Died -= Cleanup; Cleanup(); }
        // Mô tả: Dọn dẹp: hủy ngắm, xóa hiệu ứng và đạn thuộc người chơi, xóa danh sách aura.
        private void Cleanup() { if (targeting != null) targeting.Cancel(); SkillVfxLibrary.ReleaseOwned(transform); PlayerArrowProjectile.ClearOwned(transform); auras.Clear(); }
        // Mô tả: Thời gian hồi chiêu còn lại của kỹ năng ở ô (0 nếu bật chế độ test không hồi chiêu).
        public float GetCooldownRemaining(int slot)
        {
            if (SkillTestingSettings.NoCooldowns || slot < 0 || slot >= SpellCatalog.SkillBarSlotCount) return 0f;
            var def = book != null ? book.GetEquippedSpell(slot) : null;
            return def != null && readyAt.TryGetValue(def.id, out float time) ? Mathf.Max(0f, time - Time.time) : 0f;
        }

        // Mô tả: Chiêu chuột phải theo vũ khí đang cầm: kiếm → 'sword_dash', cung → 'bow_backstep', không vũ khí → null.
        public SpellDefinition WeaponAction => controller == null || controller.EquippedWeaponItem == null ? null
            : controller.CurrentWeaponKind == PlayerWeaponKind.Sword ? SpellCatalog.Get("sword_dash")
            : controller.CurrentWeaponKind == PlayerWeaponKind.Bow ? SpellCatalog.Get("bow_backstep") : null;

        // Mô tả: Thời gian hồi còn lại của chiêu chuột phải (chiêu vũ khí).
        public float GetWeaponActionCooldownRemaining()
        {
            var def = WeaponAction;
            return !SkillTestingSettings.NoCooldowns && def != null && weaponReadyAt.TryGetValue(def.id, out float ready)
                ? Mathf.Max(0f, ready - Time.time) : 0f;
        }

        // Mô tả: Dùng chiêu chuột phải: chặn khi tạm dừng, mở UI, đang bận/chết, đang ngắm hoặc chuột trên UI;
        //   kiểm tra hồi chiêu, mana, thể lực rồi tung chiêu theo hướng ngắm.
        public bool TryUseWeaponAction()
        {
            ResolveReferences();
            if (Time.timeScale <= 0f || DungeonMerchant.Core.WorldInputGate.Blocked || !isActiveAndEnabled
                || !controller.isActiveAndEnabled || controller.IsBusy || controller.IsDead
                || PlayerGroundTargeting.BlocksSecondaryAttack || (targeting != null && targeting.PointerOverUI())) return false;
            var def = WeaponAction;
            if (def == null || !controller.CanUseSkillWithCurrentWeapon(def, out _) || GetWeaponActionCooldownRemaining() > 0f
                || stats == null || stats.CurrentMana < SpellCatalog.GetManaCost(def) || !stats.HasStamina(SpellCatalog.GetStaminaCost(def))) return false;
            // Available without learning. Preserve levels already purchased in older saves.
            int level = Mathf.Clamp(book != null ? book.GetSpellLevel(def.id) : 1, 1, def.GetEffectiveMaxLevel());
            return CommitCast(-1, def, level, controller.GetAimDirection(), transform.position);
        }

        // Mô tả: Kiểm tra kỹ năng ở ô có dùng được ngay không: ô hợp lệ, không tạm dừng/mở UI, không bận/chết,
        //   đã gán và học phép, hết hồi chiêu, đúng loại vũ khí, đủ mana và thể lực. Trả phép và cấp.
        public bool CanPrepareSkill(int slot, out SpellDefinition def, out int level)
        {
            def = null; level = 0;
            // A HUD may create this component before the player's Awake adds its dependencies.
            ResolveReferences();
            if (slot < 0 || slot >= SpellCatalog.SkillBarSlotCount || Time.timeScale <= 0f || DungeonMerchant.Core.WorldInputGate.Blocked
                || !isActiveAndEnabled || !controller.isActiveAndEnabled || controller.IsBusy || controller.IsDead) return false;
            if (book == null) book = GetComponent<PlayerSpellbook>();
            def = book != null ? book.GetEquippedSpell(slot) : null;
            level = def != null ? book.GetSpellLevel(def.id) : 0;
            if (def == null || level <= 0 || GetCooldownRemaining(slot) > 0f || !controller.CanUseSkillWithCurrentWeapon(def, out _)) return false;
            int manaCost = SpellCatalog.GetManaCost(def);
            float staminaCost = SpellCatalog.GetStaminaCost(def);
            if (stats == null || stats.CurrentMana < manaCost || !stats.HasStamina(staminaCost)) return false;
            return true;
        }

        // Mô tả: Lý do tiếng Việt vì sao không dùng được kỹ năng ở ô (hiện trên thanh kỹ năng); chuỗi rỗng nếu dùng được.
        public string GetSkillBlockReason(int slot)
        {
            ResolveReferences();
            if (Time.timeScale <= 0f || DungeonMerchant.Core.WorldInputGate.Blocked) return "Đóng menu để dùng kỹ năng.";
            if (controller.IsDead) return "Không thể dùng kỹ năng khi đã gục ngã.";
            if (controller.IsBusy) return "Chờ hành động hiện tại kết thúc.";
            var def = book != null ? book.GetEquippedSpell(slot) : null;
            if (def == null) return "Chưa gán kỹ năng cho ô này.";
            if (!controller.CanUseSkillWithCurrentWeapon(def, out string reason)) return reason;
            if (GetCooldownRemaining(slot) > 0f) return "Kỹ năng đang hồi chiêu.";
            if (stats != null && stats.CurrentMana < SpellCatalog.GetManaCost(def)) return "Không đủ mana.";
            if (stats != null && !stats.HasStamina(SpellCatalog.GetStaminaCost(def))) return "Không đủ thể lực.";
            return "";
        }

        // Mô tả: Bấm phím kỹ năng (Q/E/R/T...): phép chọn vị trí → bật chế độ ngắm mặt đất;
        //   phép khác → tung ngay theo hướng chuột.
        public bool TryCastSkill(int slot)
        {
            if (!CanPrepareSkill(slot,out var def,out int level)) return false;
            if (targeting == null) targeting = GetComponent<PlayerGroundTargeting>() ?? gameObject.AddComponent<PlayerGroundTargeting>();
            if (SpellCatalog.IsGroundTargeted(def)) return targeting.Begin(slot,def,level);
            targeting.Cancel();
            return CommitCast(slot,def,level,controller.GetAimDirection(),controller.GetAimWorldPoint(PlayerGroundTargeting.CastRange));
        }

        // Mô tả: Tung phép chọn vị trí tại điểm đã ngắm (sau khi xác nhận): kiểm tra điểm hợp lệ rồi tung, thành công thì thoát ngắm.
        public bool TryCastSkillAt(int slot, Vector2 point)
        {
            if (!CanPrepareSkill(slot,out var def,out int level) || !SpellCatalog.IsGroundTargeted(def)) return false;
            if (targeting == null) targeting = GetComponent<PlayerGroundTargeting>() ?? gameObject.AddComponent<PlayerGroundTargeting>();
            if (!targeting.CanPlaceAt(point,out _)) return false;
            Vector2 direction = point-(Vector2)transform.position;
            bool accepted = CommitCast(slot,def,level,direction.sqrMagnitude>0.001f?direction.normalized:controller.GetAimDirection(),point);
            if (accepted) targeting.Cancel();
            return accepted;
        }

        // [TÌM] tung kỹ năng | hồi chiêu kỹ năng
        // [TIM] tung ky nang | hoi chieu ky nang
        // [BC-SKILL] Thi triển kỹ năng: kiểm tra & trừ mana/thể lực, đặt thời gian hồi chiêu, lấy hướng chuột tại lúc tung chiêu, rồi tạo hiệu ứng theo castType (đạn, sóng kiếm, vùng, buff...).
        // Mô tả: Thực hiện tung chiêu: trừ mana và thể lực, đặt hồi chiêu (giảm theo CooldownRate tối đa 50%),
        //   báo nhiệm vụ 'combat:cast_skill', tính sát thương (kỹ năng vật lý có thể chí mạng) và lượng hồi máu.
        //   Chiêu lướt/xoáy/lùi bắn ra ngay; chiêu khác phát hoạt ảnh thi triển và ra đòn ở khung hình 'release'.
        private bool CommitCast(int slot, SpellDefinition def, int level, Vector2 aim, Vector2 target)
        {
            // These close-range sword skills start from the player's current stance.
            if (def.castType == "SwordArcSlash" || def.castType == "SwordWhirlwind")
                aim = controller.Facing.sqrMagnitude > 0.0001f ? controller.Facing.normalized : Vector2.down;
            int manaCost = SpellCatalog.GetManaCost(def);
            float staminaCost = SpellCatalog.GetStaminaCost(def);
            if (manaCost > 0 && !stats.TrySpendMana(manaCost)) return false;
            if (staminaCost > 0f) stats.TrySpendStamina(staminaCost, 0.65f);
            float ready = Time.time + SpellCatalog.GetCooldown(def, level) * (1f - Mathf.Clamp(stats.CooldownRate, 0f, 0.5f));
            if (slot >= 0) readyAt[def.id] = ready;
            else weaponReadyAt[def.id] = ready;
            GetComponent<PlayerQuestLog>()?.NotifyEvent("combat:cast_skill");
            int damage = SpellCatalog.GetEstimatedDamage(def, level, stats.Attack, stats.MagicPower);
            if (def.IsPhysical && damage > 0 && UnityEngine.Random.value < stats.CritRate)
                damage = Mathf.Max(1, Mathf.RoundToInt(damage * stats.CritDamage));
            int heal = SpellCatalog.GetHealAmount(def, level, stats.MagicPower);
            var profile = !UseLegacyVisuals && SkillPresentationCatalog.Current != null ? SkillPresentationCatalog.Current.Find(def.id) : null;
            bool immediate = def.castType == "SwordDashStrike" || def.castType == "SwordWhirlwind" || def.castType == "BowBackstepShot";
            // Directional skills fire several frames after the key press: aim at the pointer as it is at release,
            // not where it was when the key went down. Ground-targeted and stance-based skills keep their locked aim.
            bool liveAim = !immediate && !SpellCatalog.IsGroundTargeted(def)
                && def.castType != "SwordArcSlash" && def.castType != "SwordWhirlwind";
            Action release = () =>
            {
                if (!isActiveAndEnabled || controller.IsDead || !controller.CanUseSkillWithCurrentWeapon(def, out _)) return;
                ServiceFeedback.Play(gameObject, def.id); Released?.Invoke(def.id);
                Vector2 fireAim = liveAim ? controller.GetAimDirection() : aim;
                if (fireAim.sqrMagnitude < 0.0001f) fireAim = aim;
                // Preserve original VFX independently of the corrected character/release timeline.
                Execute(def, level, damage, heal, fireAim.normalized, target, profile != null && profile.useOriginalVfx ? null : profile);
            };
            if (immediate) release();
            else
            {
                var frames = profile != null ? profile.characterFrames : def.IsPhysical
                    ? SkillVfxLibrary.GetFrames("SkillFX/Character/" + def.id + "_char") : controller.CastFrames;
                float fps = profile != null ? profile.characterFps : def.IsPhysical ? 13f : controller.CastFps;
                int frame = profile != null ? profile.releaseFrame : def.id == "sword_soul_wave" ? 6 : 4;
                controller.PlaySkillPresentation(frames, fps, frame, !def.IsPhysical, aim, release, profile?.characterMaterial,
                    directionalSword: def.castType == "SwordArcSlash", trackAim: liveAim);
            }
            return true;
        }

        // Mô tả: Bắn một viên đạn kỹ năng: có bộ hiển thị mới thì dùng PlayerArrowProjectile với profile,
        //   không thì dùng đạn hoạt ảnh kiểu cũ của controller. 'origin' cho phép bắn từ điểm khác (vd tâm nổ).
        private void Projectile(SpellDefinition def, SkillPresentationProfile p, Vector2 dir, float speed, int damage,
            int hits, string legacy, float fps, string impact = null, float impactFps = 14f, bool alternate = false, Vector2? origin = null)
        {
            bool modern = p != null && p.projectile != null && p.projectile.IsValid;
            if (!modern && !origin.HasValue)
            { controller.SpawnAnimatedSkillProjectile(dir, speed, damage, def.knockback, def.GetAccentColor(), hits, legacy, fps, impact, impactFps); return; }
            Vector2 start = (origin ?? (Vector2)transform.position) + dir * 0.4f + (modern ? p.projectileOriginOffset : Vector2.zero);
            var projectile = PlayerArrowProjectile.Spawn(start, dir, speed, damage,
                def.knockback, transform, null, modern?Color.white:def.GetAccentColor(), view.sortingLayerID, SkillVfxLibrary.SortingOrder(view), hits);
            if (modern) projectile.ConfigurePresentation(p, alternate);
            else projectile.ConfigureAnimation(SkillVfxLibrary.GetFrames(legacy),fps,impact,impactFps);
        }
        private const string SwordWaveFrames = "SkillFX/FX/fx_sword_soul_wave_crescent";
        // Mô tả: Chém sóng kiếm (Hồn kiếm): bắn sóng hình trăng khuyết bay xa theo tầm vũ khí, xuyên nhiều mục tiêu.
        private void SwordWave(SpellDefinition def, SkillPresentationProfile p, Vector2 dir, int damage, int hits)
        {
            var frames = SkillVfxLibrary.GetFrames(SwordWaveFrames);
            if (frames.Length == 0)
            { Projectile(def, p, dir, def.projectileSpeed, damage, hits, "SkillFX/FX/fx_sword_soul_wave_proj", 12f); return; }
            // Sized and paced with the character so the crescent reads as a ranged wave in every scene scale.
            float reach = controller.ReachScale;
            float speed = Mathf.Max(1f, def.projectileSpeed * reach);
            float range = (def.projectileRange > 0f ? def.projectileRange : 8f) * reach;
            Vector2 start = (Vector2)transform.position + dir * 0.55f * reach;
            var wave = PlayerArrowProjectile.Spawn(start, dir, speed, damage, def.knockback, transform, null, Color.white,
                view.sortingLayerID, SkillVfxLibrary.SortingOrder(view), hits, range / speed);
            wave.ConfigureWave(frames, 16f, reach, 0.8f * reach, 0.22f, 0.035f, new Color(0.7f, 0.5f, 1f, 0.45f));
        }
        // Mô tả: Tạo hiệu ứng nổ tại một điểm (dùng clip mới nếu có, không thì hiệu ứng cũ).
        private void BurstAt(SkillPresentationProfile p, string legacy, float fps, Vector2 point, float width = 0f, int order = 2)
        {
            if (p != null && p.cast != null && p.cast.IsValid) SkillVfxLibrary.SpawnClip(p.cast,(Vector3)point-(Vector3)p.cast.offset,view,transform,width:width);
            else SkillVfxLibrary.SpawnOneShot(legacy,point,fps,view.sortingLayerID,SkillVfxLibrary.SortingOrder(view)+order);
        }
        // Mô tả: Tạo hiệu ứng nổ tại vị trí người chơi (dùng clip mới nếu có, không thì hiệu ứng cũ).
        private void Burst(SkillPresentationProfile p, string legacy, float fps, float width = 0f, int order = 2)
        {
            if (p != null && p.cast != null && p.cast.IsValid) SkillVfxLibrary.SpawnClip(p.cast, transform.position, view, transform, width: width);
            else controller.SpawnVfxAtPlayer(legacy, fps, order);
        }
        // Mô tả: Hiệu ứng hào quang cho buff có thời hạn (khiên, gió): nếu đang có thì làm mới thời gian,
        //   nếu chưa thì tạo hiệu ứng 3 pha (bắt đầu/lặp/kết thúc) bám theo người chơi, thời gian còn lại lấy từ buff.
        private void AuraEffect(SpellDefinition def, SkillPresentationProfile p, float duration, ItemEffectType buff,
            string start, float sfps, string loop, float lfps, string end, float efps)
        {
            if (auras.TryGetValue(def.id, out var existing) && existing.runner != null && existing.runner.Lease == existing.lease && existing.runner.gameObject.activeSelf)
            {
                existing.runner.Refresh(duration);
                existing.runner.BindRemaining(() => stats != null ? stats.GetTimedBuffRemaining(buff) : 0f);
                if (existing.back != null && existing.back.Lease == existing.backLease)
                {
                    existing.back.Refresh(duration);
                    existing.back.BindRemaining(() => stats != null ? stats.GetTimedBuffRemaining(buff) : 0f);
                }
                return;
            }
            SpriteEffectRunner runner;
            if (p != null && p.auraLoop != null && p.auraLoop.IsValid)
            {
                runner = SkillVfxLibrary.SpawnClip(p.auraLoop, transform.position, view, transform, transform, duration: duration);
                runner.InitializePhased(p.auraStart?.frames, p.auraStart?.fps ?? 24f, p.auraLoop.frames, p.auraLoop.fps,
                    p.auraEnd?.frames, p.auraEnd?.fps ?? 24f, duration, transform, p.auraLoop.offset);
                runner.SetWidth(p.auraLoop.width);
            }
            else runner = SkillVfxLibrary.SpawnPhasedAura(start, sfps, loop, lfps, end, efps, duration, transform,
                Vector3.zero, view.sortingLayerID, view.sortingOrder + 2);
            if (runner == null) return;
            runner.BindRemaining(() => stats != null ? stats.GetTimedBuffRemaining(buff) : 0f);
            var aura = new Aura { runner = runner, lease = runner.Lease };
            if (p != null && p.ground != null && p.ground.IsValid)
            {
                aura.back = SkillVfxLibrary.SpawnClip(p.ground, transform.position, view, transform, transform, duration: duration);
                aura.backLease = aura.back.Lease;
                aura.back.BindRemaining(() => stats != null ? stats.GetTimedBuffRemaining(buff) : 0f);
            }
            auras[def.id] = aura;
        }
        // Mô tả: Thực thi hiệu ứng kỹ năng theo castType:
        //   đạn đơn/xuyên/quạt (cầu lửa, mảnh băng, mưa tên quạt), nổ vòng (RadialNova), khiên hồi máu + tăng thủ,
        //   buff gió (công, tốc chạy, chí mạng), sóng chấn động, xoáy hồn (hút máu theo số trúng),
        //   chém vòng cung, lướt chém, xoáy kiếm, sóng kiếm, lùi bắn, tên xuyên, mưa tên.
        private void Execute(SpellDefinition def, int level, int dmg, int heal, Vector2 aim, Vector2 target, SkillPresentationProfile p)
        {
            float radius = SpellCatalog.GetAreaRadius(def, level);
            int maxHits = SpellCatalog.GetMaxHits(def, level);
            switch (def.castType)
            {
                case "SingleProjectile":
                    Projectile(def, p, aim, def.projectileSpeed, dmg, maxHits, "SpellFX/fireball_projectile", 12f, "SpellFX/fireball_impact", 16f); break;
                case "PiercingProjectile":
                    Projectile(def, p, aim, def.projectileSpeed, dmg, maxHits, "SpellFX/shadow_bolt_projectile", 12f, "SpellFX/shadow_bolt_impact"); break;
                case "FanProjectile":
                case "BowFanVolley":
                {
                    bool bow = def.castType == "BowFanVolley";
                    int count = Mathf.Max(3, SpellCatalog.GetProjectileCount(def, level));
                    float spread = bow ? (count >= 5 ? 24f : 14f) : (count >= 5 ? 28f : 16f);
                    for (int a = 0; a < count; a++)
                    {
                        Vector2 dir = Rotate(aim, Mathf.Lerp(-spread, spread, (float)a / (count - 1)));
                        string path = bow ? a == count / 2 ? "SkillFX/FX/fx_bow_multishot_arrow_cream" : "SkillFX/FX/fx_bow_multishot_arrow_green" : "SpellFX/ice_shard_projectile";
                        Projectile(def, p, dir, def.projectileSpeed, Mathf.Max(4, dmg), maxHits, path, 12f,
                            bow ? null : "SpellFX/ice_shard_impact", alternate: bow && a == count / 2);
                    }
                    break;
                }
                case "RadialNova":
                {
                    BurstAt(p, "SpellFX/flame_nova_burst", 14f, target, radius > 0f ? radius * 2f : 0f, 1);
                    if (p != null) SkillVfxLibrary.SpawnClip(p.centerBurst,target,view,transform);
                    int count = Mathf.Max(6, SpellCatalog.GetProjectileCount(def, level));
                    for (int a = 0; a < count; a++) Projectile(def, p, Rotate(aim, 360f * a / count), def.projectileSpeed,
                        Mathf.Max(4, dmg), 1, "SpellFX/flame_nova_ball", 12f, "SpellFX/flame_nova_ball_impact", origin:target);
                    break;
                }
                case "BarrierHeal":
                {
                    float duration = SpellCatalog.GetBuffDuration(def, level);
                    stats.RestoreHealth(heal); stats.AddTimedBuff(ItemEffectType.IncreaseDefense, SpellCatalog.GetBuffValue(def, level), duration);
                    AuraEffect(def, p, duration, ItemEffectType.IncreaseDefense, "SpellFX/arcane_barrier_cast", 14f,
                        "SpellFX/arcane_barrier_loop", 10f, "SpellFX/arcane_barrier_break", 12f); break;
                }
                case "WindBuff":
                {
                    float duration = SpellCatalog.GetBuffDuration(def, level);
                    stats.AddTimedBuff(ItemEffectType.IncreaseAttack, SpellCatalog.GetBuffValue(def, level), duration);
                    stats.AddTimedBuff(ItemEffectType.IncreaseMoveSpeed, 1f + 0.12f * (level - 1), duration);
                    stats.AddTimedBuff(ItemEffectType.IncreaseCritRate, 0.10f + 0.02f * (level - 1), duration);
                    AuraEffect(def, p, duration, ItemEffectType.IncreaseMoveSpeed, "SpellFX/wind_haste_cast", 14f,
                        "SpellFX/wind_haste_loop", 12f, null, 10f); break;
                }
                case "AreaShockwave":
                    Burst(p, "SpellFX/shockwave_burst", 16f, radius * 2f);
                    controller.DealAreaSkillDamageAt(transform.position, radius, dmg, def.knockback, p); break;
                case "SoulVortex":
                    if (p != null) BurstAt(p,"SpellFX/soul_vortex_start",12f,target,radius*2f,-1);
                    else
                    {
                        var aura=SkillVfxLibrary.SpawnPhasedAura("SpellFX/soul_vortex_start",12f,"SpellFX/soul_vortex_loop",10f,"SpellFX/soul_vortex_end",10f,1.1f,null,target,view.sortingLayerID,SkillVfxLibrary.SortingOrder(view)-1);
                        if(aura!=null)aura.Owner=transform;
                    }
                    int hitCount = controller.DealAreaSkillDamageAt(target, radius, dmg, def.knockback, p);
                    stats.RestoreHealth(heal + hitCount * (4 + level * 2)); break;
                case "SwordArcSlash":
                    Vector2 center = (Vector2)transform.position + aim * (radius * 0.55f);
                    if (p != null) SkillVfxLibrary.SpawnClip(p.ground, center, view, transform, width: radius * 2f);
                    controller.PlaySwordSkillSlash(aim);
                    controller.DealAreaSkillDamageAt(center, radius, dmg, def.knockback, p); break;
                case "SwordDashStrike":
                    controller.ExecuteSwordDashStrike(aim, 3.2f + 0.35f * (level - 1), radius, dmg, def.knockback, p); break;
                case "SwordWhirlwind":
                    controller.ExecuteSwordWhirlwind(Mathf.Max(3, def.projectileCount + (level >= 4 ? 1 : 0)), radius, dmg, def.knockback, p); break;
                case "SwordWaveProjectile":
                    SwordWave(def, p, aim, dmg, maxHits);
                    if (heal > 0) stats.RestoreHealth(heal); break;
                case "BowBackstepShot":
                    controller.ExecuteBowBackstepShot(aim, def.projectileSpeed, dmg, def.knockback, def.GetAccentColor(), p); break;
                case "BowPiercingShot":
                    Projectile(def, p, aim, def.projectileSpeed, dmg, maxHits, "SkillFX/FX/fx_bow_pierce_arrow", 12f, "SkillFX/FX/fx_bow_pierce_ring"); break;
                case "BowArrowRain":
                    controller.ExecuteBowArrowRain(target, Mathf.Max(3, SpellCatalog.GetProjectileCount(def, level)), radius, dmg, def.knockback, def.GetAccentColor(), p, false); break;
            }
        }
        // Mô tả: Xoay vector theo góc (độ) và chuẩn hóa; dùng để rải đạn hình quạt/vòng tròn.
        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            float angle = degrees * Mathf.Deg2Rad, c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c).normalized;
        }
    }
}
