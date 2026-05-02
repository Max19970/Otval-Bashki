using UnityEngine;

namespace Otval.Interaction
{
    public readonly struct InteractionRequest
    {
        public InteractionRequest(GameObject actor, Transform viewTransform, IInteractionTarget target, InteractionInputPhase phase, float time, float distance = 0f, Vector3 hitPoint = default)
        {
            Actor = actor;
            ViewTransform = viewTransform;
            Target = target;
            Phase = phase;
            Time = time;
            Distance = distance > 0f ? distance : 0f;
            HitPoint = hitPoint;
        }

        public GameObject Actor { get; }
        public Transform ViewTransform { get; }
        public IInteractionTarget Target { get; }
        public InteractionInputPhase Phase { get; }
        public float Time { get; }
        public float Distance { get; }
        public Vector3 HitPoint { get; }
    }
}
