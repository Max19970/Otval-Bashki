namespace Otval.NPC
{
    public interface IClientBrain
    {
        void Initialize(ClientNpc client);
        void Tick(float deltaTime);
        void FixedTick();
        void HandleOrderAccepted();
    }
}
