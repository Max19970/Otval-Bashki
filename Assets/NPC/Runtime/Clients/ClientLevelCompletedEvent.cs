using Otval.Events;

namespace Otval.NPC
{
    public sealed class ClientLevelCompletedEvent : IGameEvent
    {
        public ClientLevelCompletedEvent(
            ClientQueueController queueController,
            int totalServedClients,
            int maxClientsPerLevel)
        {
            QueueController = queueController;
            TotalServedClients = totalServedClients;
            MaxClientsPerLevel = maxClientsPerLevel;
        }

        public ClientQueueController QueueController { get; }
        public int TotalServedClients { get; }
        public int MaxClientsPerLevel { get; }
    }
}
