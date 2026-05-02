using Otval.Events;
using Otval.Interaction;
using UnityEngine;

namespace Otval.NPC
{
    public sealed class ClientDrinkOfferedEvent : IGameEvent
    {
        public ClientDrinkOfferedEvent(
            ClientNpc client,
            ClientQueueController queueController,
            GameObject actor,
            ClientOrderRequest requestedOrder,
            string offeredItemId,
            DrinkState offeredDrinkState,
            bool isCorrect)
        {
            Client = client;
            QueueController = queueController;
            Actor = actor;
            RequestedOrder = requestedOrder;
            OfferedItemId = offeredItemId ?? string.Empty;
            OfferedDrinkState = offeredDrinkState;
            IsCorrect = isCorrect;
        }

        public ClientNpc Client { get; }
        public ClientQueueController QueueController { get; }
        public GameObject Actor { get; }
        public ClientOrderRequest RequestedOrder { get; }
        public string OfferedItemId { get; }
        public DrinkState OfferedDrinkState { get; }
        public bool IsCorrect { get; }
    }
}
