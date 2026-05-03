using UnityEngine;
using UnityEngine.Events;

namespace Otval.Interaction
{
    public sealed class ApplyDrinkIngredientAction : InteractionAction
    {
        [SerializeField] private DrinkIngredient ingredient;
        [SerializeField] private HeldItemController heldItemController;
        [SerializeField] private Transform fallbackSocket;
        [SerializeField] private UnityEvent onIngredientApplied = new UnityEvent();

        public override bool CanExecute(in InteractionRequest request)
        {
            if (!base.CanExecute(request))
            {
                return false;
            }

            HeldItemController controller = ResolveController(request, false);
            DrinkState state = controller != null ? controller.CurrentDrinkState : DrinkState.Empty;

            return state.CanApply(ingredient);
        }

        public override bool ShouldBlockSiblingActions(in InteractionRequest request)
        {
            if (!base.CanExecute(request))
            {
                return false;
            }

            HeldItemController controller = ResolveController(request, false);
            DrinkState state = controller != null ? controller.CurrentDrinkState : DrinkState.Empty;

            return state.HasIngredient(ingredient);
        }

        public override void Execute(in InteractionRequest request)
        {
            HeldItemController controller = ResolveController(request, true);

            if (controller != null && controller.TryApplyDrinkIngredient(ingredient))
            {
                onIngredientApplied.Invoke();
            }
        }

        private HeldItemController ResolveController(in InteractionRequest request, bool createIfMissing)
        {
            if (heldItemController != null)
            {
                return heldItemController;
            }

            return createIfMissing
                ? HeldItemController.GetOrCreate(request.Actor, fallbackSocket)
                : HeldItemController.Resolve(request.Actor, fallbackSocket);
        }

#if UNITY_EDITOR
        public void SetIngredientForTests(DrinkIngredient ingredient)
        {
            this.ingredient = ingredient;
        }

        public void SetHeldItemControllerForTests(HeldItemController heldItemController)
        {
            this.heldItemController = heldItemController;
        }

        public void SetFallbackSocketForTests(Transform fallbackSocket)
        {
            this.fallbackSocket = fallbackSocket;
        }

        public void SetSuccessEventForTests(UnityEvent successEvent)
        {
            onIngredientApplied = successEvent;
        }
#endif
    }
}
