using UnityEngine;

namespace DungeonMerchant.World
{
    /// <summary>
    /// Shared "loot on the floor" look: a soft coloured glow, a dark pixel outline and a ground
    /// shadow under a bobbing icon, plus a twinkle and an optional quantity tag. Small material
    /// icons (herbs, leaves) otherwise blend into grass and floor clutter.
    /// The root keeps its own SpriteRenderer (disabled) so callers can still read its sorting layer;
    /// every visible part is a child, and only the icon moves, so the shadow stays on the ground.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GroundLootVisual : MonoBehaviour
    {
        /// <summary>Pass as iconSize to size the icon from the player sprite (scenes use different world scales).</summary>
        public const float AutoSize = 0f;
        private static readonly Color CommonGlow = new Color(1f, 0.84f, 0.38f);

        private static Sprite glowSprite;
        private static Sprite sparkleSprite;

        private Transform icon;
        private SpriteRenderer glow;
        private Transform sparkle;
        private SpriteRenderer sparkleRenderer;
        private Color glowColor;
        private float phase;
        private float sparkleAt;

        /// <summary>
        /// Glow colour for an item: warm gold for common and uncommon loot (the uncommon green would
        /// vanish on grass), the rarity colour from rare upward.
        /// </summary>
        public static Color AccentFor(ItemData item)
        {
            if (item == null || item.Rarity <= ItemRarity.Uncommon) return CommonGlow;
            return ItemSlotBadgeHelper.GetRarityColor(item.Rarity);
        }

        /// <summary>
        /// Icon size in world units: about the player's height in the dungeons and the open world
        /// (player ~1 unit) and capped in the swamp, where the player sprite is twice as tall.
        /// </summary>
        public static float SizeNearPlayer()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            var view = player != null ? player.GetComponentInChildren<SpriteRenderer>() : null;
            float height = view != null && view.sprite != null ? view.bounds.size.y : 1f;
            return Mathf.Clamp(height * 0.72f, 1.1f, 1.5f);
        }

        public static GroundLootVisual Apply(GameObject root, ItemData item, int quantity, float iconSize = AutoSize)
            => Apply(root, item != null ? item.Icon : null, AccentFor(item), quantity, iconSize);

        public static GroundLootVisual Apply(GameObject root, Sprite sprite, Color accent, int quantity, float iconSize = AutoSize)
        {
            if (root == null || sprite == null) return null;
            if (iconSize <= 0f) iconSize = SizeNearPlayer();
            var view = root.GetComponent<SpriteRenderer>();
            if (view == null) view = root.AddComponent<SpriteRenderer>();
            int layer = view.sortingLayerID;
            int order = view.sortingOrder;
            view.enabled = false;
            root.transform.localScale = Vector3.one;

            var visual = root.GetComponent<GroundLootVisual>();
            if (visual == null) visual = root.AddComponent<GroundLootVisual>();
            visual.Build(sprite, accent, Mathf.Max(1, quantity), iconSize, layer, order);
            return visual;
        }

        private void Build(Sprite sprite, Color accent, int quantity, float iconSize, int layer, int order)
        {
            for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);
            glowColor = accent;
            phase = Random.value * 10f;
            sparkleAt = Time.time + Random.Range(0.2f, 1f);

            float extent = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
            float scale = extent > 0f ? iconSize / extent : 1f;

            var shadow = Part("Shadow", transform, GlowSprite, new Color(0f, 0f, 0f, 0.45f), layer, order);
            shadow.transform.localPosition = new Vector3(0f, -iconSize * 0.42f, 0f);
            shadow.transform.localScale = new Vector3(iconSize * 0.95f, iconSize * 0.32f, 1f);

            glow = Part("Glow", transform, GlowSprite, accent, layer, order + 1);
            glow.transform.localScale = Vector3.one * iconSize * 1.75f;

            icon = new GameObject("Icon").transform;
            icon.SetParent(transform, false);
            icon.localScale = Vector3.one * scale;
            // A 1-texel dark outline (four offset silhouettes) separates the icon from busy ground.
            float texel = sprite.pixelsPerUnit > 0f ? 1.25f / sprite.pixelsPerUnit : 0.04f;
            Vector2[] offsets = { Vector2.left, Vector2.right, Vector2.up, Vector2.down };
            foreach (var offset in offsets)
            {
                var outline = Part("Outline", icon, sprite, new Color(0.05f, 0.03f, 0.02f, 0.95f), layer, order + 2);
                outline.transform.localPosition = offset * texel;
            }
            Part("Sprite", icon, sprite, Color.white, layer, order + 3);

