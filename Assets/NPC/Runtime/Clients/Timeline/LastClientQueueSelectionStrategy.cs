using System.Collections.Generic;
using UnityEngine;

namespace Otval.NPC
{
    [CreateAssetMenu(menuName = "Otval/NPC/Client Queue Selection/Last", fileName = "LastClientQueueSelectionStrategy")]
    public sealed class LastClientQueueSelectionStrategy : ClientQueueSelectionStrategy
    {
        protected override ClientNpc SelectClient(IReadOnlyList<ClientNpc> clients)
        {
            if (clients == null)
            {
                return null;
            }

            for (int i = clients.Count - 1; i >= 0; i--)
            {
                if (IsSelectable(clients[i]))
                {
                    return clients[i];
                }
            }

            return null;
        }
    }
}
