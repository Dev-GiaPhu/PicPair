using UnityEditor;
using UnityEngine;

namespace PicPair.EditorTools
{
    /// <summary>Import settings for every generated sprite, including 9-slice borders for UI frames.</summary>
    public sealed class SpriteImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/PicPair/Sprites/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.spritePixelsPerUnit = 100;
            ti.isReadable = assetPath.Contains("/creatures/"); // BoardView samples their colour for particles
            if (ti.isReadable) ti.textureCompression = TextureImporterCompression.Uncompressed;

            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            Vector4 border = Vector4.zero; // left, bottom, right, top
            if (name.StartsWith("button_")) border = new Vector4(50, 58, 50, 50);
            else if (name.StartsWith("panel")) border = new Vector4(60, 72, 60, 60);
            else if (name == "pill_dark" || name == "bar_bg") border = new Vector4(44, 40, 44, 40);
            // Keep the rounded pill corners intact for both horizontal Match3 bars
            // and the vertical Classic timer.
            else if (name == "bar_fill") border = new Vector4(30, 30, 30, 30);
            else if (name == "card_white") border = new Vector4(44, 56, 44, 44);
            else if (name == "ribbon") border = new Vector4(150, 0, 150, 0);
            else if (name == "toggle_track") border = new Vector4(46, 0, 46, 0);

            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteBorder = border;
            settings.wrapMode = name == "bg_pattern" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.SetTextureSettings(settings);
            string normalizedPath = assetPath.Replace('\\', '/');
            if (normalizedPath.Contains("/creatures/pokemon/") || normalizedPath.Contains("/creatures/foodpixel/"))
                ti.filterMode = FilterMode.Point; // Preserve the crisp pixel edges in these separate pixel-art packs.
        }
    }
}
