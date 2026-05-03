using System;
using Otval.Events;
using UnityEngine;
using UnityEngine.Playables;

namespace Otval.Cutscenes
{
    [DisallowMultipleComponent]
    public sealed class CutsceneService : MonoBehaviour
    {
        [SerializeField] private CutsceneCatalog catalog;
        [SerializeField] private PlayerControlLock playerControlLock;

        public bool IsPlaying => CurrentDefinition != null;
        public CutsceneDefinition CurrentDefinition { get; private set; }
        public CutsceneEndReason LastEndReason { get; private set; }

        private IPlayerControlLock runtimeControlLock;
        private IDisposable controlToken;
        private PlayableDirector currentDirector;
        private bool suppressDirectorPlaybackForTests;

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnDisable()
        {
            if (IsPlaying)
            {
                EndCurrent(CutsceneEndReason.Stopped, true);
            }
        }

        public bool Play(string id)
        {
            ResolveReferences();

            if (catalog == null)
            {
                Debug.LogWarning("CutsceneService: Cannot play by id because no catalog is assigned.");
                return false;
            }

            if (!catalog.TryGetDefinition(id, out CutsceneDefinition definition))
            {
                Debug.LogWarning($"CutsceneService: Cutscene id '{id}' was not found.");
                return false;
            }

            return Play(definition);
        }

        public bool Play(CutsceneDefinition definition)
        {
            ResolveReferences();

            if (!CanPlay(definition))
            {
                return false;
            }

            if (IsPlaying)
            {
                if (definition.OverlapPolicy == CutsceneOverlapPolicy.Reject)
                {
                    return false;
                }

                EndCurrent(CutsceneEndReason.Interrupted, true);
            }

            CurrentDefinition = definition;
            currentDirector = definition.Director;
            controlToken = runtimeControlLock?.Acquire();

            currentDirector.stopped += HandleDirectorStopped;

            if (!suppressDirectorPlaybackForTests)
            {
                currentDirector.Play();
            }

            PublishStarted(definition);
            return true;
        }

        public bool StopCurrent()
        {
            if (!IsPlaying)
            {
                return false;
            }

            EndCurrent(CutsceneEndReason.Stopped, true);
            return true;
        }

        private bool CanPlay(CutsceneDefinition definition)
        {
            if (definition == null)
            {
                Debug.LogWarning("CutsceneService: Cannot play a null cutscene definition.");
                return false;
            }

            if (!definition.HasValidId)
            {
                Debug.LogWarning("CutsceneService: Cannot play a cutscene definition with an empty id.");
                return false;
            }

            if (definition.Director == null)
            {
                Debug.LogWarning($"CutsceneService: Cutscene '{definition.Id}' has no PlayableDirector.");
                return false;
            }

            return true;
        }

        private void HandleDirectorStopped(PlayableDirector director)
        {
            if (director != currentDirector)
            {
                return;
            }

            EndCurrent(CutsceneEndReason.Completed, false);
        }

        private void EndCurrent(CutsceneEndReason reason, bool stopDirector)
        {
            CutsceneDefinition endedDefinition = CurrentDefinition;
            PlayableDirector endedDirector = currentDirector;
            IDisposable endedToken = controlToken;

            CurrentDefinition = null;
            currentDirector = null;
            controlToken = null;
            LastEndReason = reason;

            if (endedDirector != null)
            {
                endedDirector.stopped -= HandleDirectorStopped;

                if (stopDirector && !suppressDirectorPlaybackForTests)
                {
                    endedDirector.Stop();
                }
            }

            endedToken?.Dispose();
            PublishEnded(endedDefinition, reason);
        }

        private void ResolveReferences()
        {
            if (playerControlLock == null)
            {
                playerControlLock = FindAnyObjectByType<PlayerControlLock>();
            }

            if (runtimeControlLock == null)
            {
                runtimeControlLock = playerControlLock;
            }
        }

        private static void PublishStarted(CutsceneDefinition definition)
        {
            if (GameEventBus.IsInitialized)
            {
                GameEventBus.Publish(new CutsceneStartedEvent(definition));
            }
        }

        private static void PublishEnded(CutsceneDefinition definition, CutsceneEndReason reason)
        {
            if (GameEventBus.IsInitialized)
            {
                GameEventBus.Publish(new CutsceneEndedEvent(definition, reason));
            }
        }

#if UNITY_EDITOR
        public void SetReferencesForTests(CutsceneCatalog catalog, IPlayerControlLock playerControlLock)
        {
            this.catalog = catalog;
            runtimeControlLock = playerControlLock;
            suppressDirectorPlaybackForTests = true;
        }

        public void HandleDirectorStoppedForTests(PlayableDirector director)
        {
            HandleDirectorStopped(director);
        }
#endif
    }
}
