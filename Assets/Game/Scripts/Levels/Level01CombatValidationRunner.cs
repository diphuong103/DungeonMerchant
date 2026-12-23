#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.Player;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace DungeonMerchant.Levels
{
    // Disposable Editor integration tests; CryptLevelValidation owns save/PlayerPrefs isolation.
    // [BC-EDITOR][BC-COMBAT] Kiểm thử tự động chiến đấu Level 1 (403 kiểm tra: mọi vũ khí, kỹ năng, lưu/tải).
    public sealed class Level01CombatValidationRunner : MonoBehaviour
    {
        [Serializable] private sealed class Report
        {
            public bool passed;
            public int weapons, skills;
            public List<string> checks = new List<string>();
            public List<string> failures = new List<string>();
        }
        public bool Done { get; private set; }
        private readonly Report report = new Report();
        private readonly List<GameObject> fixtures = new List<GameObject>();
        private CryptLevelController run;
        private TopDownCharacterController controller;
        private PlayerEquipment equipment;
        private PlayerStats stats;
        private PlayerSpellbook book;
        private PlayerSkillCaster caster;
        private PlayerProgressionRow[] levels;
        private readonly Vector2 origin = new Vector2(200f, 200f);
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        private static void Set(object target, string field, object value) => target.GetType().GetField(field, Flags).SetValue(target, value);
        private void Check(bool valid, string name)
        {
            report.checks.Add((valid ? "PASS " : "FAIL ") + name);
            if (!valid) report.failures.Add(name);
        }
        private void Place(Vector2 point)
        {
            var body = controller.GetComponent<Rigidbody2D>();
            body.position = point; controller.transform.position = point; body.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
        }
        private void Prepare(int level, string weapon)
        {
            controller.CancelCurrentAction();
            PlayerArrowProjectile.ClearOwned(controller.transform);
            Place(origin);
            var row = levels[level - 1];
            stats.RestoreSavedState(row.TotalEXP, 0, row.MaxHP, row.MaxMana);
            stats.RestoreStatAllocations(new int[6]);
            stats.RestoreFullStamina();
            equipment.RestoreEquipment(new ItemData[5]);
            run.Inventory.RestoreStacks(new List<InventoryStack>());
            run.Inventory.AddItem(weapon);
            Check(equipment.TryEquipToSlot(weapon, EquipmentSlot.MainHand), weapon + " equips at level " + level);
            controller.RefreshActiveWeaponProfile();
        }
        private SkillVfxValidationTarget Target(Vector2 point)
        {
            var go = new GameObject("Combat damage receiver"); fixtures.Add(go); go.transform.position = point;
            go.AddComponent<CircleCollider2D>().radius = .3f;
            go.GetComponent<Collider2D>().isTrigger = true;
            go.AddComponent<BoxCollider2D>().isTrigger = true;
            return go.AddComponent<SkillVfxValidationTarget>();
        }
        private GameObject Wall(Vector2 point)
        {
            var go = new GameObject("Solid validation wall"); fixtures.Add(go); go.transform.position = point;
            go.AddComponent<BoxCollider2D>().size = new Vector2(.15f, 8f);
            Physics2D.SyncTransforms(); return go;
        }
        private void ClearFixtures()
        {
            PlayerArrowProjectile.ClearOwned(controller.transform);
            foreach (var go in fixtures) if (go != null) DestroyImmediate(go);
            fixtures.Clear();
        }
        private IEnumerator Start()
        {
            var suite = Run();
            while (true)
            {
                object next;
                try { if (!suite.MoveNext()) break; next = suite.Current; }
                catch (Exception error) { Check(false, error.ToString()); break; }
                yield return next;
            }
            report.passed = report.failures.Count == 0;
            Directory.CreateDirectory("Artifacts/Level01Validation");
            File.WriteAllText("Artifacts/Level01Validation/combat-persistence.json", JsonUtility.ToJson(report,true));
            Debug.Log("[Level01Combat] " + (report.passed ? "PASS" : "FAIL") + ": " + report.checks.Count + " checks; " + report.failures.Count + " failures.");
            Done = true;
        }

        private IEnumerator Run()
        {
            // Give all gameplay Start methods, including initial equipment and quick slots, one frame.
            yield return null;
            run = CryptLevelController.Instance;
            controller = run.Player.GetComponent<TopDownCharacterController>();
            equipment = run.Player.GetComponent<PlayerEquipment>(); stats = run.Stats;
            book = run.Player.GetComponent<PlayerSpellbook>(); caster = run.Player.GetComponent<PlayerSkillCaster>();
            levels = JsonUtility.FromJson<PlayerProgressionTable>(Resources.Load<TextAsset>("PlayerProgression").text).levels;
            Check(stats.Level == 1 && stats.TotalExperience == 0, "Fresh profile starts at level 1");
            Check(equipment.GetEquipped(EquipmentSlot.MainHand)?.ItemId == "I111", "Fresh profile equips starter sword");
            Check(run.Inventory.CountOf("I127") == 1 && run.Inventory.CountOf("I130") == 1 && run.Inventory.Gold == 150, "Fresh profile has exactly one HP, one mana and 150 gold");
            var bar = FindFirstObjectByType<ConsumableQuickBarUI>();
            Check(bar.GetAssignment(0) == "I127" && bar.GetAssignment(1) == "I130", "Starter quick slots assigned");
            Check(!SkillTestingSettings.NoCooldowns && !SkillTestingSettings.NoResourceCosts, "Resource costs and cooldowns enabled");
            Check(!(bool)typeof(TopDownCharacterController).GetField("bypassSkillWeaponRequirementsForTest", Flags).GetValue(controller), "Weapon and level restrictions enabled");
            run.enabled = false;
            foreach (var guard in run.ResidentGuards) guard.gameObject.SetActive(false);
            controller.EditorInputEnabled = true;
            Set(controller, "hasMapBounds", false);
            var grid = new GameObject("Validation floor", typeof(Grid));
            var floor = new GameObject("Ground", typeof(Tilemap)); floor.transform.SetParent(grid.transform, false);
            var tile = ScriptableObject.CreateInstance<Tile>();
            for (int x=190; x<=210; x++) for (int y=190; y<=210; y++) floor.GetComponent<Tilemap>().SetTile(new Vector3Int(x,y), tile);
            Time.timeScale = 2f;
            foreach (var weapon in Resources.Load<PlayerWeaponVisualDatabase>("PlayerWeaponVisualDatabase").weaponProfiles)
            {
                var item = run.Inventory.Database.Get(weapon.itemId);
                Prepare(item.RequiredLevel, item.ItemId);
                Check(weapon.attackSprites.Length >= (weapon.weaponKind == PlayerWeaponKind.Bow ? 8 : 32) && weapon.attackSprites.All(s=>s != null), item.ItemId + " authored attack frames resolve");
                foreach (var direction in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
                {
                    Place(origin);
                    var target = Target(origin + direction * 1.3f);
                    controller.EditorAimPoint = target.transform.position;
                    Set(controller, "normalAttackComboCount", 0);
                    int mana = stats.CurrentMana;
                    typeof(TopDownCharacterController).GetMethod("BeginAttack", Flags).Invoke(controller, null);
                    yield return new WaitForSeconds(1.2f);
                    Check(target.hitAmounts.Count == 1 && target.hitAmounts[0] > 0, item.ItemId + " " + direction + " hits once with duplicate colliders");
                    if (weapon.weaponKind == PlayerWeaponKind.Bow) Check(stats.CurrentMana == mana, item.ItemId + " normal shot does not require mana");
                    ClearFixtures();
                }
                report.weapons++;
            }
            Prepare(1, "I115");
            var offhandBow = run.Inventory.Database.Get("I115");
            equipment.RestoreEquipment(new[] { null, offhandBow, null, null, null });
            controller.RefreshActiveWeaponProfile();
            int beforeWear = equipment.GetDurability(offhandBow);
            controller.EditorAimPoint = origin + Vector2.right * 2f;
            typeof(TopDownCharacterController).GetMethod("BeginAttack", Flags).Invoke(controller, null);
            yield return new WaitForSeconds(1.2f);
            Check(equipment.GetDurability(offhandBow) == beforeWear - 1, "Offhand-only weapon wears after attacking");
            beforeWear = equipment.GetDurability(offhandBow);
            typeof(TopDownCharacterController).GetMethod("BeginAttack", Flags).Invoke(controller, null);
            yield return null;
            controller.CancelCurrentAction();
            controller.CancelCurrentAction();
            Check(equipment.GetDurability(offhandBow) == beforeWear - 1, "Canceled attack consumes durability exactly once");
            ClearFixtures();
            foreach (var def in SpellCatalog.Spells)
            {
                string id = def.RequiresBow ? "I118" : "I114";
                Prepare(18, id);
                book.Restore(new List<SavedSpellProgress>{new SavedSpellProgress{spellId=def.id,level=1}}, new[]{def.IsWeaponDefault ? null : def.id,null,null,null});
                var target = Target(origin + Vector2.right * (def.RequiresSword ? 1.1f : 2f));
                controller.EditorAimPoint = target.transform.position;
                int mana = stats.CurrentMana; float stamina = stats.CurrentStamina;
                int releases = 0;
                Action<string> listener = released => { if (released == def.id) releases++; };
                caster.Released += listener;
                bool accepted = def.IsWeaponDefault ? caster.TryUseWeaponAction() : SpellCatalog.IsGroundTargeted(def)
                    ? caster.TryCastSkillAt(0, target.transform.position) : caster.TryCastSkill(0);
                Check(accepted, def.id + " accepts real weapon and player level");
                Check(stats.CurrentMana == mana - SpellCatalog.GetManaCost(def) && Mathf.Abs(stats.CurrentStamina - (stamina - SpellCatalog.GetStaminaCost(def))) < .01f, def.id + " charges resources once");
                Check(!(def.IsWeaponDefault ? caster.TryUseWeaponAction() : caster.TryCastSkill(0)), def.id + " duplicate cast rejected");
                if (!def.IsWeaponDefault)
                {
                    book.EquipSpell(1, def.id);
                    Check(caster.GetCooldownRemaining(1) > 0f, def.id + " cooldown follows skill when moved to another slot");
                }
                yield return new WaitForSeconds(2.1f);
                Check(releases == 1, def.id + " releases exactly once");
                if (def.castType != "BarrierHeal" && def.castType != "WindBuff") Check(target.hitAmounts.Count > 0, def.id + " deals real damage");
                caster.Released -= listener;
                ClearFixtures(); report.skills++;
            }
            // Authored enemies have elevated sprites and a small ground collider. Aim at the
            // visible body, rather than only testing receivers centered on their feet.
            ClearFixtures();
            foreach (var enemy in run.Definition.enemies)
            {
                var brain = Instantiate(enemy.prefab, origin + Vector2.right * 5f, Quaternion.identity);
                fixtures.Add(brain.gameObject);
                brain.ConfigureEncounter(enemy.id, 1000, 0, 0, 0, false);
                brain.enabled = false;
                brain.GetComponent<CryptEnemyCombat>().enabled = false;
                brain.GetComponent<Rigidbody2D>().constraints = RigidbodyConstraints2D.FreezeAll;
                var hurtbox = brain.transform.Find("Body hitbox")?.GetComponent<BoxCollider2D>();
                Check(hurtbox != null && hurtbox.isTrigger, enemy.id + " has a body hitbox separate from movement");
                if (hurtbox != null)
                {
                    Physics2D.SyncTransforms();
                    foreach (float height in new[] { -.3f, 0f, .3f })
                    foreach (var heading in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
                    {
                        Vector2 aim = hurtbox.bounds.center;
                        aim.y += height * hurtbox.bounds.size.y;
                        int before = brain.CurrentHealth;
                        PlayerArrowProjectile.Spawn(aim - heading * 4f, heading, 120f, 7, 0f, controller.transform, null, Color.white, 0, 0, 3);
                        yield return new WaitForSeconds(.1f);
                        Check(brain.CurrentHealth == before - 7, enemy.id + " arrow body hit exactly once " + heading + " height " + height);
                        PlayerArrowProjectile.ClearOwned(controller.transform);
                    }
                    int hp = brain.CurrentHealth;
                    var obstacle = Wall((Vector2)hurtbox.bounds.center - Vector2.right * 2f);
                    PlayerArrowProjectile.Spawn((Vector2)hurtbox.bounds.center - Vector2.right * 4f, Vector2.right, 120f, 7, 0f, controller.transform, null, Color.white, 0, 0);
                    yield return new WaitForSeconds(.1f);
                    Check(brain.CurrentHealth == hp, enemy.id + " body hitbox remains blocked by walls");
                }
                ClearFixtures();
            }
            Prepare(1, "I111");
            Check(!controller.CanUseSkillWithCurrentWeapon(SpellCatalog.Get("bow_multishot"), out _), "Sword rejects bow skill");
            Check(!controller.CanUseSkillWithCurrentWeapon(SpellCatalog.Get("sword_whirlwind"), out _), "Starter sword rejects higher-level skill");
            book.Restore(new List<SavedSpellProgress>{new SavedSpellProgress{spellId="fireball",level=1}},new[]{"fireball",null,null,null});
            Set(stats,"currentMana",0);
            Check(!caster.TryCastSkill(0), "Empty mana rejects spell");
            stats.RestoreMana(stats.MaxMana); Set(stats,"currentStamina",0f);
            Check(!caster.TryCastSkill(0), "Empty stamina rejects spell");
            stats.RestoreFullStamina();
            Time.timeScale=0f; Check(!caster.TryCastSkill(0), "Pause rejects cast"); Time.timeScale=2f;
            var receiver = Target(origin+Vector2.right);
            var wall = Wall(origin+Vector2.right*.5f);
            Check(controller.DealAreaSkillDamageAt(origin,2f,20,0f)==0 && receiver.hitAmounts.Count==0, "Area damage blocked by solid wall");
            var arrow = PlayerArrowProjectile.Spawn(origin,Vector2.right,120f,20,0f,controller.transform,null,Color.white,0,0);
            yield return new WaitForSeconds(.1f);
            Check(receiver.hitAmounts.Count==0 && arrow==null, "Fast projectile stops at thin wall");
            DestroyImmediate(wall); Physics2D.SyncTransforms();
            Check(controller.DealAreaSkillDamageAt(origin,2f,20,0f)==1 && receiver.hitAmounts.Count==1, "Area damage deduplicates receiver colliders");
            wall=Wall(origin+Vector2.right*1.5f);
            controller.ExecuteSwordDashStrike(Vector2.right,5f,.4f,10,0f);
            yield return new WaitForSeconds(.6f);
            Check(controller.transform.position.x < origin.x+1.5f, "Sword dash cannot cross solid gate");
            ClearFixtures(); Place(origin);
            Prepare(1,"I115");
            wall=Wall(origin+Vector2.left*1.5f);
            controller.ExecuteBowBackstepShot(Vector2.right,10f,10,0f,Color.white);
            yield return new WaitForSeconds(.6f);
            Check(controller.transform.position.x > origin.x-1.5f, "Bow backstep cannot cross solid gate");
            ClearFixtures();
            Prepare(1,"I111");
            var sword=equipment.GetEquipped(EquipmentSlot.MainHand);
            equipment.RestoreDurabilities(new List<SavedItemDurability>{new SavedItemDurability{itemId=sword.ItemId,current=1,max=sword.Durability}});
            receiver=Target(origin+Vector2.right*1.3f); controller.EditorAimPoint=receiver.transform.position;
            typeof(TopDownCharacterController).GetMethod("BeginAttack",Flags).Invoke(controller,null);
            yield return new WaitForSeconds(1.2f);
            Check(receiver.hitAmounts.Count==1 && equipment.GetEquipped(EquipmentSlot.MainHand)==null,"Last durability resolves attack before breaking weapon");
            ClearFixtures();
            var full=new List<InventoryStack>(); var potion=run.Inventory.Database.Get("I127");
            for(int i=0;i<run.Inventory.Capacity;i++)full.Add(new InventoryStack(potion,potion.MaxStack));
            run.Inventory.RestoreStacks(full);
            Check(run.Inventory.AddGold(150) && !run.Inventory.AddItem("I130"), "Currency works while item bag is full");
            var save=run.Player.GetComponent<PlayerSaveAgent>();
            Check(save.Save(), "Full item bag plus currency saves successfully");
            var gold=run.Inventory.Database.Get(PlayerInventory.GoldItemId);
            run.Inventory.RestoreStacks(new List<InventoryStack>{new InventoryStack(gold,gold.MaxStack)});
            Check(run.Inventory.AddGold(25) && (long)run.Inventory.Gold==(long)gold.MaxStack+25,"Gold overflow creates next stack without losing reward");
            Check(save.Save(), "Multiple currency stacks save successfully");
            run.Inventory.RestoreStacks(new List<InventoryStack>());
            run.Inventory.AddGold(int.MaxValue);
            ((bool[])typeof(CryptLevelController).GetField("seals", Flags).GetValue(run))[2] = true;
            bool opened = run.OpenChest();
            var droppedGold = FindObjectsByType<CryptPickup>(FindObjectsSortMode.None).FirstOrDefault(p =>
                (CryptPickupKind)typeof(CryptPickup).GetField("kind", Flags).GetValue(p) == CryptPickupKind.Gold);
            Check(opened && droppedGold != null && !run.OpenChest(), "Chest gold becomes a pickup when credit fails; chest opens only once");
            run.Inventory.TrySpendGold(20);
            if (droppedGold != null)
            {
                Place(droppedGold.transform.position);
                typeof(CryptPickup).GetMethod("Update", Flags).Invoke(droppedGold, null);
            }
            Check(run.Inventory.Gold == int.MaxValue, "Deferred gold pickup preserves the full reward amount");
            Place(origin);
            run.Inventory.RestoreStacks(new List<InventoryStack>{new InventoryStack(gold,150)});
            Check(!WorldMapProgress.IsCleared("crypt"),"Fresh profile not marked clear before victory");
            string originalSavePath = PlayerSaveAgent.SavePath;
            PlayerSaveAgent.EditorSavePathOverride = originalSavePath + ".missing-directory/save.json";
            try { Check(!save.SaveCryptVictory() && !WorldMapProgress.IsCleared("crypt"), "Failed write never marks world map clear"); }
            finally { PlayerSaveAgent.EditorSavePathOverride = originalSavePath; }
            Check(save.SaveCryptVictory(),"Victory commits character save before map clear");
            var data=JsonUtility.FromJson<PlayerSaveData>(File.ReadAllText(PlayerSaveAgent.SavePath));
            Check(data.version==2 && data.cryptCleared && data.clearedDungeons!=null && data.clearedDungeons.Contains("crypt") && WorldMapProgress.IsCleared("crypt"),"Save v2 persists clear flag and map state with character");
            ClearFixtures();
            var remaining=Target(origin+Vector2.right*3f);
            PlayerArrowProjectile.Spawn(origin,Vector2.right,2f,20,0f,controller.transform,null,Color.white,0,0);
            run.PlayerHealth.TakeDamage(100000,Vector2.zero);
            yield return null;
            Check(!FindObjectsByType<PlayerArrowProjectile>(FindObjectsSortMode.None).Any(),"Player death cancels damaging and decorative projectiles");
            yield return new WaitForSecondsRealtime(.1f);
            Check(remaining.hitAmounts.Count==0,"No projectile damage after player death");
            Destroy(grid); Destroy(tile);
        }
    }
}
#endif
