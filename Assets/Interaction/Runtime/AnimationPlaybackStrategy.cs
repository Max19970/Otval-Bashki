using UnityEngine;

namespace Otval.Interaction
{
    public abstract class AnimationPlaybackStrategy : ScriptableObject
    {
        internal abstract bool CanCreateSession { get; }

        internal abstract AnimationPlaybackSession CreateSession();
    }
}
