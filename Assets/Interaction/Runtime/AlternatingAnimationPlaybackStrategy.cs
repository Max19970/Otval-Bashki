using UnityEngine;

namespace Otval.Interaction
{
    [CreateAssetMenu(menuName = "Otval/Interaction/Animation Playback/Alternating", fileName = "AlternatingAnimationPlaybackStrategy")]
    public sealed class AlternatingAnimationPlaybackStrategy : AnimationPlaybackStrategy
    {
        [SerializeField] private AnimationClip firstClip;
        [SerializeField] private string firstAnimatorStateName;
        [SerializeField] private AnimationClip secondClip;
        [SerializeField] private string secondAnimatorStateName;
        [SerializeField] private int layerIndex;
        [SerializeField, Range(0f, 1f)] private float normalizedTime;

        internal override bool CanCreateSession => HasFirstState && HasSecondState;

        private bool HasFirstState => firstClip != null || !string.IsNullOrWhiteSpace(firstAnimatorStateName);
        private bool HasSecondState => secondClip != null || !string.IsNullOrWhiteSpace(secondAnimatorStateName);

        internal override AnimationPlaybackSession CreateSession()
        {
            return new Session(this);
        }

        private void PlayFirst(Animator animator)
        {
            AnimationPlaybackSession.PlayAnimatorState(animator, firstClip, firstAnimatorStateName, layerIndex, normalizedTime);
        }

        private void PlaySecond(Animator animator)
        {
            AnimationPlaybackSession.PlayAnimatorState(animator, secondClip, secondAnimatorStateName, layerIndex, normalizedTime);
        }

        private sealed class Session : AnimationPlaybackSession
        {
            private readonly AlternatingAnimationPlaybackStrategy strategy;
            private bool shouldPlayFirst = true;

            public Session(AlternatingAnimationPlaybackStrategy strategy)
            {
                this.strategy = strategy;
            }

            public override bool CanPlay => strategy != null && strategy.CanCreateSession;

            public override void Play(Animator animator)
            {
                if (strategy == null)
                {
                    return;
                }

                if (shouldPlayFirst)
                {
                    strategy.PlayFirst(animator);
                }
                else
                {
                    strategy.PlaySecond(animator);
                }

                shouldPlayFirst = !shouldPlayFirst;
            }
        }

#if UNITY_EDITOR
        public void SetClipsForTests(AnimationClip firstClip, AnimationClip secondClip)
        {
            this.firstClip = firstClip;
            this.secondClip = secondClip;
            firstAnimatorStateName = string.Empty;
            secondAnimatorStateName = string.Empty;
        }

        public void SetForTests(
            AnimationClip firstClip,
            AnimationClip secondClip,
            string firstAnimatorStateName,
            string secondAnimatorStateName,
            int layerIndex = 0,
            float normalizedTime = 0f)
        {
            this.firstClip = firstClip;
            this.secondClip = secondClip;
            this.firstAnimatorStateName = firstAnimatorStateName;
            this.secondAnimatorStateName = secondAnimatorStateName;
            this.layerIndex = layerIndex;
            this.normalizedTime = normalizedTime;
        }
#endif
    }
}
