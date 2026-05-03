using Otval.Interaction;
using UnityEngine;

namespace Otval.NPC
{
    public struct ClientOrderRequest
    {
        private ClientOrderKind kind;
        private bool hasDrinkState;
        private DrinkState requiredDrinkState;
        private PickupItemDefinition item;
        private Sprite icon;

        public ClientOrderKind Kind => kind;
        public bool HasDrinkState => hasDrinkState;
        public DrinkState RequiredDrinkState => requiredDrinkState;
        public PickupItemDefinition Item => item;
        public Sprite Icon => icon;
        public bool IsValid => hasDrinkState || item != null;

        public static ClientOrderRequest CreateDrink(ClientOrderKind kind, PickupItemDefinition item, Sprite icon)
        {
            return new ClientOrderRequest
            {
                kind = kind,
                hasDrinkState = true,
                requiredDrinkState = ClientOrderRecipe.CreateRequiredState(kind),
                item = item,
                icon = icon
            };
        }

        public static ClientOrderRequest CreateLegacy(PickupItemDefinition item, Sprite icon)
        {
            return new ClientOrderRequest
            {
                kind = ClientOrderKind.SimpleCoffee,
                hasDrinkState = false,
                requiredDrinkState = DrinkState.Empty,
                item = item,
                icon = icon
            };
        }
    }
}
