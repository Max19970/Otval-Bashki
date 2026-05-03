using System;
using Otval.Events;
using Otval.SceneLoading;
using UnityEngine;

namespace Otval.Dialogue
{
    [DisallowMultipleComponent]
    public sealed class DialogueEndedSceneTransition : MonoBehaviour
    {
        [SerializeField] private DialogueData dialogue;
        [SerializeField] private string targetSceneName = "Main";
        [SerializeField] private string loadingSceneName = SceneTransitionRequest.DefaultLoadingSceneName;
        [SerializeField] private float minimumLoadingSeconds = SceneTransitionRequest.DefaultMinimumLoadingSeconds;
        [SerializeField] private bool allowSceneActivation = true;

        private IDisposable subscription;

        private void OnEnable()
        {
            EnsureSubscribed();
        }

        private void Update()
        {
            EnsureSubscribed();
        }

        private void OnDisable()
        {
            subscription?.Dispose();
            subscription = null;
        }

        private void EnsureSubscribed()
        {
            if (subscription != null || !GameEventBus.IsInitialized)
            {
                return;
            }

            subscription = GameEventBus.Subscribe<DialogueEndedEvent>(HandleDialogueEnded);
        }

        private void HandleDialogueEnded(DialogueEndedEvent gameEvent)
        {
            if (dialogue == null)
            {
                Debug.LogWarning("DialogueEndedSceneTransition: No dialogue assigned.", this);
                return;
            }

            if (gameEvent.Dialogue != dialogue)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(targetSceneName))
            {
                Debug.LogWarning("DialogueEndedSceneTransition: No target scene assigned.", this);
                return;
            }

            var request = SceneTransitionRequest.Create(
                targetSceneName,
                loadingSceneName,
                minimumLoadingSeconds,
                allowSceneActivation);

            if (!SceneTransitionService.LoadScene(request))
            {
                Debug.LogWarning("DialogueEndedSceneTransition: Scene transition is already in progress.", this);
            }
        }

#if UNITY_EDITOR
        public void SetForTests(
            DialogueData dialogue,
            string targetSceneName,
            string loadingSceneName,
            float minimumLoadingSeconds,
            bool allowSceneActivation = true)
        {
            this.dialogue = dialogue;
            this.targetSceneName = targetSceneName;
            this.loadingSceneName = loadingSceneName;
            this.minimumLoadingSeconds = minimumLoadingSeconds;
            this.allowSceneActivation = allowSceneActivation;
        }

        public void SubscribeForTests()
        {
            EnsureSubscribed();
        }
#endif
    }
}
