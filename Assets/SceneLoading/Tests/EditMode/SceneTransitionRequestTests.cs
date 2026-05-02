using System;
using NUnit.Framework;

namespace Otval.SceneLoading.Tests
{
    public sealed class SceneTransitionRequestTests
    {
        [Test]
        public void CreateUsesLoadingSceneAndMinimumDurationDefaults()
        {
            var request = SceneTransitionRequest.Create("Main");

            Assert.That(request.TargetSceneName, Is.EqualTo("Main"));
            Assert.That(request.LoadingSceneName, Is.EqualTo("Loading"));
            Assert.That(request.MinimumLoadingSeconds, Is.EqualTo(0.35f));
            Assert.That(request.AllowSceneActivation, Is.True);
        }

        [Test]
        public void CreateRejectsBlankTargetSceneName()
        {
            Assert.Throws<ArgumentException>(() => SceneTransitionRequest.Create(" "));
        }

        [Test]
        public void CreateClampsNegativeMinimumLoadingDuration()
        {
            var request = SceneTransitionRequest.Create("Main", minimumLoadingSeconds: -1f);

            Assert.That(request.MinimumLoadingSeconds, Is.EqualTo(0f));
        }
    }
}
