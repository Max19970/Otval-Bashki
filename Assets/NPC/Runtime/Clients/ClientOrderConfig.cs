using Otval.Interaction;
using UnityEngine;

namespace Otval.NPC
{
    [CreateAssetMenu(menuName = "Otval/NPC/Client Order Config", fileName = "ClientOrderConfig")]
    public sealed class ClientOrderConfig : ScriptableObject
    {
        [SerializeField] private ClientDrinkOrderOption[] scriptedDrinkOrders;
        [SerializeField] private ClientDrinkOrderOption[] drinkOrders;
        [SerializeField] private ClientOrderOption[] orders;

        private static readonly ClientDrinkOrderOption[] DefaultDrinkOrders =
        {
            new ClientDrinkOrderOption(ClientOrderKind.SimpleCoffee, null, null, 1f, 0),
            new ClientDrinkOrderOption(ClientOrderKind.CoffeeWithMilk, null, null, 1f, 0),
            new ClientDrinkOrderOption(ClientOrderKind.CoffeeWithSyrup1, null, null, 1f, 0),
            new ClientDrinkOrderOption(ClientOrderKind.CoffeeWithSyrup2, null, null, 1f, 0),
            new ClientDrinkOrderOption(ClientOrderKind.CoffeeWithSyrup3, null, null, 1f, 0),
            new ClientDrinkOrderOption(ClientOrderKind.RafWithSyrup1, null, null, 1f, 0),
            new ClientDrinkOrderOption(ClientOrderKind.RafWithSyrup2, null, null, 1f, 0),
            new ClientDrinkOrderOption(ClientOrderKind.RafWithSyrup3, null, null, 1f, 0)
        };

        public bool TryResolveOrder(out PickupItemDefinition item, out Sprite icon)
        {
            if (TryResolveLegacyOrder(out item, out icon))
            {
                return true;
            }

            if (TryResolveOrder(0, 0, null, null, out ClientOrderRequest request))
            {
                item = request.Item;
                icon = request.Icon;
                return true;
            }

            return false;
        }

        public bool TryResolveOrder(
            int assignedOrderCount,
            int maxOrderCount,
            int[] assignedDrinkOrderCounts,
            System.Random random,
            out ClientOrderRequest request)
        {
            request = default;

            if (TryResolveScriptedOrder(assignedOrderCount, out request))
            {
                return true;
            }

            ClientDrinkOrderOption[] candidates = ResolveDrinkOrders();

            if (candidates == null || candidates.Length == 0)
            {
                return TryResolveLegacyRequest(out request);
            }

            int selectedIndex = SelectDrinkOrderIndex(candidates, assignedOrderCount, maxOrderCount, assignedDrinkOrderCounts, random);

            if (selectedIndex < 0)
            {
                return TryResolveLegacyRequest(out request);
            }

            request = candidates[selectedIndex].CreateRequest();
            return true;
        }

        private ClientDrinkOrderOption[] ResolveDrinkOrders()
        {
            if (HasSelectableDrinkOrder(drinkOrders))
            {
                return drinkOrders;
            }

            return HasAnyLegacyOrder() ? null : DefaultDrinkOrders;
        }

        private static bool HasSelectableDrinkOrder(ClientDrinkOrderOption[] options)
        {
            if (options == null)
            {
                return false;
            }

            for (var i = 0; i < options.Length; i++)
            {
                if (options[i].IsSelectable)
                {
                    return true;
                }
            }

            return false;
        }

        private bool TryResolveScriptedOrder(int assignedOrderCount, out ClientOrderRequest request)
        {
            request = default;

            if (scriptedDrinkOrders == null
                || assignedOrderCount < 0
                || assignedOrderCount >= scriptedDrinkOrders.Length)
            {
                return false;
            }

            ClientDrinkOrderOption order = scriptedDrinkOrders[assignedOrderCount];
            if (!ClientOrderRecipe.IsDefined(order.Kind))
            {
                return false;
            }

            request = order.CreateRequest();
            return true;
        }

