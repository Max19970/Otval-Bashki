using System.Collections.Generic;
using UnityEngine;

namespace Otval.NPC
{
    [CreateAssetMenu(menuName = "Otval/NPC/Client Queue Selection/First Matching", fileName = "FirstMatchingClientQueueSelectionStrategy")]
    public sealed class FirstMatchingClientQueueSelectionStrategy : ClientQueueMatchingSelectionStrategy
    {
        protected override ClientNpc SelectClient(IReadOnlyList<ClientNpc> clients)
        {
            if (clients == null)
            {
                return null;
            }

            for (var i = 0; i < clients.Count; i++)
            {
                if (Matches(clients[i]))
                {
                    return clients[i];
                }
            }

            return null;
        }
    }
}
