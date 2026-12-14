#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using DungeonMerchant.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace DungeonMerchant.Core
{
    /// <summary>Editor-only integration fixture. Runs in an empty scene and isolated settings directory.</summary>
    public sealed class FoundationPlayModeProbe : MonoBehaviour
    {
        [Serializable] private sealed class Report { public bool passed; public string error; public List<string> checks = new List<string>(); }
        private Report report = new Report();
        private Keyboard virtualKeyboard, previousKeyboard;
        private GameSettingsPanel panel;
        private bool rebindAccepted;
        private void Check(bool condition, string message) { if(!condition) throw new InvalidOperationException(message); report.checks.Add(message); }
        private IEnumerator Start()
        {
            yield return null;
            try { FirstChecks(); }
            catch(Exception e) { Fail(e); yield break; }
            yield return null; yield return null;
            try { RebindChecks(); }
            catch(Exception e) { Fail(e); yield break; }
            yield return new WaitForSecondsRealtime(.15f);
            try { PersistenceAndDisplayChecks(); }
            catch(Exception e) { Fail(e); yield break; }
            yield return new WaitForSecondsRealtime(2.3f);
            try
            {
                Check(AudioService.Instance.CurrentTrack=="Hub","Hub music selected and crossfade runs");
                var sources=AudioService.Instance.GetComponents<AudioSource>();
                int playing=0;foreach(var source in sources)if(source.isPlaying)playing++;
                Check(playing==1,"Crossfade leaves exactly one music source playing");
                var duplicate=new GameObject("Duplicate service test").AddComponent<AudioService>();
            }
            catch(Exception e){Fail(e);yield break;}
            yield return null;
            try
            {
                Check(UnityEngine.Object.FindObjectsByType<AudioService>(FindObjectsSortMode.None).Length==1,"Duplicate AudioService is discarded");
                panel.ShowPage(0);
                panel.gameObject.SetActive(false);panel.gameObject.SetActive(true);
                Check(Mathf.Approximately(panel.master.value,.42f),"Reopened Settings retains volume");
                report.passed=true;Write();Cleanup();
            }
            catch(Exception e){Fail(e);}
        }

        private void FirstChecks()
        {
            Check(!string.IsNullOrEmpty(UnityEditor.SessionState.GetString("DungeonMerchant.FoundationTestDirectory","")),"Isolated profile selected before startup");
            Check(AudioService.Instance!=null&&AudioService.Instance.VoiceCount==12,"Persistent audio bootstrap creates a bounded pool");
            panel=UnityEngine.Object.FindFirstObjectByType<GameSettingsPanel>();
            Check(panel!=null,"Authored Settings view enables without missing references");
            panel.master.value=.42f;
            Check(Mathf.Approximately(GameSettingsService.Current.master,.42f),"Slider updates Settings and persists");
            Check(Resources.Load<AudioCatalog>("GameAudioCatalog").mixer.GetFloat("MasterVolume",out float db)&&Mathf.Abs(db-AudioService.Decibels(.42f))<.01f,"Volume slider reaches mixer parameter");
            previousKeyboard=Keyboard.current;virtualKeyboard=InputSystem.AddDevice<Keyboard>("Foundation validation keyboard");
            InputSystem.QueueStateEvent(virtualKeyboard,new KeyboardState(Key.W));InputSystem.Update();
            Check(GameInputService.Movement.y>.9f,"Gameplay movement action receives keyboard input");
            InputSystem.QueueStateEvent(virtualKeyboard,new KeyboardState());InputSystem.Update();
            Check(GameInputService.Movement==Vector2.zero,"Movement stops on release");
            GameInputService.BeginRebind("Gameplay/Interact",0,(success,error)=>{});
            Check(GameInputService.IsRebinding,"Interactive rebind starts");
            InputSystem.QueueStateEvent(virtualKeyboard,new KeyboardState(Key.W));InputSystem.Update();
            Check(GameInputService.Movement==Vector2.zero,"Gameplay is suppressed during rebinding");
            GameInputService.CancelRebind();
            InputSystem.QueueStateEvent(virtualKeyboard,new KeyboardState());InputSystem.Update();
            Check(!GameInputService.IsRebinding,"Rebind cancel releases capture");
        }

        private void RebindChecks()
        {
            GameInputService.BeginRebind("Gameplay/Interact",0,(success,error)=>{rebindAccepted=success;});
            InputSystem.QueueStateEvent(virtualKeyboard,new KeyboardState(Key.G));InputSystem.Update();
        }

        private void PersistenceAndDisplayChecks()
        {
            Check(rebindAccepted&&GameInputService.Find("Gameplay/Interact").bindings[0].effectivePath=="<Keyboard>/g","Interactive rebind writes selected key");
            Check(!GameInputService.Pressed("Interact"),"Selected held key does not trigger interaction");
            InputSystem.QueueStateEvent(virtualKeyboard,new KeyboardState());InputSystem.Update();
            string directory=UnityEditor.SessionState.GetString("DungeonMerchant.FoundationTestDirectory","");
            Check(File.Exists(Path.Combine(directory,"input-bindings.v1.json"))&&File.Exists(Path.Combine(directory,"game-settings.v1.json")),"Input and Settings save separately inside test profile");
            Check(!GameInputService.IsRebinding,"Interactive operation completes");
            var before=GameSettingsService.Current;
            Check(GameSettingsService.PreviewDisplay(before.width,before.height,before.fullscreen,out string error),"Display preview starts: "+error);
            Check(GameSettingsService.DisplayConfirmationPending&&GameSettingsService.DisplaySecondsLeft>=14,"Display has a 15-second confirmation window");
            Time.timeScale=0;
            typeof(GameSettingsService).GetField("displayDeadline",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,Time.realtimeSinceStartup-1);
            GameSettingsService.Tick();
            Check(!GameSettingsService.DisplayConfirmationPending,"Display timeout reverts even while paused");
            Time.timeScale=1;
            Check(GameSettingsService.PreviewDisplay(before.width,before.height,before.fullscreen,out error)&&GameSettingsService.ConfirmDisplay(out error),"Confirmed display persists");
            panel.ShowPage(2);
            Check(panel.pages[2].activeSelf&&!panel.pages[0].activeSelf,"Tabs switch authored pages");
        }

        private void Fail(Exception e){report.error=e.ToString();Write();Cleanup();Debug.LogError(e);}
        private void Write(){Directory.CreateDirectory("Artifacts/PlanAudit");File.WriteAllText("Artifacts/PlanAudit/foundation-playmode.json",JsonUtility.ToJson(report,true));}
        private void Cleanup()
        {
            Time.timeScale=1;
            if(virtualKeyboard!=null){InputSystem.RemoveDevice(virtualKeyboard);virtualKeyboard=null;}
            if(previousKeyboard!=null&&previousKeyboard.added)previousKeyboard.MakeCurrent();
        }
        private void OnDestroy(){Cleanup();}
    }
}
#endif
