using System.IO;
using UnityEditor;
using UnityEngine;

namespace DungeonMerchant.Editor
{
    /// <summary>Import settings for the artwork supplied in D:/hub.</summary>
    public sealed class HubRefreshSpriteImporter : AssetPostprocessor
    {
        private const string Root = "Assets/Game/Art/UI/HubRefresh/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root, System.StringComparison.Ordinal)) return;

            var importer = (TextureImporter)assetImporter;
            var name = Path.GetFileNameWithoutExtension(assetPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = name == "portrait_hiep_si" ? FilterMode.Bilinear : FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;

            var border = name switch
            {
                "window_frame_9slice" => 24,
                "panel_9slice_24" => 8,
                "hud_panel_9slice" or "title_banner_9slice" or "level_plate_9slice" => 16,
                "bigmap_frame" => 24,
                "quest_panel" or "banner" => 12,
                _ when name.EndsWith("_9slice", System.StringComparison.Ordinal) => 12,
                _ => 0
            };
            importer.spriteBorder = new Vector4(border, border, border, border);
        }
    }
}
