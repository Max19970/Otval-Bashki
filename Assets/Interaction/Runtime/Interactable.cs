using System.Collections.Generic;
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
        [SerializeField] private List<Collider> additionalColliders = new List<Collider>();

        private static readonly Dictionary<Collider, Interactable> registeredColliderTargets = new Dictionary<Collider, Interactable>();
        private readonly List<Collider> registeredColliders = new List<Collider>();
        private bool consumed;

        public InteractableDefinition Definition => definition;
        public Transform FocusPoint => focusPointOverride != null ? focusPointOverride : transform;
        public bool IsConsumed => consumed;

        private void OnEnable()
        {
            RefreshColliderRegistration();
        }

        private void OnDisable()
        {
            UnregisterColliders();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (isActiveAndEnabled)
            {
                RefreshColliderRegistration();
            }
        }
#endif

        internal static bool TryGetRegisteredTarget(Collider collider, out IInteractionTarget target)
        {
            target = null;

            if (collider == null)
            {
                return false;
            }

            if (!registeredColliderTargets.TryGetValue(collider, out Interactable interactable) || interactable == null)
            {
                return false;
            }

            target = interactable;
            return true;
        }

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

                if (action != null && action.ShouldBlockSiblingActions(request))
                {
                    return;
                }
            }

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

        private void RefreshColliderRegistration()
        {
            UnregisterColliders();

            Collider[] ownColliders = GetComponents<Collider>();

            for (var i = 0; i < ownColliders.Length; i++)
            {
                RegisterCollider(ownColliders[i]);
            }

            for (var i = 0; i < additionalColliders.Count; i++)
            {
                RegisterCollider(additionalColliders[i]);
            }
        }

        private void RegisterCollider(Collider collider)
        {
            if (collider == null || registeredColliders.Contains(collider))
            {
                return;
            }

            registeredColliderTargets[collider] = this;
            registeredColliders.Add(collider);
        }

        private void UnregisterColliders()
        {
            for (var i = 0; i < registeredColliders.Count; i++)
            {
                Collider collider = registeredColliders[i];

                if (collider != null
                    && registeredColliderTargets.TryGetValue(collider, out Interactable interactable)
                    && ReferenceEquals(interactable, this))
                {
                    registeredColliderTargets.Remove(collider);
                }
            }

            registeredColliders.Clear();
        }

#if UNITY_EDITOR
        public void SetDefinitionForTests(InteractableDefinition definition)
        {
            this.definition = definition;
        }

        public void SetAdditionalCollidersForTests(params Collider[] colliders)
        {
            additionalColliders.Clear();

            if (colliders != null)
            {
                additionalColliders.AddRange(colliders);
            }

            if (isActiveAndEnabled)
            {
                RefreshColliderRegistration();
            }
        }
#endif
    }
}
