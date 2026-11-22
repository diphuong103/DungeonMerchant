#if UNITY_EDITOR
// Đặt file này trong thư mục "Editor" của project Unity.
// Chọn các file .png trong Project window -> Tools > Dungeon Pack > Slice Selected Sheets
// (file .json cùng tên phải nằm cạnh file .png). Script chưa được test trong Unity thực tế.
#pragma warning disable 618
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class DungeonPackSlicer
{
    [System.Serializable] class SpriteInfo { public string name; public int x, y, w, h; }
    [System.Serializable] class SheetInfo { public string sheet; public int cellSize, width, height; public List<SpriteInfo> sprites; }

    [MenuItem("Tools/Dungeon Pack/Slice Selected Sheets")]
    static void Slice()
    {
        foreach (var obj in Selection.objects)
        {
            string path = AssetDatabase.GetAssetPath(obj);
            if (!path.EndsWith(".png")) continue;
            string json = Path.ChangeExtension(path, ".json");
            if (!File.Exists(json)) { Debug.LogWarning("Thiếu file " + json); continue; }
            var info = JsonUtility.FromJson<SheetInfo>(File.ReadAllText(json));

            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritePixelsPerUnit = info.cellSize;      // 32 px = 1 unit
            imp.filterMode = FilterMode.Point;             // giữ pixel sắc nét
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;

            var metas = new List<SpriteMetaData>();
            foreach (var s in info.sprites)
                metas.Add(new SpriteMetaData {
                    name = s.name,
                    rect = new Rect(s.x, info.height - s.y - s.h, s.w, s.h), // json: gốc trên-trái, Unity: dưới-trái
                    alignment = (int)SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f) });
            imp.spritesheet = metas.ToArray();
            imp.SaveAndReimport();
            Debug.Log("Sliced " + info.sprites.Count + " sprites: " + path);
        }
    }
}
#endif
