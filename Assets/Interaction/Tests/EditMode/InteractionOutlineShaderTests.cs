using NUnit.Framework;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Otval.Interaction.Tests
{
    public sealed class InteractionOutlineShaderTests
    {
        [Test]
        public void MaskShaderCanBeFound()
        {
            Assert.That(Shader.Find("Otval/Interaction/Outline Mask"), Is.Not.Null);
        }

        [Test]
        public void CompositeShaderExposesExpectedControls()
        {
            Shader shader = Shader.Find("Otval/Interaction/Outline Composite");
            Assert.That(shader, Is.Not.Null);

            var material = new Material(shader);

            try
            {
                Assert.That(material.HasProperty("_OutlineMask"), Is.True);
                Assert.That(material.HasProperty("_SilhouetteMask"), Is.True);
                Assert.That(material.HasProperty("_SceneDepthTexture"), Is.True);
                Assert.That(material.HasProperty("_OutlineColor"), Is.True);
                Assert.That(material.HasProperty("_OutlineWidth"), Is.True);
                Assert.That(material.HasProperty("_OutlineIntensity"), Is.True);
                Assert.That(material.HasProperty("_PulseStrength"), Is.True);
                Assert.That(material.HasProperty("_PulsePhase"), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void GlowCompositeShaderExposesExpectedControls()
        {
            Shader shader = Shader.Find("Otval/Interaction/Outline Glow Composite");
            Assert.That(shader, Is.Not.Null);

            var material = new Material(shader);

            try
            {
                Assert.That(material.HasProperty("_OutlineMask"), Is.True);
                Assert.That(material.HasProperty("_SilhouetteMask"), Is.True);
                Assert.That(material.HasProperty("_SceneDepthTexture"), Is.True);
                Assert.That(material.HasProperty("_OutlineColor"), Is.True);
                Assert.That(material.HasProperty("_OutlineWidth"), Is.True);
                Assert.That(material.HasProperty("_OutlineIntensity"), Is.True);
                Assert.That(material.HasProperty("_PulseStrength"), Is.True);
                Assert.That(material.HasProperty("_PulsePhase"), Is.True);
                Assert.That(material.HasProperty("_GlowColor"), Is.True);
                Assert.That(material.HasProperty("_GlowWidth"), Is.True);
                Assert.That(material.HasProperty("_GlowIntensity"), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void MaskShaderProvidesVisibleAndSilhouettePasses()
        {
            Shader shader = Shader.Find("Otval/Interaction/Outline Mask");
            Assert.That(shader, Is.Not.Null);
            Assert.That(shader.passCount, Is.GreaterThanOrEqualTo(2));
            Assert.That(shader.FindPassTagValue(0, new ShaderTagId("LightMode")).name, Is.EqualTo("SRPDefaultUnlit").IgnoreCase);
            Assert.That(shader.FindPassTagValue(1, new ShaderTagId("LightMode")).name, Is.EqualTo("SRPDefaultUnlit").IgnoreCase);
        }

        [Test]
        public void MaskShaderMatchesRetroPs1GeometryDeformation()
        {
            string shaderPath = Path.Combine(Application.dataPath, "Interaction/Shaders/InteractionOutlineMask.shader");
            string shaderSource = File.ReadAllText(shaderPath);

            Assert.That(shaderSource, Does.Contain("_PS1VertexSnap"));
            Assert.That(shaderSource, Does.Contain("_PS1VertexWarpingStrength"));
            Assert.That(shaderSource, Does.Contain("WarpWorldPosition"));
            Assert.That(shaderSource, Does.Contain("SnapClipPosition"));
            Assert.That(shaderSource, Does.Not.Contain("TransformObjectToHClip(input.positionOS.xyz)"));
        }

        [Test]
        public void CompositeShadersUseSilhouetteOnlyForThroughWallOutlines()
        {
            string compositePath = Path.Combine(Application.dataPath, "Interaction/Shaders/InteractionOutlineComposite.shader");
            string glowPath = Path.Combine(Application.dataPath, "Interaction/Shaders/InteractionOutlineGlowComposite.shader");

            string compositeSource = File.ReadAllText(compositePath);
            string glowSource = File.ReadAllText(glowPath);

            Assert.That(compositeSource, Does.Contain("float outline = outsideSilhouette;"));
            Assert.That(compositeSource, Does.Not.Contain("depthAllowsOutline"));
            Assert.That(compositeSource, Does.Not.Contain("visibleEdge"));

            Assert.That(glowSource, Does.Contain("float outsideCore = saturate(coreSilhouetteEdge - silhouetteCenter);"));
            Assert.That(glowSource, Does.Contain("float outsideGlow = saturate(glowSilhouetteEdge - silhouetteCenter) * glowFalloff;"));
            Assert.That(glowSource, Does.Not.Contain("depthAllowsOutline"));
            Assert.That(glowSource, Does.Not.Contain("Visible"));
        }
    }
}
