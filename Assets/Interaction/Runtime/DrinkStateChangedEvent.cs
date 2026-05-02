using Otval.Events;

namespace Otval.Interaction
{
    public sealed class DrinkStateChangedEvent : IGameEvent
    {
        public DrinkStateChangedEvent(
            HeldItemController controller,
            DrinkIngredient ingredient,
            DrinkState previousState,
            DrinkState currentState)
        {
            Controller = controller;
            Ingredient = ingredient;
            PreviousState = previousState;
            CurrentState = currentState;
        }

        public HeldItemController Controller { get; }
        public DrinkIngredient Ingredient { get; }
        public DrinkState PreviousState { get; }
        public DrinkState CurrentState { get; }
    }
}
