using UnityEngine;

namespace DungeonMerchant.Player
{
    [CreateAssetMenu(menuName = "Dungeon Merchant/Skills/Testing Settings")]
    public sealed class SkillTestingSettings : ScriptableObject
    {
        [Tooltip("Use zero cooldown for every skill/spell while testing. Applies in the Editor and player builds.")]
        public bool disableSkillCooldowns;
        [Tooltip("Use zero mana and stamina costs for every skill/spell while testing. Applies in the Editor and player builds.")]
        public bool disableSkillResourceCosts;

        private static SkillTestingSettings current;
        public static bool NoCooldowns
        {
            get
            {
                if (current == null) current = Resources.Load<SkillTestingSettings>("SkillTestingSettings");
                return current != null && current.disableSkillCooldowns;
            }
        }

        public static bool NoResourceCosts
        {
            get
            {
                if (current == null) current = Resources.Load<SkillTestingSettings>("SkillTestingSettings");
                return current != null && current.disableSkillResourceCosts;
            }
        }

#if UNITY_EDITOR
        private const string MenuPath = "Dungeon Merchant/Skills/Testing/Disable Skill Cooldowns";
        private const string ResourceMenuPath = "Dungeon Merchant/Skills/Testing/Disable Skill Resource Costs";
        [UnityEditor.MenuItem(MenuPath)]
        private static void ToggleCooldowns() { Toggle(false); }
        [UnityEditor.MenuItem(ResourceMenuPath)]
        private static void ToggleResourceCosts() { Toggle(true); }
        private static void Toggle(bool resourceCosts)
        {
            const string path = "Assets/Game/Resources/SkillTestingSettings.asset";
            var settings = UnityEditor.AssetDatabase.LoadAssetAtPath<SkillTestingSettings>(path);
            if (settings == null)
            {
                settings = CreateInstance<SkillTestingSettings>();
                UnityEditor.AssetDatabase.CreateAsset(settings, path);
            }
            if (resourceCosts) settings.disableSkillResourceCosts = !settings.disableSkillResourceCosts;
            else settings.disableSkillCooldowns = !settings.disableSkillCooldowns;
            current = settings;
            UnityEditor.EditorUtility.SetDirty(settings);
            UnityEditor.AssetDatabase.SaveAssets();
        }
        [UnityEditor.MenuItem(MenuPath, true)]
        private static bool ValidateToggle()
        {
            UnityEditor.Menu.SetChecked(MenuPath, NoCooldowns);
            return true;
        }
        [UnityEditor.MenuItem(ResourceMenuPath, true)]
        private static bool ValidateResourceToggle()
        {
            UnityEditor.Menu.SetChecked(ResourceMenuPath, NoResourceCosts);
            return true;
        }
#endif
    }
}
