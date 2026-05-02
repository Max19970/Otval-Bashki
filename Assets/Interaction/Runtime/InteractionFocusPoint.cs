using UnityEngine;

namespace Otval.Interaction
{
    [DisallowMultipleComponent]
    public sealed class InteractionFocusPoint : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour targetOverride;
        [SerializeField, Min(0f)] private float focusRadius = 0.35f;

        public float FocusRadius => focusRadius;

        public bool TryGetTarget(out IInteractionTarget target)
        {
            if (targetOverride is IInteractionTarget explicitTarget)
            {
                target = explicitTarget;
                return true;
            }

            target = GetComponentInParent<IInteractionTarget>();
            return target != null;
        }
    }
}
