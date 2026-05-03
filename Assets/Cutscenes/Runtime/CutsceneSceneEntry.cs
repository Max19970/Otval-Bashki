using System;
using UnityEngine;
using UnityEngine.Timeline;

namespace Otval.Cutscenes
{
    [Serializable]
    public sealed class CutsceneSceneEntry
    {
        [SerializeField] private string id;
        [SerializeField] private TimelineAsset timeline;
        [SerializeField] private CutsceneOverlapPolicy overlapPolicy = CutsceneOverlapPolicy.Reject;

        public CutsceneSceneEntry(string id, TimelineAsset timeline, CutsceneOverlapPolicy overlapPolicy)
        {
            this.id = id;
            this.timeline = timeline;
            this.overlapPolicy = overlapPolicy;
        }

        public string Id => id;
        public TimelineAsset Timeline => timeline;
        public CutsceneOverlapPolicy OverlapPolicy => overlapPolicy;
        public bool HasValidId => !string.IsNullOrWhiteSpace(id);
    }
}
