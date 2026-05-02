using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Otval.SceneLoading
{
    [DisallowMultipleComponent]
    public sealed class LoadingSceneController : MonoBehaviour
    {
        private const float SceneReadyProgress = 0.9f;

        [SerializeField] private LoadingScreenView loadingScreenView;
        [SerializeField] private string fallbackSceneName = "Menu";

        private void Start()
        {
            StartCoroutine(LoadTargetSceneRoutine());
        }

        public static float NormalizeProgress(float asyncProgress)
        {
            return Mathf.Clamp01(asyncProgress / SceneReadyProgress);
        }

        public static bool CanActivate(float asyncProgress, float elapsedSeconds, float minimumLoadingSeconds)
        {
            return asyncProgress >= SceneReadyProgress && elapsedSeconds >= minimumLoadingSeconds;
        }

        private IEnumerator LoadTargetSceneRoutine()
        {
            SceneTransitionRequest request;

            if (!SceneTransitionService.TryConsumePendingRequest(out request))
            {
                if (string.IsNullOrWhiteSpace(fallbackSceneName))
                {
                    Debug.LogWarning("Loading scene opened without a pending scene transition request.");
                    yield break;
                }

                Debug.LogWarning($"Loading scene opened without a pending request. Falling back to '{fallbackSceneName}'.");
                request = SceneTransitionRequest.Create(fallbackSceneName, minimumLoadingSeconds: 0f);
            }

            AsyncOperation operation = SceneManager.LoadSceneAsync(request.TargetSceneName);

            if (operation == null)
            {
                Debug.LogError($"Could not start async load for scene '{request.TargetSceneName}'.");
                yield break;
            }

            operation.allowSceneActivation = false;

            float elapsedSeconds = 0f;

            while (!CanActivate(operation.progress, elapsedSeconds, request.MinimumLoadingSeconds))
            {
                loadingScreenView?.SetProgress(NormalizeProgress(operation.progress));
                elapsedSeconds += Time.unscaledDeltaTime;
                yield return null;
            }

            loadingScreenView?.SetProgress(1f);

            if (request.AllowSceneActivation)
            {
                operation.allowSceneActivation = true;
            }
        }
    }
}
