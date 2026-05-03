using UnityEngine;
using Unity.Cinemachine;

namespace Otval.PostProcessing
{
    /// <summary>
    /// Cinemachine extension that pulses the camera FOV in sync with
    /// <see cref="PostProcessIntensityService"/> heartbeat.
    /// Add this extension to your CinemachineCamera component.
    /// </summary>
    [AddComponentMenu("Otval/Post Processing/Heartbeat FOV Extension")]
    public sealed class HeartbeatFOVExtension : CinemachineExtension
    {
        [Tooltip("Override the FOV punch (degrees). If 0, uses the value from PostProcessIntensityService.")]
        [SerializeField] private float fovPunchOverride;

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage,
            ref CameraState state,
            float deltaTime)
        {
            // Apply FOV modification at the Finalize stage.
            if (stage != CinemachineCore.Stage.Finalize) return;

            var service = PostProcessIntensityService.ActiveInstance;
            if (service == null) return;

            float pulse = service.CurrentPulse;
            if (pulse <= 0f) return;

            float punch = fovPunchOverride > 0f ? fovPunchOverride : service.HeartbeatFOVPunch;

            // Negative = FOV narrows at peak → creates a "tunnel vision" heartbeat feel.
            state.Lens.FieldOfView -= pulse * punch;
        }
    }
}
