#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.Enemies;
using DungeonMerchant.Player;
using DungeonMerchant.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonMerchant.Levels
{
    // Development player only, opt-in, with a separate company/product profile.
    // This verifies process/scene persistence; the clear flag is seeded, not earned in combat.
    public sealed class Level01StandaloneSmoke : MonoBehaviour
    {
        [Serializable] private sealed class Report
        {
            public string method = "Standalone persistence smoke; victory is seeded, no combat balance claim.";
            public string phase, persistentDataPath;
            public bool passed;
            public List<string> checks = new List<string>();
            public List<string> failures = new List<string>();
        }
        private readonly Report report = new Report();
        private string output;
        private float deadline;
        private bool finished;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
#if !UNITY_EDITOR && DEVELOPMENT_BUILD
            string[] args = Environment.GetCommandLineArgs();
            int flag = Array.IndexOf(args, "--level01-smoke");
            int path = Array.IndexOf(args, "--level01-report");
            if (flag < 0 || path < 0 || flag + 1 >= args.Length || path + 1 >= args.Length) return;
            if (!Application.companyName.StartsWith("DungeonMerchantQA", StringComparison.Ordinal)) return;
            var runner = new GameObject("Standalone persistence smoke").AddComponent<Level01StandaloneSmoke>();
            runner.report.phase = args[flag + 1];
            runner.output = args[path + 1];
#endif
        }
        private void Check(bool valid, string message)
        {
            report.checks.Add((valid ? "PASS " : "FAIL ") + message);
            if (!valid) report.failures.Add(message);
        }
        private IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            Application.runInBackground = true;
            deadline = Time.realtimeSinceStartup + 90f;
            report.persistentDataPath = Application.persistentDataPath;
            Application.logMessageReceived += OnLog;
            IEnumerator flow = Run();
            while (true)
            {
                object current;
                try { if (!flow.MoveNext()) break; current = flow.Current; }
                catch (Exception ex) { report.failures.Add(ex.ToString()); break; }
                yield return current;
            }
            Finish();
        }
        private void Update()
        {
            if (!finished && deadline > 0 && Time.realtimeSinceStartup > deadline)
            { report.failures.Add("Timed out waiting for scene initialization."); Finish(); }
        }
        private void OnLog(string condition, string trace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                report.failures.Add(condition);
            if (type == LogType.Warning && condition.IndexOf("missing", StringComparison.OrdinalIgnoreCase) >= 0)
                report.failures.Add(condition);
        }
        private IEnumerator Run()
        {
            var intro = FindFirstObjectByType<IntroScreen>();
            Check(intro != null, "Game opens on the title screen");
            if (intro != null)
            {
                while (!intro.Ready) yield return null;
                yield return Shot("intro");
                intro.Continue();
                while (SceneManager.GetActiveScene().name == "Intro") yield return null;
            }
            yield return null;
            yield return null;
            var agent = FindFirstObjectByType<PlayerSaveAgent>();
            while (agent == null) { yield return null; agent = FindFirstObjectByType<PlayerSaveAgent>(); }
            var inventory = agent.GetComponent<PlayerInventory>();
            var equipment = agent.GetComponent<PlayerEquipment>();
            var stats = agent.GetComponent<PlayerStats>();
            Check(SceneManager.GetActiveScene().name == "Gameplay", "Boot into Hub");
            Check(!SkillTestingSettings.NoCooldowns && !SkillTestingSettings.NoResourceCosts, "Player build enforces cooldown and resource costs");
            if (report.phase == "reopen")
            {
                VerifyRestored(agent);
                yield break;
            }
            if (report.phase == "level2")
            {
                yield return Level2Flow();
                yield break;
            }
            Check(stats.Level == 1 && stats.TotalExperience == 0, "New character starts at level 1");
            Check(inventory.Gold == 150 && inventory.CountOf("I127") == 1 && inventory.CountOf("I130") == 1, "Starter gold and one potion of each kind");
            Check(equipment.GetEquipped(EquipmentSlot.MainHand)?.ItemId == "I111", "Starter sword equipped");
            Check(agent.QuickSlots[0] == "I127" && agent.QuickSlots[1] == "I130", "Starter quick slots assigned");
            var bow = inventory.Database.Get("I115");
            Check(inventory.TrySpendGold(bow.BuyPrice) && inventory.AddItem(bow, 1) && equipment.TryEquipToSlot(bow.ItemId, EquipmentSlot.OffHand), "Buy and equip starter bow using inventory transaction");
            var book = agent.GetComponent<PlayerSpellbook>();
            string moved = book.GetEquippedSpellId(0);
            Check(book.EquipSpell(1, moved), "Change skill assignment");
            WorldMapProgress.SetReturnScene("Gameplay");
            WorldMapProgress.SetCurrentDungeonId("crypt");
            Check(agent.Save(), "Save before entering Crypt");
            SceneManager.LoadScene("Level01_Crypt");
            yield return null;
            yield return null;
            var run = CryptLevelController.Instance;
            while (run == null || run.Player == null) { yield return null; run = CryptLevelController.Instance; }
            yield return Shot("level1");
            agent = run.Player.GetComponent<PlayerSaveAgent>();
            Check(run.CurrentZone <= 1 && !run.Seals.Any(s => s), "Crypt begins at entry/zone 1 without seals");
            run.PlayerHealth.TakeDamage(20, Vector2.zero);
            Check(run.Player.GetComponent<PlayerConsumableUse>().UseItem("I127"), "Use a real HP potion after damage");
            equipment = run.Player.GetComponent<PlayerEquipment>();
            equipment.ConsumeWeaponDurability(run.Inventory.Database.Get("I111"));
            run.Stats.AddExperience(3);
            Check(agent.SaveCryptVictory(), "Persist seeded clear flag");
            Check(WorldMapProgress.ReturnToVillage(), "Return through scene/save transition");
            yield return null;
            yield return null;
            agent = FindFirstObjectByType<PlayerSaveAgent>();
            while (agent == null) { yield return null; agent = FindFirstObjectByType<PlayerSaveAgent>(); }
            VerifyRestored(agent);
        }
        private IEnumerator Shot(string name)
        {
            yield return new WaitForSecondsRealtime(1f);
            ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output)), report.phase + "-" + name + ".png"));
            yield return new WaitForSecondsRealtime(0.5f);
        }
        // Runs after "reopen": Level 1 is already cleared, so the map must offer Level 2.
        private IEnumerator Level2Flow()
        {
            yield return Shot("hub");
            var map = FindFirstObjectByType<WorldMapScreen>(FindObjectsInactive.Include);
            map.Open();
            yield return Shot("map");
            var node = FindObjectsByType<WorldMapNode>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(n => n.NodeID == "spider");
            Check(node.IsUnlocked, "Level 2 unlocked on the map after Level 1");
            map.SelectNode(node);
            map.SendMessage("StartSelectedDungeon");
            while (SceneManager.GetActiveScene().name != "level2_v2") yield return null;
            yield return Shot("level2");
            Check(FindFirstObjectByType<Level2V2CombatHUD>() != null && DungeonOverlayUI.Instance != null, "Level 2 HUD and menus present");
            var boss = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).First(e => e.IsBoss);
            boss.TakeDamage(100000, Vector2.zero);
            yield return new WaitForSecondsRealtime(0.5f);
            FindFirstObjectByType<Level2NorthDungeonEntrance>().SendMessage("LeaveLevel");
            while (SceneManager.GetActiveScene().name != "Gameplay") yield return null;
            yield return null;
            Check(WorldMapProgress.IsCleared("spider"), "Level 2 clear persisted");
        }
        private void VerifyRestored(PlayerSaveAgent agent)
        {
            var inventory = agent.GetComponent<PlayerInventory>();
            var equipment = agent.GetComponent<PlayerEquipment>();
            var stats = agent.GetComponent<PlayerStats>();
            Check(SceneManager.GetActiveScene().name == "Gameplay", "Returned/reopened at Hub");
            Check(inventory.Gold == 150 - inventory.Database.Get("I115").BuyPrice, "Gold purchase persisted exactly once");
            Check(inventory.CountOf("I127") == 0 && inventory.CountOf("I130") == 1, "Consumed potion remains consumed");
            Check(equipment.GetEquipped(EquipmentSlot.MainHand)?.ItemId == "I111" && equipment.GetEquipped(EquipmentSlot.OffHand)?.ItemId == "I115", "Both weapons persisted");
            var sword = inventory.Database.Get("I111");
            Check(equipment.GetDurability(sword) == sword.Durability - 1, "Weapon wear persisted");
            Check(stats.TotalExperience == 3, "Experience persisted");
            Check(agent.QuickSlots[0] == "I127" && agent.QuickSlots[1] == "I130", "Quick slots persisted");
            Check(agent.GetComponent<PlayerSpellbook>().GetEquippedSpellId(1) == "fireball", "Changed skill slot persisted");
            Check(WorldMapProgress.IsCleared("crypt"), "World map clear persisted");
            Check(agent.Save() && JsonUtility.FromJson<PlayerSaveData>(File.ReadAllText(PlayerSaveAgent.SavePath)).cryptCleared, "Save v1 contains durable clear flag");
        }
        private void Finish()
        {
            if (finished) return;
            finished = true;
            Application.logMessageReceived -= OnLog;
            report.passed = report.failures.Count == 0;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            File.WriteAllText(output, JsonUtility.ToJson(report, true));
            Application.Quit(report.passed ? 0 : 1);
        }
    }
}
#endif
