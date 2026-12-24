using UnityEngine;

namespace DungeonMerchant.UI
{
    /// <summary>
    /// Hub Refresh sprites, loaded at runtime from Resources so the dungeon HUDs can share the Hub look.
    /// The asset (Resources/DungeonHudSkin) is created and filled by DungeonHudSkinSetup in the Editor.
    /// </summary>
    // [TÌM] skin HUD dùng chung | đồng bộ giao diện Hub và hầm ngục
    // [TIM] skin hud dung chung | dong bo giao dien hub va ham nguc
    [CreateAssetMenu(menuName = "Dungeon Merchant/UI/Dungeon HUD Skin", fileName = "DungeonHudSkin")]
    public sealed class DungeonHudSkin : ScriptableObject
    {
        public const string ResourceName = "DungeonHudSkin";

        [SerializeField] private Sprite panel;
        [SerializeField] private Sprite portrait;
        [SerializeField] private Sprite portraitFrame;
        [SerializeField] private Sprite barBack;
        [SerializeField] private Sprite hpFill;
        [SerializeField] private Sprite mpFill;
        [SerializeField] private Sprite expFill;
        [SerializeField] private Sprite buttonNormal;
        [SerializeField] private Sprite buttonHighlight;
        [SerializeField] private Sprite buttonPressed;
        [SerializeField] private Sprite bagIcon;

        public Sprite Panel => panel;
        public Sprite Portrait => portrait;
        public Sprite PortraitFrame => portraitFrame;
        public Sprite BarBack => barBack;
        public Sprite HpFill => hpFill;
        public Sprite MpFill => mpFill;
        public Sprite ExpFill => expFill;
        public Sprite ButtonNormal => buttonNormal;
        public Sprite ButtonHighlight => buttonHighlight;
        public Sprite ButtonPressed => buttonPressed;
        public Sprite BagIcon => bagIcon;

        // Mô tả: Nạp skin HUD từ Resources (null nếu asset chưa được tạo trong Editor).
        public static DungeonHudSkin Load() => Resources.Load<DungeonHudSkin>(ResourceName);
    }
}
