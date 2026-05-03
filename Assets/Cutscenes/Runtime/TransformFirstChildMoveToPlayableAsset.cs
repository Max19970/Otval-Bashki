using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Otval.Cutscenes
{
    [Serializable]
    public sealed class TransformFirstChildMoveToPlayableAsset : PlayableAsset, ITimelineClipAsset
    {
        [SerializeField] private ExposedReference<Transform> targetParent;
        [SerializeField] private ExposedReference<Transform> destination;

        public ClipCaps clipCaps => ClipCaps.None;

        public ExposedReference<Transform> TargetParent
        {
            get => targetParent;
            set => targetParent = value;
        }

        public ExposedReference<Transform> Destination
        {
            get => destination;
            set => destination = value;
        }

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<TransformFirstChildMoveToPlayableBehaviour>.Create(graph);
            TransformFirstChildMoveToPlayableBehaviour behaviour = playable.GetBehaviour();
            behaviour.TargetParent = targetParent.Resolve(graph.GetResolver());
            behaviour.Destination = destination.Resolve(graph.GetResolver());
            return playable;
        }
    }
}
