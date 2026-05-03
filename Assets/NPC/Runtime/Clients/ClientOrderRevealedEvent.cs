using Otval.Events;

namespace Otval.NPC
{
    public sealed class ClientOrderRevealedEvent : IGameEvent
    {
        public ClientOrderRevealedEvent(
            ClientNpc client,
            ClientQueueController queueController,
            ClientOrderRequest requestedOrder)
        {
            Client = client;
            QueueController = queueController;
            RequestedOrder = requestedOrder;
        }

        public ClientNpc Client { get; }
        public ClientQueueController QueueController { get; }
        public ClientOrderRequest RequestedOrder { get; }
    }
}
