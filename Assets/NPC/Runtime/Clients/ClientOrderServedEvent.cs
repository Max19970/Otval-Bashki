using Otval.Events;

namespace Otval.NPC
{
    public sealed class ClientOrderServedEvent : IGameEvent
    {
        public ClientOrderServedEvent(
            ClientNpc client,
            ClientQueueController queueController,
            ClientOrderRequest requestedOrder,
            string acceptedItemId,
            int totalServedClients,
            int maxClientsPerLevel)
        {
            Client = client;
            QueueController = queueController;
            RequestedOrder = requestedOrder;
            AcceptedItemId = acceptedItemId ?? string.Empty;
            TotalServedClients = totalServedClients;
            MaxClientsPerLevel = maxClientsPerLevel;
        }

        public ClientNpc Client { get; }
        public ClientQueueController QueueController { get; }
        public ClientOrderRequest RequestedOrder { get; }
        public string AcceptedItemId { get; }
        public int TotalServedClients { get; }
        public int MaxClientsPerLevel { get; }
    }
}
