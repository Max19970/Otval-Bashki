using System;
using Otval.Events;
using UnityEngine;

namespace Otval.Interaction
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class DrinkStateConsoleLogger : MonoBehaviour
    {
        private IDisposable subscription;

        private void OnEnable()
        {
            if (!GameEventBus.IsInitialized)
            {
                return;
            }

            subscription = GameEventBus.Subscribe<DrinkStateChangedEvent>(HandleDrinkStateChanged);
        }

        private void OnDisable()
        {
            subscription?.Dispose();
            subscription = null;
        }

        private void HandleDrinkStateChanged(DrinkStateChangedEvent gameEvent)
        {
            Debug.Log(FormatMessage(gameEvent), this);
        }

        private static string FormatMessage(DrinkStateChangedEvent gameEvent)
        {
            DrinkState state = gameEvent.CurrentState;
            string source = gameEvent.Controller != null
                ? gameEvent.Controller.gameObject.name
                : "Unknown";

            return $"[Drink] Source={source} | Ingredient={gameEvent.Ingredient} | Cup={FormatFlag(state.HasCup)} | Coffee={FormatFlag(state.HasCoffee)} | Milk={FormatFlag(state.HasMilk)} | Lid={FormatFlag(state.HasLid)} | Syrup={state.Syrup}";
        }

        private static string FormatFlag(bool value)
        {
            return value ? "Yes" : "No";
        }
    }
}
