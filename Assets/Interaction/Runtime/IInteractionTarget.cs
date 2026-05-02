namespace Otval.Interaction
{
    public interface IInteractionTarget
    {
        bool CanInteract(in InteractionRequest request);
        InteractionPrompt GetPrompt(in InteractionRequest request);
        void BeginInteraction(in InteractionRequest request);
        void CancelInteraction(in InteractionRequest request);
        void PerformInteraction(in InteractionRequest request);
    }
}
