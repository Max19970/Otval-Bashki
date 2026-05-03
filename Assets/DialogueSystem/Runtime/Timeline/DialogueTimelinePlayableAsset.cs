using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Otval.Dialogue
{
    [Serializable]
    public sealed class DialogueTimelinePlayableAsset : PlayableAsset, ITimelineClipAsset
    {
        [SerializeField] private ExposedReference<DialogueManager> dialogueManager;
        [SerializeField] private DialogueData dialogue;

        public ClipCaps clipCaps => ClipCaps.None;

        public ExposedReference<DialogueManager> DialogueManager
        {
            get => dialogueManager;
            set => dialogueManager = value;
        }

        public DialogueData Dialogue
        {
            get => dialogue;
            set => dialogue = value;
        }

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<DialogueTimelinePlayableBehaviour>.Create(graph);
            DialogueTimelinePlayableBehaviour behaviour = playable.GetBehaviour();
            behaviour.DialogueManager = dialogueManager.Resolve(graph.GetResolver());
            behaviour.Dialogue = dialogue;
            return playable;
        }
    }
}
