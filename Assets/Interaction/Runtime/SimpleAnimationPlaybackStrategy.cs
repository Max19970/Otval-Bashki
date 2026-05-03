using UnityEngine;

namespace Otval.Interaction
{
    [CreateAssetMenu(menuName = "Otval/Interaction/Animation Playback/Simple", fileName = "SimpleAnimationPlaybackStrategy")]
    public sealed class SimpleAnimationPlaybackStrategy : AnimationPlaybackStrategy
    {
        [SerializeField] private AnimationClip clip;
        [SerializeField] private string animatorStateName;
        [SerializeField] private int layerIndex;
        [SerializeField, Range(0f, 1f)] private float normalizedTime;

        internal override bool CanCreateSession => clip != null || !string.IsNullOrWhiteSpace(animatorStateName);

        internal override AnimationPlaybackSession CreateSession()
        {
            return new Session(this);
        }

        private void Play(Animator animator)
        {
            AnimationPlaybackSession.PlayAnimatorState(animator, clip, animatorStateName, layerIndex, normalizedTime);
        }

        private sealed class Session : AnimationPlaybackSession
        {
            private readonly SimpleAnimationPlaybackStrategy strategy;

            public Session(SimpleAnimationPlaybackStrategy strategy)
            {
                this.strategy = strategy;
            }

            public override bool CanPlay => strategy != null && strategy.CanCreateSession;

            public override void Play(Animator animator)
            {
                strategy?.Play(animator);
            }
        }

#if UNITY_EDITOR
        public void SetClipForTests(AnimationClip clip)
        {
            this.clip = clip;
            animatorStateName = string.Empty;
        }

        public void SetForTests(AnimationClip clip, string animatorStateName, int layerIndex = 0, float normalizedTime = 0f)
        {
            this.clip = clip;
            this.animatorStateName = animatorStateName;
            this.layerIndex = layerIndex;
            this.normalizedTime = normalizedTime;
        }
#endif
    }
}
