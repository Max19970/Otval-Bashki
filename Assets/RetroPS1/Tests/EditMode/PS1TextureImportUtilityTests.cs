using System.IO;
using NUnit.Framework;
using Otval.RetroPS1.Editor;
using UnityEditor;
using UnityEngine;

namespace Otval.RetroPS1.Tests
{
    public sealed class PS1TextureImportUtilityTests
    {
        private const string TestTexturePath = "Assets/RetroPS1/Tests/EditMode/TempImportTexture.png";
        private const string NonTexturePath = "Assets/RetroPS1/Tests/EditMode/TempTextAsset.txt";

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(TestTexturePath);
            AssetDatabase.DeleteAsset(NonTexturePath);
        }

        [Test]
        public void ConfigureTextureImporterAppliesPointSampledLowResSettings()
        {
            CreateTextureAsset(TestTexturePath);

            var changed = PS1TextureImportUtility.ConfigureTextureImporter(TestTexturePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(TestTexturePath);

            Assert.That(changed, Is.True);
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            Assert.That(importer.maxTextureSize, Is.EqualTo(256));
        }

        [Test]
        public void ConfigureTextureImporterIgnoresNonTextureAssets()
        {
            File.WriteAllText(NonTexturePath, "not a texture");
            AssetDatabase.ImportAsset(NonTexturePath);

            var changed = PS1TextureImportUtility.ConfigureTextureImporter(NonTexturePath);

            Assert.That(changed, Is.False);
        }

        private static void CreateTextureAsset(string path)
        {
            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            for (var y = 0; y < texture.height; y++)
            {
                for (var x = 0; x < texture.width; x++)
                {
                    texture.SetPixel(x, y, ((x + y) & 1) == 0 ? Color.white : Color.black);
                }
            }

            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
        }
    }
}
