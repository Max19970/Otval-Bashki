using UnityEngine;

namespace Otval.NPC
{
    public abstract class ClientBrainProfile : ScriptableObject
    {
        public abstract IClientBrain CreateBrain();
    }
}
