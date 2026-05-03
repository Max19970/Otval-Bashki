using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Otval.Cutscenes
{
    [Serializable]
    public sealed class TransformMoveToPlayableAsset : PlayableAsset, ITimelineClipAsset
    {
        [SerializeField] private ExposedReference<Transform> target;
        [SerializeField] private ExposedReference<Transform> destination;

        public ClipCaps clipCaps => ClipCaps.None;

        public ExposedReference<Transform> Target
        {
            get => target;
            set => target = value;
        }

        public ExposedReference<Transform> Destination
        {
            get => destination;
            set => destination = value;
        }

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<TransformMoveToPlayableBehaviour>.Create(graph);
            TransformMoveToPlayableBehaviour behaviour = playable.GetBehaviour();
            behaviour.Target = target.Resolve(graph.GetResolver());
            behaviour.Destination = destination.Resolve(graph.GetResolver());
            return playable;
        }
    }
}
