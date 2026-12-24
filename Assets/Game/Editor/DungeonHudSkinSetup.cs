using DungeonMerchant.UI;
using UnityEditor;
using UnityEngine;

namespace DungeonMerchant.Editor
{
    /// <summary>
    /// Creates Resources/DungeonHudSkin.asset from the Hub Refresh sprites (the ones HubRefreshApply puts on the Hub),
    /// so DungeonHudSync can give the dungeon HUD the same look at runtime. Runs once automatically when missing.
    /// </summary>
    // [TÌM] tạo asset skin HUD hầm ngục | đồng bộ giao diện Hub
    // [TIM] tao asset skin hud ham nguc | dong bo giao dien hub
    [InitializeOnLoad]
    public static class DungeonHudSkinSetup
    {
        private const string AssetPath = "Assets/Game/Resources/DungeonHudSkin.asset";
        private const string Root = "Assets/Game/Art/UI/HubRefresh/";

        // Mô tả: Sau khi Editor nạp xong script, tự tạo asset skin nếu chưa có.
        static DungeonHudSkinSetup()
        {
            EditorApplication.delayCall += EnsureSkin;
        }

        // Mô tả: Chỉ tạo khi asset chưa tồn tại và Editor không ở Play Mode.
        private static void EnsureSkin()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (AssetDatabase.LoadAssetAtPath<DungeonHudSkin>(AssetPath) != null) return;
            Rebuild();
        }

        // Mô tả: Tạo (hoặc cập nhật) asset skin và gán các sprite Hub Refresh vào.
        [MenuItem("Dungeon Merchant/UI/Rebuild Dungeon HUD Skin")]
        public static void Rebuild()
        {
            DungeonHudSkin skin = AssetDatabase.LoadAssetAtPath<DungeonHudSkin>(AssetPath);
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<DungeonHudSkin>();
                AssetDatabase.CreateAsset(skin, AssetPath);
            }
            var data = new SerializedObject(skin);
            Assign(data, "panel", "HUD/hud_panel_9slice");
            Assign(data, "portrait", "HUD/portrait_hiep_si");
            Assign(data, "portraitFrame", "HUD/portrait_frame");
            Assign(data, "barBack", "HUD/bar_bg_9slice");
            Assign(data, "hpFill", "HUD/bar_fill_hp");
            Assign(data, "mpFill", "HUD/bar_fill_mp");
            Assign(data, "expFill", "HUD/bar_fill_exp");
            Assign(data, "buttonNormal", "HUD/button_normal_9slice");
            Assign(data, "buttonHighlight", "HUD/button_highlight_9slice");
            Assign(data, "buttonPressed", "HUD/button_pressed_9slice");
            Assign(data, "bagIcon", "HUD/icon_bag");
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(skin);
            AssetDatabase.SaveAssets();
            Debug.Log("[DungeonHudSkin] Hub Refresh skin saved to " + AssetPath);
        }

        // Mô tả: Nạp sprite theo tên rồi gán vào field; báo lỗi nếu thiếu sprite.
        private static void Assign(SerializedObject data, string field, string sprite)
        {
            Sprite asset = AssetDatabase.LoadAssetAtPath<Sprite>(Root + sprite + ".png");
            if (asset == null) Debug.LogWarning("[DungeonHudSkin] Missing sprite: " + Root + sprite + ".png");
            SerializedProperty property = data.FindProperty(field);
            if (property != null) property.objectReferenceValue = asset;
        }
    }
}
