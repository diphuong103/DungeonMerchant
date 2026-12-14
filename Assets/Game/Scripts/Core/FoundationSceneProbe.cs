#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Cainos.PixelArtTopDown_Basic;
using DungeonMerchant.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonMerchant.Core
{
    public sealed class FoundationSceneProbe : MonoBehaviour
    {
        [Serializable] private sealed class Report { public bool passed; public string startedIn; public string error; public List<string> checks=new List<string>(); }
        private readonly Report report=new Report();
        private int serviceId;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if(UnityEditor.SessionState.GetBool("DungeonMerchant.FoundationSceneSmoke",false))
                new GameObject("Foundation scene smoke probe").AddComponent<FoundationSceneProbe>();
        }
        private void Check(bool condition,string message){if(!condition)throw new InvalidOperationException(message);report.checks.Add(message);}
        private IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);report.startedIn=SceneManager.GetActiveScene().name;
            yield return new WaitForSecondsRealtime(2.5f);
            try
            {
                Check(AudioService.Instance!=null,"Services bootstrap when starting directly in "+report.startedIn);
                Check(PlayerSaveAgent.SavePath.StartsWith(UnityEditor.SessionState.GetString("DungeonMerchant.FoundationTestDirectory","")),"Character save uses test profile");
                serviceId=AudioService.Instance.GetInstanceID();
                if(report.startedIn=="Level01_Crypt")Check(AudioService.Instance.CurrentTrack=="Crypt","Direct Crypt start selects Crypt music");
            }
            catch(Exception e){Fail(e);yield break;}
            if(SceneManager.GetActiveScene().name!="Gameplay")
            {SceneManager.LoadScene("Gameplay");yield return new WaitForSecondsRealtime(2.5f);}
            try
            {
                HubMenuHotkeys.Instance.ToggleSettings();
                var panel=UnityEngine.Object.FindFirstObjectByType<GameSettingsPanel>();
                Check(panel!=null&&GameInputService.GameplayBlocked,"Hub Settings opens and blocks gameplay");
                panel.master.value=.37f;
                Check(GameInputService.TryRebind("Gameplay/Interact",0,"<Keyboard>/g",out string error),"Bind key in test profile: "+error);
                HubMenuHotkeys.Instance.CloseSettings();
                Check(UnityEngine.Object.FindFirstObjectByType<PlayerSaveAgent>().Save(),"Hub character saves before transition");
                SceneManager.LoadScene("Level01_Crypt");
            }
            catch(Exception e){Fail(e);yield break;}
            yield return new WaitForSecondsRealtime(2.5f);
            try
            {
                Check(AudioService.Instance.GetInstanceID()==serviceId,"Audio service survives Hub to Crypt");
                Check(UnityEngine.Object.FindObjectsByType<AudioService>(FindObjectsSortMode.None).Length==1,"No duplicate services in Crypt");
                Check(AudioService.Instance.CurrentTrack=="Crypt","Crypt music replaces Hub music");
                Check(Mathf.Approximately(GameSettingsService.Current.master,.37f),"Volume persists across scenes");
                Check(GameInputService.Find("Gameplay/Interact").bindings[0].effectivePath=="<Keyboard>/g","Input override persists across scenes");
                DungeonOverlayUI.Instance.OpenSettings();
                Check(UnityEngine.Object.FindFirstObjectByType<GameSettingsPanel>()!=null&&GameInputService.GameplayBlocked,"Crypt Settings opens and blocks gameplay");
                Check(UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length==1,"Crypt has one AudioListener");
                DungeonOverlayUI.Instance.ResumeGame();
                SceneManager.LoadScene("Gameplay");
            }
            catch(Exception e){Fail(e);yield break;}
            yield return new WaitForSecondsRealtime(2.5f);
            try
            {
                Check(AudioService.Instance.GetInstanceID()==serviceId&&AudioService.Instance.CurrentTrack=="Hub","Return to Hub preserves service and switches music");
                Check(UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length==1,"Hub has one AudioListener");
                Check(Mathf.Approximately(GameSettingsService.Current.master,.37f),"Settings persist on return to Hub");
                HubMenuHotkeys.Instance.ToggleSettings();
                report.passed=true;Write();
            }
            catch(Exception e){Fail(e);}
        }
        private void Fail(Exception e){report.error=e.ToString();Write();Debug.LogError(e);}
        private void Write(){Directory.CreateDirectory("Artifacts/PlanAudit");File.WriteAllText("Artifacts/PlanAudit/foundation-scenes-"+report.startedIn+".json",JsonUtility.ToJson(report,true));}
    }
}
#endif
