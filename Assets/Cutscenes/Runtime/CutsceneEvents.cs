using Otval.Events;

namespace Otval.Cutscenes
{
    public readonly struct CutsceneStartedEvent : IGameEvent
    {
        public readonly string Id;
        public readonly CutsceneDefinition Definition;

        public CutsceneStartedEvent(CutsceneDefinition definition)
        {
            Definition = definition;
            Id = definition != null ? definition.Id : string.Empty;
        }
    }

    public readonly struct CutsceneEndedEvent : IGameEvent
    {
        public readonly string Id;
        public readonly CutsceneDefinition Definition;
        public readonly CutsceneEndReason Reason;

        public CutsceneEndedEvent(CutsceneDefinition definition, CutsceneEndReason reason)
        {
            Definition = definition;
            Id = definition != null ? definition.Id : string.Empty;
            Reason = reason;
        }
    }
}
