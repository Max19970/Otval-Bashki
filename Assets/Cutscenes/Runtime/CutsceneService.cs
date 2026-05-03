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
        [SerializeField] private CutsceneSceneEntry[] sceneEntries = new CutsceneSceneEntry[0];
        [SerializeField] private PlayerControlLock playerControlLock;

        public bool IsPlaying => currentDirector != null;
        public string CurrentId { get; private set; }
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
                if (TryGetSceneEntry(id, out CutsceneSceneEntry sceneEntry))
                {
                    return Play(sceneEntry);
                }

                Debug.LogWarning("CutsceneService: Cannot play by id because no catalog is assigned and no matching scene entry exists.");
                return false;
            }

            if (catalog.TryGetDefinition(id, out CutsceneDefinition definition))
            {
                return Play(definition);
            }

            if (TryGetSceneEntry(id, out CutsceneSceneEntry fallbackSceneEntry))
            {
                return Play(fallbackSceneEntry);
            }

            Debug.LogWarning($"CutsceneService: Cutscene id '{id}' was not found.");
            return false;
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

            CurrentId = definition.Id;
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

        private bool Play(CutsceneSceneEntry entry)
        {
            ResolveReferences();

            if (!CanPlay(entry))
            {
                return false;
            }

            if (IsPlaying)
            {
                if (entry.OverlapPolicy == CutsceneOverlapPolicy.Reject)
                {
                    return false;
                }

                EndCurrent(CutsceneEndReason.Interrupted, true);
            }

            CurrentId = entry.Id;
            CurrentDefinition = null;
            currentDirector = entry.Director;
            controlToken = runtimeControlLock?.Acquire();

            currentDirector.stopped += HandleDirectorStopped;

            if (!suppressDirectorPlaybackForTests)
            {
                currentDirector.Play();
            }

            PublishStarted(CurrentId, null);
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

        private bool CanPlay(CutsceneSceneEntry entry)
        {
            if (entry == null)
            {
                Debug.LogWarning("CutsceneService: Cannot play a null scene cutscene entry.");
                return false;
            }

            if (!entry.HasValidId)
            {
                Debug.LogWarning("CutsceneService: Cannot play a scene cutscene entry with an empty id.");
                return false;
            }

            if (entry.Director == null)
            {
                Debug.LogWarning($"CutsceneService: Scene cutscene '{entry.Id}' has no PlayableDirector.");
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
            string endedId = CurrentId;
            PlayableDirector endedDirector = currentDirector;
            IDisposable endedToken = controlToken;

            CurrentId = string.Empty;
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
            PublishEnded(endedId, endedDefinition, reason);
        }

        private bool TryGetSceneEntry(string id, out CutsceneSceneEntry entry)
        {
            entry = null;

            if (string.IsNullOrWhiteSpace(id) || sceneEntries == null)
            {
                return false;
            }

            for (int i = 0; i < sceneEntries.Length; i++)
            {
                CutsceneSceneEntry candidate = sceneEntries[i];

                if (candidate != null && string.Equals(candidate.Id, id, StringComparison.Ordinal))
                {
                    entry = candidate;
                    return true;
                }
            }

            return false;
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
            PublishStarted(definition != null ? definition.Id : string.Empty, definition);
        }

        private static void PublishStarted(string id, CutsceneDefinition definition)
        {
            if (GameEventBus.IsInitialized)
            {
                GameEventBus.Publish(new CutsceneStartedEvent(id, definition));
            }
        }

        private static void PublishEnded(string id, CutsceneDefinition definition, CutsceneEndReason reason)
        {
            if (GameEventBus.IsInitialized)
            {
                GameEventBus.Publish(new CutsceneEndedEvent(id, definition, reason));
            }
        }

#if UNITY_EDITOR
        public void SetReferencesForTests(CutsceneCatalog catalog, IPlayerControlLock playerControlLock)
        {
            this.catalog = catalog;
            runtimeControlLock = playerControlLock;
            suppressDirectorPlaybackForTests = true;
        }

        public void SetSceneEntriesForTests(params CutsceneSceneEntry[] sceneEntries)
        {
            this.sceneEntries = sceneEntries;
        }

        public void HandleDirectorStoppedForTests(PlayableDirector director)
        {
            HandleDirectorStopped(director);
        }
#endif
    }
}
