#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Cainos.PixelArtTopDown_Basic;
using UnityEngine;

namespace DungeonMerchant.Player
{
    // Run in an empty sample scene. Tests create isolated players and never attach a save agent.
    public sealed class SkillVfxValidationRunner : MonoBehaviour
    {
        private readonly List<string> results = new List<string>();
        private bool failed;
        public static bool Done { get; private set; }
        public static string Result { get; private set; }
        private readonly List<GameObject> fixtures = new List<GameObject>();
        private readonly List<UnityEngine.Object> fixtureAssets = new List<UnityEngine.Object>();
        private int oldVsync, oldFps;
        private float oldCapture;
        private void Check(bool condition, string message)
        { results.Add((condition ? "PASS " : "FAIL ") + message); failed |= !condition; }
        private static void Set(object o, string field, object value) => o.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(o, value);
        private static object Get(object o, string field) => o.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(o);
        private PlayerSkillCaster Player(string id, int level, Vector2 origin)
        {
            var go = new GameObject("Validation " + id); go.SetActive(false); fixtures.Add(go);
            go.transform.position = origin;
            go.AddComponent<SpriteRenderer>(); go.AddComponent<Rigidbody2D>(); go.AddComponent<Animator>();
            var stats = go.AddComponent<PlayerStats>();
            var book = go.AddComponent<PlayerSpellbook>();
            go.AddComponent<PlayerEquipment>();
            var controller = go.AddComponent<TopDownCharacterController>();
            Set(controller, "bypassSkillWeaponRequirementsForTest", true);
            go.SetActive(true);
            book.Restore(new List<SavedSpellProgress> { new SavedSpellProgress { spellId = id, level = level } }, new[] { id, null, null, null });
            Set(stats, "currentMana", 10000); Set(stats, "currentStamina", 10000f);
            return go.GetComponent<PlayerSkillCaster>();
        }
        private SkillVfxValidationTarget Target(Vector2 position, float radius = 0.3f)
        {
            var go = new GameObject("Validation target"); fixtures.Add(go); go.transform.position = position;
            go.AddComponent<CircleCollider2D>().radius = radius;
            return go.AddComponent<SkillVfxValidationTarget>();
        }
        private void Clear()
        {
            foreach (var go in fixtures) if (go != null) Destroy(go); fixtures.Clear();
            foreach (var asset in fixtureAssets) if (asset != null) Destroy(asset); fixtureAssets.Clear();
            foreach (var p in FindObjectsByType<PlayerArrowProjectile>(FindObjectsSortMode.None)) Destroy(p.gameObject);
        }
        private void PrepareWeaponFixture(GameObject player, SpellDefinition def)
        {
            ItemData weapon = ScriptableObject.CreateInstance<ItemData>();
            fixtureAssets.Add(weapon);
            Set(weapon, "itemId", "validation_" + def.id);
            Set(weapon, "itemName", "Validation weapon");
            Set(weapon, "category", ItemCategory.Weapon);
            Set(weapon, "equipmentSlot", EquipmentSlot.MainHand);
            player.GetComponent<PlayerEquipment>().RestoreEquipment(new[] { weapon, null, null, null, null });
            Set(player.GetComponent<TopDownCharacterController>(), "activeProfile", new WeaponVisualProfile
            {
                itemId = weapon.ItemId,
                weaponKind = def.RequiresSword ? PlayerWeaponKind.Sword : PlayerWeaponKind.Bow
            });
        }
        private IEnumerator Start()
        {
            Done = false; Result = "Running";
            Time.timeScale = 1f;
            oldVsync = QualitySettings.vSyncCount; oldFps = Application.targetFrameRate; oldCapture = Time.captureDeltaTime;
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            foreach (int fps in new[] { 30, 60, 120 })
            {
                Time.captureDeltaTime = 1f / fps;
                yield return null; // Capture delta changes on the next frame.
                foreach (int level in new[] { 1, 3, 5 })
                foreach (var def in SpellCatalog.Spells)
                {
                    var caster = Player(def.id, level, Vector2.zero);
                    if (def.IsWeaponDefault) PrepareWeaponFixture(caster.gameObject, def);
                    var controller = caster.GetComponent<TopDownCharacterController>();
                    var stats = caster.GetComponent<PlayerStats>();
                    var profile = SkillPresentationCatalog.Current.Find(def.id);
                    int released = 0; float releasedAt = -1f;
                    caster.Released += id => { released++; releasedAt = Time.time; };
                    float start = Time.time;
                    int mana = stats.CurrentMana; float stamina = stats.CurrentStamina;
                    bool accepted = def.IsWeaponDefault ? caster.TryUseWeaponAction() : caster.TryCastSkill(0);
                    Check(accepted, def.id + " L" + level + " @" + fps + " accepted");
                    if (accepted && SpellCatalog.IsGroundTargeted(def)) Check(caster.TryCastSkillAt(0,caster.transform.position),def.id+" confirms ground target");
                    Check(stats.CurrentMana == mana - SpellCatalog.GetManaCost(def) && Mathf.Abs(stats.CurrentStamina - (stamina - SpellCatalog.GetStaminaCost(def))) < 0.01f, def.id + " pays cost once");
                    Check(!(def.IsWeaponDefault ? caster.TryUseWeaponAction() : caster.TryCastSkill(0)), def.id + " rejects duplicate input");
                    bool instant = profile.releaseFrame == 0;
                    if (!instant) Check(released == 0, def.id + " does not release at animation start");
                    yield return new WaitForSeconds(Mathf.Max(1.5f, profile.characterFrames.Length / profile.characterFps + 0.1f));
                    Check(released == 1, def.id + " releases once");
                    if (!instant) Check(releasedAt - start >= profile.releaseFrame / profile.characterFps - 0.002f
                        && releasedAt - start <= profile.releaseFrame / profile.characterFps + 2.1f / fps,
                        def.id + " release aligns to animation frame");
                    Check(!controller.IsBusy, def.id + " returns to idle");
                    Clear(); yield return null;
                }
                // Multi-hit counts under deliberately large frame steps catch skipped coroutine ticks.
                var spin = Player("sword_whirlwind", 5, Vector2.zero);
                var victim = Target(Vector2.zero, 2f);
                int expected = Mathf.Max(3, SpellCatalog.Get("sword_whirlwind").projectileCount + 1);
                spin.TryCastSkill(0); yield return new WaitForSeconds(expected * 0.16f + 0.1f);
                Check(victim.hitTimes.Count == expected, "Whirlwind exact hit count @" + fps);
                Clear(); yield return null;
                var rain = Player("bow_soul_rain", 5, Vector2.zero);
                Vector2 target = rain.GetComponent<TopDownCharacterController>().GetAimWorldPoint(6.5f);
                victim = Target(target, 0.2f);
                float release = 0f; rain.Released += id => release = Time.time;
                rain.TryCastSkill(0);
                int waves = Mathf.Max(3, SpellCatalog.GetProjectileCount(SpellCatalog.Get("bow_soul_rain"), 5));
                yield return new WaitForSeconds(0.5f + 0.38f + waves * 0.26f);
                Check(victim.hitTimes.Count == waves, "Rain exact waves and no decorative hits @" + fps);
                if (victim.hitTimes.Count > 0) Check(victim.hitTimes[0] - release >= 0.38f - 1.1f / fps, "Rain damage waits for landing @" + fps);
                Clear(); yield return null;
            }
            Time.captureDeltaTime = 1f / 60;
            var early = Player("fireball",1,Vector2.zero);
            Set(early,"stats",null); Set(early,"book",null);
            Check(early.TryCastSkill(0),"Early HUD bootstrap resolves late-created player dependencies");
            Clear(); yield return null;
            var c = Player("fireball", 1, Vector2.zero);
            var ctrl = c.GetComponent<TopDownCharacterController>();
            int releases = 0; c.Released += id => releases++;
            c.TryCastSkill(0); yield return new WaitForSeconds(0.1f);
            ctrl.SendMessage("OnPlayerDamaged", Vector2.left);
            yield return new WaitForSeconds(0.9f);
            Check(releases == 0 && !ctrl.IsBusy, "Hurt cancels pre-release spell and clears busy state");
            Clear(); yield return null;
            c = Player("fireball", 1, Vector2.zero); ctrl = c.GetComponent<TopDownCharacterController>(); releases = 0;
            c.Released += id => releases++; c.TryCastSkill(0); yield return new WaitForSeconds(0.1f);
            Time.timeScale = 0f; yield return new WaitForSecondsRealtime(0.15f);
            Check(releases == 0 && !c.TryCastSkill(1), "Pause freezes release and rejects casting");
            Time.timeScale = 1f; yield return new WaitForSeconds(0.8f);
            Check(releases == 1 && !ctrl.IsBusy, "Resume completes spell once");
            Clear(); yield return null;
            c = Player("arcane_barrier", 1, Vector2.zero); c.TryCastSkill(0);
            yield return new WaitForSeconds(7f);
            Check(SkillVfxLibrary.ActiveCount >= 1 && c.GetComponent<PlayerStats>().GetTimedBuffRemaining(ItemEffectType.IncreaseDefense) > 0f, "Barrier remains visible beyond six seconds");
            c.GetComponent<TopDownCharacterController>().enabled = false;
            yield return null;
            Check(!c.GetComponent<TopDownCharacterController>().IsBusy && SkillVfxLibrary.ActiveCount == 0, "Disable clears busy and owned aura");
            Clear(); yield return null;
            c = Player("arcane_barrier", 1, Vector2.zero); c.TryCastSkill(0);
            yield return new WaitForSeconds(0.6f);
            int auraCount = SkillVfxLibrary.ActiveCount;
            ((float[])Get(c,"readyAt"))[0] = 0f;
            c.GetComponent<TopDownCharacterController>().CancelCurrentAction();
            c.TryCastSkill(0); yield return new WaitForSeconds(0.6f);
            Check(SkillVfxLibrary.ActiveCount == auraCount, "Recasting refreshes aura without stacking");
            c.GetComponent<PlayerStats>().AddTimedBuff(ItemEffectType.IncreaseDefense,1f,0.1f);
            yield return new WaitForSeconds(0.6f);
            Check(SkillVfxLibrary.ActiveCount == 0, "Aura end follows actual buff expiry");
            Clear(); yield return null;
            c = Player("fireball", 1, Vector2.zero); releases=0; c.Released += id=>releases++;
            c.TryCastSkill(0); yield return new WaitForSeconds(0.1f);
            c.GetComponent<TopDownCharacterController>().SendMessage("OnPlayerDied");
            yield return new WaitForSeconds(0.6f);
            Check(releases == 0 && !c.TryCastSkill(0), "Death cancels pending release and rejects casting");
            Clear(); yield return null;
            for(int direction=0;direction<8;direction++)
            {
                Vector2 dir=new Vector2(Mathf.Cos(direction*Mathf.PI/4),Mathf.Sin(direction*Mathf.PI/4));
                var a=Target(dir,0.2f); var b=Target(dir*2f,0.2f);
                var extra=new GameObject("Extra collider"); extra.transform.SetParent(a.transform,false); extra.AddComponent<CircleCollider2D>().radius=0.15f;
                var arrow=PlayerArrowProjectile.Spawn(Vector3.zero,dir,10f,7,0f,null,null,Color.white,0,0,2);
                arrow.ConfigurePresentation(SkillPresentationCatalog.Current.Find("shadow_bolt"));
                yield return new WaitForSeconds(0.4f);
                Check(a.hitTimes.Count==1&&b.hitTimes.Count==1,"Piercing deduplicates colliders, direction "+direction);
                Clear(); yield return null;
            }
            c=Player("sword_dash",1,Vector2.zero); ctrl=c.GetComponent<TopDownCharacterController>();
            yield return null; // Allow Start to finish discovering scene bounds.
            Set(ctrl,"hasMapBounds",true); Set(ctrl,"mapBounds",new Bounds(Vector3.zero,new Vector3(2,2,1)));
            ctrl.ExecuteSwordDashStrike(Vector2.right,6f,0.3f,1,0f);
            yield return new WaitForSeconds(0.4f);
            Check(ctrl.transform.position.x<=0.551f&&!ctrl.IsBusy,"Dash clamps to map edge and releases motion state");
            Clear(); yield return null;
            c=Player("sword_dash",1,Vector2.zero); ctrl=c.GetComponent<TopDownCharacterController>();
            c.gameObject.AddComponent<CircleCollider2D>().radius=0.15f;
            var wall=new GameObject("Validation wall"); fixtures.Add(wall); wall.transform.position=new Vector3(0.8f,0f);
            wall.AddComponent<BoxCollider2D>().size=new Vector2(0.1f,3f);
            yield return null;
            ctrl.ExecuteSwordDashStrike(Vector2.right,6f,0.3f,1,0f);
            yield return new WaitForSeconds(0.4f);
            Check(ctrl.transform.position.x<0.65f&&!ctrl.IsBusy,"Dash stops at solid wall without tunneling");
            Clear(); yield return null;
            // Lifetime-bound pooled handles cannot accidentally refresh a subsequent lease.
            var clip = SkillPresentationCatalog.Current.Find("fireball").impact;
            var effect = SkillVfxLibrary.SpawnClip(clip, Vector3.zero, null);
            uint lease = effect.Lease; effect.Stop(false);
            var reused = SkillVfxLibrary.SpawnClip(clip, Vector3.zero, null);
            Check(reused.Lease != lease, "Pool increments lease and resets state");
            reused.Stop(false);
            Check(SkillVfxLibrary.ActiveCount == 0 && SkillVfxLibrary.PooledCount <= 128, "Pool returns to bounded idle");
            yield return Benchmark();
            Finish();
        }
        private IEnumerator Benchmark()
        {
            Time.captureDeltaTime = 0f;
            var before = new List<float>(); var after = new List<float>();
            var stages = new List<string>();
            string[] legacy = { "SpellFX/fireball_projectile", "SpellFX/ice_shard_projectile", "SpellFX/arcane_barrier_loop", "SpellFX/shockwave_burst", "SpellFX/shadow_bolt_projectile", "SpellFX/wind_haste_loop", "SpellFX/flame_nova_burst", "SpellFX/soul_vortex_loop", "SkillFX/Character/sword_cleave_char", "SkillFX/FX/fx_sword_dash_streak", "SkillFX/Character/sword_whirlwind_char", "SkillFX/FX/fx_sword_soul_wave_proj", "SkillFX/FX/fx_bow_multishot_arrow_green", "SkillFX/FX/fx_bow_backstep_arrow", "SkillFX/FX/fx_bow_pierce_arrow", "SkillFX/FX/fx_bow_soul_rain_impact" };
            var profiles = SkillPresentationCatalog.Current.profiles;
            var oldFrames = legacy.Select(path=>SkillVfxLibrary.GetFrames(path)).ToArray();
            foreach(bool upgraded in new[]{ false,true,true,false,false,true })
            {
                float start = Time.unscaledTime; int spawned = 0; var sample = new List<float>();
                while(Time.unscaledTime-start<4f)
                {
                    float age=Time.unscaledTime-start;
                    while(spawned<Mathf.FloorToInt(age*64f))
                    {
                        int index=spawned%16; var position=new Vector3((index%4-1.5f)*2f,(index/4-1.5f)*1.6f);
                        if(upgraded)
                        {
                            var p=profiles[index]; var clip=new[]{p.projectile,p.auraLoop,p.cast,p.ground,p.impact}.First(c=>c!=null&&c.IsValid);
                            SkillVfxLibrary.SpawnClip(clip,position,null);
                        }
                        else
                        {
                            var go=new GameObject("Legacy benchmark",typeof(SpriteRenderer)); go.transform.position=position;
                            var effect=go.AddComponent<SkillVfxBenchmarkEffect>(); effect.frames=oldFrames[index]; effect.fps=14f;
                            go.GetComponent<SpriteRenderer>().sprite=effect.frames[0];
                        }
                        spawned++;
                    }
                    if(age>=1f) sample.Add(Time.unscaledDeltaTime*1000f);
                    yield return null;
                }
                sample.Sort(); float p95=sample[Mathf.Min(sample.Count-1,Mathf.FloorToInt(sample.Count*0.95f))];
                (upgraded?after:before).Add(p95);
                stages.Add((upgraded?"upgraded":"baseline")+": p95="+p95.ToString("F3")+" ms, samples="+sample.Count+", spawned="+spawned);
                yield return new WaitForSeconds(3.2f);
                Check(SkillVfxLibrary.ActiveCount==0&&FindObjectsByType<SkillVfxBenchmarkEffect>(FindObjectsSortMode.None).Length==0,"Stress stage returns to idle: "+(upgraded?"new":"old"));
            }
            before.Sort(); after.Sort();
            float ratio=after[1]/before[1];
            stages.Add("Median stage p95 baseline="+before[1].ToString("F3")+" ms; upgraded="+after[1].ToString("F3")+" ms; ratio="+ratio.ToString("F3"));
            Check(ratio<=1.1f,"Stress median p95 regression <=10% (ratio "+ratio.ToString("F3")+")");
            File.WriteAllText("Artifacts/SkillVfx/performance.txt","64 cosmetic spawns/sec, 16 skill visual profiles, empty validation scene, 3 alternating trials per path.\n"+string.Join("\n",stages));
        }
        private void Finish()
        {
            Clear(); Time.timeScale = 1f; Time.captureDeltaTime = oldCapture;
            QualitySettings.vSyncCount = oldVsync; Application.targetFrameRate = oldFps;
            Done = true; Result = (failed ? "FAIL" : "PASS") + ": " + results.Count + " play mode assertions";
            Directory.CreateDirectory("Artifacts/SkillVfx");
            File.WriteAllText("Artifacts/SkillVfx/playmode-validation.txt", Result + "\n" + string.Join("\n", results));
            Debug.Log("[SkillVFX] " + Result);
        }
        private void OnDestroy()
        {
            Clear();
            Time.captureDeltaTime = oldCapture; Time.timeScale = 1f;
            QualitySettings.vSyncCount = oldVsync; Application.targetFrameRate = oldFps;
        }
    }
}
#endif
