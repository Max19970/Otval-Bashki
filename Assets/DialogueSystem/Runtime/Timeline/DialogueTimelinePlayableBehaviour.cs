using UnityEngine;
using UnityEngine.Playables;

namespace Otval.Dialogue
{
    public sealed class DialogueTimelinePlayableBehaviour : PlayableBehaviour
    {
        private bool missingReferenceWarningLogged;

        public DialogueManager DialogueManager { get; set; }
        public DialogueData Dialogue { get; set; }
        public bool HasStarted { get; private set; }

        public override void OnGraphStart(Playable playable)
        {
            ResetPlaybackState();
        }

        public override void OnBehaviourPlay(Playable playable, FrameData info)
        {
            if (DialogueManager != null)
            {
                TryStartDialogue(playable, null);
            }
        }

        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            TryStartDialogue(playable, playerData);
        }

        private void TryStartDialogue(Playable playable, object playerData)
        {
            if (HasStarted)
            {
                return;
            }

            DialogueManager manager = DialogueManager != null ? DialogueManager : playerData as DialogueManager;
            if (manager == null || Dialogue == null)
            {
                LogMissingReferenceWarning(manager);
                return;
            }

            manager.StartDialogue(Dialogue, ResolveDuration(playable));
            HasStarted = true;
        }

        private static float ResolveDuration(Playable playable)
        {
            if (!playable.IsValid())
            {
                return 0f;
            }

            double duration = playable.GetDuration();
            return duration > 0d && !double.IsInfinity(duration) ? (float)duration : 0f;
        }

        private void LogMissingReferenceWarning(DialogueManager manager)
        {
            if (missingReferenceWarningLogged)
            {
                return;
            }

            missingReferenceWarningLogged = true;
            Debug.LogWarning(manager == null
                ? "DialogueTimelinePlayableBehaviour: No DialogueManager assigned or bound to the track."
                : "DialogueTimelinePlayableBehaviour: No DialogueData assigned.");
        }

        private void ResetPlaybackState()
        {
            HasStarted = false;
            missingReferenceWarningLogged = false;
        }
    }
}
