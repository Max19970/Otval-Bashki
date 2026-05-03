using Otval.Interaction;
using UnityEngine;

namespace Otval.Cutscenes
{
    public sealed class PlayCutsceneAction : InteractionAction
    {
        [SerializeField] private CutsceneService cutsceneService;
        [SerializeField] private CutsceneDefinition cutscene;
        [SerializeField] private string cutsceneId;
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

            bool started;

            if (cutscene != null)
            {
                started = cutsceneService.Play(cutscene);
            }
            else if (!string.IsNullOrWhiteSpace(cutsceneId))
            {
                started = cutsceneService.Play(cutsceneId);
            }
            else
            {
                Debug.LogWarning("PlayCutsceneAction: No cutscene definition or id assigned.");
                return;
            }

            if (started)
            {
                hasPlayed = true;
            }
        }

#if UNITY_EDITOR
        public void SetForTests(CutsceneService cutsceneService, CutsceneDefinition cutscene, bool oneShot)
        {
            SetForTests(cutsceneService, cutscene, oneShot, string.Empty);
        }

        public void SetForTests(CutsceneService cutsceneService, CutsceneDefinition cutscene, bool oneShot, string cutsceneId)
        {
            this.cutsceneService = cutsceneService;
            this.cutscene = cutscene;
            this.oneShot = oneShot;
            this.cutsceneId = cutsceneId;
        }
#endif
    }
}
