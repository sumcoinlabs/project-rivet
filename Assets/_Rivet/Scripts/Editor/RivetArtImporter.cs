// Imports original PNG illustrations as native Unity Sprites.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ProjectRivet.Editor
{
    public sealed class RivetArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            bool art = assetPath.StartsWith("Assets/_Rivet/Resources/RivetArt/", StringComparison.Ordinal);
            bool ui = assetPath.StartsWith("Assets/_Rivet/Art/UI/", StringComparison.Ordinal);
            if (!art && !ui) return;
            var importer = (TextureImporter)assetImporter;
            string file = Path.GetFileNameWithoutExtension(assetPath);
            if (file.StartsWith("ui_", StringComparison.Ordinal))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 2048;
                importer.spriteBorder = file.Contains("panel") ? new Vector4(48, 48, 48, 48)
                    : file.Contains("card") ? new Vector4(40, 40, 40, 40)
                    : file.Contains("button") ? new Vector4(44, 44, 44, 44)
                    : new Vector4(48, 48, 48, 48);
                return;
            }
            bool vehicle = file.StartsWith("car_", StringComparison.Ordinal) || file == "wingo_car";
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = vehicle;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = vehicle ? FilterMode.Trilinear : FilterMode.Bilinear;
            importer.anisoLevel = vehicle ? 8 : 1;
            importer.maxTextureSize = 2048;
            if (vehicle)
            {
                // Razor-sharp cars on desktop, mobile, and WebGL: no compression, slight negative mip bias.
                importer.mipMapBias = -0.5f;
                foreach (string platform in new[] { "Standalone", "WebGL", "Android", "iPhone" })
                {
                    TextureImporterPlatformSettings ps = importer.GetPlatformTextureSettings(platform);
                    ps.overridden = platform != "Standalone" ? true : ps.overridden;
                    ps.maxTextureSize = 2048;
                    ps.textureCompression = TextureImporterCompression.Uncompressed;
                    ps.format = TextureImporterFormat.RGBA32;
                    importer.SetPlatformTextureSettings(ps);
                }
                TextureImporterPlatformSettings def = importer.GetDefaultPlatformTextureSettings();
                def.maxTextureSize = 2048;
                def.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SetPlatformTextureSettings(def);
            }
            importer.npotScale = TextureImporterNPOTScale.None;
        }

        [MenuItem("Project Rivet/Reimport Flap N Charge Art")]
        public static void ReimportAll()
        {
            string folder = Path.Combine(Application.dataPath, "_Rivet/Resources/RivetArt");
            if (!Directory.Exists(folder)) throw new Exception("Missing art folder: " + folder);
            string[] paths = Directory.GetFiles(folder, "*.png", SearchOption.TopDirectoryOnly);
            int count = 0;
            foreach (string sourceFile in paths)
            {
                string asset = "Assets/_Rivet/Resources/RivetArt/" + Path.GetFileName(sourceFile);
                AssetDatabase.ImportAsset(asset, ImportAssetOptions.ForceUpdate);
                if (AssetDatabase.LoadAssetAtPath<Sprite>(asset) == null)
                    throw new Exception("Not imported as Sprite: " + asset);
                count++;
            }
            if (count < 20) throw new Exception("Flap N Charge art incomplete: imported " + count);
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/_Rivet/Scenes/FirstFlight.unity") == null)
                throw new Exception("FirstFlight.unity scene missing");
            AssetDatabase.SaveAssets();
            Debug.Log("RIVET_FLAP_N_CHARGE_VALIDATED: " + count + " original sprite assets and FirstFlight scene OK");
        }
    }
}
