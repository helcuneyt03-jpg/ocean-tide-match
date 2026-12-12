using UnityEditor;
using UnityEngine;

namespace Tide.EditorTools
{
    /// <summary>
    /// Automatically imports bespoke tropical reef art (Resources/Art) and Cartoon FX
    /// sprites (Resources/StoreArt) with exact PPU and 9-slice borders.
    /// </summary>
    public sealed class TideArtImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.Contains("/Resources/Art/") && !p.Contains("/Resources/StoreArt/")) return;

            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.sRGBTexture = true;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;

            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(s);

            if (p.Contains("/Art/Tiles/") || p.Contains("/Art/Props/"))
            {
                ti.spritePixelsPerUnit = 256f;
                ti.maxTextureSize = 256;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
            }
            else if (p.Contains("/Art/bg_"))
            {
                ti.spritePixelsPerUnit = 100f;
                ti.maxTextureSize = 2048;
                ti.alphaIsTransparency = false;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
            }
            else if (p.Contains("/Art/Ui/"))
            {
                ti.spritePixelsPerUnit = 100f;
                ti.maxTextureSize = 512;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                if (p.Contains("/panel_")) ti.spriteBorder = new Vector4(68, 68, 68, 68);
                else if (p.EndsWith("btn_gold.png") || p.EndsWith("btn_green.png") || p.EndsWith("btn_cyan.png") ||
                         p.EndsWith("btn_red.png") || p.EndsWith("btn_violet.png"))
                    ti.spriteBorder = new Vector4(64, 52, 64, 52);
                else if (p.EndsWith("ribbon_coral.png")) ti.spriteBorder = new Vector4(120, 42, 120, 42);
            }
            else if (p.Contains("/Art/Boosters/"))
            {
                ti.spritePixelsPerUnit = 256f;
                ti.maxTextureSize = 512;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.spriteBorder = Vector4.zero;
            }
            else if (p.Contains("/StoreArt/Envato/"))
            {
                // 3D icons from the user's Envato Elements packs, pre-cropped to 384 px (git-ignored)
                ti.spritePixelsPerUnit = 100f;
                ti.maxTextureSize = 512;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
            }
            else if (p.Contains("/StoreArt/Vfx/"))
            {
                ti.spritePixelsPerUnit = 256f;
                ti.maxTextureSize = 512;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
            }
        }

        [MenuItem("Tide/Reimport Visual Assets")]
        public static void ReimportArt()
        {
            AssetDatabase.ImportAsset("Assets/_Project/Resources/Art", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/_Project/Resources/StoreArt", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets();
            Debug.Log("[TideArtImport] Reimported Art and StoreArt.");
        }
    }
}
