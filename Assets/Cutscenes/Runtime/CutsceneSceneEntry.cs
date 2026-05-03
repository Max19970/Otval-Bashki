using System;
using UnityEngine;
using UnityEngine.Playables;

namespace Otval.Cutscenes
{
    [Serializable]
    public sealed class CutsceneSceneEntry
    {
        [SerializeField] private string id;
        [SerializeField] private PlayableDirector director;
        [SerializeField] private CutsceneOverlapPolicy overlapPolicy = CutsceneOverlapPolicy.Reject;

        public CutsceneSceneEntry(string id, PlayableDirector director, CutsceneOverlapPolicy overlapPolicy)
        {
            this.id = id;
            this.director = director;
            this.overlapPolicy = overlapPolicy;
        }

        public string Id => id;
        public PlayableDirector Director => director;
        public CutsceneOverlapPolicy OverlapPolicy => overlapPolicy;
        public bool HasValidId => !string.IsNullOrWhiteSpace(id);
    }
}
