using UnityEngine.Timeline;

namespace Otval.Dialogue
{
    [TrackClipType(typeof(DialogueTimelinePlayableAsset))]
    [TrackBindingType(typeof(DialogueManager))]
    public sealed class DialogueTimelineTrack : TrackAsset
    {
    }
}
