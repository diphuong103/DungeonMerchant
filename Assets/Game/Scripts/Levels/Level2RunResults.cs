using System.Collections;
using System.Collections.Generic;
using DungeonMerchant.Enemies;
using DungeonMerchant.Player;
using DungeonMerchant.UI;
using UnityEngine;

namespace DungeonMerchant.Levels
{
    /// <summary>
    /// Level 2 run bookkeeping: counts kills, EXP, gold and falls, shows the victory panel when the boss
    /// dies (the player may stay to loot, then leave by the north exit) and tells the minimap where to go.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Level2RunResults : MonoBehaviour
    {
        [SerializeField, Tooltip("Optional: found through the north exit when empty.")] private EnemyBrain boss;
        [SerializeField, Tooltip("Optional: found in the scene when empty.")] private Level2NorthDungeonEntrance exit;
        [SerializeField, Min(0f), Tooltip("Seconds between the boss falling and the victory panel.")]
        private float victoryPanelDelay = 2.5f;
        [SerializeField] private string bossName = "Cự Thần Đầm Lầy";

        [Header("Difficulty by player level (level 1 = scene values)")]
        [SerializeField, Min(0f), Tooltip("Extra boss health per player level above 1 (0.12 = +12% per level, as in the crypt).")]
        private float bossHealthPerLevel = 0.12f;
        [SerializeField, Min(0f), Tooltip("Base damage multiplier for every enemy.")]
        private float enemyDamageMultiplier = 1.5f;
        [SerializeField, Min(0f), Tooltip("Extra enemy damage per player level above 1.")]
        private float damagePerLevel = 0.06f;
        [SerializeField, Tooltip("Show the boss special's warning ring.")]
        private bool showBossSpecialWarning;

        public static Level2RunResults Instance { get; private set; }

        private readonly List<EnemyBrain> tracked = new List<EnemyBrain>();
        private PlayerStats stats;
        private PlayerInventory inventory;
        private PlayerHealth playerHealth;
        private int startGold, experienceEarned, kills, deaths;
        private float startedAt;
        private bool victoryShown;

        // Mô tả: Lưu instance để các script khác (checkpoint, HUD) lấy thống kê lượt chơi.
        private void Awake() { Instance = this; }

        // Mô tả: Đầu màn 2: tìm boss (qua cổng Bắc hoặc quái có IsBoss), người chơi; áp độ khó theo cấp;
        //   ghi nhận vàng và thời gian lúc bắt đầu; đăng ký sự kiện nhận EXP, người chơi chết và từng quái chết để đếm.
        private void Start()
        {
            if (exit == null) exit = FindFirstObjectByType<Level2NorthDungeonEntrance>();
            if (boss == null && exit != null) boss = exit.GuardedBoss;
            if (boss == null)
                foreach (var enemy in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    if (enemy.IsBoss) { boss = enemy; break; }

            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                stats = player.GetComponent<PlayerStats>();
                inventory = player.GetComponent<PlayerInventory>();
                playerHealth = player.GetComponent<PlayerHealth>();
            }
            ApplyDifficulty();
            startGold = inventory != null ? inventory.Gold : 0;
            startedAt = Time.time;
            if (stats != null) stats.ExperienceGained += CountExperience;
            if (playerHealth != null) playerHealth.Died += CountDeath;
            foreach (var enemy in FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (enemy.IsDead) continue;
                enemy.Died += EnemyDied; tracked.Add(enemy);
            }
        }

        // Mô tả: Tăng độ khó theo cấp người chơi: sát thương mọi quái x1.5 x (1 + 6% mỗi cấp trên 1), máu boss +12% mỗi cấp.
        //   Bỏ qua quái do controller khác quản lý (ManagedCombat).
        private void ApplyDifficulty()
        {
            int extraLevels = Mathf.Max(0, (stats != null ? stats.Level : 1) - 1);
            float damage = enemyDamageMultiplier * (1f + damagePerLevel * extraLevels);
            foreach (var enemy in FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (enemy.ManagedCombat) continue;
                enemy.ApplyEncounterScaling(enemy == boss ? 1f + bossHealthPerLevel * extraLevels : 1f, damage);
                enemy.ShowSpecialWarning = showBossSpecialWarning;
            }
        }

        // Mô tả: Hủy mọi đăng ký sự kiện và xóa instance khi rời scene.
        private void OnDestroy()
        {
            if (stats != null) stats.ExperienceGained -= CountExperience;
            if (playerHealth != null) playerHealth.Died -= CountDeath;
            foreach (var enemy in tracked) if (enemy != null) enemy.Died -= EnemyDied;
            if (Instance == this) Instance = null;
        }

        // Mô tả: Cộng dồn EXP nhận được trong lượt chơi (dừng đếm sau khi đã thắng).
        private void CountExperience(int amount) { if (!victoryShown) experienceEarned += Mathf.Max(0, amount); }
        // Mô tả: Đếm số lần người chơi gục ngã.
        private void CountDeath() => deaths++;

        // Mô tả: Một quái chết: tăng số quái đã hạ; nếu là boss thì bắt đầu hiện bảng chiến thắng.
        private void EnemyDied(EnemyBrain enemy)
        {
            if (!victoryShown) kills++;
            if (enemy == boss && !victoryShown) StartCoroutine(ShowVictory());
        }

        // [TÌM] thắng màn 2 | bảng chiến thắng
        // [TIM] thang man 2 | bang chien thang
        // Mô tả: Chờ 2.5 giây rồi hiện bảng CHIẾN THẮNG màn 2 kèm thống kê, nhắc người chơi đi qua cổng Bắc.
        private IEnumerator ShowVictory()
        {
            victoryShown = true;
            yield return new WaitForSecondsRealtime(victoryPanelDelay);
            var overlay = DungeonOverlayUI.Instance;
            if (overlay == null) yield break;
            overlay.ShowVictory("Đã hạ " + bossName + "! Cổng Bắc đã mở.",
                RunSummary() + "\n\n<size=80%>Chọn \"Quay lại map\" rồi đi qua cổng Bắc khi sẵn sàng.</size>", true);
        }

        // Mô tả: Tạo chuỗi thống kê lượt chơi: số quái hạ, EXP, vàng nhận được (so với lúc bắt đầu), số lần gục, thời gian phút:giây.
        /// <summary>Run summary for the victory and game-over panels.</summary>
        public string RunSummary()
        {
            int gold = inventory != null ? Mathf.Max(0, inventory.Gold - startGold) : 0;
            int seconds = Mathf.FloorToInt(Time.time - startedAt);
            return "Kẻ địch hạ gục: " + kills
                + "\nEXP nhận được: +" + experienceEarned
                + "\nVàng nhận được: +" + gold
                + "\nSố lần gục ngã: " + deaths
                + "\nThời gian: " + seconds / 60 + ":" + (seconds % 60).ToString("00");
        }

        // Mô tả: Trả về vị trí mục tiêu hiện tại cho mũi tên chỉ đường / minimap: boss khi còn sống, sau đó là cổng thoát (isExit = true).
        /// <summary>Minimap target: the boss while it lives, then the north exit.</summary>
        public bool TryGetObjective(out Vector2 point, out bool isExit)
        {
            point = default; isExit = false;
            if (boss != null && !boss.IsDead) { point = boss.transform.position; return true; }
            if (exit == null) return false;
            point = exit.transform.position; isExit = true; return true;
        }
    }
}
