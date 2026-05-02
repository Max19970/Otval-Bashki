using UnityEngine;

namespace Otval.Interaction
{
    public readonly struct InteractionTargetHit
    {
        public InteractionTargetHit(IInteractionTarget target, float distance, Vector3 point, float score)
        {
            Target = target;
            Distance = distance;
            Point = point;
            Score = score;
        }

        public IInteractionTarget Target { get; }
        public float Distance { get; }
        public Vector3 Point { get; }
        public float Score { get; }
    }
}
