using System;
using Otval.Cutscenes;
using Otval.Events;
using UnityEngine;

namespace Otval.NPC
{
    [DisallowMultipleComponent]
    public sealed class ClientLevelCompletedCutscenePlayer : MonoBehaviour
    {
        [SerializeField] private CutsceneService cutsceneService;
        [SerializeField] private string cutsceneId = "final";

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

            subscription = GameEventBus.Subscribe<ClientLevelCompletedEvent>(HandleLevelCompleted);
        }

        private void HandleLevelCompleted(ClientLevelCompletedEvent gameEvent)
        {
            if (cutsceneService == null)
            {
                cutsceneService = FindAnyObjectByType<CutsceneService>();
            }

            if (cutsceneService == null)
            {
                Debug.LogError("ClientLevelCompletedCutscenePlayer: No CutsceneService found.", this);
                return;
            }

            if (string.IsNullOrWhiteSpace(cutsceneId))
            {
                Debug.LogWarning("ClientLevelCompletedCutscenePlayer: No cutscene id assigned.", this);
                return;
            }

            cutsceneService.Play(cutsceneId);
        }

#if UNITY_EDITOR
        public void SetForTests(CutsceneService cutsceneService, string cutsceneId)
        {
            this.cutsceneService = cutsceneService;
            this.cutsceneId = cutsceneId;
        }

        public void SubscribeForTests()
        {
            EnsureSubscribed();
        }
#endif
    }
}
