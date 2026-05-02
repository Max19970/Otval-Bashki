using Otval.Events;

namespace Otval.Dialogue
{
    /// <summary>
    /// Published when a dialogue conversation starts.
    /// </summary>
    public readonly struct DialogueStartedEvent : IGameEvent
    {
        public readonly DialogueData Dialogue;

        public DialogueStartedEvent(DialogueData dialogue)
        {
            Dialogue = dialogue;
        }
    }

    /// <summary>
    /// Published when a dialogue line changes (new line displayed).
    /// </summary>
    public readonly struct DialogueLineChangedEvent : IGameEvent
    {
        public readonly DialogueData Dialogue;
        public readonly int LineIndex;
        public readonly DialogueLine Line;

        public DialogueLineChangedEvent(DialogueData dialogue, int lineIndex, DialogueLine line)
        {
            Dialogue = dialogue;
            LineIndex = lineIndex;
            Line = line;
        }
    }

    /// <summary>
    /// Published when a dialogue conversation ends (all lines read or manually closed).
    /// </summary>
    public readonly struct DialogueEndedEvent : IGameEvent
    {
        public readonly DialogueData Dialogue;

        public DialogueEndedEvent(DialogueData dialogue)
        {
            Dialogue = dialogue;
        }
    }
}
