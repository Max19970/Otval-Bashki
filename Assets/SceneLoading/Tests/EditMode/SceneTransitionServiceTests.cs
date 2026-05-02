using NUnit.Framework;

namespace Otval.SceneLoading.Tests
{
    public sealed class SceneTransitionServiceTests
    {
        [TearDown]
        public void TearDown()
        {
            SceneTransitionService.ResetForTests();
        }

        [Test]
        public void LoadSceneStoresPendingRequestAndLoadsLoadingScene()
        {
            string loadedScene = null;
            SceneTransitionService.SetSceneLoaderForTests(name => loadedScene = name);

            bool started = SceneTransitionService.LoadScene("Main");

            Assert.That(started, Is.True);
            Assert.That(loadedScene, Is.EqualTo("Loading"));
            Assert.That(SceneTransitionService.TryConsumePendingRequest(out SceneTransitionRequest request), Is.True);
            Assert.That(request.TargetSceneName, Is.EqualTo("Main"));
        }

        [Test]
        public void LoadSceneRejectsOverlappingTransition()
        {
            SceneTransitionService.SetSceneLoaderForTests(_ => { });

            Assert.That(SceneTransitionService.LoadScene("Main"), Is.True);
            Assert.That(SceneTransitionService.LoadScene("Level02"), Is.False);
        }

        [Test]
        public void ConsumePendingRequestClearsTransitionState()
        {
            SceneTransitionService.SetSceneLoaderForTests(_ => { });
            SceneTransitionService.LoadScene("Main");

            Assert.That(SceneTransitionService.TryConsumePendingRequest(out _), Is.True);
            Assert.That(SceneTransitionService.TryConsumePendingRequest(out _), Is.False);
            Assert.That(SceneTransitionService.LoadScene("Level02"), Is.True);
        }
    }
}
