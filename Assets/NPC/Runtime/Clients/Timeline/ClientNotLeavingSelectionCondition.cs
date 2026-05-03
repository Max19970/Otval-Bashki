using UnityEngine;

namespace Otval.NPC
{
    [CreateAssetMenu(menuName = "Otval/NPC/Client Queue Conditions/Not Leaving", fileName = "ClientNotLeavingSelectionCondition")]
    public sealed class ClientNotLeavingSelectionCondition : ClientQueueSelectionCondition
    {
        public override bool IsMatch(ClientNpc client)
        {
            return client != null && !client.IsLeaving;
        }
    }
}
