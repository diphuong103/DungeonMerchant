using System.Linq;
using DungeonMerchant.Levels;
using UnityEditor;
using UnityEngine;

// Keep the small ground collider for navigation; arrows also hit the visible body.
public static class CryptEnemyHitboxSetup
{
    public static void Fit(GameObject enemy)
    {
        var sprite = enemy.GetComponent<SpriteRenderer>().sprite;
        var path = AssetDatabase.GetAssetPath(sprite.texture);
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            texture.LoadImage(System.IO.File.ReadAllBytes(path));
            var rect = sprite.rect;
            int minX = (int)rect.width, minY = (int)rect.height, maxX = -1, maxY = -1;
            var pixels = texture.GetPixels32();
            for (int y = 0; y < (int)rect.height; y++)
            for (int x = 0; x < (int)rect.width; x++)
            {
                if (pixels[((int)rect.y + y) * texture.width + (int)rect.x + x].a < 64) continue;
                minX = Mathf.Min(minX, x); minY = Mathf.Min(minY, y);
                maxX = Mathf.Max(maxX, x); maxY = Mathf.Max(maxY, y);
            }
            if (maxX < minX) throw new System.InvalidOperationException("Empty enemy sprite: " + sprite.name);
            var child = enemy.transform.Find("Body hitbox");
            if (child == null)
            {
                child = new GameObject("Body hitbox").transform;
                child.SetParent(enemy.transform, false);
            }
            var hitbox = child.GetComponent<BoxCollider2D>();
            if (hitbox == null) hitbox = child.gameObject.AddComponent<BoxCollider2D>();
            hitbox.isTrigger = true;
            hitbox.size = new Vector2(maxX - minX + 1, maxY - minY + 1) / sprite.pixelsPerUnit;
            hitbox.offset = (new Vector2((minX + maxX + 1) * .5f, (minY + maxY + 1) * .5f) - sprite.pivot) / sprite.pixelsPerUnit;
        }
        finally { Object.DestroyImmediate(texture); }
    }

    [MenuItem("Dungeon Merchant/Levels/Repair Level 01 Body Hitboxes")]
    public static void Repair()
    {
        var definition = AssetDatabase.LoadAssetAtPath<CryptLevelDefinition>("Assets/Game/Data/Levels/Level01Definition.asset");
        foreach (var path in definition.enemies.Select(e => AssetDatabase.GetAssetPath(e.prefab)).Distinct())
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try { Fit(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
