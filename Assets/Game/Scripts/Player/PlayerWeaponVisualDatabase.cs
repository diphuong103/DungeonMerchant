using System;
using UnityEngine;

namespace DungeonMerchant.Player
{
    public enum PlayerWeaponKind
    {
        Unarmed = 0,
        Sword = 1,
        Bow = 2
    }

    [Serializable]
    public sealed class WeaponVisualProfile
    {
        public string itemId;
        public string displayName;
        public PlayerWeaponKind weaponKind = PlayerWeaponKind.Sword;
        [Tooltip("16 sprites: 4 rows (Down 0..3, Left 4..7, Right 8..11, Up 12..15).")]
        public Sprite[] walk4Dir;
        [Tooltip("32 sprites (4 dirs x 8 frames) for Sword/4-dir Bow, or 8 sprites (1-dir right) for Bow.")]
        public Sprite[] attackSprites;
        [Tooltip("8 sprites for death/fall animation with this weapon.")]
        public Sprite[] fallSprites;
        [Tooltip("8 sprites for jump animation with this weapon (optional).")]
        public Sprite[] jumpSprites;
        [Min(1)]
        public int arrowPierceCount = 1;
        public Color arrowTint = Color.white;
        public Sprite customArrowSprite;
    }

    [CreateAssetMenu(fileName = "PlayerWeaponVisualDatabase", menuName = "Dungeon Merchant/Player/Weapon Visual Database")]
    public sealed class PlayerWeaponVisualDatabase : ScriptableObject
    {
        [Header("Base (Unarmed) Animations")]
        [Tooltip("16 sprites: Down 0..3, Left 4..7, Right 8..11, Up 12..15.")]
        public Sprite[] baseWalk4Dir;
        public Sprite[] baseIdle;
        public Sprite[] basePunch;
        public Sprite[] baseDodge;
        public Sprite[] baseHurt;
        public Sprite[] baseFall;
        public Sprite[] baseCast;

        [Header("Weapon Profiles (4 Swords + 4 Bows)")]
        public WeaponVisualProfile[] weaponProfiles = Array.Empty<WeaponVisualProfile>();

        public WeaponVisualProfile FindProfile(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId) || weaponProfiles == null)
                return null;

            string trimmed = itemId.Trim();
            for (int i = 0; i < weaponProfiles.Length; i++)
            {
                WeaponVisualProfile profile = weaponProfiles[i];
                if (profile != null &&
                    !string.IsNullOrWhiteSpace(profile.itemId) &&
                    string.Equals(profile.itemId.Trim(), trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    return profile;
                }
            }

            return null;
        }
    }
}
