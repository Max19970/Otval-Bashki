using System;
using Otval.Events;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Serialization;
using UnityEngine.Timeline;

namespace Otval.Cutscenes
{
    [DisallowMultipleComponent]
    public sealed class CutsceneService : MonoBehaviour
    {
        [SerializeField] private CutsceneCatalog catalog;
        [SerializeField] private CutsceneSceneEntry[] sceneEntries = new CutsceneSceneEntry[0];
        [SerializeField] private PlayerControlLock playerControlLock;
        [FormerlySerializedAs("timelineDirector")]
        [SerializeField] private PlayableDirector director;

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

        public void PlayById(string id)
        {
            Play(id);
        }

        public bool Play(CutsceneDefinition definition)
        {
            ResolveReferences();

            if (!CanPlay(definition))
            {
                return false;
            }

            return PlayTimeline(definition.Id, definition, definition.Timeline, definition.OverlapPolicy);
        }

        public bool Play(TimelineAsset timeline, CutsceneOverlapPolicy overlapPolicy = CutsceneOverlapPolicy.Reject)
        {
            ResolveReferences();

            if (!CanPlay(timeline))
            {
                return false;
            }

            return PlayTimeline(timeline.name, null, timeline, overlapPolicy);
        }

        private bool Play(CutsceneSceneEntry entry)
        {
            ResolveReferences();

            if (!CanPlay(entry))
            {
                return false;
            }

            return PlayTimeline(entry.Id, null, entry.Timeline, entry.OverlapPolicy);
        }

        private bool CanPlay(TimelineAsset timeline)
        {
            if (timeline == null)
            {
                Debug.LogWarning("CutsceneService: Cannot play a null timeline asset.");
                return false;
            }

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

            if (definition.Timeline == null)
            {
                Debug.LogWarning($"CutsceneService: Cutscene '{definition.Id}' has no timeline asset.");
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

            if (entry.Timeline == null)
            {
                Debug.LogWarning($"CutsceneService: Scene cutscene '{entry.Id}' has no timeline asset.");
                return false;
            }

            return true;
        }

        private bool PlayTimeline(string id, CutsceneDefinition definition, TimelineAsset timeline, CutsceneOverlapPolicy overlapPolicy)
        {
            if (!TryGetDirector(out PlayableDirector playbackDirector))
            {
                return false;
            }

            if (IsPlaying)
            {
                if (overlapPolicy == CutsceneOverlapPolicy.Reject)
                {
                    return false;
                }

                EndCurrent(CutsceneEndReason.Interrupted, true);
            }

            CurrentId = id;
            CurrentDefinition = definition;
            currentDirector = playbackDirector;
            currentDirector.playableAsset = timeline;
            controlToken = runtimeControlLock?.Acquire();

            currentDirector.stopped += HandleDirectorStopped;

            if (!suppressDirectorPlaybackForTests)
            {
                currentDirector.Play();
            }

            PublishStarted(CurrentId, definition);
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

        private bool TryGetDirector(out PlayableDirector playbackDirector)
        {
            playbackDirector = director;

            if (playbackDirector == null)
            {
                Debug.LogWarning("CutsceneService: No PlayableDirector assigned.");
                return false;
            }

            return true;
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
            SetReferencesForTests(catalog, playerControlLock, null);
        }

        public void SetReferencesForTests(CutsceneCatalog catalog, IPlayerControlLock playerControlLock, PlayableDirector director)
        {
            this.catalog = catalog;
            this.director = director;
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
