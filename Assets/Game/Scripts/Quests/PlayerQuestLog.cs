using System;
using System.Collections.Generic;
using System.Text;
using DungeonMerchant.Player;
using UnityEngine;

[Serializable]
public sealed class QuestObjectiveDefinition
{
    public string description;
    public string eventKey;
    public int targetCount = 1;
    public string collectItemId;
    public bool consumeOnClaim;

    public int EffectiveTarget => Mathf.Max(1, targetCount);
    public bool IsCollectObjective => !string.IsNullOrEmpty(collectItemId);
    public bool IsLevelObjective => !string.IsNullOrEmpty(eventKey) && eventKey.StartsWith("level:", StringComparison.OrdinalIgnoreCase);

    public int RequiredLevelValue
    {
        get
        {
            if (!IsLevelObjective) return 0;
            return int.TryParse(eventKey.Substring(6), out int lv) ? Mathf.Max(1, lv) : 1;
        }
    }
}

[Serializable]
public sealed class QuestRewardItem
{
    public string itemId;
    public int quantity = 1;
}

[Serializable]
public sealed class QuestDefinition
{
    public string id;
    public string category;
    public string title;
    public string giverHint;
    public string description;
    // Legacy single-objective fields kept for backward compatibility
    public string objective;
    public string eventKey;
    public string prerequisiteQuestId;
    public int requiredLevel = 1;
    public bool repeatable;
    public QuestObjectiveDefinition[] objectives;
    public int experienceReward;
    public int goldReward;
    public QuestRewardItem[] itemRewards;

    public QuestObjectiveDefinition[] GetObjectives()
    {
        if (objectives != null && objectives.Length > 0)
            return objectives;

        if (!string.IsNullOrWhiteSpace(objective) && !string.IsNullOrWhiteSpace(eventKey))
        {
            objectives = new[]
            {
                new QuestObjectiveDefinition
                {
                    description = objective,
                    eventKey = eventKey,
                    targetCount = 1
                }
            };
            return objectives;
        }

        return Array.Empty<QuestObjectiveDefinition>();
    }
}

[Serializable]
public sealed class QuestDefinitionTable
{
    public QuestDefinition[] quests;
}

[Serializable]
public sealed class SavedQuest
{
    public string id;
    // 0 = available (only stored when repeatable completedCount > 0), 1 = accepted, 2 = ready to claim, 3 = claimed.
    public int state;
    public int[] objectiveProgress;
    public int completedCount;
}

[DisallowMultipleComponent]
public sealed class PlayerQuestLog : MonoBehaviour
{
    private readonly Dictionary<string, int> states = new Dictionary<string, int>();
    private readonly Dictionary<string, int[]> progressMap = new Dictionary<string, int[]>();
    private readonly Dictionary<string, int> completedCounts = new Dictionary<string, int>();
    private QuestDefinition[] definitions = Array.Empty<QuestDefinition>();
    private string trackedQuestId;

    private PlayerInventory cachedInventory;
    private PlayerStats cachedStats;
    private bool subscribedLive;

    public event Action Changed;
    public IReadOnlyList<QuestDefinition> Definitions => definitions;
    public bool IsReady { get; private set; }
    public string TrackedQuestId => trackedQuestId;

    private void Awake()
    {
        try
        {
            TextAsset asset = Resources.Load<TextAsset>("QuestDefinitions");
            QuestDefinitionTable table = asset != null ? JsonUtility.FromJson<QuestDefinitionTable>(asset.text) : null;
            if (table?.quests == null) throw new InvalidOperationException("QuestDefinitions is missing or invalid.");
            var ids = new HashSet<string>();
            foreach (QuestDefinition q in table.quests)
            {
                if (q == null || string.IsNullOrWhiteSpace(q.id) || !ids.Add(q.id) ||
                    (q.category != "Main" && q.category != "Side" && q.category != "Bounty") ||
                    string.IsNullOrWhiteSpace(q.title) ||
                    q.GetObjectives().Length == 0 ||
                    q.experienceReward < 0 || q.goldReward < 0)
                {
                    throw new InvalidOperationException("QuestDefinitions contains an invalid or duplicate quest: " + (q != null ? q.id : "null"));
                }
            }
            definitions = table.quests;
            IsReady = true;
        }
        catch (Exception ex)
        {
            Debug.LogError("Cannot initialize quests: " + ex.Message, this);
        }
    }

