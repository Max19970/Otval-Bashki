using Otval.StateMachine;

namespace Otval.NPC
{
    public abstract class ClientBaseState : IState
    {
        protected ClientBaseState(ClientNpc client)
        {
            Client = client;
        }

        protected ClientNpc Client { get; }

        public virtual void OnEnter()
        {
        }

        public virtual void Update()
        {
        }

        public virtual void FixedUpdate()
        {
        }

        public virtual void OnExit()
        {
        }
    }
}
