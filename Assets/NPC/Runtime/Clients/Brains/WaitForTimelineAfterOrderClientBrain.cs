namespace Otval.NPC
{
    public sealed class WaitForTimelineAfterOrderClientBrain : DefaultClientBrain
    {
        public override void HandleOrderAccepted()
        {
            Client?.EnterTimelineControlAfterAcceptedOrder();
        }
    }
}
