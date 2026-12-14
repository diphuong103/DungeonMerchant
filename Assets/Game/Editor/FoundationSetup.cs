using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DungeonMerchant.Core;
using DungeonMerchant.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>Authoring tools. Generated once, then edit the prefab/catalog normally in the Editor.</summary>
public static class FoundationSetup
{
    public const string PrefabPath = "Assets/Game/Prefabs/UI/GameSettings.prefab";
    private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    private static readonly Color Ink = new Color(.065f,.085f,.12f,.98f);
    private static readonly Color Surface = new Color(.13f,.17f,.22f,1);
    private static readonly Color Gold = new Color(.95f,.77f,.4f,1);

    [MenuItem("Dungeon Merchant/Foundation/Create Missing Assets")]
    public static void CreateMissingAssets()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Use Edit Mode.");
        Directory.CreateDirectory("Assets/Game/Prefabs/UI");
        Directory.CreateDirectory("Assets/Game/Audio");
        AssetDatabase.Refresh();
        CreateAudio();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null) CreateSettingsPrefab();
        AssetDatabase.SaveAssets();
    }

    private static void CreateAudio()
    {
        const string mixerPath = "Assets/Game/Audio/GameAudio.mixer";
        var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(mixerPath);
        if (mixer == null || mixer.FindMatchingGroups("Music").Length == 0)
        {
            var type = Type.GetType("UnityEditor.Audio.AudioMixerController, UnityEditor.CoreModule", true);
            if (mixer == null) mixer = (AudioMixer)type.GetMethod("CreateMixerControllerAtPath", Flags).Invoke(null, new object[] { mixerPath });
            object master = type.GetProperty("masterGroup", Flags).GetValue(mixer);
            var groupType = master.GetType();
            var children = Array.CreateInstance(groupType, 3);
            string[] names = { "Music", "SFX", "UI" };
            var groups = new List<object> { master };
            for (int i = 0; i < names.Length; i++)
            {
                object group = AssetDatabase.LoadAllAssetsAtPath(mixerPath).OfType<AudioMixerGroup>().FirstOrDefault(g=>g.name==names[i]);
                if (group == null) group = type.GetMethod("CreateNewGroup", Flags).Invoke(mixer, new object[] { names[i], false });
                children.SetValue(group, i); groups.Add(group);
            }
            groupType.GetProperty("children", Flags).SetValue(master, children);
            var viewType = Type.GetType("UnityEditor.Audio.MixerGroupView, UnityEditor.CoreModule", true);
            object view = Activator.CreateInstance(viewType);
            viewType.GetField("name", Flags).SetValue(view, "All");
            viewType.GetField("guids", Flags).SetValue(view, groups.Select(g => (GUID)groupType.GetProperty("groupID",Flags).GetValue(g)).ToArray());
            var views = Array.CreateInstance(viewType,1); views.SetValue(view,0);
            type.GetProperty("views",Flags).SetValue(mixer,views);
            var parameterType = Type.GetType("UnityEditor.Audio.ExposedAudioParameter, UnityEditor.CoreModule", true);
            var parameters = Array.CreateInstance(parameterType, 4);
            string[] exposed = { "MasterVolume", "MusicVolume", "SfxVolume", "UiVolume" };
            for (int i = 0; i < groups.Count; i++)
            {
                object parameter = Activator.CreateInstance(parameterType);
                parameterType.GetField("name", Flags).SetValue(parameter, exposed[i]);
                parameterType.GetField("guid", Flags).SetValue(parameter, groupType.GetMethod("GetGUIDForVolume", Flags).Invoke(groups[i], null));
                parameters.SetValue(parameter, i);
            }
            type.GetProperty("exposedParameters", Flags).SetValue(mixer, parameters);
            EditorUtility.SetDirty(mixer);
        }
        const string catalogPath = "Assets/Game/Resources/GameAudioCatalog.asset";
        var catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>(catalogPath);
        if (catalog != null) return;
        catalog = ScriptableObject.CreateInstance<AudioCatalog>();
        catalog.mixer = mixer;
        catalog.music = mixer.FindMatchingGroups("Music").First();
        catalog.sfx = mixer.FindMatchingGroups("SFX").First();
        catalog.ui = mixer.FindMatchingGroups("UI").First();
        string[] ids = { "Hub", "Spring", "Summer", "Autumn", "Winter", "Crypt", "CryptBoss" };
        string[] files = { "Hub", "Spring", "Summer", "Autumn", "Winter", "Crypt", "Crypt_Boss" };
        catalog.tracks = ids.Select((id, i) => new AudioCatalog.MusicEntry { id = id,
            clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/BGM_" + files[i] + ".mp3") }).ToArray();
        // No replacement SFX clips were supplied. Keep explicit empty entries for content authoring.
        catalog.cues = new[] { "attack", "weapon-skill", "hurt", "death", "pickup", "service", "npc", "ui", "warning", "impact", "victory" }
            .Select(id => new AudioCatalog.CueEntry { id = id, ui = id == "ui", cooldown = .08f }).ToArray();
        AssetDatabase.CreateAsset(catalog, catalogPath);
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = new Vector2(.5f,.5f);
        rect.sizeDelta = size; rect.anchoredPosition = position;
        return rect;
    }
    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
    private static Image Paint(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>(); image.color = color; return image;
    }
    private static TMP_Text Label(string name, Transform parent, string text, Vector2 size, Vector2 position, int fontSize = 24)
    {
        var rect = Rect(name, parent, size, position);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = TMP_Settings.defaultFontAsset; label.text = text; label.fontSize = fontSize;
        label.color = Color.white; label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false; label.textWrappingMode = TextWrappingModes.Normal;
        return label;
    }
    private static Button Button(string name, Transform parent, string caption, Vector2 size, Vector2 position)
    {
        var rect = Rect(name,parent,size,position); var image=Paint(rect,Surface);
        var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;
        var label=Label("Label",rect,caption,size-Vector2.one*8,Vector2.zero,22);label.alignment=TextAlignmentOptions.Center;
        return button;
    }
    private static Slider Slider(string name, Transform parent, string caption, float y)
    {
        Label(name+" Label",parent,caption,new Vector2(340,40),new Vector2(-280,y));
        var rect=Rect(name,parent,new Vector2(500,30),new Vector2(170,y));Paint(rect,Surface);
        var fill=Rect("Fill",rect,Vector2.zero,Vector2.zero);Stretch(fill);Paint(fill,Gold);
        var handle=Rect("Handle",rect,new Vector2(18,40),Vector2.zero);var image=Paint(handle,Color.white);
        var slider=rect.gameObject.AddComponent<Slider>();slider.fillRect=fill;slider.handleRect=handle;slider.targetGraphic=image;
        slider.minValue=0;slider.maxValue=1;return slider;
    }
    private static Toggle Toggle(string name, Transform parent, string caption, Vector2 position)
    {
        var rect=Rect(name,parent,new Vector2(440,42),position);
        var box=Rect("Box",rect,new Vector2(30,30),new Vector2(-202,0));var background=Paint(box,Surface);
        var mark=Rect("Check",box,new Vector2(20,20),Vector2.zero);var image=Paint(mark,Gold);
        Label("Label",rect,caption,new Vector2(390,42),new Vector2(20,0),22);
        var toggle=rect.gameObject.AddComponent<Toggle>();toggle.targetGraphic=background;toggle.graphic=image;return toggle;
    }
    private static TMP_Dropdown Dropdown(string name, Transform parent, Vector2 position, string[] options)
    {
        var go=TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources());go.name=name;
        var rect=(RectTransform)go.transform;rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
        rect.sizeDelta=new Vector2(420,42);rect.anchoredPosition=position;
        var dropdown=go.GetComponent<TMP_Dropdown>();dropdown.ClearOptions();dropdown.AddOptions(options.ToList());
        foreach(var text in go.GetComponentsInChildren<TMP_Text>(true)){text.font=TMP_Settings.defaultFontAsset;text.fontSize=22;}
        return dropdown;
    }

    private static void CreateSettingsPrefab()
    {
        var root=Rect("Settings View",null,Vector2.zero,Vector2.zero);Stretch(root);Paint(root,new Color(0,0,0,.82f));
        try
        {
            var panel=Rect("Window",root,new Vector2(1160,880),Vector2.zero);Paint(panel,Ink);
            var frame=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/DungeonMerchantSeasons/Art/UI/panel.png");
            if(frame!=null){var image=panel.GetComponent<Image>();image.sprite=frame;image.type=Image.Type.Sliced;image.color=Color.white;}
            Paint(Rect("Interior",panel,new Vector2(1100,820),Vector2.zero),Ink);
            var title=Label("Title",panel,"THIẾT LẬP",new Vector2(850,60),new Vector2(0,380),34);title.color=Gold;title.alignment=TextAlignmentOptions.Center;
            var controller=root.gameObject.AddComponent<GameSettingsPanel>();
            controller.close=Button("Close",panel,"Đóng",new Vector2(110,44),new Vector2(480,380));
            controller.tabs=new Button[3];controller.pages=new GameObject[3];string[] tabs={"ÂM THANH","HIỂN THỊ","ĐIỀU KHIỂN"};
            for(int i=0;i<3;i++)
            {
                controller.tabs[i]=Button("Tab "+i,panel,tabs[i],new Vector2(340,48),new Vector2(-360+i*360,310));
                controller.pages[i]=Rect("Page "+i,panel,new Vector2(1040,590),new Vector2(0,-30)).gameObject;
            }
            Transform audio=controller.pages[0].transform;
            Label("Heading",audio,"Âm lượng",new Vector2(960,50),new Vector2(0,240),28).color=Gold;
            controller.master=Slider("Master",audio,"Tổng",160);controller.music=Slider("Music",audio,"Nhạc nền",85);
            controller.sfx=Slider("SFX",audio,"Hiệu ứng",10);controller.ui=Slider("UI",audio,"Giao diện",-65);
            controller.muteUnfocused=Toggle("Mute Unfocused",audio,"Tắt tiếng khi mất focus",new Vector2(-260,-160));
            Transform display=controller.pages[1].transform;
            Label("Heading",display,"Màn hình và hiệu ứng",new Vector2(960,50),new Vector2(0,240),28).color=Gold;
            Label("Resolution Label",display,"Độ phân giải",new Vector2(380,45),new Vector2(-280,160));
            controller.resolutions=Dropdown("Resolution",display,new Vector2(220,160),new[]{"1280 × 720"});
            controller.fullscreen=Toggle("Fullscreen",display,"Toàn màn hình",new Vector2(-260,85));
            controller.vsync=Toggle("VSync",display,"Đồng bộ khung hình (VSync)",new Vector2(230,85));
            Label("Effects Label",display,"Mức hiệu ứng",new Vector2(380,45),new Vector2(-280,10));
            controller.effects=Dropdown("Effects",display,new Vector2(220,10),new[]{"Thấp","Vừa","Cao"});
            controller.screenShake=Toggle("Screen Shake",display,"Rung màn hình",new Vector2(-260,-70));
            controller.applyDisplay=Button("Apply Display",display,"Thử chế độ hiển thị",new Vector2(420,48),new Vector2(220,-160));
            Label("Display Help",display,"Thay đổi độ phân giải cần xác nhận trong 15 giây.",new Vector2(960,50),new Vector2(0,-240),22);
            BuildBindings(controller,controller.pages[2].transform);
            controller.status=Label("Status",panel,"",new Vector2(1020,50),new Vector2(0,-380),20);
            var confirmation=Rect("Display Confirmation",panel,new Vector2(1080,160),new Vector2(0,-220));Paint(confirmation,Surface);
            controller.confirmation=confirmation.gameObject;
            controller.confirmationText=Label("Countdown",confirmation,"",new Vector2(1000,50),new Vector2(0,40),24);
            controller.keepDisplay=Button("Keep",confirmation,"Giữ thay đổi",new Vector2(300,44),new Vector2(-170,-35));
            controller.revertDisplay=Button("Revert",confirmation,"Hoàn tác",new Vector2(300,44),new Vector2(170,-35));
            var overlay=Rect("Rebind Blocker",root,Vector2.zero,Vector2.zero);Stretch(overlay);Paint(overlay,new Color(0,0,0,.95f));
            controller.rebindOverlay=overlay.gameObject;
            controller.rebindText=Label("Prompt",overlay,"",new Vector2(950,120),new Vector2(0,60),30);controller.rebindText.alignment=TextAlignmentOptions.Center;
            controller.cancelRebind=Button("Cancel",overlay,"Hủy đổi phím",new Vector2(340,55),new Vector2(0,-70));
            confirmation.gameObject.SetActive(false);overlay.gameObject.SetActive(false);
            controller.pages[1].SetActive(false);controller.pages[2].SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root.gameObject,PrefabPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root.gameObject); }
    }

    private static void BuildBindings(GameSettingsPanel controller,Transform page)
    {
        Label("Help",page,"Chọn phím để đổi · Escape luôn hủy · Không gán phím trùng",new Vector2(1000,44),new Vector2(0,260),21);
        controller.resetAll=Button("Reset All",page,"Khôi phục tất cả",new Vector2(300,44),new Vector2(350,-272));
        var viewport=Rect("Viewport",page,new Vector2(1020,470),new Vector2(0,-5));Paint(viewport,new Color(.04f,.06f,.09f,.9f));viewport.gameObject.AddComponent<RectMask2D>();
        var content=Rect("Binding Rows",viewport,new Vector2(1000,100),Vector2.zero);content.anchorMin=new Vector2(0,1);content.anchorMax=new Vector2(1,1);content.pivot=new Vector2(.5f,1);content.anchoredPosition=Vector2.zero;
        var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;scroll.scrollSensitivity=35;
        var input=AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Game/Resources/GameInput.inputactions");
        var rows=new List<GameSettingsPanel.BindingRow>();
        foreach(var action in input)
        {
            if(action.name=="Cancel"||action.name=="Point"||action.name=="Scroll"||action.name.StartsWith("AssignSkill")||action.name.EndsWith("Target"))continue;
            for(int index=0;index<action.bindings.Count;index++)
            {
                var binding=action.bindings[index];if(binding.isComposite)continue;
                float y=-28-rows.Count*54;
                string id=action.actionMap.name+"/"+action.name;
                Label("Action "+rows.Count,content,GameSettingsPanel.DisplayAction(action.name)+(binding.isPartOfComposite?" · "+GameSettingsPanel.DisplayAction(binding.name): index>0?" · phụ":""),new Vector2(500,42),new Vector2(-230,y),21).rectTransform.anchorMin=new Vector2(.5f,1);
                var label=content.GetChild(content.childCount-1).GetComponent<RectTransform>();label.anchorMax=new Vector2(.5f,1);label.anchoredPosition=new Vector2(-230,y);
                var button=Button("Bind "+rows.Count,content,"",new Vector2(280,42),new Vector2(170,y));var br=(RectTransform)button.transform;br.anchorMin=br.anchorMax=new Vector2(.5f,1);br.anchoredPosition=new Vector2(170,y);
                var reset=Button("Reset "+rows.Count,content,"Reset",new Vector2(120,42),new Vector2(400,y));var rr=(RectTransform)reset.transform;rr.anchorMin=rr.anchorMax=new Vector2(.5f,1);rr.anchoredPosition=new Vector2(400,y);
                rows.Add(new GameSettingsPanel.BindingRow{action=id,bindingIndex=index,value=button.GetComponentInChildren<TMP_Text>(),change=button,reset=reset});
            }
        }
        content.sizeDelta=new Vector2(0,rows.Count*54+10);controller.bindingRows=rows.ToArray();scroll.verticalNormalizedPosition=1;
    }

    private static string ActionName(string id)
    {
        var labels=new Dictionary<string,string>{{"Move","Di chuyển"},{"Attack","Đánh thường"},{"WeaponSkill","Chiêu vũ khí"},{"Interact","Tương tác"},{"Sprint","Chạy"},{"Dodge","Né"},{"Jump","Nhảy"},{"SwapWeapon","Đổi vũ khí"},{"Inventory","Túi đồ"},{"Character","Nhân vật"},{"Map","Bản đồ"},{"Pause","Tạm dừng"}};
        if(labels.TryGetValue(id,out string value))return value;
        return id.StartsWith("Skill")?"Kỹ năng "+id.Substring(5):id.StartsWith("QuickItem")?"Vật phẩm nhanh "+id.Substring(9):id;
    }

    [MenuItem("Dungeon Merchant/Foundation/Install In Build Scenes")]
    public static void InstallInBuildScenes()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Use Edit Mode.");
        for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)
            if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Save your scene edits before installation.");
        CreateMissingAssets();
        var setup=EditorSceneManager.GetSceneManagerSetup();
        try
        {
            foreach(var entry in EditorBuildSettings.scenes.Where(s=>s.enabled))
            {
                var scene=EditorSceneManager.OpenScene(entry.path,OpenSceneMode.Single);
                var roots=scene.GetRootGameObjects();
                var serializedOwners=roots.SelectMany(r=>r.GetComponentsInChildren<MonoBehaviour>(true)).Where(c=>c is Cainos.PixelArtTopDown_Basic.HubMenuHotkeys || c is DungeonOverlayUI).ToArray();
                foreach(var owner in serializedOwners)
                {
                    var serialized=new SerializedObject(owner);var property=serialized.FindProperty("settingsPanel");
                    var panel=property!=null?property.objectReferenceValue as GameObject:null;
                    if(panel==null||panel.GetComponentInChildren<GameSettingsPanel>(true)!=null)continue;
                    foreach(Transform child in panel.transform)child.gameObject.SetActive(false);
                    var legacy=panel.GetComponent<SkillEffectsSettings>();if(legacy!=null)UnityEngine.Object.DestroyImmediate(legacy);
                    var view=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath),panel.transform);
                    Stretch((RectTransform)view.transform);
                }
                foreach(var system in roots.SelectMany(r=>r.GetComponentsInChildren<EventSystem>(true)))
                {
                    var legacy=system.GetComponent<StandaloneInputModule>();if(legacy!=null)UnityEngine.Object.DestroyImmediate(legacy);
                    var module=system.GetComponent<InputSystemUIInputModule>()??system.gameObject.AddComponent<InputSystemUIInputModule>();
                    if(module.actionsAsset==null)module.AssignDefaultActions();
                }
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
        }
        finally {EditorSceneManager.RestoreSceneManagerSetup(setup);}
        AssetDatabase.SaveAssets();
    }
}
