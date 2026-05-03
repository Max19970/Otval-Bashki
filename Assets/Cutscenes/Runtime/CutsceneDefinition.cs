using UnityEngine;
using UnityEngine.Timeline;

namespace Otval.Cutscenes
{
    [CreateAssetMenu(menuName = "Otval/Cutscenes/Cutscene Definition", fileName = "CutsceneDefinition")]
    public sealed class CutsceneDefinition : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private TimelineAsset timeline;
        [SerializeField] private CutsceneOverlapPolicy overlapPolicy = CutsceneOverlapPolicy.Reject;

        public string Id => id;
        public TimelineAsset Timeline => timeline;
        public CutsceneOverlapPolicy OverlapPolicy => overlapPolicy;

        public bool HasValidId => !string.IsNullOrWhiteSpace(id);

#if UNITY_EDITOR
        public void SetForTests(string id, TimelineAsset timeline, CutsceneOverlapPolicy overlapPolicy = CutsceneOverlapPolicy.Reject)
        {
            this.id = id;
            this.timeline = timeline;
            this.overlapPolicy = overlapPolicy;
        }
#endif
    }
}
