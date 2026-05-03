using UnityEngine;

namespace Otval.NPC
{
    [CreateAssetMenu(menuName = "Otval/NPC/Client Brains/Wait For Timeline After Order", fileName = "WaitForTimelineAfterOrderClientBrainProfile")]
    public sealed class WaitForTimelineAfterOrderClientBrainProfile : ClientBrainProfile
    {
        public override IClientBrain CreateBrain()
        {
            return new WaitForTimelineAfterOrderClientBrain();
        }
    }
}
