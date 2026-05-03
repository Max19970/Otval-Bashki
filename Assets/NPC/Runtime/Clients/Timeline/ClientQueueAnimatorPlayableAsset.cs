using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Otval.NPC
{
    [Serializable]
    public sealed class ClientQueueAnimatorPlayableAsset : PlayableAsset, ITimelineClipAsset
    {
        [SerializeField] private ExposedReference<ClientQueueController> queue;
        [SerializeField] private ClientQueueSelectionStrategy selectionStrategy;
        [SerializeField] private AnimationClip animationClip;
        [SerializeField] private string animatorStateName;
        [SerializeField] private int layerIndex;

        public ClipCaps clipCaps => ClipCaps.None;
        public override double duration => animationClip != null ? animationClip.length : base.duration;

        public ExposedReference<ClientQueueController> Queue
        {
            get => queue;
            set => queue = value;
        }

        public ClientQueueSelectionStrategy SelectionStrategy
        {
            get => selectionStrategy;
            set => selectionStrategy = value;
        }

        public AnimationClip AnimationClip
        {
            get => animationClip;
            set => animationClip = value;
        }

        public string AnimatorStateName
        {
            get => animatorStateName;
            set => animatorStateName = value;
        }

        public int LayerIndex
        {
            get => layerIndex;
            set => layerIndex = value;
        }

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<ClientQueueAnimatorPlayableBehaviour>.Create(graph);
            ClientQueueAnimatorPlayableBehaviour behaviour = playable.GetBehaviour();
            behaviour.Queue = queue.Resolve(graph.GetResolver());
            behaviour.SelectionStrategy = selectionStrategy;
            behaviour.AnimationClip = animationClip;
            behaviour.AnimatorStateName = animatorStateName;
            behaviour.LayerIndex = layerIndex;
            return playable;
        }
    }
}
