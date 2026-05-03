using System.Collections.Generic;
using UnityEngine;

namespace Otval.NPC
{
    [CreateAssetMenu(menuName = "Otval/NPC/Client Queue Selection/First", fileName = "FirstClientQueueSelectionStrategy")]
    public sealed class FirstClientQueueSelectionStrategy : ClientQueueSelectionStrategy
    {
        protected override ClientNpc SelectClient(IReadOnlyList<ClientNpc> clients)
        {
            if (clients == null)
            {
                return null;
            }

            for (var i = 0; i < clients.Count; i++)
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
