using UnityEditor;
using UnityEngine;

namespace Otval.RetroPS1.Editor
{
    public static class PS1TextureImportUtility
    {
        private const int DefaultMaxTextureSize = 256;

        [MenuItem("Tools/Otval/Retro PS1/Configure Selected Textures")]
        public static void ConfigureSelectedTextures()
        {
            var changedCount = 0;
            foreach (var selectedObject in Selection.objects)
            {
                var path = AssetDatabase.GetAssetPath(selectedObject);
                if (ConfigureTextureImporter(path))
                {
                    changedCount++;
                }
            }

            Debug.Log($"Retro PS1 texture setup updated {changedCount} texture importer(s).");
        }

        [MenuItem("Tools/Otval/Retro PS1/Configure Selected Textures", true)]
        public static bool CanConfigureSelectedTextures()
        {
            foreach (var selectedObject in Selection.objects)
            {
                if (AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(selectedObject)) is TextureImporter)
                {
                    return true;
                }
            }

            return false;
        }

        public static bool ConfigureTextureImporter(string assetPath, int maxTextureSize = DefaultMaxTextureSize)
        {
            if (string.IsNullOrWhiteSpace(assetPath) ||
                AssetImporter.GetAtPath(assetPath) is not TextureImporter importer)
            {
                return false;
            }

            Undo.RecordObject(importer, "Configure PS1 Texture Importer");
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = Mathf.Max(32, maxTextureSize);
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.SaveAndReimport();
            return true;
        }
    }
}
