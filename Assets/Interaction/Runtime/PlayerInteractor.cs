using System;
using Otval.Input;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Otval.Interaction
{
    [DisallowMultipleComponent]
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform viewTransform;
        [SerializeField] private InputActionAsset inputActions;

        [Header("Input")]
        [SerializeField] private string playerMapName = "Player";
        [SerializeField] private string interactActionName = "Interact";
        [SerializeField] private string dropItemActionName = "DropItem";

        [Header("Held Item")]
        [SerializeField] private HeldItemController heldItemController;

        [Header("Detection")]
        [SerializeField, Min(0f)] private float fallbackMaxDistance = 2.5f;
        [SerializeField] private LayerMask interactionMask = ~0;

        public event Action<InteractionPrompt> PromptChanged;

        public IInteractionTarget CurrentTarget { get; private set; }
        public InteractionPrompt CurrentPrompt { get; private set; } = InteractionPrompt.Empty;
        public bool IsInteractionBlocked { get; private set; }
        public float HoldProgress => holdDuration > 0f ? Mathf.Clamp01(holdElapsed / holdDuration) : 0f;

        private InputActionMap playerMap;
        private InputAction interactAction;
        private InputAction dropItemAction;
        private InputActionMapLease inputLease;
        private bool isHolding;
        private bool hasPerformedHold;
        private float holdElapsed;
        private float holdDuration;

        private void Reset()
        {
            Camera camera = GetComponentInChildren<Camera>();
            viewTransform = camera != null ? camera.transform : transform;
        }

        private void Awake()
        {
            if (viewTransform == null)
            {
                Camera camera = GetComponentInChildren<Camera>();
                viewTransform = camera != null ? camera.transform : transform;
            }

            ResolveInputActions();
        }

        private void OnEnable()
        {
            AcquireInputActions();
        }

        private void OnDisable()
        {
            CancelCurrentHold();
            ReleaseInputActions();
        }

        private void Update()
        {
            if (IsInteractionBlocked)
            {
                ClearInteractionFocus();
                return;
            }

            ResolveCurrentTarget();
            UpdateInput();
        }

        public void SetInteractionBlocked(bool blocked)
        {
            if (IsInteractionBlocked == blocked)
            {
                return;
            }

            IsInteractionBlocked = blocked;

            if (blocked)
            {
                ClearInteractionFocus();
            }
        }

        private void ResolveInputActions()
        {
            bool wasAcquired = inputLease != null;
            ReleaseInputActions();

            if (inputActions == null)
            {
                return;
            }

            playerMap = inputActions.FindActionMap(playerMapName, false);
            interactAction = playerMap?.FindAction(interactActionName, false);
            dropItemAction = playerMap?.FindAction(dropItemActionName, false);

            if (wasAcquired)
            {
                AcquireInputActions();
            }
        }

        private void AcquireInputActions()
        {
            if (inputLease != null)
            {
                return;
            }

            inputLease = InputActionMapLease.Acquire(playerMap);
        }

        private void ReleaseInputActions()
        {
            inputLease?.Dispose();
            inputLease = null;
        }

        private void ResolveCurrentTarget()
        {
            float maxDistance = fallbackMaxDistance;

            if (InteractionTargetResolver.TryResolve(viewTransform, gameObject, maxDistance, interactionMask, out InteractionTargetHit hit))
            {
                SetCurrentTarget(hit.Target);
                return;
            }

            SetCurrentTarget(null);
        }

        private void SetCurrentTarget(IInteractionTarget target)
        {
            if (ReferenceEquals(CurrentTarget, target))
            {
                InteractionOutlineController.SetActiveTarget(ResolveOutlineTarget(target));
                return;
            }

            CancelCurrentHold();
            CurrentTarget = target;
            CurrentPrompt = target != null ? target.GetPrompt(CreateRequest(target, InteractionInputPhase.None)) : InteractionPrompt.Empty;
            InteractionOutlineController.SetActiveTarget(ResolveOutlineTarget(target));
            PromptChanged?.Invoke(CurrentPrompt);
        }

        private void UpdateInput()
        {
            if (IsInteractionBlocked)
            {
                return;
            }

            if (dropItemAction != null && dropItemAction.WasPressedThisFrame())
            {
                TryDropHeldItem();
            }

            if (interactAction == null || CurrentTarget == null)
            {
                return;
            }

            if (interactAction.WasPressedThisFrame())
            {
                BeginCurrentInteraction();
            }

            if (isHolding && interactAction.IsPressed())
            {
                UpdateHold();
            }

            if (isHolding && interactAction.WasReleasedThisFrame())
            {
                CancelCurrentHold();
            }
        }

        private void BeginCurrentInteraction()
        {
            if (CurrentTarget == null)
            {
                return;
            }

            InteractionPrompt prompt = CurrentTarget.GetPrompt(CreateRequest(CurrentTarget, InteractionInputPhase.None));
            var request = CreateRequest(CurrentTarget, InteractionInputPhase.Started);
            CurrentTarget.BeginInteraction(request);

            if (prompt.Mode == InteractionMode.Press)
            {
                CurrentTarget.PerformInteraction(CreateRequest(CurrentTarget, InteractionInputPhase.Performed));
                return;
            }

            isHolding = true;
            hasPerformedHold = false;
            holdElapsed = 0f;
            holdDuration = Mathf.Max(0.01f, prompt.HoldDuration);
        }

        private void UpdateHold()
        {
            if (CurrentTarget == null || hasPerformedHold)
            {
                return;
            }

            holdElapsed += Time.deltaTime;

            if (holdElapsed >= holdDuration)
            {
                hasPerformedHold = true;
                CurrentTarget.PerformInteraction(CreateRequest(CurrentTarget, InteractionInputPhase.Performed));
            }
        }

        private void CancelCurrentHold()
        {
            if (!isHolding)
            {
                return;
            }

            IInteractionTarget target = CurrentTarget;
            isHolding = false;
            holdElapsed = 0f;
            holdDuration = 0f;
            hasPerformedHold = false;

            if (target != null)
            {
                target.CancelInteraction(CreateRequest(target, InteractionInputPhase.Canceled));
            }
        }

        private bool TryDropHeldItem()
        {
            HeldItemController controller = heldItemController != null
                ? heldItemController
                : HeldItemController.Resolve(gameObject, null);

            if (controller == null)
            {
                return false;
            }

            if (!controller.DropHeldItem(viewTransform))
            {
                return false;
            }

            CancelCurrentHold();
            return true;
        }

        private void ClearInteractionFocus()
        {
            CancelCurrentHold();
            CurrentTarget = null;
            CurrentPrompt = InteractionPrompt.Empty;
            InteractionOutlineController.SetActiveTarget(null);
            holdElapsed = 0f;
            holdDuration = 0f;
            hasPerformedHold = false;
            PromptChanged?.Invoke(CurrentPrompt);
        }

        private InteractionRequest CreateRequest(IInteractionTarget target, InteractionInputPhase phase)
        {
            return new InteractionRequest(gameObject, viewTransform, target, phase, Time.time);
        }

        private static InteractionOutlineTarget ResolveOutlineTarget(IInteractionTarget target)
        {
            if (target is Component component)
            {
                InteractionOutlineTarget outlineTarget = component.GetComponent<InteractionOutlineTarget>();

                if (outlineTarget != null)
                {
                    return outlineTarget;
                }

                outlineTarget = component.GetComponentInParent<InteractionOutlineTarget>();

                if (outlineTarget != null)
                {
                    return outlineTarget;
                }

                return component.GetComponentInChildren<InteractionOutlineTarget>(true);
            }

            return null;
        }

#if UNITY_EDITOR
        public void SetReferencesForTests(Transform viewTransform, InputActionAsset inputActions)
        {
            this.viewTransform = viewTransform;
            this.inputActions = inputActions;
            ResolveInputActions();
        }

        public void SetHeldItemControllerForTests(HeldItemController heldItemController)
        {
            this.heldItemController = heldItemController;
        }
#endif
    }
}
