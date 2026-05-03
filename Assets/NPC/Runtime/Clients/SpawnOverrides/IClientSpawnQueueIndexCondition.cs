namespace Otval.NPC
{
    public interface IClientSpawnQueueIndexCondition
    {
        bool IsMatch(int queueIndex);
    }
}