        private int SelectDrinkOrderIndex(
            ClientDrinkOrderOption[] candidates,
            int assignedOrderCount,
            int maxOrderCount,
            int[] assignedDrinkOrderCounts,
            System.Random random)
        {
            bool forceMinimum = ShouldForceMinimum(candidates, assignedOrderCount, maxOrderCount, assignedDrinkOrderCounts);
            float totalWeight = 0f;

            for (var i = 0; i < candidates.Length; i++)
            {
                totalWeight += GetSelectionWeight(candidates[i], assignedDrinkOrderCounts, forceMinimum);
            }

            if (totalWeight <= 0f)
            {
                return -1;
            }

            double roll = (random != null ? random.NextDouble() : Random.value) * totalWeight;
            float cursor = 0f;

            for (var i = 0; i < candidates.Length; i++)
            {
                float weight = GetSelectionWeight(candidates[i], assignedDrinkOrderCounts, forceMinimum);

                if (weight <= 0f)
                {
                    continue;
                }

                cursor += weight;

                if (roll < cursor)
                {
                    return i;
                }
            }

            return -1;
        }

        private static bool ShouldForceMinimum(
            ClientDrinkOrderOption[] candidates,
            int assignedOrderCount,
            int maxOrderCount,
            int[] assignedDrinkOrderCounts)
        {
            if (maxOrderCount <= 0 || assignedDrinkOrderCounts == null)
            {
                return false;
            }

            int remainingAfterThisOrder = Mathf.Max(0, maxOrderCount - assignedOrderCount - 1);
            int remainingMinimums = 0;

            for (var i = 0; i < candidates.Length; i++)
            {
                remainingMinimums += GetRemainingMinimum(candidates[i], assignedDrinkOrderCounts);
            }

            return remainingMinimums > remainingAfterThisOrder;
        }

        private static float GetSelectionWeight(
            ClientDrinkOrderOption option,
            int[] assignedDrinkOrderCounts,
            bool forceMinimum)
        {
            if (!option.IsSelectable)
            {
                return 0f;
            }

            if (!forceMinimum)
            {
                return option.ProbabilityWeight;
            }

            int remainingMinimum = GetRemainingMinimum(option, assignedDrinkOrderCounts);
            return remainingMinimum > 0 ? Mathf.Max(option.ProbabilityWeight, remainingMinimum) : 0f;
        }

        private static int GetRemainingMinimum(ClientDrinkOrderOption option, int[] assignedDrinkOrderCounts)
        {
            if (assignedDrinkOrderCounts == null || !ClientOrderRecipe.IsDefined(option.Kind))
            {
                return option.MinimumCount;
            }

            int index = (int)option.Kind;
            int assignedCount = index < assignedDrinkOrderCounts.Length ? assignedDrinkOrderCounts[index] : 0;
            return Mathf.Max(0, option.MinimumCount - assignedCount);
        }

        private bool TryResolveLegacyRequest(out ClientOrderRequest request)
        {
            request = default;

            if (!TryResolveLegacyOrder(out PickupItemDefinition item, out Sprite icon))
            {
                return false;
            }

            request = ClientOrderRequest.CreateLegacy(item, icon);
            return true;
        }

        private bool TryResolveLegacyOrder(out PickupItemDefinition item, out Sprite icon)
        {
            item = null;
            icon = null;

            if (orders == null)
            {
                return false;
            }

            for (var i = 0; i < orders.Length; i++)
            {
                if (!orders[i].IsValid)
                {
                    continue;
                }

                item = orders[i].Item;
                icon = orders[i].Icon;
                return true;
            }

            return false;
        }

        private bool HasAnyLegacyOrder()
        {
            if (orders == null)
            {
                return false;
            }

            for (var i = 0; i < orders.Length; i++)
            {
                if (orders[i].IsValid)
                {
                    return true;
                }
            }

            return false;
        }

#if UNITY_EDITOR
        public void SetForTests(ClientOrderOption[] orders)
        {
            this.orders = orders;
            drinkOrders = null;
        }

        public void SetDrinkOrdersForTests(params ClientDrinkOrderOption[] drinkOrders)
        {
            this.drinkOrders = drinkOrders;
            orders = null;
        }

        public void SetScriptedDrinkOrdersForTests(params ClientOrderKind[] scriptedKinds)
        {
            scriptedDrinkOrders = new ClientDrinkOrderOption[scriptedKinds != null ? scriptedKinds.Length : 0];

            for (var i = 0; i < scriptedDrinkOrders.Length; i++)
            {
                scriptedDrinkOrders[i] = new ClientDrinkOrderOption(scriptedKinds[i], null, null, 0f, 0);
            }
        }
#endif
    }
}
