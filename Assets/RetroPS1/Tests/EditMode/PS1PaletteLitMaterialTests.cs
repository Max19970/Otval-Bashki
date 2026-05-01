using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Otval.RetroPS1.Tests
{
    public sealed class PS1PaletteLitMaterialTests
    {
        private const string ShaderName = "Otval/Retro PS1/Palette Lit";
        private const string PixPalMaterialPath = "Assets/Materials/PixPal.mat";
        private const string ScenePath = "Assets/Scenes/PS1StyleDemo.unity";
        private const string CharacterEmbeddedPaletteReference =
            "{fileID: -5641524581222674652, guid: ae404a6145ddc5747a78cfc8c737a2f4, type: 3}";
        private const string PixPalReference =
            "{fileID: 2100000, guid: 4a4b28f6701d2634591a2c00eea86a38, type: 2}";

        [Test]
        public void PaletteLitShaderCanBeFoundByMaterialMenuPath()
        {
            var shader = Shader.Find(ShaderName);

            Assert.That(shader, Is.Not.Null);
        }

        [Test]
        public void PaletteLitShaderExposesAtlasSafeControls()
        {
            var shader = Shader.Find(ShaderName);
            Assert.That(shader, Is.Not.Null);

            var material = new Material(shader);

            Assert.That(material.HasProperty("_BaseMap"), Is.True);
            Assert.That(material.HasProperty("_BaseColor"), Is.True);
            Assert.That(material.HasProperty("_EmissionMap"), Is.True);
            Assert.That(material.HasProperty("_EmissionColor"), Is.True);
            Assert.That(material.HasProperty("_LightingStrength"), Is.True);
            Assert.That(material.HasProperty("_PS1GeometryStrength"), Is.True);
            Assert.That(material.HasProperty("_PS1FogMultiplier"), Is.True);
            Assert.That(material.HasProperty("_UvQuantization"), Is.False);

            Object.DestroyImmediate(material);
        }

        [Test]
        public void PixPalMaterialUsesPaletteLitShaderWithSourceTextures()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(PixPalMaterialPath);
            var baseTexture = AssetDatabase.LoadAssetAtPath<Texture>("Assets/Textures/ImphenziaPixPal_BaseColor.png");
            var emissionTexture = AssetDatabase.LoadAssetAtPath<Texture>("Assets/Textures/ImphenziaPixPal_Emission.png");

            Assert.That(material, Is.Not.Null);
            Assert.That(material.shader.name, Is.EqualTo(ShaderName));
            Assert.That(material.GetTexture("_BaseMap"), Is.SameAs(baseTexture));
            Assert.That(material.GetTexture("_EmissionMap"), Is.SameAs(emissionTexture));
            Assert.That(material.GetColor("_EmissionColor"), Is.EqualTo(new Color(4f, 4f, 4f, 1f)));
            Assert.That(material.GetFloat("_LightingStrength"), Is.EqualTo(0.55f));
            Assert.That(material.GetFloat("_PS1GeometryStrength"), Is.EqualTo(1f));
            Assert.That(material.GetFloat("_PS1FogMultiplier"), Is.EqualTo(1f));
        }

        [Test]
        public void ActiveDemoSceneUsesSharedPixPalForCharacterPaletteRenderers()
        {
            var sceneText = File.ReadAllText(ScenePath);

            Assert.That(sceneText, Does.Not.Contain(CharacterEmbeddedPaletteReference));
            Assert.That(sceneText, Does.Contain(PixPalReference));
        }

        [Test]
        public void ScenePropModelsRemapEmbeddedPixPalMaterialToSharedPixPalAsset()
        {
            AssertModelRemapsPixPal("Assets/Models/Props/Furniture/Chair.fbx");
            AssertModelRemapsPixPal("Assets/Models/Props/Furniture/Table.fbx");
            AssertModelRemapsPixPal("Assets/Models/Props/Items/Coffe_Cup.fbx");
            AssertModelRemapsPixPal("Assets/Models/Props/Items/Coins.fbx");
        }

        private static void AssertModelRemapsPixPal(string modelPath)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            var remaps = importer.GetExternalObjectMap();
            var pixPal = AssetDatabase.LoadAssetAtPath<Material>(PixPalMaterialPath);

            Assert.That(remaps.Values, Does.Contain(pixPal), modelPath);
        }
    }
}
