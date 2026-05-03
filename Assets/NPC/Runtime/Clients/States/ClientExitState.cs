namespace Otval.NPC
{
    public sealed class ClientExitState : ClientBaseState
    {
        public ClientExitState(ClientNpc client)
            : base(client)
        {
        }

        public override void Update()
        {
            Client.MoveTowardExit();
        }
    }
}
