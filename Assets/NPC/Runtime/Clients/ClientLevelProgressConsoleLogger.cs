using System;
using Otval.Events;
using UnityEngine;

namespace Otval.NPC
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class ClientLevelProgressConsoleLogger : MonoBehaviour
    {
        private IDisposable servedSubscription;
        private IDisposable completedSubscription;

        private void OnEnable()
        {
            if (!GameEventBus.IsInitialized)
            {
                return;
            }

            servedSubscription = GameEventBus.Subscribe<ClientOrderServedEvent>(HandleOrderServed);
            completedSubscription = GameEventBus.Subscribe<ClientLevelCompletedEvent>(HandleLevelCompleted);
        }

        private void OnDisable()
        {
            servedSubscription?.Dispose();
            completedSubscription?.Dispose();
            servedSubscription = null;
            completedSubscription = null;
        }

        private void HandleOrderServed(ClientOrderServedEvent gameEvent)
        {
            Debug.Log(FormatServedMessage(gameEvent), this);
        }

        private void HandleLevelCompleted(ClientLevelCompletedEvent gameEvent)
        {
            Debug.Log(FormatCompletedMessage(gameEvent), this);
        }

        private static string FormatServedMessage(ClientOrderServedEvent gameEvent)
        {
            string clientName = gameEvent.Client != null ? gameEvent.Client.gameObject.name : "Unknown";
            return $"[ClientOrder] Served | Client={clientName} | Requested={gameEvent.RequestedOrder.Kind} | AcceptedItem={gameEvent.AcceptedItemId} | Served={gameEvent.TotalServedClients}/{gameEvent.MaxClientsPerLevel}";
        }

        private static string FormatCompletedMessage(ClientLevelCompletedEvent gameEvent)
        {
            return $"[ClientLevel] Completed | Served={gameEvent.TotalServedClients}/{gameEvent.MaxClientsPerLevel}";
        }
    }
}
