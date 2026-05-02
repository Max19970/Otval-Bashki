using System;
using Otval.Events;
using Otval.Interaction;
using UnityEngine;

namespace Otval.NPC
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class ClientDrinkOfferConsoleLogger : MonoBehaviour
    {
        private IDisposable subscription;

        private void OnEnable()
        {
            if (!GameEventBus.IsInitialized)
            {
                return;
            }

            subscription = GameEventBus.Subscribe<ClientDrinkOfferedEvent>(HandleDrinkOffered);
        }

        private void OnDisable()
        {
            subscription?.Dispose();
            subscription = null;
        }

        private void HandleDrinkOffered(ClientDrinkOfferedEvent gameEvent)
        {
            Debug.Log(FormatMessage(gameEvent), this);
        }

        private static string FormatMessage(ClientDrinkOfferedEvent gameEvent)
        {
            DrinkState state = gameEvent.OfferedDrinkState;
            string clientName = gameEvent.Client != null ? gameEvent.Client.gameObject.name : "Unknown";
            string actorName = gameEvent.Actor != null ? gameEvent.Actor.name : "Unknown";
            string result = gameEvent.IsCorrect ? "Correct" : "Wrong";

            return $"[ClientOffer] Result={result} | Client={clientName} | Actor={actorName} | Requested={gameEvent.RequestedOrder.Kind} | OfferedItem={gameEvent.OfferedItemId} | Cup={FormatFlag(state.HasCup)} | Coffee={FormatFlag(state.HasCoffee)} | Milk={FormatFlag(state.HasMilk)} | Lid={FormatFlag(state.HasLid)} | Syrup={state.Syrup}";
        }

        private static string FormatFlag(bool value)
        {
            return value ? "Yes" : "No";
        }
    }
}
