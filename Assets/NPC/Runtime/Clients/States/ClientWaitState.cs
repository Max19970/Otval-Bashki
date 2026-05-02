namespace Otval.NPC
{
    public sealed class ClientWaitState : ClientBaseState
    {
        public ClientWaitState(ClientNpc client)
            : base(client)
        {
        }

        public override void OnEnter()
        {
            Client.FaceQueueSlotForward();
        }

        public override void Update()
        {
            Client.MoveTowardQueueSlot();
        }
    }
}
