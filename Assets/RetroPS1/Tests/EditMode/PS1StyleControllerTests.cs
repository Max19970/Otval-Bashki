using NUnit.Framework;
using Otval.RetroPS1;
using UnityEngine;

namespace Otval.RetroPS1.Tests
{
    public sealed class PS1StyleControllerTests
    {
        [TearDown]
        public void TearDown()
        {
            Shader.SetGlobalFloat(PS1ShaderIDs.EffectEnabled, 0f);
        }

        [Test]
        public void ApplyProfileWritesExpectedShaderGlobals()
        {
            var profile = ScriptableObject.CreateInstance<PS1StyleProfile>();
            profile.VirtualResolution = new Vector2Int(160, 120);
            profile.ColorSteps = 12;
            profile.DitherStrength = 0.35f;
            profile.ScanlineStrength = 0.2f;
            profile.VertexSnap = 0.015f;
            profile.VertexWarpingStrength = 0.08f;
            profile.VertexWarpingSpeed = 3.5f;
            profile.UvWobbleStrength = 0.45f;
            profile.FogColor = Color.magenta;
            profile.FogStart = 4f;
            profile.FogEnd = 18f;
            profile.Validate();

            PS1StyleController.ApplyProfile(profile, true);

            Assert.That(Shader.GetGlobalFloat(PS1ShaderIDs.EffectEnabled), Is.EqualTo(1f));
            Assert.That(Shader.GetGlobalVector(PS1ShaderIDs.VirtualResolution), Is.EqualTo(new Vector4(160f, 120f, 1f / 160f, 1f / 120f)));
            Assert.That(Shader.GetGlobalFloat(PS1ShaderIDs.ColorSteps), Is.EqualTo(12f));
            Assert.That(Shader.GetGlobalFloat(PS1ShaderIDs.DitherStrength), Is.EqualTo(0.35f).Within(0.0001f));
            Assert.That(Shader.GetGlobalFloat(PS1ShaderIDs.VertexSnap), Is.EqualTo(0.015f).Within(0.0001f));
            Assert.That(Shader.GetGlobalFloat(PS1ShaderIDs.VertexWarpingStrength), Is.EqualTo(0.08f).Within(0.0001f));
            Assert.That(Shader.GetGlobalFloat(PS1ShaderIDs.VertexWarpingSpeed), Is.EqualTo(3.5f).Within(0.0001f));
            Assert.That(Shader.GetGlobalColor(PS1ShaderIDs.FogColor), Is.EqualTo(Color.magenta));
        }

        [Test]
        public void ApplyProfileClearsWarpingWhenDisabled()
        {
            var profile = PS1StyleProfile.CreateDefaultPcProfile();
            profile.EnableVertexWarping = false;
            profile.VertexWarpingStrength = 0.12f;

            PS1StyleController.ApplyProfile(profile, true);

            Assert.That(Shader.GetGlobalFloat(PS1ShaderIDs.VertexWarpingStrength), Is.EqualTo(0f));
            Assert.That(Shader.GetGlobalFloat(PS1ShaderIDs.VertexWarpingSpeed), Is.EqualTo(profile.VertexWarpingSpeed));
        }

        [Test]
        public void ApplyProfileKeepsPassiveWarpingIndependentOfCameraMotion()
        {
            var profile = PS1StyleProfile.CreateDefaultPcProfile();
            profile.VertexWarpingMode = PS1VertexWarpingMode.Passive;
            profile.VertexWarpingStrength = 0.12f;

            PS1StyleController.ApplyProfile(profile, true, 0f);

            Assert.That(Shader.GetGlobalFloat(PS1ShaderIDs.VertexWarpingStrength), Is.EqualTo(0.12f).Within(0.0001f));
        }

