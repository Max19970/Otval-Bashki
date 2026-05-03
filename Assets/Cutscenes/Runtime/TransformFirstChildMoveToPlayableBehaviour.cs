using UnityEngine;
using UnityEngine.Playables;

namespace Otval.Cutscenes
{
    public sealed class TransformFirstChildMoveToPlayableBehaviour : PlayableBehaviour
    {
        private Transform targetChild;
        private Vector3 startPosition;
        private Quaternion startRotation;
        private bool hasStartPosition;

        public Transform TargetParent { get; set; }
        public Transform Destination { get; set; }

        public override void OnGraphStart(Playable playable)
        {
            hasStartPosition = false;
            targetChild = null;
        }

        public override void OnBehaviourPlay(Playable playable, FrameData info)
        {
            CaptureStartPosition();
        }

        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            if (TargetParent == null || Destination == null)
            {
                return;
            }

            if (!hasStartPosition)
            {
                CaptureStartPosition();
            }

            double duration = playable.GetDuration();
            float progress = duration > 0d ? Mathf.Clamp01((float)(playable.GetTime() / duration)) : 1f;
            ApplyProgress(progress);
        }

        public void CaptureStartPosition()
        {
            targetChild = TargetParent != null && TargetParent.childCount > 0 ? TargetParent.GetChild(0) : null;
            if (targetChild == null)
            {
                return;
            }

            startPosition = targetChild.position;
            startRotation = targetChild.rotation;
            hasStartPosition = true;
        }

        public void ApplyProgress(float progress)
        {
            if (targetChild == null || Destination == null || !hasStartPosition)
            {
                return;
            }

            targetChild.position = Vector3.LerpUnclamped(startPosition, Destination.position, Mathf.Clamp01(progress));
            targetChild.rotation = Quaternion.Slerp(startRotation, Destination.rotation, Mathf.Clamp01(progress));
        }
    }
}