    private void Start()
    {
        BindLiveSources();
        SyncLiveObjectives(false);
        NotifyEvent("scene:" + gameObject.scene.name);
    }

    private void OnDestroy()
    {
        if (cachedInventory != null) cachedInventory.Changed -= OnLiveSourceChanged;
        if (cachedStats != null) cachedStats.Changed -= OnLiveSourceChanged;
    }

    private void BindLiveSources()
    {
        if (subscribedLive) return;
        cachedInventory = GetComponent<PlayerInventory>();
        cachedStats = GetComponent<PlayerStats>();
        if (cachedInventory != null) cachedInventory.Changed += OnLiveSourceChanged;
        if (cachedStats != null) cachedStats.Changed += OnLiveSourceChanged;
        subscribedLive = true;
    }

    private void OnLiveSourceChanged()
    {
        if (SyncLiveObjectives(true))
            Changed?.Invoke();
    }

    public int GetState(string id) => id != null && states.TryGetValue(id, out int state) ? state : 0;

    public int GetCompletedCount(string id) => id != null && completedCounts.TryGetValue(id, out int count) ? count : 0;

    public bool HasCompletedAtLeastOnce(string id) => GetState(id) == 3 || GetCompletedCount(id) > 0;

    public QuestDefinition Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < definitions.Length; i++)
            if (definitions[i].id == id) return definitions[i];
        return null;
    }

    public bool IsUnlocked(QuestDefinition quest, out string lockReason)
    {
        lockReason = string.Empty;
        if (quest == null)
        {
            lockReason = "Nhiệm vụ không tồn tại.";
            return false;
        }

        if (!string.IsNullOrEmpty(quest.prerequisiteQuestId) && !HasCompletedAtLeastOnce(quest.prerequisiteQuestId))
        {
            QuestDefinition pre = Find(quest.prerequisiteQuestId);
            string preTitle = pre != null ? pre.title : quest.prerequisiteQuestId;
            lockReason = $"Cần hoàn thành trước: {preTitle}.";
            return false;
        }

        PlayerStats stats = cachedStats != null ? cachedStats : GetComponent<PlayerStats>();
        int playerLevel = stats != null ? stats.Level : 1;
        if (quest.requiredLevel > 1 && playerLevel < quest.requiredLevel)
        {
            lockReason = $"Yêu cầu nhân vật đạt Cấp {quest.requiredLevel} (hiện tại: Cấp {playerLevel}).";
            return false;
        }

        return true;
    }

    public int GetObjectiveProgress(string questId, int objectiveIndex)
    {
        QuestDefinition q = Find(questId);
        if (q == null) return 0;
        QuestObjectiveDefinition[] objs = q.GetObjectives();
        if (objectiveIndex < 0 || objectiveIndex >= objs.Length) return 0;

        QuestObjectiveDefinition obj = objs[objectiveIndex];
        int state = GetState(questId);
        if (state == 3) return obj.EffectiveTarget;

        if (obj.eventKey != null && obj.eventKey.StartsWith("discover:", StringComparison.Ordinal))
        {
            var discovery = GetComponent<FourSeasonsWorld.SeasonalDiscoveryProgress>();
            return discovery != null && discovery.Contains(obj.eventKey.Substring(9)) ? obj.EffectiveTarget : 0;
        }
        if (obj.eventKey == "dungeon:clear:crypt" && Cainos.PixelArtTopDown_Basic.WorldMapProgress.IsCleared("crypt"))
            return obj.EffectiveTarget;

        if (obj.IsCollectObjective)
        {
            PlayerInventory inv = cachedInventory != null ? cachedInventory : GetComponent<PlayerInventory>();
            int owned = inv != null ? inv.CountOf(obj.collectItemId) : 0;
            return Mathf.Clamp(owned, 0, obj.EffectiveTarget);
        }

        if (obj.IsLevelObjective)
        {
            PlayerStats stats = cachedStats != null ? cachedStats : GetComponent<PlayerStats>();
            int lv = stats != null ? stats.Level : 1;
            return lv >= obj.RequiredLevelValue ? obj.EffectiveTarget : 0;
        }

        if (state == 2) return obj.EffectiveTarget;
        if (progressMap.TryGetValue(questId, out int[] arr) && arr != null && objectiveIndex < arr.Length)
            return Mathf.Clamp(arr[objectiveIndex], 0, obj.EffectiveTarget);
        return 0;
    }

    public bool AreAllObjectivesComplete(string questId)
    {
        QuestDefinition q = Find(questId);
        if (q == null) return false;
        QuestObjectiveDefinition[] objs = q.GetObjectives();
        for (int i = 0; i < objs.Length; i++)
        {
            if (GetObjectiveProgress(questId, i) < objs[i].EffectiveTarget)
                return false;
        }
        return objs.Length > 0;
    }

    public bool Accept(string id)
    {
        QuestDefinition quest = Find(id);
        if (!IsReady || quest == null || GetState(id) != 0) return false;
        if (!IsUnlocked(quest, out _)) return false;

        QuestObjectiveDefinition[] objs = quest.GetObjectives();
        states[id] = 1;
        progressMap[id] = new int[objs.Length];

        SyncLiveObjectives(false);

        if (string.IsNullOrEmpty(trackedQuestId) || (GetState(trackedQuestId) != 1 && GetState(trackedQuestId) != 2))
            trackedQuestId = id;

        Changed?.Invoke();
        return true;
    }

    public void NotifyEvent(string eventKey) => NotifyEvent(eventKey, 1);

    public void NotifyEvent(string eventKey, int amount)
    {
        if (!IsReady || string.IsNullOrEmpty(eventKey) || amount <= 0) return;
        bool changed = false;

        for (int qIdx = 0; qIdx < definitions.Length; qIdx++)
        {
            QuestDefinition q = definitions[qIdx];
            if (GetState(q.id) != 1) continue;

            QuestObjectiveDefinition[] objs = q.GetObjectives();
            int[] arr = EnsureProgressArray(q.id, objs.Length);
            bool questUpdated = false;

            for (int i = 0; i < objs.Length; i++)
            {
                QuestObjectiveDefinition obj = objs[i];
                if (obj.IsCollectObjective || obj.IsLevelObjective) continue;
                if (!string.Equals(obj.eventKey, eventKey, StringComparison.OrdinalIgnoreCase)) continue;

                int target = obj.EffectiveTarget;
                if (arr[i] < target)
                {
                    arr[i] = Mathf.Min(target, arr[i] + amount);
                    questUpdated = true;
                }
            }

            if (questUpdated)
            {
                changed = true;
                if (AreAllObjectivesComplete(q.id))
                    states[q.id] = 2;
            }
        }

        if (changed) Changed?.Invoke();
    }

    public bool Claim(string id) => TryClaim(id, out _);

    public bool TryClaim(string id, out string message)
    {
        message = string.Empty;
        QuestDefinition quest = Find(id);
        PlayerStats stats = cachedStats != null ? cachedStats : GetComponent<PlayerStats>();
        PlayerInventory inv = cachedInventory != null ? cachedInventory : GetComponent<PlayerInventory>();

        if (!IsReady || quest == null || stats == null)
        {
            message = "Không thể nhận thưởng nhiệm vụ lúc này.";
            return false;
        }

        SyncLiveObjectives(false);

        if (GetState(id) != 2)
        {
            message = "Chưa hoàn thành đủ mục tiêu để nhận thưởng.";
            return false;
        }

        QuestObjectiveDefinition[] objs = quest.GetObjectives();

        // 1. Validate collect/consume items before modifying anything
        for (int i = 0; i < objs.Length; i++)
        {
            QuestObjectiveDefinition obj = objs[i];
            if (!obj.IsCollectObjective || !obj.consumeOnClaim) continue;
            if (inv == null || inv.CountOf(obj.collectItemId) < obj.EffectiveTarget)
            {
                ItemData itemData = inv != null && inv.Database != null ? inv.Database.Get(obj.collectItemId) : null;
                string itemName = itemData != null ? itemData.ItemName : obj.collectItemId;
                message = $"Thiếu vật phẩm giao nộp: {itemName} (cần {obj.EffectiveTarget}).";
                return false;
            }
        }

        // 2. Validate inventory space for item rewards
        if (quest.itemRewards != null && quest.itemRewards.Length > 0 && inv != null && inv.Database != null)
        {
            int extraSlotsNeeded = EstimateExtraSlotsNeeded(inv, quest.itemRewards);
            if (inv.UsedItemSlots + extraSlotsNeeded > inv.Capacity)
            {
                message = "Túi đồ đã đầy! Hãy dọn bớt ô trống trước khi nhận thưởng.";
                return false;
            }
        }

        // 3. Consume delivery items (keep rollback list)
        var consumed = new List<(string itemId, int qty)>();
        for (int i = 0; i < objs.Length; i++)
        {
            QuestObjectiveDefinition obj = objs[i];
            if (!obj.IsCollectObjective || !obj.consumeOnClaim) continue;
            if (!inv.RemoveItem(obj.collectItemId, obj.EffectiveTarget))
            {
                RollbackItems(inv, consumed, null);
                message = "Không thể trừ vật phẩm giao nộp.";
                return false;
            }
            consumed.Add((obj.collectItemId, obj.EffectiveTarget));
        }

        // 4. Grant item rewards (rollback on failure)
        var addedRewards = new List<(string itemId, int qty)>();
        var rewardParts = new List<string>();
        if (quest.experienceReward > 0) rewardParts.Add($"+{quest.experienceReward} EXP");
        if (quest.goldReward > 0) rewardParts.Add($"+{quest.goldReward:N0} Vàng");

        if (quest.itemRewards != null && inv != null && inv.Database != null)
        {
            for (int i = 0; i < quest.itemRewards.Length; i++)
            {
                QuestRewardItem rw = quest.itemRewards[i];
                if (rw == null || string.IsNullOrEmpty(rw.itemId) || rw.quantity <= 0) continue;
                ItemData itemData = inv.Database.Get(rw.itemId);
                if (itemData == null) continue;
                if (!inv.AddItem(itemData, rw.quantity))
                {
                    RollbackItems(inv, consumed, addedRewards);
                    message = "Túi đồ không đủ chỗ trống để nhận vật phẩm thưởng.";
                    return false;
                }
                addedRewards.Add((itemData.ItemId, rw.quantity));
                rewardParts.Add($"{rw.quantity}× {itemData.ItemName}");
            }
        }

        // 5. Commit quest state before firing EXP/Gold events to prevent reentrant claim
        completedCounts[id] = GetCompletedCount(id) + 1;
        if (quest.repeatable)
        {
            states[id] = 0;
            progressMap.Remove(id);
        }
        else
        {
            states[id] = 3;
        }

        if (trackedQuestId == id)
            trackedQuestId = null;

        if (quest.goldReward > 0 && inv != null)
            inv.AddGold(quest.goldReward);
        if (quest.experienceReward > 0)
            stats.AddExperience(quest.experienceReward);

        SyncLiveObjectives(false);
        Changed?.Invoke();

        message = rewardParts.Count > 0
            ? "Đã nhận thưởng: " + string.Join(", ", rewardParts) + "!"
            : "Đã hoàn thành nhiệm vụ!";
        return true;
    }

    public bool SetTrackedQuest(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            if (trackedQuestId == null) return false;
            trackedQuestId = null;
            Changed?.Invoke();
            return true;
        }

        int st = GetState(id);
        if (st != 1 && st != 2) return false;
        if (trackedQuestId == id) return true;
        trackedQuestId = id;
        Changed?.Invoke();
        return true;
    }

    public bool HasReadyToClaim(string category = null)
    {
        for (int i = 0; i < definitions.Length; i++)
        {
            QuestDefinition q = definitions[i];
            if (!string.IsNullOrEmpty(category) && q.category != category) continue;
            if (GetState(q.id) == 2) return true;
        }
        return false;
    }

    public int CountReadyToClaim(string category = null)
    {
        int count = 0;
        for (int i = 0; i < definitions.Length; i++)
        {
            QuestDefinition q = definitions[i];
            if (!string.IsNullOrEmpty(category) && q.category != category) continue;
            if (GetState(q.id) == 2) count++;
        }
        return count;
    }

    public QuestDefinition TrackedQuest()
    {
        if (!string.IsNullOrEmpty(trackedQuestId))
        {
            int st = GetState(trackedQuestId);
            if (st == 1 || st == 2)
            {
                QuestDefinition pinned = Find(trackedQuestId);
                if (pinned != null) return pinned;
            }
        }
        for (int i = 0; i < definitions.Length; i++)
            if (GetState(definitions[i].id) == 2) return definitions[i];
        for (int i = 0; i < definitions.Length; i++)
            if (GetState(definitions[i].id) == 1) return definitions[i];
        return null;
    }

    public string TrackerText()
    {
        QuestDefinition q = TrackedQuest();
        if (q == null)
            return "Chưa có nhiệm vụ đang theo dõi\nGhé Bia Nhiệm Vụ ở sảnh để nhận.";

        int st = GetState(q.id);
        if (st == 2)
            return q.title + "\n★ Hoàn tất! Quay lại Bia Nhiệm Vụ nhận thưởng.";

        var sb = new StringBuilder();
        sb.Append(q.title);
        QuestObjectiveDefinition[] objs = q.GetObjectives();
        for (int i = 0; i < objs.Length; i++)
        {
            int cur = GetObjectiveProgress(q.id, i);
            int target = objs[i].EffectiveTarget;
            string mark = cur >= target ? "[x] " : "• ";
            sb.Append('\n').Append(mark).Append(objs[i].description).Append(" (").Append(cur).Append('/').Append(target).Append(')');
        }
        return sb.ToString();
    }

    public List<SavedQuest> Capture()
    {
        var result = new List<SavedQuest>();
        for (int i = 0; i < definitions.Length; i++)
        {
            QuestDefinition q = definitions[i];
            int st = GetState(q.id);
            int doneCount = GetCompletedCount(q.id);
            if (st == 0 && doneCount == 0) continue;

            int[] prog = null;
            if (progressMap.TryGetValue(q.id, out int[] arr) && arr != null)
                prog = (int[])arr.Clone();

            result.Add(new SavedQuest
            {
                id = q.id,
                state = st,
                objectiveProgress = prog,
                completedCount = doneCount
            });
        }
        return result;
    }

    public bool CanRestore(List<SavedQuest> saved)
    {
        if (!IsReady) return saved == null || saved.Count == 0;
        if (saved == null) return true;
        var ids = new HashSet<string>();
        foreach (SavedQuest q in saved)
        {
            if (q == null || string.IsNullOrEmpty(q.id) || q.state < 0 || q.state > 3 || !ids.Add(q.id))
                return false;
            // Unknown legacy quest IDs (e.g. from older prototypes) are safely ignored in Restore()
            // so existing player-save-v1.json files never fail to load.
        }
        return true;
    }

    public void Restore(List<SavedQuest> saved, string savedTrackedQuestId = null)
    {
        states.Clear();
        progressMap.Clear();
        completedCounts.Clear();
        trackedQuestId = null;

        if (saved != null)
        {
            foreach (SavedQuest q in saved)
            {
                if (q == null || string.IsNullOrEmpty(q.id)) continue;
                QuestDefinition def = Find(q.id);
                if (def == null) continue; // Safely skip legacy quest IDs

                if (q.state > 0) states[q.id] = q.state;
                if (q.completedCount > 0) completedCounts[q.id] = q.completedCount;
                else if (q.state == 3) completedCounts[q.id] = 1;

                QuestObjectiveDefinition[] objs = def.GetObjectives();
                if (q.state == 1 || q.state == 2)
                {
                    int[] arr = new int[objs.Length];
                    if (q.objectiveProgress != null)
                    {
                        for (int i = 0; i < Mathf.Min(arr.Length, q.objectiveProgress.Length); i++)
                            arr[i] = Mathf.Clamp(q.objectiveProgress[i], 0, objs[i].EffectiveTarget);
                    }
                    else if (q.state == 2)
                    {
                        for (int i = 0; i < arr.Length; i++)
                            arr[i] = objs[i].EffectiveTarget;
                    }
                    progressMap[q.id] = arr;
                }
            }
        }

        if (!string.IsNullOrEmpty(savedTrackedQuestId) && (GetState(savedTrackedQuestId) == 1 || GetState(savedTrackedQuestId) == 2))
            trackedQuestId = savedTrackedQuestId;

        SyncLiveObjectives(false);
        Changed?.Invoke();
    }

    private bool SyncLiveObjectives(bool onlyActiveQuests)
    {
        if (!IsReady) return false;
        bool changed = false;

        for (int qIdx = 0; qIdx < definitions.Length; qIdx++)
        {
            QuestDefinition q = definitions[qIdx];
            int st = GetState(q.id);
            if (st != 1 && st != 2) continue;

            QuestObjectiveDefinition[] objs = q.GetObjectives();
            bool hasLive = false;
            for (int i = 0; i < objs.Length; i++)
            {
                if (objs[i].IsCollectObjective || objs[i].IsLevelObjective)
                {
                    hasLive = true;
                    break;
                }
            }
            if (onlyActiveQuests && !hasLive) continue;

            bool allDone = AreAllObjectivesComplete(q.id);
            if (st == 1 && allDone)
            {
                states[q.id] = 2;
                changed = true;
            }
            else if (st == 2 && !allDone)
            {
                states[q.id] = 1;
                changed = true;
            }
            else if (hasLive)
            {
                // Inventory/level changed while quest is active — notify HUD/UI to refresh counts
                changed = true;
            }
        }

        return changed;
    }

    private int[] EnsureProgressArray(string questId, int length)
    {
        if (!progressMap.TryGetValue(questId, out int[] arr) || arr == null || arr.Length != length)
        {
            arr = new int[length];
            progressMap[questId] = arr;
        }
        return arr;
    }

    private static int EstimateExtraSlotsNeeded(PlayerInventory inv, QuestRewardItem[] rewards)
    {
        int slots = 0;
        for (int i = 0; i < rewards.Length; i++)
        {
            QuestRewardItem rw = rewards[i];
            if (rw == null || string.IsNullOrEmpty(rw.itemId) || rw.quantity <= 0) continue;
            ItemData item = inv.Database.Get(rw.itemId);
            if (item == null || item.Category == ItemCategory.Currency) continue;

            int remaining = rw.quantity;
            int maxStack = Mathf.Max(1, item.MaxStack);
            if (maxStack > 1)
            {
                foreach (InventoryStack stack in inv.Stacks)
                {
                    if (stack.Item != null && stack.Item.ItemId == item.ItemId && stack.Quantity < maxStack)
                        remaining -= (maxStack - stack.Quantity);
                }
            }
            if (remaining > 0)
                slots += Mathf.CeilToInt((float)remaining / maxStack);
        }
        return slots;
    }

    private static void RollbackItems(PlayerInventory inv, List<(string itemId, int qty)> consumed, List<(string itemId, int qty)> added)
    {
        if (inv == null) return;
        if (added != null)
        {
            for (int i = 0; i < added.Count; i++)
                inv.RemoveItem(added[i].itemId, added[i].qty);
        }
        if (consumed != null)
        {
            for (int i = 0; i < consumed.Count; i++)
                inv.AddItem(consumed[i].itemId, consumed[i].qty);
        }
    }
}
