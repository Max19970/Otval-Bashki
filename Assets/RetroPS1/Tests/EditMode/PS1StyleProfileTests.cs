using NUnit.Framework;
using Otval.RetroPS1;
using UnityEngine;

namespace Otval.RetroPS1.Tests
{
    public sealed class PS1StyleProfileTests
    {
        [Test]
        public void ValidateClampsUnsafeValues()
        {
            var profile = ScriptableObject.CreateInstance<PS1StyleProfile>();
            profile.VirtualResolution = new Vector2Int(16, -4);
            profile.ColorSteps = 1;
            profile.DitherStrength = -2f;
            profile.ScanlineStrength = 5f;
            profile.VertexSnap = -1f;
            profile.VertexWarpingStrength = -5f;
            profile.VertexWarpingSpeed = -3f;
            profile.CameraMotionPositionSensitivity = -2f;
            profile.CameraMotionRotationSensitivity = -0.5f;
            profile.UvWobbleStrength = 99f;
            profile.FogStart = 20f;
            profile.FogEnd = 2f;

            profile.Validate();

            Assert.That(profile.VirtualResolution.x, Is.EqualTo(64));
            Assert.That(profile.VirtualResolution.y, Is.EqualTo(64));
            Assert.That(profile.ColorSteps, Is.EqualTo(2));
            Assert.That(profile.DitherStrength, Is.EqualTo(0f));
            Assert.That(profile.ScanlineStrength, Is.EqualTo(1f));
            Assert.That(profile.VertexSnap, Is.EqualTo(0f));
            Assert.That(profile.VertexWarpingStrength, Is.EqualTo(0f));
            Assert.That(profile.VertexWarpingSpeed, Is.EqualTo(0f));
            Assert.That(profile.CameraMotionPositionSensitivity, Is.EqualTo(0f));
            Assert.That(profile.CameraMotionRotationSensitivity, Is.EqualTo(0f));
            Assert.That(profile.UvWobbleStrength, Is.EqualTo(1f));
            Assert.That(profile.FogEnd, Is.GreaterThan(profile.FogStart));
        }

        [Test]
        public void DefaultPcPresetUsesFullEffect()
        {
            var profile = PS1StyleProfile.CreateDefaultPcProfile();

            Assert.That(profile.EnablePostProcess, Is.True);
            Assert.That(profile.EnableVertexSnap, Is.True);
            Assert.That(profile.EnableVertexWarping, Is.True);
            Assert.That(profile.VertexWarpingMode, Is.EqualTo(PS1VertexWarpingMode.Passive));
            Assert.That(profile.EnableTextureWobble, Is.True);
            Assert.That(profile.VirtualResolution, Is.EqualTo(new Vector2Int(320, 180)));
            Assert.That(profile.ColorSteps, Is.EqualTo(32));
            Assert.That(profile.VertexWarpingStrength, Is.GreaterThan(0f));
            Assert.That(profile.VertexWarpingSpeed, Is.GreaterThan(0f));
            Assert.That(profile.CameraMotionPositionSensitivity, Is.GreaterThan(0f));
            Assert.That(profile.CameraMotionRotationSensitivity, Is.GreaterThan(0f));
        }

        [Test]
        public void MobilePresetKeepsScreenEffectLightweight()
        {
            var profile = PS1StyleProfile.CreateMobileSafeProfile();

            Assert.That(profile.EnablePostProcess, Is.True);
            Assert.That(profile.EnableVertexSnap, Is.True);
            Assert.That(profile.DitherStrength, Is.LessThan(0.5f));
            Assert.That(profile.ScanlineStrength, Is.LessThan(0.25f));
            Assert.That(profile.VirtualResolution.x, Is.GreaterThanOrEqualTo(426));
            Assert.That(profile.VertexWarpingStrength, Is.LessThan(PS1StyleProfile.CreateDefaultPcProfile().VertexWarpingStrength));
        }
    }
}
