using UnityEngine;

namespace Otval.Interaction
{
    internal abstract class AnimationPlaybackSession
    {
        public abstract bool CanPlay { get; }

        public abstract void Play(Animator animator);

        internal static void PlayAnimatorState(
            Animator animator,
            AnimationClip clip,
            string animatorStateName,
            int layerIndex,
            float normalizedTime)
        {
            if (animator == null)
            {
                return;
            }

            string stateName = !string.IsNullOrWhiteSpace(animatorStateName)
                ? animatorStateName
                : clip != null
                    ? clip.name
                    : string.Empty;

            if (string.IsNullOrWhiteSpace(stateName))
            {
                return;
            }

            animator.Play(Animator.StringToHash(stateName), layerIndex, normalizedTime);
            animator.Update(0f);
        }
    }
}
