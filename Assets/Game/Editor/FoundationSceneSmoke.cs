using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class FoundationSceneSmoke
{
    [Serializable] private sealed class Entry { public string key; public bool existed; public bool text; public string stringValue; public int intValue; }
    [Serializable] private sealed class Snapshot { public List<Entry> entries=new List<Entry>(); }
    private const string SnapshotKey="DungeonMerchant.FoundationPrefsSnapshot";
    static FoundationSceneSmoke(){EditorApplication.playModeStateChanged+=Changed;}
    private static void Changed(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredEditMode)return;
        RestorePreferences();
    }
    public static void RestorePreferences()
    {
        string json=SessionState.GetString(SnapshotKey,"");if(string.IsNullOrEmpty(json))return;
        var data=JsonUtility.FromJson<Snapshot>(json);
        foreach(var entry in data.entries)
            if(!entry.existed)PlayerPrefs.DeleteKey(entry.key);
            else if(entry.text)PlayerPrefs.SetString(entry.key,entry.stringValue);else PlayerPrefs.SetInt(entry.key,entry.intValue);
        PlayerPrefs.Save();SessionState.EraseString(SnapshotKey);
        SessionState.EraseBool("DungeonMerchant.FoundationSceneSmoke");
        SessionState.EraseString("DungeonMerchant.FoundationTestDirectory");
    }
    public static string Prepare()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Use Edit Mode");
        RestorePreferences();
        var ints=new HashSet<string>{"DungeonMerchant.Player.TotalExperience.v1","DungeonMerchant.Player.SpentSkillPoints.v1","DungeonMerchant.ScreenShake"};
        var strings=new HashSet<string>{"DungeonMerchant.Player.StatAllocations.v1","WorldMap.CurrentDungeon","WorldMap.ReturnScene"};
        foreach(var item in Resources.Load<PlayerSaveSettings>("PlayerSaveSettings").ItemDatabase.Items)
        {ints.Add("DungeonMerchant.Durability."+item.ItemId);ints.Add("DungeonMerchant.MaxDurability."+item.ItemId);}
        foreach(string id in new[]{"crypt","spider","demon","moon","eye"}){ints.Add("WorldMap.Cleared."+id);ints.Add("WorldMap.Unlocked."+id);}
        foreach(string path in Directory.GetFiles("Assets/Game/Scripts","*.cs",SearchOption.AllDirectories))
            foreach(Match match in Regex.Matches(File.ReadAllText(path),"Tutorial\\(\"([^\"]+)\""))ints.Add("Crypt.Tutorial."+match.Groups[1].Value);
        var snapshot=new Snapshot();
        foreach(string key in ints)snapshot.entries.Add(new Entry{key=key,existed=PlayerPrefs.HasKey(key),intValue=PlayerPrefs.GetInt(key)});
        foreach(string key in strings)snapshot.entries.Add(new Entry{key=key,existed=PlayerPrefs.HasKey(key),text=true,stringValue=PlayerPrefs.GetString(key)});
        SessionState.SetString(SnapshotKey,JsonUtility.ToJson(snapshot));
        foreach(var entry in snapshot.entries)PlayerPrefs.DeleteKey(entry.key);PlayerPrefs.Save();
        string directory=Path.GetFullPath("Temp/FoundationSceneSmoke-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(directory);
        SessionState.SetString("DungeonMerchant.FoundationTestDirectory",directory);
        SessionState.SetBool("DungeonMerchant.FoundationSceneSmoke",true);
        return directory;
    }
}
