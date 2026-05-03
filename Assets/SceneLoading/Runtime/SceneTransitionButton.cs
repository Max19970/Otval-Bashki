using UnityEngine;

namespace Otval.SceneLoading
{
    public sealed class SceneTransitionButton : MonoBehaviour
    {
        [SerializeField] private string targetSceneName = "Main";
        [SerializeField] private string loadingSceneName = SceneTransitionRequest.DefaultLoadingSceneName;
        [SerializeField] private float minimumLoadingSeconds = SceneTransitionRequest.DefaultMinimumLoadingSeconds;

        public void LoadTargetScene()
        {
            var request = SceneTransitionRequest.Create(targetSceneName, loadingSceneName, minimumLoadingSeconds);
            SceneTransitionService.LoadScene(request);
        }
    }
}
