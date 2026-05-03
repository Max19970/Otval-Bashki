using System.Collections.Generic;
using UnityEngine;

namespace Otval.NPC
{
    [CreateAssetMenu(menuName = "Otval/NPC/Client Queue Selection/Random", fileName = "RandomClientQueueSelectionStrategy")]
    public sealed class RandomClientQueueSelectionStrategy : ClientQueueSelectionStrategy
    {
        protected override ClientNpc SelectClient(IReadOnlyList<ClientNpc> clients)
        {
            if (clients == null)
            {
                return null;
            }

            var selectableClients = new List<ClientNpc>();
            for (var i = 0; i < clients.Count; i++)
            {
                if (IsSelectable(clients[i]))
                {
                    selectableClients.Add(clients[i]);
                }
            }

            return selectableClients.Count == 0
                ? null
                : selectableClients[Random.Range(0, selectableClients.Count)];
        }
    }
}
