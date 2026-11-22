using System;
using System.Collections.Generic;
using DungeonMerchant.Player;
using UnityEngine;

[Serializable]
public sealed class QuestDefinition
{
    public string id, category, title, description, objective, eventKey;
    public int experienceReward;
}

[Serializable]
public sealed class QuestDefinitionTable { public QuestDefinition[] quests; }

[Serializable]
public sealed class SavedQuest
{
    public string id;
    // 1 = accepted, 2 = ready to claim, 3 = claimed. Missing = available.
    public int state;
}

[DisallowMultipleComponent]
public sealed class PlayerQuestLog : MonoBehaviour
{
    private readonly Dictionary<string, int> states = new Dictionary<string, int>();
    private QuestDefinition[] definitions = Array.Empty<QuestDefinition>();
    public event Action Changed;
    public IReadOnlyList<QuestDefinition> Definitions => definitions;
    public bool IsReady { get; private set; }

    private void Awake()
    {
        try
        {
            TextAsset asset = Resources.Load<TextAsset>("QuestDefinitions");
            QuestDefinitionTable table = asset != null ? JsonUtility.FromJson<QuestDefinitionTable>(asset.text) : null;
            if (table?.quests == null) throw new InvalidOperationException("QuestDefinitions is missing or invalid.");
            var ids = new HashSet<string>();
            foreach (QuestDefinition q in table.quests)
                if (q == null || string.IsNullOrWhiteSpace(q.id) || !ids.Add(q.id) ||
                    (q.category != "Main" && q.category != "Side") || string.IsNullOrWhiteSpace(q.title) ||
                    string.IsNullOrWhiteSpace(q.objective) || string.IsNullOrWhiteSpace(q.eventKey) || q.experienceReward < 0)
                    throw new InvalidOperationException("QuestDefinitions contains an invalid or duplicate quest.");
            definitions = table.quests;
            IsReady = true;
        }
        catch (Exception ex) { Debug.LogError("Cannot initialize quests: " + ex.Message, this); }
    }

    private void Start() => NotifyEvent("scene:" + gameObject.scene.name);
    public int GetState(string id) => id != null && states.TryGetValue(id, out int state) ? state : 0;
    public QuestDefinition Find(string id)
    {
        foreach (QuestDefinition q in definitions) if (q.id == id) return q;
        return null;
    }
    public bool Accept(string id)
    {
        if (!IsReady || Find(id) == null || GetState(id) != 0) return false;
        states[id] = 1;
        Changed?.Invoke();
        return true;
    }
    public void NotifyEvent(string eventKey)
    {
        if (!IsReady || string.IsNullOrEmpty(eventKey)) return;
        bool changed = false;
        foreach (QuestDefinition q in definitions)
        {
            if (GetState(q.id) != 1 || q.eventKey != eventKey) continue;
            states[q.id] = 2;
            changed = true;
        }
        if (changed) Changed?.Invoke();
    }
    public bool Claim(string id)
    {
        QuestDefinition quest = Find(id);
        PlayerStats stats = GetComponent<PlayerStats>();
        if (!IsReady || quest == null || GetState(id) != 2 || stats == null) return false;
        // Update state before publishing EXP events to prevent a reentrant claim.
        states[id] = 3;
        if (quest.experienceReward > 0) stats.AddExperience(quest.experienceReward);
        Changed?.Invoke();
        return true;
    }
    public QuestDefinition TrackedQuest()
    {
        foreach (QuestDefinition q in definitions) if (GetState(q.id) == 2) return q;
        foreach (QuestDefinition q in definitions) if (GetState(q.id) == 1) return q;
        return null;
    }
    public string TrackerText()
    {
        QuestDefinition q = TrackedQuest();
        return q == null ? "Chưa có nhiệm vụ\nNhận nhiệm vụ tại bia ở sảnh." :
            q.title + "\n" + (GetState(q.id) == 2 ? "Quay lại bia nhiệm vụ để nhận thưởng." : q.objective);
    }
    public List<SavedQuest> Capture()
    {
        var result = new List<SavedQuest>();
        foreach (QuestDefinition q in definitions)
            if (GetState(q.id) != 0) result.Add(new SavedQuest { id = q.id, state = GetState(q.id) });
        return result;
    }
    public bool CanRestore(List<SavedQuest> saved)
    {
        if (!IsReady) return saved == null || saved.Count == 0;
        if (saved == null) return true; // Save files created before quests were introduced.
        var ids = new HashSet<string>();
        foreach (SavedQuest q in saved)
            if (q == null || string.IsNullOrEmpty(q.id) || Find(q.id) == null ||
                q.state < 1 || q.state > 3 || !ids.Add(q.id)) return false;
        return true;
    }
    public void Restore(List<SavedQuest> saved)
    {
        states.Clear();
        if (saved != null) foreach (SavedQuest q in saved) states.Add(q.id, q.state);
        Changed?.Invoke();
    }
}
