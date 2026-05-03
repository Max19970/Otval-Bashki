using System.Collections.Generic;
using UnityEngine;

namespace Otval.NPC
{
    public abstract class ClientQueueSelectionStrategy : ScriptableObject
    {
        public ClientNpc SelectClient(ClientQueueController queue)
        {
            return queue == null ? null : SelectClient(queue.Clients);
        }

        protected abstract ClientNpc SelectClient(IReadOnlyList<ClientNpc> clients);

        protected static bool IsSelectable(ClientNpc client)
        {
            return client != null && client.isActiveAndEnabled;
        }
    }
}
