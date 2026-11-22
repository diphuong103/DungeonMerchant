#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Static, foot-level collision for the crypt's solid decorations.</summary>
public static class CryptDecorationPhysics
{
    private static readonly string[] SolidPrefixes =
    {
        "Pillar_", "Statue_", "Brazier_", "Pedestal_", "Altar_", "Boss_Throne",
        "Crate_", "Barrel_", "Pot_", "Table_", "Candelabra_", "Chest_",
        "Obelisk_", "Coffin_", "Crystal_"
    };

    public static bool IsSolid(string spriteName)
    {
        if (spriteName.EndsWith("_Shards", StringComparison.Ordinal)) return false;
        return Array.Exists(SolidPrefixes, prefix => spriteName.StartsWith(prefix, StringComparison.Ordinal));
    }

    [MenuItem("Tools/Improve Map/Add Decoration Physics")]
    public static void ApplyToActiveScene()
    {
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("Stop Play Mode before saving decoration physics.");
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var grid = Array.Find(scene.GetRootGameObjects(), root => root.name == "Dungeon Grid");
        if (grid == null) throw new InvalidOperationException("No Dungeon Grid in the active scene.");
        var props = grid.transform.Find("Props");
        int count = 0;
        foreach (Transform child in props)
        {
            var renderer = child.GetComponent<SpriteRenderer>();
            if (renderer == null || renderer.sprite == null || !IsSolid(renderer.sprite.name)) continue;
            Configure(renderer);
            count++;
        }
        var player = Array.Find(scene.GetRootGameObjects(), root => root.CompareTag("Player"));
        if (player != null) ConfigureDepthSorting(player);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Crypt decoration physics: {count} solid objects configured.");
    }

    public static void Configure(SpriteRenderer renderer)
    {
        var sprite = renderer.sprite;
        if (!IsSolid(sprite.name)) return;
        // Sizes are local to the sprite, so the existing 2x Dungeon Grid scale
        // automatically applies to collision as well as artwork.
        Vector2 size = sprite.rect.size / sprite.pixelsPerUnit;
        Vector2 bottomLeft = -sprite.pivot / sprite.pixelsPerUnit;
        bool broad = sprite.name.StartsWith("Table_") || sprite.name.StartsWith("Altar_")
            || sprite.name.StartsWith("Boss_");
        bool coffin = sprite.name.StartsWith("Coffin_");
        float width = size.x * (broad ? 0.84f : 0.60f);
        float depth = coffin ? size.y * 0.70f : Mathf.Min(size.y * 0.48f, broad ? 0.65f : 0.42f);
        // The throne's seat/platform occupies more floor than a narrow pedestal.
        if (sprite.name == "Boss_Throne") depth = size.y * 0.45f;
        var collider = renderer.GetComponent<BoxCollider2D>();
        if (collider == null) collider = Undo.AddComponent<BoxCollider2D>(renderer.gameObject);
        Undo.RecordObject(collider, "Configure decoration footprint");
        collider.size = new Vector2(width, depth);
        collider.offset = bottomLeft + new Vector2(size.x * 0.5f, 0.08f + depth * 0.5f);
        collider.isTrigger = false;
        collider.enabled = true;
        EditorUtility.SetDirty(collider);
        ConfigureDepthSorting(renderer.gameObject);
    }

    private static void ConfigureDepthSorting(GameObject target)
    {
        var group = target.GetComponent<UnityEngine.Rendering.SortingGroup>();
        if (group == null) group = Undo.AddComponent<UnityEngine.Rendering.SortingGroup>(target);
        Undo.RecordObject(group, "Sort crypt objects by ground position");
        // Keep character and weapon together, preserving their internal ordering.
        foreach (var sprite in target.GetComponentsInChildren<SpriteRenderer>(true))
        {
            Undo.RecordObject(sprite, "Use shared world sorting layer");
            sprite.sortingLayerName = "Default";
            EditorUtility.SetDirty(sprite);
        }
        var depth = target.GetComponent<DungeonMerchant.World.CryptDepthSorting>();
        if (depth == null) depth = Undo.AddComponent<DungeonMerchant.World.CryptDepthSorting>(target);
        Physics2D.SyncTransforms();
        depth.RefreshOrder();
        EditorUtility.SetDirty(group);
    }
}
#endif
