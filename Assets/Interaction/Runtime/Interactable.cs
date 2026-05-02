using UnityEngine;

namespace Otval.Interaction
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(InteractionOutlineTarget))]
    public sealed class Interactable : MonoBehaviour, IInteractionTarget
    {
        [SerializeField] private InteractableDefinition definition;
        [SerializeField] private Transform focusPointOverride;
        [SerializeField] private bool includeActionsInChildren = true;

        private bool consumed;

        public InteractableDefinition Definition => definition;
        public Transform FocusPoint => focusPointOverride != null ? focusPointOverride : transform;
        public bool IsConsumed => consumed;

        public bool CanInteract(in InteractionRequest request)
        {
            bool withinDistance = request.Distance <= 0f || definition == null || definition.MaxDistance <= 0f || request.Distance <= definition.MaxDistance;

            return isActiveAndEnabled
                && definition != null
                && withinDistance
                && (definition.CanRepeat || !consumed);
        }

        public InteractionPrompt GetPrompt(in InteractionRequest request)
        {
            return definition != null ? definition.CreatePrompt() : InteractionPrompt.Empty;
        }

        public void BeginInteraction(in InteractionRequest request)
        {
        }

        public void CancelInteraction(in InteractionRequest request)
        {
        }

        public void PerformInteraction(in InteractionRequest request)
        {
            if (!CanInteract(request))
            {
                return;
            }

            InteractionAction[] actions = includeActionsInChildren
                ? GetComponentsInChildren<InteractionAction>(true)
                : GetComponents<InteractionAction>();

            for (var i = 0; i < actions.Length; i++)
            {
                InteractionAction action = actions[i];

                if (action != null && action.CanExecute(request))
                {
                    action.Execute(request);
                }
            }

            if (!definition.CanRepeat)
            {
                consumed = true;
            }
        }

        public void ResetConsumed()
        {
            consumed = false;
        }

#if UNITY_EDITOR
        public void SetDefinitionForTests(InteractableDefinition definition)
        {
            this.definition = definition;
        }
#endif
    }
}
