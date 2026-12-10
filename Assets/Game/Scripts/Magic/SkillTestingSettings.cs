using UnityEngine;

namespace DungeonMerchant.Player
{
    [CreateAssetMenu(menuName = "Dungeon Merchant/Skills/Testing Settings")]
    public sealed class SkillTestingSettings : ScriptableObject
    {
        [Tooltip("Editor only: use zero cooldown while testing. Ignored in player builds.")]
        public bool disableSkillCooldowns;
        [Tooltip("Editor only: use zero mana and stamina costs. Ignored in player builds.")]
        public bool disableSkillResourceCosts;

        private static SkillTestingSettings current;
        public static bool NoCooldowns
        {
            get
            {
#if UNITY_EDITOR
                if (current == null) current = Resources.Load<SkillTestingSettings>("SkillTestingSettings");
                return current != null && current.disableSkillCooldowns;
#else
                return false;
#endif
            }
        }

        public static bool NoResourceCosts
        {
            get
            {
#if UNITY_EDITOR
                if (current == null) current = Resources.Load<SkillTestingSettings>("SkillTestingSettings");
                return current != null && current.disableSkillResourceCosts;
#else
                return false;
#endif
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
