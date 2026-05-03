using System;
using UnityEngine.SceneManagement;

namespace Otval.SceneLoading
{
    public static class SceneTransitionService
    {
        private static Action<string> sceneLoader = SceneManager.LoadScene;
        private static SceneTransitionRequest pendingRequest;
        private static bool hasPendingRequest;

        public static bool LoadScene(string targetSceneName)
        {
            return LoadScene(SceneTransitionRequest.Create(targetSceneName));
        }

        public static bool LoadScene(SceneTransitionRequest request)
        {
            if (hasPendingRequest)
            {
                return false;
            }

            pendingRequest = request;
            hasPendingRequest = true;
            sceneLoader.Invoke(request.LoadingSceneName);
            return true;
        }

        public static bool TryConsumePendingRequest(out SceneTransitionRequest request)
        {
            if (!hasPendingRequest)
            {
                request = default;
                return false;
            }

            request = pendingRequest;
            pendingRequest = default;
            hasPendingRequest = false;
            return true;
        }

        public static void ResetForTests()
        {
            pendingRequest = default;
            hasPendingRequest = false;
            sceneLoader = SceneManager.LoadScene;
        }

        public static void SetSceneLoaderForTests(Action<string> loader)
        {
            sceneLoader = loader ?? throw new ArgumentNullException(nameof(loader));
        }
    }
}
