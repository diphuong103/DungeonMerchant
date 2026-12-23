using DungeonMerchant.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DungeonMerchant.Editor
{
    /// <summary>
    /// Re-skins the menu hubs (Settings, dungeon Pause / Game Over / Victory) with the crisp HubRefresh
    /// pixel-art kit: gold bevel buttons, steel key caps, framed lists and dialogs. Safe to run repeatedly.
    /// </summary>
    public static class HubButtonSkin
    {
        private const string Kit = "Assets/Game/Art/UI/HubRefresh/";
        private const string SettingsPrefab = "Assets/Game/Prefabs/UI/GameSettings.prefab";
        private const string OverlayPrefab = "Assets/Game/Prefabs/UI/PF_DungeonOverlayUI.prefab";
        private const string Level2Scene = "Assets/Game/Scenes/Gameplay/level2_v2.unity";

        private static readonly Color Label = new Color32(0xF0, 0xE6, 0xD2, 0xFF);
        private static readonly Color Gold = new Color32(0xF2, 0xC4, 0x66, 0xFF);
        private static readonly Color Danger = new Color32(0xF2, 0x8C, 0x7C, 0xFF);

        private sealed class Kitset
        {
            public Sprite button, hover, pressed, keyCap, list, dialog, bar, knob, banner, window;
        }

        [MenuItem("Dungeon Merchant/UI/Apply Hub Button Skin")]
        public static void ApplyAll()
        {
            var kit = LoadKit();
            if (kit == null) return;

            EditPrefab(SettingsPrefab, root => SkinSettings(root.transform, kit));
            EditPrefab(OverlayPrefab, root => SkinOverlay(root.transform, kit));
            SkinSceneSettingsCopy(Level2Scene, kit);
            AssetDatabase.SaveAssets();
            Debug.Log("[HubButtonSkin] Settings, dungeon overlay and level2_v2 settings re-skinned.");
        }

        private static Kitset LoadKit()
        {
            var kit = new Kitset
            {
                button = Load("HUD/button_normal_9slice"),
                hover = Load("HUD/button_highlight_9slice"),
                pressed = Load("HUD/button_pressed_9slice"),
                keyCap = Load("HUD/bar_bg_9slice"),
                // Hotbar/panel_9slice_24's declared border does not match its art; the steel inset slices cleanly.
                list = Load("CharacterInfo/inner_panel_9slice"),
                dialog = Load("HUD/hud_panel_9slice"),
                bar = Load("HUD/bar_bg_9slice"),
                knob = Load("Hotbar/keybind_badge"),
                banner = Load("CharacterInfo/title_banner_9slice"),
                window = Load("CharacterInfo/window_frame_9slice"),
            };
            if (kit.button == null || kit.hover == null || kit.pressed == null)
            {
                Debug.LogError("[HubButtonSkin] HubRefresh button sprites are missing under " + Kit);
                return null;
            }
            return kit;
        }

        private static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Kit + name + ".png");

        private static void EditPrefab(string path, System.Action<GameObject> edit)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                edit(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void SkinSceneSettingsCopy(string path, Kitset kit)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            bool wasOpen = scene.IsValid() && scene.isLoaded;
            if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            bool changed = false;
            foreach (GameObject go in scene.GetRootGameObjects())
            foreach (GameSettingsPanel panel in go.GetComponentsInChildren<GameSettingsPanel>(true))
            {
                // Prefab instances already follow GameSettings.prefab.
                if (PrefabUtility.IsPartOfPrefabInstance(panel)) continue;
                SkinSettings(panel.transform, kit);
                changed = true;
            }
            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }

        // ------------------------------------------------------------------ settings hub

        private static void SkinSettings(Transform root, Kitset kit)
        {
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                string n = button.name;
                bool keyCap = n.StartsWith("Bind ");
                SkinButton(button, keyCap ? kit.keyCap : kit.button, kit);
                Color color = n == "Confirm Quit" ? Danger : n == "Confirm Title" ? Gold : Label;
                SetLabel(button.transform, color);
            }

            var panel = root.GetComponent<GameSettingsPanel>();
            if (panel != null)
            {
                var so = new SerializedObject(panel);
                so.FindProperty("tabActiveSprite").objectReferenceValue = kit.hover;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            foreach (Slider slider in root.GetComponentsInChildren<Slider>(true))
            {
                if (slider.GetComponentInParent<TMP_Dropdown>(true) != null) continue;
                SetImage(slider.GetComponent<Image>(), kit.bar, Image.Type.Sliced);
                if (slider.handleRect != null)
                {
                    var knob = slider.handleRect.GetComponent<Image>();
                    SetImage(knob, kit.knob, Image.Type.Simple);
                    knob.preserveAspect = true;
                    slider.handleRect.sizeDelta = new Vector2(36f, slider.handleRect.sizeDelta.y);
                }
                if (slider.fillRect != null)
                {
                    // Keep the gold fill inside the bar's bevel.
                    // The slider drives the fill's x anchors; its offsets are ours to inset.
                    var area = slider.fillRect.parent as RectTransform;
                    RectTransform target = area != null && area != slider.transform ? area : slider.fillRect;
                    target.offsetMin = new Vector2(6f, 7f);
                    target.offsetMax = new Vector2(target == slider.fillRect ? 0f : -6f, -7f);
                }
            }

            foreach (Toggle toggle in root.GetComponentsInChildren<Toggle>(true))
            {
                if (toggle.GetComponentInParent<TMP_Dropdown>(true) != null) continue;
                Transform box = toggle.transform.Find("Box");
                if (box == null) continue;
                SetImage(box.GetComponent<Image>(), kit.button, Image.Type.Sliced);
                Transform check = box.Find("Check");
                if (check != null) ((RectTransform)check).sizeDelta = new Vector2(12f, 12f);
            }

            foreach (TMP_Dropdown dropdown in root.GetComponentsInChildren<TMP_Dropdown>(true))
                SkinDropdown(dropdown, kit);

            SkinPanel(root, "Viewport", kit.list);
            SkinPanel(root, "Display Confirmation", kit.dialog);
            SkinPanel(root, "Quit Confirmation", kit.dialog);
            AddBanner(root.Find("Window"), "Title", kit.banner, new Vector2(440f, 64f));
        }

        private static void SkinDropdown(TMP_Dropdown dropdown, Kitset kit)
        {
            SetImage(dropdown.GetComponent<Image>(), kit.button, Image.Type.Sliced);
            dropdown.transition = Selectable.Transition.SpriteSwap;
            dropdown.spriteState = new SpriteState { highlightedSprite = kit.hover, pressedSprite = kit.pressed };
            if (dropdown.captionText != null)
            {
                dropdown.captionText.color = Label;
                // Clear the bevel on the left.
                var caption = dropdown.captionText.rectTransform;
                caption.offsetMin = new Vector2(Mathf.Max(caption.offsetMin.x, 16f), caption.offsetMin.y);
            }

            Transform arrow = dropdown.transform.Find("Arrow");
            if (arrow != null)
            {
                // A small gold diamond reads as the drop marker without a glyph the font may lack.
                var rt = (RectTransform)arrow;
                rt.sizeDelta = new Vector2(10f, 10f);
                rt.localRotation = Quaternion.Euler(0f, 0f, 45f);
                var img = arrow.GetComponent<Image>();
                img.sprite = null;
                img.color = Gold;
            }

            if (dropdown.template != null)
            {
                SetImage(dropdown.template.GetComponent<Image>(), kit.list, Image.Type.Sliced);
                foreach (Toggle item in dropdown.template.GetComponentsInChildren<Toggle>(true))
                {
                    // Rows were 20 units tall under 22 pt text, so options overlapped.
                    const float rowHeight = 36f;
                    var itemRect = (RectTransform)item.transform;
                    itemRect.sizeDelta = new Vector2(itemRect.sizeDelta.x, rowHeight);
                    if (itemRect.parent is RectTransform content)
                        content.sizeDelta = new Vector2(content.sizeDelta.x, rowHeight);
                    if (item.transform.Find("Item Checkmark") is RectTransform mark)
                    {
                        mark.anchorMin = mark.anchorMax = new Vector2(0f, 0.5f);
                        mark.pivot = new Vector2(0.5f, 0.5f);
                        mark.anchoredPosition = new Vector2(18f, 0f);
                        mark.sizeDelta = new Vector2(10f, 10f);
                        mark.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    }
                    if (item.transform.Find("Item Label") is RectTransform itemLabel)
                        itemLabel.offsetMin = new Vector2(Mathf.Max(itemLabel.offsetMin.x, 34f), itemLabel.offsetMin.y);
                    Transform bg = item.transform.Find("Item Background");
                    if (bg != null) bg.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
                    var colors = item.colors;
                    colors.normalColor = new Color(1f, 1f, 1f, 0f);
                    colors.highlightedColor = new Color32(0xF2, 0xC4, 0x66, 0x55);
                    colors.pressedColor = new Color32(0xF2, 0xC4, 0x66, 0x88);
                    colors.selectedColor = new Color32(0xF2, 0xC4, 0x66, 0x33);
                    item.colors = colors;
                    Transform check = item.transform.Find("Item Checkmark");
                    if (check != null) check.GetComponent<Image>().color = Gold;
                    var label = item.GetComponentInChildren<TMP_Text>(true);
                    if (label != null) label.color = Label;
                }
                foreach (Scrollbar bar in dropdown.template.GetComponentsInChildren<Scrollbar>(true))
                {
                    SetImage(bar.GetComponent<Image>(), kit.bar, Image.Type.Sliced);
                    if (bar.handleRect != null) SetImage(bar.handleRect.GetComponent<Image>(), kit.keyCap, Image.Type.Sliced);
                }
            }
        }

        // ------------------------------------------------------------------ dungeon overlay

        private static void SkinOverlay(Transform root, Kitset kit)
        {
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                // The nested settings prefab is skinned through its own asset.
                if (button.GetComponentInParent<GameSettingsPanel>(true) != null) continue;
                SkinButton(button, kit.button, kit);
            }
            foreach (Image image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.GetComponentInParent<GameSettingsPanel>(true) != null || image.sprite == null) continue;
                if (image.sprite.name.StartsWith("panel_9slice")) SetImage(image, kit.window, Image.Type.Sliced);
                else if (image.sprite.name.StartsWith("panel_frame_only")) SetImage(image, kit.banner, Image.Type.Sliced);
            }
        }

        // ------------------------------------------------------------------ helpers

        private static void SkinButton(Button button, Sprite normal, Kitset kit)
        {
            SetImage(button.image != null ? button.image : button.GetComponent<Image>(), normal, Image.Type.Sliced);
            button.transition = Selectable.Transition.SpriteSwap;
            // No selected sprite: a clicked button must not stay lit after the mouse leaves.
            button.spriteState = new SpriteState { highlightedSprite = kit.hover, pressedSprite = kit.pressed };
        }

        private static void SetImage(Image image, Sprite sprite, Image.Type type)
        {
            if (image == null || sprite == null) return;
            image.sprite = sprite;
            image.type = type;
            image.color = Color.white;
            image.pixelsPerUnitMultiplier = 1f;
            image.fillCenter = true;
        }

        private static void SetLabel(Transform button, Color color)
        {
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.color = color;
        }

        private static void SkinPanel(Transform root, string name, Sprite sprite)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name && t.GetComponent<Button>() == null && t.GetComponentInParent<TMP_Dropdown>(true) == null)
                    SetImage(t.GetComponent<Image>(), sprite, Image.Type.Sliced);
        }

        private static void AddBanner(Transform window, string titleName, Sprite banner, Vector2 size)
        {
            if (window == null || banner == null) return;
            var title = window.Find(titleName) as RectTransform;
            if (title == null) return;
            var rt = window.Find("Title Banner") as RectTransform;
            if (rt == null)
            {
                var go = new GameObject("Title Banner", typeof(RectTransform), typeof(Image));
                rt = (RectTransform)go.transform;
                rt.SetParent(window, false);
            }
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            // localPosition is the pivot in parent space: move from the title's pivot to its centre.
            Vector2 center = (Vector2)title.localPosition + Vector2.Scale(new Vector2(0.5f, 0.5f) - title.pivot, title.rect.size);
            rt.localPosition = center;
            // Draw behind the title (only move it when it currently sits in front).
            if (rt.GetSiblingIndex() > title.GetSiblingIndex()) rt.SetSiblingIndex(title.GetSiblingIndex());
            var img = rt.GetComponent<Image>();
            SetImage(img, banner, Image.Type.Sliced);
            img.raycastTarget = false;
        }
    }
}
