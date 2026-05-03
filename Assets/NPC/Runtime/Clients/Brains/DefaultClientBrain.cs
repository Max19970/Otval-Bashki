using Otval.StateMachine;

namespace Otval.NPC
{
    public class DefaultClientBrain : IClientBrain
    {
        private readonly StateMachine.StateMachine stateMachine = new();
        protected ClientNpc Client { get; private set; }

        public virtual void Initialize(ClientNpc client)
        {
            Client = client;
            var enterState = new ClientEnterState(client);
            var waitState = new ClientWaitState(client);
            var exitState = new ClientExitState(client);
            stateMachine.AddTransition(enterState, waitState, new FuncPredicate(() => client.HasReachedQueueSlot));
            stateMachine.AddAnyTransition(exitState, new FuncPredicate(() => client.IsLeaving));
            stateMachine.SetState(enterState);
        }

        public void Tick(float deltaTime)
        {
            stateMachine.Update();
        }

        public void FixedTick()
        {
            stateMachine.FixedUpdate();
        }

        public virtual void HandleOrderAccepted()
        {
            Client?.LeaveQueueAfterAcceptedOrder();
        }
    }
}
