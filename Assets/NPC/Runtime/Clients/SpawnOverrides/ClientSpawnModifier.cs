using UnityEngine;

namespace Otval.NPC
{
    public abstract class ClientSpawnModifier : ScriptableObject
    {
        public abstract void Apply(ClientNpc client);
    }
}
