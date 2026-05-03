using Otval.Interaction;
using UnityEngine;

namespace Otval.Cutscenes
{
    public sealed class PlayCutsceneAction : InteractionAction
    {
        [SerializeField] private CutsceneService cutsceneService;
        [SerializeField] private CutsceneDefinition cutscene;
        [SerializeField] private bool oneShot;

        private bool hasPlayed;

        public override bool CanExecute(in InteractionRequest request)
        {
            return base.CanExecute(request) && !(oneShot && hasPlayed);
        }

        public override void Execute(in InteractionRequest request)
        {
            if (cutsceneService == null)
            {
                cutsceneService = FindAnyObjectByType<CutsceneService>();
            }

            if (cutsceneService == null)
            {
                Debug.LogError("PlayCutsceneAction: No CutsceneService found.");
                return;
            }

            if (cutscene == null)
            {
                Debug.LogWarning("PlayCutsceneAction: No cutscene definition assigned.");
                return;
            }

            if (cutsceneService.Play(cutscene))
            {
                hasPlayed = true;
            }
        }

#if UNITY_EDITOR
        public void SetForTests(CutsceneService cutsceneService, CutsceneDefinition cutscene, bool oneShot)
        {
            this.cutsceneService = cutsceneService;
            this.cutscene = cutscene;
            this.oneShot = oneShot;
        }
#endif
    }
}