            sparkleRenderer = Part("Sparkle", transform, SparkleSprite, Color.white, layer, order + 4);
            sparkle = sparkleRenderer.transform;
            sparkle.localScale = Vector3.zero;

            if (quantity > 1) Label("x" + quantity, iconSize, layer, order + 5);
        }

        private void Update()
        {
            if (icon == null) return;
            float t = Time.time + phase;
            icon.localPosition = new Vector3(0f, 0.06f + Mathf.Sin(t * 3f) * 0.06f, 0f);
            var c = glowColor; c.a = 0.78f + Mathf.Sin(t * 4f) * 0.18f;
            glow.color = c;

            // Short twinkle at a random spot on the icon every ~1.5 s.
            float age = Time.time - sparkleAt;
            if (age >= 0.45f)
            {
                sparkleAt = Time.time + Random.Range(0.9f, 1.8f);
                Vector2 spot = Random.insideUnitCircle * 0.3f;
                sparkle.localPosition = new Vector3(spot.x, spot.y + 0.1f, 0f);
                sparkle.localScale = Vector3.zero;
            }
            else if (age >= 0f)
            {
                float k = Mathf.Sin(age / 0.45f * Mathf.PI);
                sparkle.localScale = Vector3.one * 0.32f * k;
                sparkle.localRotation = Quaternion.Euler(0f, 0f, age * 160f);
            }
        }

        private static SpriteRenderer Part(string name, Transform parent, Sprite sprite, Color color, int layer, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingLayerID = layer;
            renderer.sortingOrder = order;
            return renderer;
        }

        private void Label(string text, float iconSize, int layer, int order)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            for (int pass = 0; pass < 2; pass++)
            {
                var go = new GameObject(pass == 0 ? "Amount Shadow" : "Amount");
                go.transform.SetParent(icon, false);
                // Undo the icon scale so the text has the same size whatever the icon resolution.
                float inverse = 1f / Mathf.Max(0.0001f, icon.localScale.x);
                go.transform.localScale = Vector3.one * inverse;
                Vector3 at = new Vector3(iconSize * 0.42f, -iconSize * 0.3f, 0f) * inverse;
                if (pass == 0) at += new Vector3(0.025f, -0.025f, 0f) * inverse;
                go.transform.localPosition = at;
                var mesh = go.AddComponent<TextMesh>();
                mesh.font = font; mesh.text = text; mesh.fontSize = 48; mesh.characterSize = 0.06f;
                mesh.fontStyle = FontStyle.Bold; mesh.anchor = TextAnchor.MiddleCenter;
                mesh.color = pass == 0 ? new Color(0f, 0f, 0f, 0.9f) : new Color(1f, 0.95f, 0.75f);
                var renderer = go.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = font.material;
                renderer.sortingLayerID = layer;
                renderer.sortingOrder = order + pass;
            }
        }

        private static Sprite GlowSprite
        {
            get
            {
                if (glowSprite != null) return glowSprite;
                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                var pixels = new Color32[size * size];
                float half = (size - 1) * 0.5f;
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Clamp01(Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half)) / half);
                    float a = Mathf.Pow(1f - d, 1.25f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
                texture.SetPixels32(pixels); texture.Apply();
                glowSprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
                glowSprite.hideFlags = HideFlags.HideAndDontSave;
                return glowSprite;
            }
        }

        private static Sprite SparkleSprite
        {
            get
            {
                if (sparkleSprite != null) return sparkleSprite;
                const int size = 32;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                var pixels = new Color32[size * size];
                float half = (size - 1) * 0.5f;
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - half) / half, dy = Mathf.Abs(y - half) / half;
                    // Four-point star: thin bright cross that fades toward the tips.
                    float a = Mathf.Max(Mathf.Clamp01(1f - dx) * Mathf.Clamp01(1f - dy * 6f),
                                        Mathf.Clamp01(1f - dy) * Mathf.Clamp01(1f - dx * 6f));
                    a = Mathf.Max(a, Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 3f));
                    pixels[y * size + x] = new Color32(255, 255, 235, (byte)(Mathf.Clamp01(a) * 255f));
                }
                texture.SetPixels32(pixels); texture.Apply();
                sparkleSprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
                sparkleSprite.hideFlags = HideFlags.HideAndDontSave;
                return sparkleSprite;
            }
        }
    }
}
