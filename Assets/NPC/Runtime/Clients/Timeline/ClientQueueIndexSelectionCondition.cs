using UnityEngine;

namespace Otval.NPC
{
    [CreateAssetMenu(menuName = "Otval/NPC/Client Queue Conditions/Queue Index", fileName = "ClientQueueIndexSelectionCondition")]
    public sealed class ClientQueueIndexSelectionCondition : ClientQueueSelectionCondition
    {
        [SerializeField, Min(0)] private int minIndex;
        [SerializeField, Min(0)] private int maxIndex = int.MaxValue;

        public override bool IsMatch(ClientNpc client)
        {
            return client != null && client.QueueIndex >= minIndex && client.QueueIndex <= maxIndex;
        }

#if UNITY_EDITOR
        public void SetForTests(int minIndex, int maxIndex)
        {
            this.minIndex = Mathf.Max(0, minIndex);
            this.maxIndex = Mathf.Max(this.minIndex, maxIndex);
        }
#endif
    }
}
