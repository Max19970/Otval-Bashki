using UnityEngine;

namespace Otval.NPC
{
    [CreateAssetMenu(menuName = "Otval/NPC/Client Queue Conditions/Requested Item Id", fileName = "ClientRequestedItemIdSelectionCondition")]
    public sealed class ClientRequestedItemIdSelectionCondition : ClientQueueSelectionCondition
    {
        [SerializeField] private string requestedItemId;

        public override bool IsMatch(ClientNpc client)
        {
            return client != null && client.RequestedItemId == requestedItemId;
        }

#if UNITY_EDITOR
        public void SetForTests(string requestedItemId)
        {
            this.requestedItemId = requestedItemId;
        }
#endif
    }
}
