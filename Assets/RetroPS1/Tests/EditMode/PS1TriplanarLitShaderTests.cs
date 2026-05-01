using NUnit.Framework;
using UnityEngine;

namespace Otval.RetroPS1.Tests
{
    public sealed class PS1TriplanarLitShaderTests
    {
        private const string ShaderName = "Otval/Retro PS1/Triplanar Lit";

        [Test]
        public void ShaderCanBeFoundByMaterialMenuPath()
        {
            var shader = Shader.Find(ShaderName);

            Assert.That(shader, Is.Not.Null);
        }

        [Test]
        public void ShaderExposesExpectedMaterialControls()
        {
            var shader = Shader.Find(ShaderName);
            Assert.That(shader, Is.Not.Null);

            var material = new Material(shader);

            Assert.That(material.HasProperty("_BaseMap"), Is.True);
            Assert.That(material.HasProperty("_BaseColor"), Is.True);
            Assert.That(material.HasProperty("_NormalMap"), Is.True);
            Assert.That(material.HasProperty("_NormalStrength"), Is.True);
            Assert.That(material.HasProperty("_MOSMap"), Is.True);
            Assert.That(material.HasProperty("_Metallic"), Is.True);
            Assert.That(material.HasProperty("_Smoothness"), Is.True);
            Assert.That(material.HasProperty("_OcclusionStrength"), Is.True);
            Assert.That(material.HasProperty("_EmissionMap"), Is.True);
            Assert.That(material.HasProperty("_EmissionColor"), Is.True);
            Assert.That(material.HasProperty("_TriplanarScale"), Is.True);
            Assert.That(material.HasProperty("_BlendSharpness"), Is.True);
            Assert.That(material.HasProperty("_TriplanarFilterStrength"), Is.True);
            Assert.That(material.HasProperty("_ProjectionOffset"), Is.True);
            Assert.That(material.HasProperty("_PS1GeometryStrength"), Is.True);
            Assert.That(material.HasProperty("_PS1TextureWobbleEnabled"), Is.True);
            Assert.That(material.HasProperty("_PS1TextureWobbleStrength"), Is.True);
            Assert.That(material.HasProperty("_PS1FogMultiplier"), Is.True);

            Object.DestroyImmediate(material);
        }

        [Test]
        public void ShaderDefaultsKeepTriplanarProjectionStable()
        {
            var shader = Shader.Find(ShaderName);
            Assert.That(shader, Is.Not.Null);

            var material = new Material(shader);

            Assert.That(material.GetFloat("_TriplanarFilterStrength"), Is.GreaterThan(0f));
            Assert.That(material.GetFloat("_PS1TextureWobbleEnabled"), Is.EqualTo(0f));

            Object.DestroyImmediate(material);
        }
    }
}
