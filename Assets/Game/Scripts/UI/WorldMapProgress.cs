using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Cainos.PixelArtTopDown_Basic
{
    // [TÌM] bản đồ thế giới | chọn hầm ngục | mở khóa màn
    // [TIM] ban do the gioi | chon ham nguc | mo khoa man
    // [BC-SCENE][BC-SAVE] Tiến trình bản đồ thế giới: hầm ngục nào đã mở khóa / đã phá; vào hầm ngục = lưu save rồi SceneLoader.Load(scene).
    /// <summary>
    /// World-map progression (cleared / unlocked dungeons). The data lives in the player
    /// save file (PlayerSaveData v2) so a profile reset or a restored backup always keeps
    /// the map consistent with the character. PlayerSaveAgent restores and captures it;
    /// <see cref="Changed"/> asks the agent to persist immediately.
    /// Navigation hints (current dungeon, return scene) stay in PlayerPrefs because they
    /// only describe the scene transition in progress.
    /// </summary>
    public static class WorldMapProgress
    {
        internal const string LegacyClearedKeyPrefix = "WorldMap.Cleared.";
        internal const string LegacyUnlockedKeyPrefix = "WorldMap.Unlocked.";
        private const string CurrentDungeonKey = "WorldMap.CurrentDungeon";
        private const string ReturnSceneKey = "WorldMap.ReturnScene";
        internal static readonly string[] KnownDungeonIds = { "crypt", "spider", "demon", "moon", "eye" };

        private static readonly HashSet<string> cleared = new HashSet<string>(StringComparer.Ordinal);
        private static readonly HashSet<string> unlocked = new HashSet<string>(StringComparer.Ordinal);
        private static bool loaded;

        /// <summary>Raised after a dungeon is cleared or unlocked.</summary>
        public static event Action Changed;

        // Mô tả: Reset dữ liệu tĩnh khi vào Play: xóa danh sách hầm đã phá/đã mở, đánh dấu chưa nạp, bỏ mọi listener.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            cleared.Clear();
            unlocked.Clear();
            loaded = false;
            Changed = null;
        }

        // Mô tả: Hầm ngục có id này đã được hoàn thành (đánh boss) chưa.
        public static bool IsCleared(string dungeonId)
        {
            if (string.IsNullOrWhiteSpace(dungeonId)) return false;
            EnsureLoaded();
            return cleared.Contains(dungeonId);
        }

        // Mô tả: Hầm ngục có id này đã được mở khóa chưa.
        public static bool IsUnlocked(string dungeonId)
        {
            if (string.IsNullOrWhiteSpace(dungeonId)) return false;
            EnsureLoaded();
            return unlocked.Contains(dungeonId);
        }

        // Mô tả: Mở khóa một hầm ngục; nếu mới mở thì báo sự kiện Changed để UI bản đồ cập nhật.
        public static void Unlock(string dungeonId)
        {
            if (string.IsNullOrWhiteSpace(dungeonId)) return;
            EnsureLoaded();
            if (unlocked.Add(dungeonId)) Changed?.Invoke();
        }

        // Mô tả: Đánh dấu hầm ngục đã hoàn thành (đồng thời mở khóa); báo Changed nếu có thay đổi.
        /// <summary>Persist a clear and unlock the dungeon on the map.</summary>
        public static void MarkDungeonCleared(string dungeonId)
        {
            if (string.IsNullOrWhiteSpace(dungeonId)) return;
            EnsureLoaded();
            bool changed = cleared.Add(dungeonId);
            changed |= unlocked.Add(dungeonId);
            if (changed) Changed?.Invoke();
        }

        // Mô tả: Đánh dấu hoàn thành hầm ngục đang vào (id lưu trong PlayerPrefs).
        /// <summary>
        /// Convenience hook for a dungeon victory screen. The selected ID is saved
        /// immediately before loading its configured scene.
        /// </summary>
        public static void MarkCurrentDungeonCleared()
        {
            MarkDungeonCleared(GetCurrentDungeonId());
        }

        // Mô tả: Đọc id hầm ngục người chơi đang vào từ PlayerPrefs.
        public static string GetCurrentDungeonId()
        {
            return PlayerPrefs.GetString(CurrentDungeonKey, string.Empty);
        }

        // Mô tả: Ghi id hầm ngục sắp vào vào PlayerPrefs.
        public static void SetCurrentDungeonId(string dungeonId)
        {
            PlayerPrefs.SetString(CurrentDungeonKey, dungeonId ?? string.Empty);
            PlayerPrefs.Save();
        }

        // Mô tả: Ghi tên scene xuất phát (làng/sảnh) để biết đường quay về sau khi rời hầm ngục.
        public static void SetReturnScene(string sceneName)
        {
            PlayerPrefs.SetString(ReturnSceneKey, sceneName ?? string.Empty);
            PlayerPrefs.Save();
        }

        // Mô tả: Quay về làng: hỏi CryptLevelController có cho rời đi không, lưu game trước khi chuyển,
        //   rồi nạp scene xuất phát. Báo lỗi nếu chưa có scene hoặc scene không nằm trong Build Settings.
        /// <summary>Wire this to the exit/return button in a dungeon scene.</summary>
        public static bool ReturnToVillage()
        {
            var run = DungeonMerchant.Levels.CryptLevelController.Instance;
            if (run != null && !run.PrepareDeparture()) return false;
            string sceneName = PlayerPrefs.GetString(ReturnSceneKey, string.Empty);
            if (!string.IsNullOrWhiteSpace(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName))
            {
                if (!PlayerSaveAgent.SaveBeforeTransition()) return false;
                DungeonMerchant.Core.SceneLoader.Load(sceneName);
                return true;
            }

            Debug.LogError("Không thể quay lại làng: scene xuất phát chưa được lưu hoặc chưa có trong Build Settings.");
            return false;
        }

        // Mô tả: Xóa toàn bộ tiến độ bản đồ (dùng khi bắt đầu game mới): danh sách hầm, scene quay về và khóa PlayerPrefs kiểu cũ.
        /// <summary>Wipes map progression for a new profile (memory, navigation hints and legacy keys).</summary>
        public static void ResetProgress()
        {
            cleared.Clear();
            unlocked.Clear();
            loaded = true;
            PlayerPrefs.DeleteKey(CurrentDungeonKey);
            PlayerPrefs.DeleteKey(ReturnSceneKey);
            DeleteLegacyKeys();
            PlayerPrefs.Save();
        }

        // ---- Save integration (PlayerSaveAgent) ----

        // Mô tả: Nạp lại tiến độ từ file save; nếu save cũ không có 2 danh sách này thì đọc từ khóa PlayerPrefs kiểu cũ.
        /// <summary>
        /// Replaces the in-memory state with the saved lists. Null lists mean a v1 save
        /// (or a brand-new profile), whose map state still lives in legacy PlayerPrefs keys.
        /// </summary>
        internal static void Restore(List<string> savedCleared, List<string> savedUnlocked)
        {
            cleared.Clear();
            unlocked.Clear();
            loaded = true;
            if (savedCleared == null && savedUnlocked == null)
            {
                ReadLegacyKeys();
                return;
            }
            AddAll(cleared, savedCleared);
            AddAll(unlocked, savedUnlocked);
        }

        // Mô tả: Trả danh sách hầm đã hoàn thành (đã sắp xếp) để ghi vào file save.
        internal static List<string> CaptureCleared()
        {
            EnsureLoaded();
            return Sorted(cleared);
        }

        // Mô tả: Trả danh sách hầm đã mở khóa (đã sắp xếp) để ghi vào file save.
        internal static List<string> CaptureUnlocked()
        {
            EnsureLoaded();
            return Sorted(unlocked);
        }

        // Mô tả: Xóa các khóa PlayerPrefs kiểu cũ (WorldMap.Cleared.* / WorldMap.Unlocked.*).
        internal static void DeleteLegacyKeys()
        {
            foreach (string id in KnownDungeonIds)
            {
                PlayerPrefs.DeleteKey(LegacyClearedKeyPrefix + id);
                PlayerPrefs.DeleteKey(LegacyUnlockedKeyPrefix + id);
            }
        }

        // Mô tả: Nạp tiến độ lười (chỉ một lần): đọc file save chính, lỗi thì thử file .bak,
        //   không có cả hai thì đọc khóa PlayerPrefs kiểu cũ.
        /// <summary>
        /// Map queries can run before the player (and its save agent) exists, e.g. from a
        /// map screen's Awake. Read the lists straight from the save file in that case.
        /// </summary>
        private static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            foreach (string path in new[] { PlayerSaveAgent.SavePath, PlayerSaveAgent.SavePath + ".bak" })
            {
                try
                {
                    if (!File.Exists(path)) continue;
                    PlayerSaveData data = JsonUtility.FromJson<PlayerSaveData>(File.ReadAllText(path));
                    if (data == null) continue;
                    Restore(data.clearedDungeons, data.unlockedDungeons);
                    return;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("World map could not read " + path + ": " + ex.Message);
                }
            }
            ReadLegacyKeys();
        }

        // Mô tả: Đọc tiến độ từ các khóa PlayerPrefs kiểu cũ cho từng id hầm đã biết.
        private static void ReadLegacyKeys()
        {
            foreach (string id in KnownDungeonIds)
            {
                if (PlayerPrefs.GetInt(LegacyClearedKeyPrefix + id, 0) == 1) cleared.Add(id);
                if (PlayerPrefs.GetInt(LegacyUnlockedKeyPrefix + id, 0) == 1) unlocked.Add(id);
            }
        }

        // Mô tả: Thêm các id hợp lệ (không rỗng) từ danh sách vào tập hợp.
        private static void AddAll(HashSet<string> target, List<string> source)
        {
            if (source == null) return;
            foreach (string id in source)
                if (!string.IsNullOrWhiteSpace(id)) target.Add(id);
        }

        // Mô tả: Chuyển tập hợp thành danh sách sắp xếp theo thứ tự chữ (để file save ổn định).
        private static List<string> Sorted(HashSet<string> source)
        {
            var list = new List<string>(source);
            list.Sort(StringComparer.Ordinal);
            return list;
        }
    }
}
