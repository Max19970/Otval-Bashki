namespace Otval.Interaction
{
    public readonly struct InteractionPrompt
    {
        public static readonly InteractionPrompt Empty = new InteractionPrompt(string.Empty, string.Empty, InteractionMode.Press, 0f);

        public InteractionPrompt(string displayName, string actionText, InteractionMode mode, float holdDuration)
        {
            DisplayName = displayName ?? string.Empty;
            ActionText = actionText ?? string.Empty;
            Mode = mode;
            HoldDuration = holdDuration > 0f ? holdDuration : 0f;
        }

        public string DisplayName { get; }
        public string ActionText { get; }
        public InteractionMode Mode { get; }
        public float HoldDuration { get; }
    }
}
