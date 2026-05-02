using UnityEngine;
using UnityEngine.Events;

namespace Otval.Interaction
{
    public sealed class InvokeUnityEventAction : InteractionAction
    {
        [SerializeField] private UnityEvent onInteract = new UnityEvent();

        public override void Execute(in InteractionRequest request)
        {
            onInteract.Invoke();
        }

#if UNITY_EDITOR
        public void SetEventForTests(UnityEvent interactionEvent)
        {
            onInteract = interactionEvent;
        }
#endif
    }
}
