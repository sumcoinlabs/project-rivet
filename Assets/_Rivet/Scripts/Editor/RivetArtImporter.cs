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
            if (!assetPath.StartsWith("Assets/_Rivet/Resources/RivetArt/", StringComparison.Ordinal)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spritePixelsPerUnit = 100f;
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
