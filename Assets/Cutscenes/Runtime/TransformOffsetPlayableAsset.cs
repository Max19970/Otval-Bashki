using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Otval.Cutscenes
{
    [Serializable]
    public sealed class TransformOffsetPlayableAsset : PlayableAsset, ITimelineClipAsset
    {
        [SerializeField] private ExposedReference<Transform> target;
        [SerializeField] private Vector3 offset;

        public ClipCaps clipCaps => ClipCaps.None;

        public ExposedReference<Transform> Target
        {
            get => target;
            set => target = value;
        }

        public Vector3 Offset
        {
            get => offset;
            set => offset = value;
        }

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<TransformOffsetPlayableBehaviour>.Create(graph);
            TransformOffsetPlayableBehaviour behaviour = playable.GetBehaviour();
            behaviour.Target = target.Resolve(graph.GetResolver());
            behaviour.Offset = offset;
            return playable;
        }
    }
}
