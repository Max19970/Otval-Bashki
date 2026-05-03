using UnityEngine;
using UnityEngine.Playables;

namespace Otval.NPC
{
    public sealed class ClientQueueAnimatorPlayableBehaviour : PlayableBehaviour
    {
        private bool missingStateWarningLogged;

        public ClientQueueController Queue { get; set; }
        public ClientQueueSelectionStrategy SelectionStrategy { get; set; }
        public AnimationClip AnimationClip { get; set; }
        public string AnimatorStateName { get; set; }
        public int LayerIndex { get; set; }
        public ClientNpc SelectedClient { get; private set; }
        public Animator SelectedAnimator { get; private set; }

        public override void OnGraphStart(Playable playable)
        {
            ClearSelection();
        }

        public override void OnBehaviourPlay(Playable playable, FrameData info)
        {
            SelectClientForPlayback();
            ApplyAnimatorProgress(playable);
        }

        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            if (SelectedClient == null || SelectedAnimator == null)
            {
                SelectClientForPlayback();
            }

            ApplyAnimatorProgress(playable);
        }

        public override void OnBehaviourPause(Playable playable, FrameData info)
        {
            ClearSelection();
        }

        public void SelectClientForPlayback()
        {
            SelectedClient = SelectionStrategy != null ? SelectionStrategy.SelectClient(Queue) : null;
            SelectedAnimator = SelectedClient != null ? SelectedClient.GetComponentInChildren<Animator>(true) : null;
        }

        private void ApplyAnimatorProgress(Playable playable)
        {
            if (SelectedAnimator == null)
            {
                return;
            }

            string stateName = ResolveAnimatorStateName();
            if (string.IsNullOrWhiteSpace(stateName))
            {
                LogMissingStateWarning();
                return;
            }

            double duration = playable.GetDuration();
            float normalizedTime = duration > 0d ? Mathf.Clamp01((float)(playable.GetTime() / duration)) : 0f;
            SelectedAnimator.Play(Animator.StringToHash(stateName), LayerIndex, normalizedTime);
            SelectedAnimator.Update(0f);
        }

        private string ResolveAnimatorStateName()
        {
            return !string.IsNullOrWhiteSpace(AnimatorStateName)
                ? AnimatorStateName
                : AnimationClip != null
                    ? AnimationClip.name
                    : string.Empty;
        }

        private void LogMissingStateWarning()
        {
            if (missingStateWarningLogged)
            {
                return;
            }

            missingStateWarningLogged = true;
            Debug.LogWarning("ClientQueueAnimatorPlayableBehaviour: No animator state name or animation clip assigned.");
        }

        private void ClearSelection()
        {
            SelectedClient = null;
            SelectedAnimator = null;
            missingStateWarningLogged = false;
        }
    }
}