        [Test]
        public void ApplyProfileScalesCameraMotionWarping()
        {
            var profile = PS1StyleProfile.CreateDefaultPcProfile();
            profile.VertexWarpingMode = PS1VertexWarpingMode.CameraMotion;
            profile.VertexWarpingStrength = 0.12f;

            PS1StyleController.ApplyProfile(profile, true, 0f);
            Assert.That(Shader.GetGlobalFloat(PS1ShaderIDs.VertexWarpingStrength), Is.EqualTo(0f));

            PS1StyleController.ApplyProfile(profile, true, 0.5f);
            Assert.That(Shader.GetGlobalFloat(PS1ShaderIDs.VertexWarpingStrength), Is.EqualTo(0.06f).Within(0.0001f));
        }

        [Test]
        public void CalculateCameraMotionWarpFactorRespondsToCameraDelta()
        {
            var still = PS1StyleController.CalculateCameraMotionWarpFactor(
                Vector3.zero,
                Quaternion.identity,
                Vector3.zero,
                Quaternion.identity,
                4f,
                0.02f);
            var moved = PS1StyleController.CalculateCameraMotionWarpFactor(
                Vector3.zero,
                Quaternion.identity,
                new Vector3(0.25f, 0f, 0f),
                Quaternion.Euler(0f, 15f, 0f),
                4f,
                0.02f);

            Assert.That(still, Is.EqualTo(0f));
            Assert.That(moved, Is.GreaterThan(0f));
            Assert.That(moved, Is.LessThanOrEqualTo(1f));
        }

        [Test]
        public void CalculateCameraMotionWarpFactorUsesVelocityAndDecay()
        {
            var moving = PS1StyleController.CalculateCameraMotionWarpFactor(
                Vector3.zero,
                Quaternion.identity,
                new Vector3(0.01f, 0f, 0f),
                Quaternion.identity,
                4f,
                0.02f,
                0f,
                1f / 60f,
                10f);
            var decayed = PS1StyleController.CalculateCameraMotionWarpFactor(
                Vector3.zero,
                Quaternion.identity,
                Vector3.zero,
                Quaternion.identity,
                4f,
                0.02f,
                moving,
                1f / 60f,
                10f);

            Assert.That(moving, Is.GreaterThan(0.5f));
            Assert.That(decayed, Is.GreaterThan(0f));
            Assert.That(decayed, Is.LessThan(moving));
        }

        [Test]
        public void ResolveCameraForMotionUsesRenderingCameraInEditMode()
        {
            var sourceObject = new GameObject("Source Camera");
            var renderingObject = new GameObject("Rendering Camera");
            try
            {
                var sourceCamera = sourceObject.AddComponent<Camera>();
                var renderingCamera = renderingObject.AddComponent<Camera>();

                var resolved = PS1StyleController.ResolveCameraForMotion(sourceCamera, renderingCamera, false);

                Assert.That(resolved, Is.EqualTo(renderingCamera));
            }
            finally
            {
                Object.DestroyImmediate(sourceObject);
                Object.DestroyImmediate(renderingObject);
            }
        }

        [Test]
        public void ResolveCameraForMotionPrefersSourceCameraInPlayMode()
        {
            var sourceObject = new GameObject("Source Camera");
            var renderingObject = new GameObject("Rendering Camera");
            try
            {
                var sourceCamera = sourceObject.AddComponent<Camera>();
                var renderingCamera = renderingObject.AddComponent<Camera>();

                var resolved = PS1StyleController.ResolveCameraForMotion(sourceCamera, renderingCamera, true);

                Assert.That(resolved, Is.EqualTo(sourceCamera));
            }
            finally
            {
                Object.DestroyImmediate(sourceObject);
                Object.DestroyImmediate(renderingObject);
            }
        }

        [Test]
        public void ToggleDisablesEffectWithoutClearingProfileValues()
        {
            var profile = PS1StyleProfile.CreateDefaultPcProfile();

            PS1StyleController.ApplyProfile(profile, false);

            Assert.That(Shader.GetGlobalFloat(PS1ShaderIDs.EffectEnabled), Is.EqualTo(0f));
            Assert.That(Shader.GetGlobalFloat(PS1ShaderIDs.ColorSteps), Is.EqualTo(profile.ColorSteps));
        }
    }
}
