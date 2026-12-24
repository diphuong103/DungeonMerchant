using UnityEngine;
using UnityEngine.UI;
using DungeonMerchant.Enemies;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FourSeasonsWorld
{
    /// <summary>North-up terrain map baked from the actual Gameplay scene, with world-space markers.</summary>
    public sealed class SeasonalMinimap : MonoBehaviour
    {
        public Texture2D terrain;
        public Vector2 worldMin = new Vector2(-101,-97), worldSize = new Vector2(200,200);
        [Header("Hub Refresh artwork")]
        [SerializeField] private Sprite minimapMask;
        [SerializeField] private Sprite minimapFrame;
        [SerializeField] private Sprite bigMapFrame;
        [SerializeField] private Sprite playerIcon;
        [SerializeField] private Sprite portalIcon;
        [SerializeField] private Sprite questIcon;
        [Header("Canvas objects, saved in the scene. Missing ones are rebuilt at startup.")]
        [SerializeField] private Canvas canvas;
        [SerializeField] private RectTransform panel, playerMarker;
        [SerializeField] private RawImage map;
        [SerializeField] private Image panelImage, frameImage;
        [SerializeField] private Mask circularMask;
        [SerializeField] private Text heading;
        private Transform player;
        private Cainos.PixelArtTopDown_Basic.TopDownCharacterController playerController;
        private bool expanded;
        private readonly System.Collections.Generic.List<RectTransform> markers = new System.Collections.Generic.List<RectTransform>();
        private readonly System.Collections.Generic.List<Vector2> points = new System.Collections.Generic.List<Vector2>();
        private readonly System.Collections.Generic.Dictionary<int,string> campRegions = new System.Collections.Generic.Dictionary<int,string>();
        private readonly System.Collections.Generic.Dictionary<int,string> campQuestIds = new System.Collections.Generic.Dictionary<int,string>();
        private readonly System.Collections.Generic.List<Image> markerImages = new System.Collections.Generic.List<Image>();
        private readonly System.Collections.Generic.List<EnemyBrain> mapEnemies = new System.Collections.Generic.List<EnemyBrain>();
        private readonly System.Collections.Generic.List<RectTransform> enemyMarkers = new System.Collections.Generic.List<RectTransform>();
        private static Sprite enemyDotSprite;
        private float nextEnemyRefreshAt;
        private SeasonalDiscoveryProgress discovery;
        private PlayerQuestLog quests;
        private string headingRegion;
        private bool headingExpanded;
        private float headingRefreshAt;
        public Vector2 WorldToUV(Vector2 p) => new Vector2((p.x-worldMin.x)/worldSize.x,(p.y-worldMin.y)/worldSize.y);
        void Start()
        {
            if(canvas==null)Build();
            AddMarkers();
            EnableClickToggle();
            Layout();
        }
        // [TÌM] click minimap mở bản đồ lớn | [TIM] click minimap mo ban do lon
        // Mô tả: Cho phép click chuột vào minimap để mở bản đồ lớn (click lần nữa để thu nhỏ), giống phím Map (N).
        void EnableClickToggle()
        {
            if(canvas.GetComponent<GraphicRaycaster>()==null)canvas.gameObject.AddComponent<GraphicRaycaster>();
            map.raycastTarget=true;
            var button=map.GetComponent<Button>();
            if(button==null)button=map.gameObject.AddComponent<Button>();
            button.transition=Selectable.Transition.None;
            var navigation=button.navigation;navigation.mode=Navigation.Mode.None;button.navigation=navigation;
            button.onClick.RemoveListener(ToggleExpanded);
            button.onClick.AddListener(ToggleExpanded);
        }
        // Mô tả: Mở/thu bản đồ lớn.
        public void ToggleExpanded(){expanded=!expanded;Layout();}
        [ContextMenu("Create Editable Minimap")]
        void Build()
        {
            var go=new GameObject("Seasonal Minimap Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            go.transform.SetParent(transform,false);canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=10;
            var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
            panel=Rect("Map",go.transform,new Vector2(256,256));
            panelImage=panel.gameObject.AddComponent<Image>();panelImage.sprite=minimapMask;panelImage.raycastTarget=false;
            circularMask=panel.gameObject.AddComponent<Mask>();circularMask.showMaskGraphic=false;
            var mapRect=Rect("Terrain",panel,Vector2.zero);
            mapRect.anchorMin=Vector2.zero;mapRect.anchorMax=Vector2.one;mapRect.offsetMin=mapRect.offsetMax=Vector2.zero;
            map=mapRect.gameObject.AddComponent<RawImage>();map.texture=terrain;map.raycastTarget=false;
            heading=Label("Heading",go.transform); heading.rectTransform.anchorMin=heading.rectTransform.anchorMax=new Vector2(1,1);heading.rectTransform.pivot=new Vector2(1,1);
            heading.rectTransform.sizeDelta=new Vector2(310,30);heading.rectTransform.anchoredPosition=new Vector2(-24,-18);
            playerMarker=Rect("Player",panel,new Vector2(14,14));var image=playerMarker.gameObject.AddComponent<Image>();image.sprite=playerIcon;image.color=Color.white;image.raycastTarget=false;
            var frameRect=Rect("Map Frame",go.transform,new Vector2(264,264));
            frameImage=frameRect.gameObject.AddComponent<Image>();frameImage.sprite=minimapFrame;frameImage.raycastTarget=false;
            Layout();
        }
        // Landmarks follow the steles and camps found in the scene, so they stay generated.
        void AddMarkers()
        {
            foreach(var stele in Object.FindObjectsByType<Cainos.PixelArtTopDown_Basic.SteleInteractable>(FindObjectsSortMode.None)) Marker(stele.transform.position,new Color(1,.8f,.3f),null);
            foreach(var p in new[]{new Vector2(-76.1f,90.6f),new Vector2(75,84),new Vector2(75.5f,-67),new Vector2(-58,-58)})Marker(p,Color.white,portalIcon);
            var world=Object.FindFirstObjectByType<OutdoorCampController>();
            if(world!=null && world.definition!=null)foreach(var camp in world.definition.camps)
            {campRegions[markers.Count]=camp.region;campQuestIds[markers.Count]="bounty_outdoor_"+camp.region.ToLowerInvariant();Marker(camp.center,camp.enemies.Length==1?new Color(1,.4f,.2f):new Color(1,.7f,.4f),questIcon);}
            playerMarker.SetAsLastSibling();
        }
        static RectTransform Rect(string name,Transform parent,Vector2 size)
        {
            var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;r.sizeDelta=size;return r;
        }
        static Text Label(string name,Transform parent)
        {
            var r=Rect(name,parent,new Vector2(300,30));var t=r.gameObject.AddComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.fontSize=18;t.alignment=TextAnchor.MiddleLeft;t.color=Color.white;t.raycastTarget=false;return t;
        }
        void Marker(Vector2 p,Color color,Sprite sprite)
        {var r=Rect("Landmark",panel,new Vector2(sprite!=null?14:6,sprite!=null?14:6));var i=r.gameObject.AddComponent<Image>();i.sprite=sprite;i.color=color;i.raycastTarget=false;markers.Add(r);markerImages.Add(i);points.Add(p);}
        void Layout()
        {
            panel.anchorMin=panel.anchorMax=expanded?new Vector2(.5f,.5f):new Vector2(1,1);
            panel.pivot=expanded?new Vector2(.5f,.5f):new Vector2(1,1);
            panel.anchoredPosition=expanded?new Vector2(0,60):new Vector2(-24,-52);
            panel.sizeDelta=Vector2.one*(expanded?620:256);
            playerMarker.sizeDelta=Vector2.one*(expanded?30f:22f);
            circularMask.enabled=!expanded;
            panelImage.enabled=!expanded;
            var frameRect=(RectTransform)frameImage.transform;
            frameRect.anchorMin=panel.anchorMin;frameRect.anchorMax=panel.anchorMax;frameRect.pivot=panel.pivot;
            frameRect.anchoredPosition=panel.anchoredPosition;
            frameRect.sizeDelta=panel.sizeDelta+Vector2.one*(expanded?24:8);
            frameImage.sprite=expanded?bigMapFrame:minimapFrame;
            frameImage.type=expanded?Image.Type.Sliced:Image.Type.Simple;
            frameImage.fillCenter=false;
            // [TÌM] chữ tiêu đề minimap đè viền | [TIM] chu tieu de minimap de vien
            // Small map: the caption sits under the disc (it used to overlap the frame's top), centred on it.
            heading.rectTransform.anchorMin=heading.rectTransform.anchorMax=expanded?new Vector2(.5f,.5f):new Vector2(1,1);
            heading.rectTransform.pivot=expanded?new Vector2(.5f,0):new Vector2(.5f,1);
            heading.rectTransform.anchoredPosition=expanded?new Vector2(0,390):new Vector2(-24-128,-52-256-8);
            heading.rectTransform.sizeDelta=new Vector2(expanded?620:300,26);
            heading.alignment=TextAnchor.MiddleCenter;
            heading.fontSize=expanded?22:17;
            if(heading.GetComponent<Outline>()==null){var outline=heading.gameObject.AddComponent<Outline>();outline.effectColor=new Color(0,0,0,.85f);outline.effectDistance=new Vector2(1.5f,-1.5f);}
        }
        void Update()
        {
            if(canvas==null)return;
            bool blocked=DungeonMerchant.Core.WorldInputGate.Blocked;
            canvas.enabled=!blocked;
            if(blocked)return;
            bool toggle=DungeonMerchant.Core.GameInputService.UIPressed("Map");
            if(toggle)ToggleExpanded();
            if(player==null)
            {
                var go=GameObject.FindGameObjectWithTag("Player");
                if(go!=null){player=go.transform;playerController=go.GetComponent<Cainos.PixelArtTopDown_Basic.TopDownCharacterController>();discovery=go.GetComponent<SeasonalDiscoveryProgress>();quests=go.GetComponent<PlayerQuestLog>();}
            }
            if(player==null)return;
            Vector2 uv=WorldToUV(player.position);
            float span=expanded?1:.28f;
            Vector2 origin=expanded?Vector2.zero:new Vector2(Mathf.Clamp(uv.x-span*.5f,0,1-span),Mathf.Clamp(uv.y-span*.5f,0,1-span));
            map.uvRect=new Rect(origin,Vector2.one*span);
            Position(playerMarker,uv,origin,span);
            Vector2 facing=playerController!=null?playerController.Facing:Vector2.down;
            playerMarker.localRotation=Quaternion.FromToRotation(Vector3.up,new Vector3(facing.x,facing.y,0f));
            UpdateEnemyMarkers(origin,span);
            for(int i=0;i<markers.Count;i++)
            {
                Vector2 markerUv=WorldToUV(points[i]);
                Vector2 markerPosition=(markerUv-origin)/span;
                bool visible=markerPosition.x>=0 && markerPosition.y>=0 && markerPosition.x<=1 && markerPosition.y<=1;
                markers[i].anchoredPosition=(markerPosition-Vector2.one*.5f)*panel.rect.width;
                if(campRegions.TryGetValue(i,out string region))
                {
                    visible=visible && discovery!=null && discovery.Contains(region);
                    bool tracked=quests!=null && quests.TrackedQuestId==campQuestIds[i];
                    markers[i].sizeDelta=Vector2.one*(tracked?11:6);
                    markerImages[i].color=tracked?Color.yellow:new Color(1,.45f,.25f);
                }
                if(markers[i].gameObject.activeSelf!=visible)markers[i].gameObject.SetActive(visible);
            }
            playerMarker.SetAsLastSibling();
            // Rebuild the heading when the region or size changes; once a second also picks up a rebound Map key.
            string playerRegion=SeasonalDiscoveryProgress.RegionAt(player.position);
            if(playerRegion!=headingRegion || expanded!=headingExpanded || Time.unscaledTime>=headingRefreshAt)
            {
                headingRegion=playerRegion;headingExpanded=expanded;headingRefreshAt=Time.unscaledTime+1f;
                heading.text=playerRegion+"  •  ["+DungeonMerchant.Core.GameInputService.Label("UI/Map")+"] "+(expanded?"Thu nhỏ":"Toàn cảnh");
            }
        }
        void Position(RectTransform marker,Vector2 uv,Vector2 origin,float span)
        {Vector2 p=(uv-origin)/span;bool visible=p.x>=0 && p.y>=0 && p.x<=1 && p.y<=1;if(marker.gameObject.activeSelf!=visible)marker.gameObject.SetActive(visible);marker.anchoredPosition=(p-Vector2.one*.5f)*panel.rect.width;}

        void UpdateEnemyMarkers(Vector2 origin,float span)
        {
            if(Time.unscaledTime>=nextEnemyRefreshAt)
            {
                nextEnemyRefreshAt=Time.unscaledTime+0.5f;
                mapEnemies.Clear();
                mapEnemies.AddRange(Object.FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None));
                while(enemyMarkers.Count<mapEnemies.Count)
                {
                    var marker=Rect("Enemy Map Dot",panel,new Vector2(9,9));
                    var image=marker.gameObject.AddComponent<Image>();
                    image.sprite=GetEnemyDotSprite();image.color=Color.red;image.raycastTarget=false;
                    enemyMarkers.Add(marker);
                }
            }

            for(int i=0;i<enemyMarkers.Count;i++)
            {
                bool active=i<mapEnemies.Count&&mapEnemies[i]!=null&&!mapEnemies[i].IsDead;
                var marker=enemyMarkers[i];
                marker.sizeDelta=Vector2.one*(expanded?14f:9f);
                if(marker.gameObject.activeSelf!=active)marker.gameObject.SetActive(active);
                if(!active)continue;
                Vector2 markerUv=WorldToUV(mapEnemies[i].transform.position);
                Vector2 position=(markerUv-origin)/span;
                bool visible=position.x>=0&&position.y>=0&&position.x<=1&&position.y<=1;
                if(marker.gameObject.activeSelf!=visible)marker.gameObject.SetActive(visible);
                marker.anchoredPosition=(position-Vector2.one*.5f)*panel.rect.width;
            }
        }

        static Sprite GetEnemyDotSprite()
        {
            if(enemyDotSprite!=null)return enemyDotSprite;
            const int size=16;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Enemy Map Dot"};
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float dx=x-7.5f,dy=y-7.5f;
                pixels[y*size+x]=dx*dx+dy*dy<=49f?new Color32(255,255,255,255):new Color32(0,0,0,0);
            }
            texture.SetPixels32(pixels);texture.Apply(false,true);
            enemyDotSprite=Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100f);
            return enemyDotSprite;
        }
    }
}
