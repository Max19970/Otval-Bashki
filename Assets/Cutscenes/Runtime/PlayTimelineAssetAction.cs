using Otval.Interaction;
using UnityEngine;
using UnityEngine.Timeline;

namespace Otval.Cutscenes
{
    public sealed class PlayTimelineAssetAction : InteractionAction
    {
        [SerializeField] private CutsceneService cutsceneService;
        [SerializeField] private TimelineAsset timeline;
        [SerializeField] private CutsceneOverlapPolicy overlapPolicy = CutsceneOverlapPolicy.Reject;
        [SerializeField] private bool oneShot;

        private bool hasPlayed;

        public override bool CanExecute(in InteractionRequest request)
        {
            return base.CanExecute(request) && timeline != null && !(oneShot && hasPlayed);
        }

        public override void Execute(in InteractionRequest request)
        {
            if (cutsceneService == null)
            {
                cutsceneService = FindAnyObjectByType<CutsceneService>();
            }

            if (cutsceneService == null)
            {
                Debug.LogError("PlayTimelineAssetAction: No CutsceneService found.");
                return;
            }

            if (timeline == null)
            {
                Debug.LogWarning("PlayTimelineAssetAction: No timeline asset assigned.");
                return;
            }

            if (cutsceneService.Play(timeline, overlapPolicy))
            {
                hasPlayed = true;
            }
        }

#if UNITY_EDITOR
        public void SetForTests(CutsceneService cutsceneService, TimelineAsset timeline, bool oneShot, CutsceneOverlapPolicy overlapPolicy)
        {
            this.cutsceneService = cutsceneService;
            this.timeline = timeline;
            this.oneShot = oneShot;
            this.overlapPolicy = overlapPolicy;
        }
#endif
    }
}
