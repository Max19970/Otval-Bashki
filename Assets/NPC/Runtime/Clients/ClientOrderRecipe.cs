using Otval.Interaction;

namespace Otval.NPC
{
    public static class ClientOrderRecipe
    {
        public const int KindCount = 8;

        public static bool IsDefined(ClientOrderKind kind)
        {
            int index = (int)kind;
            return index >= 0 && index < KindCount;
        }

        public static DrinkState CreateRequiredState(ClientOrderKind kind)
        {
            var state = DrinkState.Empty;
            ApplyRequired(ref state, DrinkIngredient.Cup);
            ApplyRequired(ref state, DrinkIngredient.Coffee);
            ApplyRequired(ref state, DrinkIngredient.Lid);

            switch (kind)
            {
                case ClientOrderKind.CoffeeWithMilk:
                    ApplyRequired(ref state, DrinkIngredient.Milk);
                    break;
                case ClientOrderKind.CoffeeWithSyrup1:
                    ApplyRequired(ref state, DrinkIngredient.Syrup1);
                    break;
                case ClientOrderKind.CoffeeWithSyrup2:
                    ApplyRequired(ref state, DrinkIngredient.Syrup2);
                    break;
                case ClientOrderKind.CoffeeWithSyrup3:
                    ApplyRequired(ref state, DrinkIngredient.Syrup3);
                    break;
                case ClientOrderKind.RafWithSyrup1:
                    ApplyRequired(ref state, DrinkIngredient.Milk);
                    ApplyRequired(ref state, DrinkIngredient.Syrup1);
                    break;
                case ClientOrderKind.RafWithSyrup2:
                    ApplyRequired(ref state, DrinkIngredient.Milk);
                    ApplyRequired(ref state, DrinkIngredient.Syrup2);
                    break;
                case ClientOrderKind.RafWithSyrup3:
                    ApplyRequired(ref state, DrinkIngredient.Milk);
                    ApplyRequired(ref state, DrinkIngredient.Syrup3);
                    break;
            }

            return state;
        }

        private static void ApplyRequired(ref DrinkState state, DrinkIngredient ingredient)
        {
            state.TryApply(ingredient);
        }
    }
}
