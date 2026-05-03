using UnityEngine;

namespace Otval.NPC
{
    public abstract class NpcVariantCondition : ScriptableObject
    {
        public abstract bool IsMatch(NpcVariantDefinition variant);
    }
}
