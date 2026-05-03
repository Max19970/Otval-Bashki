using UnityEngine;

namespace Otval.Interaction
{
    public sealed class PlayAnimationInteractionAction : InteractionAction
    {
        [SerializeField] private Animator animator;
        [SerializeField] private AnimationPlaybackStrategy strategy;

        private AnimationPlaybackStrategy sessionStrategy;
        private AnimationPlaybackSession session;

        public override bool CanExecute(in InteractionRequest request)
        {
            return base.CanExecute(request) && ResolveAnimator() != null && ResolveSession()?.CanPlay == true;
        }

        public override void Execute(in InteractionRequest request)
        {
            Animator resolvedAnimator = ResolveAnimator();
            AnimationPlaybackSession resolvedSession = ResolveSession();

            if (resolvedAnimator == null || resolvedSession?.CanPlay != true)
            {
                return;
            }

            resolvedSession.Play(resolvedAnimator);
        }

        private Animator ResolveAnimator()
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>(true);
            }

            return animator;
        }

        private AnimationPlaybackSession ResolveSession()
        {
            if (strategy == null || !strategy.CanCreateSession)
            {
                session = null;
                sessionStrategy = null;
                return null;
            }

            if (session == null || sessionStrategy != strategy)
            {
                session = strategy.CreateSession();
                sessionStrategy = strategy;
            }

            return session;
        }

#if UNITY_EDITOR
        public void SetForTests(Animator animator, AnimationPlaybackStrategy strategy)
        {
            this.animator = animator;
            this.strategy = strategy;
            session = null;
            sessionStrategy = null;
        }
#endif
    }
}
