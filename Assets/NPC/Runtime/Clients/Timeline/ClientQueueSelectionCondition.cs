using UnityEngine;

namespace Otval.NPC
{
    public abstract class ClientQueueSelectionCondition : ScriptableObject
    {
        public abstract bool IsMatch(ClientNpc client);
    }
}
