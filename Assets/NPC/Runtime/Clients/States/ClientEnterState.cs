namespace Otval.NPC
{
    public sealed class ClientEnterState : ClientBaseState
    {
        public ClientEnterState(ClientNpc client)
            : base(client)
        {
        }

        public override void Update()
        {
            Client.MoveTowardQueueSlot();
        }
    }
}
