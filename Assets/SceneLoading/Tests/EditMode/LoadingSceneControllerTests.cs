using NUnit.Framework;

namespace Otval.SceneLoading.Tests
{
    public sealed class LoadingSceneControllerTests
    {
        [Test]
        public void NormalizeProgressMapsAsyncProgressToFullRange()
        {
            Assert.That(LoadingSceneController.NormalizeProgress(0f), Is.EqualTo(0f));
            Assert.That(LoadingSceneController.NormalizeProgress(0.45f), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(LoadingSceneController.NormalizeProgress(0.9f), Is.EqualTo(1f));
        }

        [Test]
        public void NormalizeProgressClampsValuesOutsideExpectedRange()
        {
            Assert.That(LoadingSceneController.NormalizeProgress(-1f), Is.EqualTo(0f));
            Assert.That(LoadingSceneController.NormalizeProgress(1f), Is.EqualTo(1f));
        }

        [Test]
        public void CanActivateWhenProgressCompleteAndMinimumDurationElapsed()
        {
            Assert.That(LoadingSceneController.CanActivate(0.89f, 10f, 0.35f), Is.False);
            Assert.That(LoadingSceneController.CanActivate(0.9f, 0.1f, 0.35f), Is.False);
            Assert.That(LoadingSceneController.CanActivate(0.9f, 0.35f, 0.35f), Is.True);
        }
    }
}
