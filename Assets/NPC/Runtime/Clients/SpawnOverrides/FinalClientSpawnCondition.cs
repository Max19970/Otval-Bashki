using UnityEngine;

namespace Otval.NPC
{
    [CreateAssetMenu(menuName = "Otval/NPC/Client Spawn Conditions/Final Client", fileName = "FinalClientSpawnCondition")]
    public sealed class FinalClientSpawnCondition : ClientSpawnCondition, IClientSpawnLevelProgressCondition
    {
        public bool IsMatch(int totalSpawnedClientCount, int maxClientsPerLevel)
        {
            return maxClientsPerLevel > 0 && totalSpawnedClientCount == maxClientsPerLevel - 1;
        }
    }
}
