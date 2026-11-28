// Auto import settings for everything under Assets/Art.
// Characters/FX: 64 px = 1 world unit. Environment art (higher-res): 128 px = 1 unit, scaled per object by the level builder.
using UnityEditor;
using UnityEngine;

namespace ZS.EditorTools
{
    public class ArtImportRules : AssetPostprocessor
    {
        public const float PPU = 64f;
        public const float EnvPPU = 128f;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = assetPath.StartsWith("Assets/Art/Env/") ? EnvPPU : PPU;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Uncompressed;

            // Ground textures tile seamlessly (Tiled draw mode needs Full Rect meshes + Repeat wrap).
            bool tiled = assetPath.StartsWith("Assets/Art/Ground/") || assetPath.StartsWith("Assets/Art/Env/Ground/");
            ti.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = tiled ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            ti.SetTextureSettings(s);

            // UI images: 100 px per unit, rounded panels are 9-sliced so they stretch cleanly.
            if (assetPath.StartsWith("Assets/Art/UI/"))
            {
                ti.spritePixelsPerUnit = 100f;
                ti.wrapMode = TextureWrapMode.Clamp;
                if (assetPath.Contains("panel_")) ti.spriteBorder = new Vector4(30, 30, 30, 30);
                var u = new TextureImporterSettings();
                ti.ReadTextureSettings(u);
                u.spriteMeshType = SpriteMeshType.FullRect;
                ti.SetTextureSettings(u);
            }
        }
    }
}
