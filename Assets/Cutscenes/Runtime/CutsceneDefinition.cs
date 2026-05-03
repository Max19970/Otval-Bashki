using UnityEngine;
using UnityEngine.Playables;

namespace Otval.Cutscenes
{
    [CreateAssetMenu(menuName = "Otval/Cutscenes/Cutscene Definition", fileName = "CutsceneDefinition")]
    public sealed class CutsceneDefinition : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private PlayableDirector director;
        [SerializeField] private CutsceneOverlapPolicy overlapPolicy = CutsceneOverlapPolicy.Reject;

        public string Id => id;
        public PlayableDirector Director => director;
        public CutsceneOverlapPolicy OverlapPolicy => overlapPolicy;

        public bool HasValidId => !string.IsNullOrWhiteSpace(id);

#if UNITY_EDITOR
        public void SetForTests(string id, PlayableDirector director, CutsceneOverlapPolicy overlapPolicy = CutsceneOverlapPolicy.Reject)
        {
            this.id = id;
            this.director = director;
            this.overlapPolicy = overlapPolicy;
        }
#endif
    }
}
