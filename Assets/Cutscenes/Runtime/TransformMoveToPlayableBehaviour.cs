using UnityEngine;
using UnityEngine.Playables;

namespace Otval.Cutscenes
{
    public sealed class TransformMoveToPlayableBehaviour : PlayableBehaviour
    {
        private Vector3 startPosition;
        private Quaternion startRotation;
        private bool hasStartPosition;

        public Transform Target { get; set; }
        public Transform Destination { get; set; }

        public override void OnGraphStart(Playable playable)
        {
            hasStartPosition = false;
        }

        public override void OnBehaviourPlay(Playable playable, FrameData info)
        {
            CaptureStartPosition();
        }

        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            if (Target == null || Destination == null)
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
            if (Target == null)
            {
                return;
            }

            startPosition = Target.position;
            startRotation = Target.rotation;
            hasStartPosition = true;
        }

        public void ApplyProgress(float progress)
        {
            if (Target == null || Destination == null || !hasStartPosition)
            {
                return;
            }

            Target.position = Vector3.LerpUnclamped(startPosition, Destination.position, Mathf.Clamp01(progress));
            Target.rotation = Quaternion.Slerp(startRotation, Destination.rotation, Mathf.Clamp01(progress));
        }
    }
}
