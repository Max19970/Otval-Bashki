using UnityEngine;

namespace Otval.NPC
{
    [CreateAssetMenu(menuName = "Otval/NPC/Client Spawn Conditions/Queue Index", fileName = "QueueIndexClientSpawnCondition")]
    public sealed class QueueIndexClientSpawnCondition : ClientSpawnCondition, IClientSpawnQueueIndexCondition
    {
        [SerializeField, Min(0)] private int queueIndex;

        public bool IsMatch(int queueIndex)
        {
            return this.queueIndex == queueIndex;
        }

#if UNITY_EDITOR
        public void SetForTests(int queueIndex)
        {
            this.queueIndex = Mathf.Max(0, queueIndex);
        }
#endif
    }
}
