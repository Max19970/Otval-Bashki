namespace Otval.NPC
{
    public interface IClientSpawnLevelProgressCondition
    {
        bool IsMatch(int totalSpawnedClientCount, int maxClientsPerLevel);
    }
}
