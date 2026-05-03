using UnityEngine;

namespace Otval.NPC
{
    internal readonly struct ClientQueueEntry
    {
        public ClientQueueEntry(ClientNpc client, Transform slot)
        {
            Client = client;
            Slot = slot;
        }

        public ClientNpc Client { get; }
        public Transform Slot { get; }
    }
}
