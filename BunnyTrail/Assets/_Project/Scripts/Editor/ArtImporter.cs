using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace BunnyTrail.EditorTools
{
    /// <summary>Import rules for generated art and audio (PPU, 9-slice borders, compression, audio load types).</summary>
    public sealed class ArtImporter : AssetPostprocessor
    {
        static readonly Regex Slice = new Regex(@"^9s_(\d+)_");

        void OnPreprocessTexture()
        {
            var path = assetPath.Replace('\\', '/');
            if (!path.Contains("/_Project/Resources/Art/") && !path.Contains("/_Project/Icons/")) return;
            var ti = (TextureImporter)assetImporter;
            if (path.Contains("/_Project/Icons/"))
            {
                ti.textureType = TextureImporterType.Default;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                return;
            }
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.spritePixelsPerUnit = path.Contains("/Art/UI/") ? 100 : 192;

            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteGenerateFallbackPhysicsShape = false;
            ti.SetTextureSettings(settings);

            var name = System.IO.Path.GetFileNameWithoutExtension(path);
            var m = Slice.Match(name);
            if (m.Success)
            {
                float b = float.Parse(m.Groups[1].Value);
                ti.spriteBorder = new Vector4(b, b, b, b);
            }

            bool isBg = path.Contains("/Art/Bg/bg_");
            var android = ti.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.format = isBg ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_4x4;
            android.maxTextureSize = isBg ? 2048 : 1024;
            android.compressionQuality = 60;
            ti.SetPlatformTextureSettings(android);
            ti.maxTextureSize = isBg ? 2048 : 1024;
        }

        void OnPreprocessAudio()
        {
            var path = assetPath.Replace('\\', '/');
            if (!path.Contains("/_Project/Resources/Audio/")) return;
            var ai = (AudioImporter)assetImporter;
            ai.forceToMono = true;
            bool music = System.IO.Path.GetFileName(path).StartsWith("music_");
            var s = ai.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? 0.45f : 0.6f;
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.preloadAudioData = !music;
            ai.defaultSampleSettings = s;
            ai.loadInBackground = music;
        }
    }
}
