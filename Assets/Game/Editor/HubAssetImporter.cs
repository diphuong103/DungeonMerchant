// Put this file in Assets/Editor/. Copy sheets/ and assets_manifest.json into Assets/Game/Art/Environments/CentralHubV2/.
// Needs the "2D Sprite" package. Menu: Tools > Central Hub > Import Sheets
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class HubAssetImporter
{
    const string Root = "Assets/Game/Art/Environments/CentralHubV2/";

    [Serializable] class Box { public float x, y, w, h; }
    [Serializable] class Vec { public float x, y; }
    [Serializable] class Sheet { public string file; public int width, height; }
    [Serializable] class Asset { public string id, sheet; public Box rect; public Vec pivot; }
    [Serializable] class Manifest { public int ppu; public Sheet[] sheets; public Asset[] assets; }

    [MenuItem("Tools/Central Hub/Import Sheets")]
    public static void Import()
    {
        var m = JsonUtility.FromJson<Manifest>(File.ReadAllText(Root + "assets_manifest.json"));
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        foreach (var sheet in m.sheets)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Root + sheet.file);
            if (importer == null) { Debug.LogError("Missing " + Root + sheet.file); continue; }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = m.ppu;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 4096;
            importer.npotScale = TextureImporterNPOTScale.None;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);

            var data = factory.GetSpriteEditorDataProviderFromObject(importer);
            data.InitSpriteEditorDataProvider();
            var old = data.GetSpriteRects();   // reuse IDs so re-import keeps scene references
            var rects = m.assets.Where(a => a.sheet == sheet.file).Select(a => new SpriteRect
            {
                name = a.id,
                rect = new Rect(a.rect.x, a.rect.y, a.rect.w, a.rect.h),
                alignment = SpriteAlignment.Custom,
                pivot = new Vector2(a.pivot.x, a.pivot.y),
                spriteID = old.FirstOrDefault(o => o.name == a.id)?.spriteID ?? GUID.Generate()
            }).ToArray();
            data.SetSpriteRects(rects);
            data.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(
                rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
            data.Apply();
            importer.SaveAndReimport();
            Debug.Log($"{sheet.file}: {rects.Length} sprites");
        }
    }
}
