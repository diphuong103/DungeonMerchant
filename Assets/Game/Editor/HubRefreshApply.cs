using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DungeonMerchant.Editor
{
    /// <summary>Applies the D:/hub artwork to the existing, data-bound Hub UI.</summary>
    public static class HubRefreshApply
    {
        private const string Root = "Assets/Game/Art/UI/HubRefresh/";

        [MenuItem("Tools/Dungeon Merchant/Apply Hub Refresh")]
        public static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Game/Scenes/Gameplay/Gameplay.unity")
            {
                Debug.LogError("Open Gameplay.unity before applying the Hub refresh.");
                return;
            }

            var canvas = GameObject.Find("UI - Rough Frame");
            if (canvas == null)
            {
                Debug.LogError("UI - Rough Frame was not found.");
                return;
            }

            var hud = canvas.transform.Find("HUD - Player");
            if (hud != null) hud.gameObject.SetActive(true);
            Skin(hud, "", "HUD/hud_panel_9slice", Image.Type.Sliced);
            Skin(hud, "Avatar Placeholder", "HUD/portrait_hiep_si");
            var avatar = hud?.Find("Avatar Placeholder");
            if (avatar != null)
            {
                var label = avatar.Find("Avatar");
                if (label != null) label.gameObject.SetActive(false);
                var rim = avatar.Find("Hub Refresh Portrait Frame");
                if (rim == null)
                {
                    var go = new GameObject("Hub Refresh Portrait Frame", typeof(RectTransform), typeof(Image));
                    Undo.RegisterCreatedObjectUndo(go, "Add Hub portrait frame");
                    rim = go.transform;
                    rim.SetParent(avatar, false);
                    var rect = (RectTransform)rim;
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.offsetMin = new Vector2(-4, -4);
                    rect.offsetMax = new Vector2(4, 4);
                }
                Skin(rim, "", "HUD/portrait_frame");
                rim.GetComponent<Image>().raycastTarget = false;
            }
            Skin(hud, "HP Back", "HUD/bar_bg_9slice", Image.Type.Sliced);
            Skin(hud, "MP Back", "HUD/bar_bg_9slice", Image.Type.Sliced);
            Skin(hud, "EXP Back", "HUD/bar_bg_9slice");
            Skin(hud, "HP Fill", "HUD/bar_fill_hp");
            Skin(hud, "MP Fill", "HUD/bar_fill_mp");
            Skin(hud, "EXP Fill", "HUD/bar_fill_exp");

            var nav = canvas.transform.Find("HUD - Top Navigation");
            if (nav is RectTransform navRect)
            {
                Undo.RecordObject(navRect, "Place Hub navigation");
                navRect.anchorMin = navRect.anchorMax = new Vector2(0, 1);
                navRect.pivot = new Vector2(0, 1);
                navRect.anchoredPosition = new Vector2(32, -250);
            }
            Skin(nav, "", "HUD/hud_panel_9slice", Image.Type.Sliced);
            SkinButton(nav, "Button - Inventory", "HUD/button_normal_9slice", "HUD/button_highlight_9slice", "HUD/button_pressed_9slice");
            SkinButton(nav, "Button - Settings", "HUD/button_normal_9slice", "HUD/button_highlight_9slice", "HUD/button_pressed_9slice");
            Skin(nav, "Button - Inventory/Backpack Icon Body", "HUD/icon_bag");
            Skin(nav, "Button - Settings/Settings Cog Center", "HUD/icon_settings");
            HideChildren(nav?.Find("Button - Inventory/Backpack Icon Body"));
            var settingsButton = nav?.Find("Button - Settings");
            if (settingsButton != null)
                foreach (Transform child in settingsButton)
                    if (child.name.StartsWith("Gear Tooth ")) child.gameObject.SetActive(false);

            var questTracker = canvas.transform.Find("HUD - Quest Tracker");
            if (questTracker != null)
            {
                if (questTracker is RectTransform questRect)
                {
                    Undo.RecordObject(questRect, "Place Hub quest tracker");
                    questRect.anchoredPosition = new Vector2(-32, -344);
                }
                var image = questTracker.GetComponent<Image>();
                if (image == null) image = Undo.AddComponent<Image>(questTracker.gameObject);
                SetImage(image, "MapHUD/quest_panel", Image.Type.Sliced);
                image.raycastTarget = false;
            }

            var character = canvas.transform.Find("Panel - Character/Window Frame");
            Skin(character, "", "CharacterInfo/window_frame_9slice", Image.Type.Sliced);
            Skin(character, "Header", "CharacterInfo/title_banner_9slice", Image.Type.Sliced);
            Skin(character, "Character Portrait", "CharacterInfo/inner_panel_9slice", Image.Type.Sliced);
            Skin(character, "Stats Panel", "CharacterInfo/inner_panel_9slice", Image.Type.Sliced);
            Skin(character, "Character Portrait/Profile Content/Player Portrait", "HUD/portrait_hiep_si");
            SkinButton(character, "Close Button", "CharacterInfo/close_button_normal", null, "CharacterInfo/close_button_pressed");
            var closeMark = character?.Find("Close Button/Close Mark");
            if (closeMark != null) closeMark.gameObject.SetActive(false);
            var profile = character?.Find("Stats Panel/Profile Content");
            if (profile != null)
                foreach (Transform child in profile)
                    if (child.name.StartsWith("Equipment Slot - "))
                        Skin(child, "", "CharacterInfo/equip_slot_9slice", Image.Type.Sliced);

            var inventory = canvas.transform.Find("Panel - Inventory/Window Frame");
            Skin(inventory, "", "CharacterInfo/window_frame_9slice", Image.Type.Sliced);

            ApplyHotbar(canvas.transform);
            foreach (var path in new[] { "HUD - Player/HP Text", "HUD - Player/MP Text", "HUD - Quest Tracker/Quest Body", "HUD - Top Navigation/Button - Inventory/Inventory Label", "HUD - Top Navigation/Button - Settings/Settings Label" })
            {
                var label = canvas.transform.Find(path)?.GetComponent<TMPro.TMP_Text>();
                if (label == null) continue;
                Undo.RecordObject(label, "Improve Hub label readability");
                label.fontSize = 20;
                label.color = new Color(.91f, .92f, .89f, 1f);
            }

            foreach (var map in Object.FindObjectsByType<FourSeasonsWorld.SeasonalMinimap>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var serialized = new SerializedObject(map);
                SetSpriteProperty(serialized, "minimapMask", "MapHUD/minimap_mask");
                SetSpriteProperty(serialized, "minimapFrame", "MapHUD/minimap_frame");
                SetSpriteProperty(serialized, "bigMapFrame", "CharacterInfo/window_frame_9slice");
                SetSpriteProperty(serialized, "playerIcon", "MapHUD/icon_player");
                SetSpriteProperty(serialized, "portalIcon", "MapHUD/icon_portal");
                SetSpriteProperty(serialized, "questIcon", "MapHUD/icon_quest");
                serialized.ApplyModifiedProperties();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Hub Refresh applied to HUD, character/inventory panels and Seasonal Minimap.");
        }

        private static void SetSpriteProperty(SerializedObject target, string name, string sprite)
        {
            var property = target.FindProperty(name);
            if (property != null) property.objectReferenceValue = Load(sprite);
        }

        private static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Root + name + ".png");

        private static void Skin(Transform root, string path, string sprite, Image.Type type = Image.Type.Simple)
        {
            var target = string.IsNullOrEmpty(path) ? root : root?.Find(path);
            if (target == null) return;
            var image = target.GetComponent<Image>();
            if (image != null) SetImage(image, sprite, type);
        }

        private static void SetImage(Image image, string sprite, Image.Type type)
        {
            var asset = Load(sprite);
            if (asset == null)
            {
                Debug.LogError("Missing Hub Refresh sprite: " + sprite);
                return;
            }
            Undo.RecordObject(image, "Apply Hub Refresh sprite");
            image.sprite = asset;
            image.type = type;
            image.color = Color.white;
            image.preserveAspect = sprite.EndsWith("portrait_hiep_si");
            EditorUtility.SetDirty(image);
        }

        private static void SkinButton(Transform root, string path, string normal, string highlighted, string pressed)
        {
            Skin(root, path, normal, normal.EndsWith("_9slice") ? Image.Type.Sliced : Image.Type.Simple);
            var target = root?.Find(path);
            var button = target != null ? target.GetComponent<Button>() : null;
            if (button == null) return;
            Undo.RecordObject(button, "Apply Hub Refresh button sprites");
            var state = button.spriteState;
            state.highlightedSprite = highlighted != null ? Load(highlighted) : Load(normal);
            state.pressedSprite = pressed != null ? Load(pressed) : Load(normal);
            button.spriteState = state;
            button.transition = Selectable.Transition.SpriteSwap;
            EditorUtility.SetDirty(button);
        }

        private static void HideChildren(Transform root)
        {
            if (root == null) return;
            foreach (Transform child in root) child.gameObject.SetActive(false);
        }

        /// <summary>Lays out "HUD - Skills" + "HUD - Quick Items" under <paramref name="canvas"/> as the Hub hotbar.
        /// Also used for the dungeon levels (see LevelHotbarApply).</summary>
        internal const string HotbarPrefabPath = "Assets/Game/Prefabs/UI/PF_Hotbar.prefab";

        internal static void ApplyHotbar(Transform canvas)
        {
            // [TÌM] hotbar prefab PF_Hotbar | [TIM] hotbar prefab PF_Hotbar
            // The hotbar is now the shared prefab PF_Hotbar ("HUD - Hotbar"): edit it there, never overwrite it from code.
            Transform hotbarSkills = DungeonMerchant.UI.HotbarLookup.Find(canvas, "HUD - Skills");
            if (hotbarSkills != null && hotbarSkills.parent != canvas)
            {
                Debug.Log("[Hotbar] " + canvas.name + " dùng prefab " + HotbarPrefabPath + " - mở prefab đó để chỉnh, bỏ qua bố cục bằng code.");
                return;
            }
            var skills = canvas.Find("HUD - Skills") as RectTransform;
            var items = canvas.Find("HUD - Quick Items") as RectTransform;
            if (skills == null || items == null)
            {
                Debug.LogError("Both Hub hotbars must exist before applying the new frame.");
                return;
            }

            var backdrop = EnsureImage(canvas, "Hub Refresh Hotbar Frame");
            SetRect((RectTransform)backdrop.transform, new Vector2(.5f, 0), new Vector2(.5f, 0),
                new Vector2(0, 6), new Vector2(780, 185));
            SetImage(backdrop, "Hotbar/hud_bar_frame_with_gem", Image.Type.Simple);
            backdrop.raycastTarget = false;
            backdrop.transform.SetAsFirstSibling();

            var divider = EnsureImage(canvas, "Hub Refresh Hotbar Divider");
            SetRect((RectTransform)divider.transform, new Vector2(.5f, 0), new Vector2(.5f, 0),
                new Vector2(0, 88), new Vector2(14, 92));
            SetImage(divider, "Hotbar/divider_vertical", Image.Type.Simple);
            divider.raycastTarget = false;
            divider.transform.SetSiblingIndex(1);
            // The bars sit right above their frame and below every menu panel on the same canvas
            // (pause, settings, results, bag), or they would be drawn over those panels.
            skills.SetSiblingIndex(2);
            items.SetSiblingIndex(3);

            SetRect(skills, new Vector2(.5f, 0), Vector2.zero, new Vector2(-390, 6), new Vector2(380, 185));
            SetRect(items, new Vector2(.5f, 0), Vector2.zero, new Vector2(-10, 6), new Vector2(380, 185));
            MakeTransparent(skills.GetComponent<Image>());
            MakeTransparent(items.GetComponent<Image>());

            SetupTitle(skills, "Skills Title", "CHIÊU THỨC", 210);
            SetupTitle(items, "Hotbar Title", "VẬT PHẨM SỬ DỤNG", 190); // centre of the item slots (70..310)

            int[] skillX = { 90, 170, 250, 330 };
            int[] itemX = { 70, 150, 230, 310 };
            for (int i = 0; i < 4; i++)
            {
                SetupSlot(skills.Find("Skill Slot " + (i + 1)), skillX[i], "Hotbar/slot_skill_frame", "Skill Key");
                SetupSlot(items.Find("Quick Slot " + (i + 1)), itemX[i], "Hotbar/slot_item_frame", "Slot Key");
            }
        }

        private static void SetupTitle(Transform bar, string name, string caption, float x)
        {
            var title = bar.Find(name) as RectTransform;
            if (title == null) return;
            var plaque = EnsureImage(bar, "Hub Refresh Title Plaque");
            SetRect((RectTransform)plaque.transform, new Vector2(0, 0), new Vector2(.5f, .5f),
                new Vector2(x, 163), new Vector2(244, 37));
            SetImage(plaque, "Hotbar/title_plaque_large", Image.Type.Simple);
            plaque.raycastTarget = false;
            plaque.transform.SetAsFirstSibling();
            SetRect(title, Vector2.zero, new Vector2(.5f, .5f), new Vector2(x, 164), new Vector2(218, 28));
            var text = title.GetComponent<TMPro.TMP_Text>();
            if (text != null)
            {
                Undo.RecordObject(text, "Style Hub hotbar title");
                text.text = caption;
                text.margin = Vector4.zero;
                text.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                text.fontSize = 20;
                text.enableAutoSizing = false;
                text.alignment = TMPro.TextAlignmentOptions.Center;
                text.color = new Color(1f, .86f, .58f, 1f);
                text.raycastTarget = false;
            }
            title.SetAsLastSibling();
        }

        private static void SetupSlot(Transform slot, float x, string sprite, string keyName)
        {
            if (slot == null) return;
            var rect = slot as RectTransform;
            SetRect(rect, Vector2.zero, new Vector2(.5f, .5f), new Vector2(x, 80), new Vector2(72, 72));
            Skin(slot, "", sprite);
            // Explicit null check: GetComponent returns a fake-null object in the Editor, so ?? would not add one.
            var button = slot.GetComponent<Button>();
            if (button == null) button = Undo.AddComponent<Button>(slot.gameObject);
            Undo.RecordObject(button, "Style Hub hotbar slot");
            var state = button.spriteState;
            state.highlightedSprite = Load(sprite.Replace("_frame", "_selected"));
            state.pressedSprite = state.highlightedSprite;
            state.selectedSprite = state.highlightedSprite;
            button.spriteState = state;
            button.transition = Selectable.Transition.SpriteSwap;
            button.targetGraphic = slot.GetComponent<Image>();

            var icon = slot.Find("Skill Icon Placeholder") as RectTransform;
            if (icon != null)
                SetRect(icon, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(48, 48));

            var name = slot.Find("Skill Name");
            if (name != null) name.gameObject.SetActive(false);

            if (sprite.Contains("slot_item"))
            {
                var quantity = EnsureImage(slot, "Hub Refresh Quantity Badge");
                SetRect((RectTransform)quantity.transform, new Vector2(1, 0), new Vector2(.5f, .5f),
                    new Vector2(-3, 4), new Vector2(42, 19));
                SetImage(quantity, "Hotbar/quantity_badge", Image.Type.Simple);
                quantity.raycastTarget = false;
                quantity.gameObject.SetActive(false);
            }

            var badge = EnsureImage(slot, "Hub Refresh Key Badge");
            SetRect((RectTransform)badge.transform, new Vector2(0, 1), new Vector2(.5f, .5f),
                new Vector2(3, -3), new Vector2(28, 28));
            SetImage(badge, "Hotbar/keybind_badge", Image.Type.Simple);
            badge.raycastTarget = false;
            var key = slot.Find(keyName) as RectTransform;
            if (key != null)
            {
                // Badge directly under the key text. Moving the badge alone is not repeatable: on a second
                // run the badge already sits before the key and SetSiblingIndex would lift it above the text.
                badge.transform.SetSiblingIndex(key.GetSiblingIndex());
                if (badge.transform.GetSiblingIndex() > key.GetSiblingIndex())
                    key.SetSiblingIndex(badge.transform.GetSiblingIndex());
                SetRect(key, new Vector2(0, 1), new Vector2(.5f, .5f),
                    new Vector2(3, -3), new Vector2(24, 22));
                var keyText = key.GetComponent<TMPro.TMP_Text>();
                if (keyText != null)
                {
                    Undo.RecordObject(keyText, "Style Hub hotbar key");
                    keyText.fontSize = 18;
                    keyText.alignment = TMPro.TextAlignmentOptions.Center;
                    keyText.color = new Color(1f, .88f, .59f, 1f);
                }
            }
        }

        private static Image EnsureImage(Transform parent, string name)
        {
            var child = parent.Find(name);
            if (child == null)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(Image));
                Undo.RegisterCreatedObjectUndo(go, "Add Hub hotbar artwork");
                child = go.transform;
                child.SetParent(parent, false);
            }
            var image = child.GetComponent<Image>();
            return image != null ? image : Undo.AddComponent<Image>(child.gameObject);
        }

        private static void SetRect(RectTransform rect, Vector2 anchors, Vector2 pivot, Vector2 position, Vector2 size)
        {
            Undo.RecordObject(rect, "Lay out Hub hotbar");
            rect.localScale = Vector3.one;
            rect.anchorMin = anchors;
            rect.anchorMax = anchors;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            EditorUtility.SetDirty(rect);
        }

        private static void MakeTransparent(Image image)
        {
            if (image == null) return;
            Undo.RecordObject(image, "Clear old Hub hotbar background");
            image.color = Color.clear;
            image.raycastTarget = false;
        }
    }
}
