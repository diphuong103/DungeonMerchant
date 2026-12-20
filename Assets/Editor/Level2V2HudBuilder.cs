#if UNITY_EDITOR
using DungeonMerchant.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Level2V2HudBuilder
{
    public static void Build(Scene scene)
    {
        ImportBossBarSprites();
        GameObject old = null;
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == "Level2 V2 HUD") { old = root; break; }
        if (old != null) Undo.DestroyObjectImmediate(old);

        var canvasObject = new GameObject("Level2 V2 HUD", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(Level2V2CombatHUD), typeof(Level2V2BossHealthUI));
        Undo.RegisterCreatedObjectUndo(canvasObject, "Build Level 2 HUD");
        SceneManager.MoveGameObjectToScene(canvasObject, scene);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1440f, 900f);
        scaler.matchWidthOrHeight = 0.5f;

        var serialized = new SerializedObject(canvasObject.GetComponent<Level2V2CombatHUD>());
        serialized.FindProperty("panelFrame").objectReferenceValue = LoadSprite("Assets/Game/Art/UI/HubRefresh/Hotbar/panel_9slice_24.png");
        serialized.FindProperty("skillFrame").objectReferenceValue = LoadSprite("Assets/Game/Art/UI/HubRefresh/Hotbar/slot_skill_frame.png");
        serialized.FindProperty("itemFrame").objectReferenceValue = LoadSprite("Assets/Game/Art/UI/HubRefresh/Hotbar/slot_item_frame.png");
        serialized.FindProperty("panelFrame").objectReferenceValue = LoadSprite("Assets/Game/Art/UI/HubRefresh/HUD/hud_panel_9slice.png");
        serialized.FindProperty("portrait").objectReferenceValue = LoadSprite("Assets/Game/Art/UI/HubRefresh/HUD/portrait_hiep_si.png");
        serialized.FindProperty("portraitFrame").objectReferenceValue = LoadSprite("Assets/Game/Art/UI/HubRefresh/HUD/portrait_frame.png");
        serialized.FindProperty("namePlate").objectReferenceValue = LoadSprite("Assets/Game/Art/UI/HubRefresh/Hotbar/title_plaque_small.png");
        serialized.FindProperty("barFrame").objectReferenceValue = LoadSprite("Assets/Game/Art/UI/HubRefresh/HUD/bar_bg_9slice.png");
        serialized.FindProperty("hpBarSprite").objectReferenceValue = LoadSprite("Assets/Game/Art/UI/HubRefresh/HUD/bar_fill_hp.png");
        serialized.FindProperty("mpBarSprite").objectReferenceValue = LoadSprite("Assets/Game/Art/UI/HubRefresh/HUD/bar_fill_mp.png");
        serialized.FindProperty("hotbarFrame").objectReferenceValue = LoadSprite("Assets/Game/Art/UI/HubRefresh/Hotbar/hud_bar_frame_with_gem.png");
        serialized.FindProperty("minimapFrame").objectReferenceValue = LoadSprite("Assets/Game/Art/UI/HubRefresh/MapHUD/minimap_frame.png");
        serialized.FindProperty("minimapMask").objectReferenceValue = LoadSprite("Assets/Game/Art/UI/HubRefresh/MapHUD/minimap_mask.png");
        serialized.FindProperty("playerMapIcon").objectReferenceValue = LoadSprite("Assets/Game/Art/UI/HubRefresh/MapHUD/icon_player.png");
        serialized.ApplyModifiedPropertiesWithoutUndo();

        var bossHud = canvasObject.GetComponent<Level2V2BossHealthUI>();
        if (bossHud != null)
        {
            var bossSerialized = new SerializedObject(bossHud);
            bossSerialized.FindProperty("bossFrame").objectReferenceValue = LoadSprite("Assets/Game/Art/UI/HealthBars/Boss/boss_hp_frame.png");
            bossSerialized.FindProperty("bossFillSprite").objectReferenceValue = LoadSprite("Assets/Game/Art/UI/HealthBars/Boss/boss_hp_fill.png");
            bossSerialized.FindProperty("bossBarFull").objectReferenceValue = LoadSprite("Assets/Game/Art/UI/HealthBars/Boss/Level2V2Dragon/boss_bar_full_clean.png");
            bossSerialized.FindProperty("phaseDiamondEmpty").objectReferenceValue = LoadSprite("Assets/Game/Art/UI/HealthBars/Boss/Level2V2Dragon/phase_diamond_empty.png");
            bossSerialized.FindProperty("phaseDiamondLit").objectReferenceValue = LoadSprite("Assets/Game/Art/UI/HealthBars/Boss/Level2V2Dragon/phase_diamond_lit.png");
            bossSerialized.ApplyModifiedPropertiesWithoutUndo();
        }

        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            var eventObject = new GameObject("Level2 V2 Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(eventObject, "Add UI Event System");
            SceneManager.MoveGameObjectToScene(eventObject, scene);
            var module = eventObject.GetComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }
        EditorSceneManager.MarkSceneDirty(scene);
    }

    private static Sprite LoadSprite(string path)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
        foreach (Object asset in assets)
            if (asset is Sprite sprite) return sprite;
        return null;
    }

    private static void ImportBossBarSprites()
    {
        string folder = "Assets/Game/Art/UI/HealthBars/Boss/Level2V2Dragon";
        string[] names = { "banner_left", "banner_right", "boss_bar_full", "boss_bar_full_clean", "dragon_head", "name_plate", "phase_diamond_empty", "phase_diamond_lit" };
        foreach (string name in names)
        {
            string path = folder + "/" + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            bool changed = importer.textureType != TextureImporterType.Sprite
                || importer.spriteImportMode != SpriteImportMode.Single
                || importer.filterMode != FilterMode.Bilinear
                || importer.textureCompression != TextureImporterCompression.Uncompressed
                || importer.mipmapEnabled || !importer.alphaIsTransparency
                || importer.wrapMode != TextureWrapMode.Clamp;
            if (!changed) continue;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }
    }
}
#endif
