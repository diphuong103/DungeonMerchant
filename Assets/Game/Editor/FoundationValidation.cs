using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DungeonMerchant.Core;
using DungeonMerchant.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

public static class FoundationValidation
{
    [Serializable] public sealed class Report
    {
        public bool passed;
        public string error;
        public List<string> checks = new List<string>();
    }
    private const BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Static;
    private static void Check(Report report, bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        report.checks.Add(message);
    }

    [MenuItem("Dungeon Merchant/Foundation/Validate Input Settings Audio")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Run in Edit Mode with an isolated profile.");
        var report = new Report();
        string temp = Path.Combine(Application.dataPath, "../Temp/FoundationValidation/" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        var service = typeof(GameInputService);
        string[] fields = { "actions", "validationBindingPath", "suppressThroughFrame", "waitForRelease", "BindingsChanged", "<LastBindingError>k__BackingField" };
        var saved = fields.ToDictionary(name => name, name => service.GetField(name, Flags).GetValue(null));
        var created = new List<InputActionAsset>();
        try
        {
            Check(report, !GameInputService.IsRebinding, "No active player rebinding is interrupted");
            var source = Resources.Load<InputActionAsset>("GameInput");
            Check(report, source != null && source.FindActionMap("Gameplay") != null && source.FindActionMap("UI") != null, "Authored Gameplay and UI maps import");
            var instance = UnityEngine.Object.Instantiate(source); created.Add(instance);
            service.GetField("actions", Flags).SetValue(null, instance);
            service.GetField("BindingsChanged", Flags).SetValue(null, null);
            service.GetField("validationBindingPath", Flags).SetValue(null, Path.Combine(temp, "bindings.json"));
            string error;
            Check(report, instance.FindAction("Gameplay/Move").bindings.Count(b => b.isPartOfComposite) == 8, "WASD and arrow directions are individually bindable");
            Check(report, !GameInputService.TryRebind("Gameplay/Skill1",0,"<Keyboard>/b",out error) && error.Contains("Inventory"), "Concurrent inventory/skill duplicate is rejected with owner");
            Check(report, !GameInputService.TryRebind("Gameplay/Interact",0,"<Keyboard>/escape",out error), "Escape stays reserved");
            Check(report, !GameInputService.TryRebind("Gameplay/Interact",0,"<Mouse>/position",out error), "Pointer motion cannot become a button");
            Check(report, GameInputService.TryRebind("Gameplay/Interact",0,"<Keyboard>/g",out error), "Valid rebind saves to isolated profile");
            Check(report, source.FindAction("Gameplay/Interact").bindings[0].overridePath == null, "Runtime overrides leave authored input asset unchanged");
            Check(report, GameInputService.TryRebind("Gameplay/QuickItem1",0,"<Keyboard>/f",out error), "A released default key can be reused");
            Check(report, !GameInputService.ResetBindings("Gameplay/Interact",out error), "Reset action cannot introduce a duplicate");
            Check(report, GameInputService.Find("Gameplay/Interact").bindings[0].effectivePath == "<Keyboard>/g", "Failed reset keeps prior binding");
            Check(report, GameInputService.ResetBindings(null,out error), "Reset all restores defaults atomically");
            Check(report, GameInputService.TryRebind("Gameplay/Skill1",0,"<Keyboard>/g",out error), "Skill rebind succeeds");
            Check(report, GameInputService.Label("UI/AssignSkill1") == GameInputService.Label("Gameplay/Skill1"), "NPC assignment and skill HUD use the same rebound label");
            instance.Disable();
            service.GetField("actions",Flags).SetValue(null,null);
            var reloaded=GameInputService.Find("Gameplay/Skill1");created.Add(reloaded.actionMap.asset);
            Check(report,reloaded.bindings[0].effectivePath=="<Keyboard>/g","Binding JSON survives service recreation");
            var before=reloaded.bindings[0].effectivePath;
            string blocked=Path.Combine(temp,"directory-as-file");Directory.CreateDirectory(blocked);
            service.GetField("validationBindingPath",Flags).SetValue(null,blocked);
            Check(report,!GameInputService.TryRebind("Gameplay/Skill1",0,"<Keyboard>/h",out error) && reloaded.bindings[0].effectivePath==before,"Write failure rolls back bindings");
            string settings=Path.Combine(temp,"settings.json");
            var data=new GameSettingsData{master=.31f,music=.43f,width=1920,height=1080,fullscreen=true,effects=1};
            Check(report,GameSettingsService.Save(settings,data,out error),"Settings use isolated file");
            var loaded=GameSettingsService.Load(settings,out error);
            Check(report,error==null&&Mathf.Approximately(loaded.master,.31f)&&loaded.width==1920&&loaded.fullscreen&&loaded.effects==1,"Audio/display/effects settings roundtrip");
            File.WriteAllText(settings,"corrupt data");loaded=GameSettingsService.Load(settings,out error);
            Check(report,error!=null&&loaded.version==1&&Mathf.Approximately(loaded.master,.8f),"Malformed settings restore defaults with explanation");
            data.master=float.NaN;
            Check(report,!GameSettingsService.Save(settings,data,out error),"Nonfinite settings are rejected");
            data.master=.5f;
            Check(report,!GameSettingsService.Save(blocked,data,out error),"Settings file write failure is reported");
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(FoundationSetup.PrefabPath);
            var panel=prefab!=null?prefab.GetComponent<GameSettingsPanel>():null;
            Check(report,panel!=null&&panel.pages.Length==3&&panel.tabs.Length==3&&panel.bindingRows.Length>=30,"Settings prefab has three tabs and all binding rows");
            var serialized=new SerializedObject(panel);var property=serialized.GetIterator();
            while(property.NextVisible(true))if(property.propertyType==SerializedPropertyType.ObjectReference&&property.name!="m_Script")
                Check(report,property.objectReferenceValue!=null,"Settings reference: "+property.propertyPath);
            var audio=Resources.Load<AudioCatalog>("GameAudioCatalog");
            Check(report,audio!=null&&audio.tracks.Length==7&&audio.tracks.All(t=>t.clip!=null),"Seven supplied region/Crypt tracks are wired");
            Check(report,audio.music!=null&&audio.sfx!=null&&audio.ui!=null,"All audio groups assigned");
            foreach(string parameter in new[]{"MasterVolume","MusicVolume","SfxVolume","UiVolume"})
                Check(report,audio.mixer.GetFloat(parameter,out float volume),"Exposed mixer parameter: "+parameter);
            Check(report,Mathf.Approximately(AudioService.Decibels(1),0)&&AudioService.Decibels(0)==-80f,"Volume conversion supports unity gain and mute");
            report.passed=true;
        }
        catch(Exception e){report.error=e.ToString();}
        finally
        {
            foreach(var asset in created.Distinct()){if(asset!=null){asset.Disable();UnityEngine.Object.DestroyImmediate(asset);}}
            foreach(var field in saved)service.GetField(field.Key,Flags).SetValue(null,field.Value);
            string output="Artifacts/PlanAudit/foundation-validation.json";Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.WriteAllText(output,JsonUtility.ToJson(report,true));
        }
        if(!report.passed)throw new InvalidOperationException(report.error);
        Debug.Log("Foundation validation passed: "+report.checks.Count+" checks; player profile untouched.");
    }
}
