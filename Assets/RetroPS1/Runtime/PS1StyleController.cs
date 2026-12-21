using UnityEngine;
using UnityEngine.Rendering;

namespace Otval.RetroPS1
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class PS1StyleController : MonoBehaviour
    {
        [SerializeField] private PS1StyleProfile profile;
        [SerializeField] private bool effectEnabled = true;
        [SerializeField] private bool applyEveryFrame = true;
        [SerializeField] private Camera sourceCamera;

        private bool hasLastCameraPose;
        private Vector3 lastCameraPosition;
        private Quaternion lastCameraRotation;
        private float cameraMotionWarpFactor;
        private float lastMotionSampleTime;
        private Camera lastMotionCamera;

        public PS1StyleProfile Profile
        {
            get => profile;
            set
            {
                profile = value;
                Apply();
            }
        }

        public bool EffectEnabled
        {
            get => effectEnabled;
            set
            {
                effectEnabled = value;
                Apply();
            }
        }

        public static void ApplyProfile(PS1StyleProfile sourceProfile, bool enabled)
        {
            ApplyProfile(sourceProfile, enabled, 1f);
        }

        public static void ApplyProfile(PS1StyleProfile sourceProfile, bool enabled, float cameraMotionWarpFactor)
        {
            if (sourceProfile == null)
            {
                Shader.SetGlobalFloat(PS1ShaderIDs.EffectEnabled, 0f);
                return;
            }

            sourceProfile.Validate();

            var virtualResolution = sourceProfile.VirtualResolution;
            Shader.SetGlobalFloat(PS1ShaderIDs.EffectEnabled, enabled && sourceProfile.EnablePostProcess ? 1f : 0f);
            Shader.SetGlobalVector(
                PS1ShaderIDs.VirtualResolution,
                new Vector4(virtualResolution.x, virtualResolution.y, 1f / virtualResolution.x, 1f / virtualResolution.y));
            Shader.SetGlobalFloat(PS1ShaderIDs.ColorSteps, sourceProfile.ColorSteps);
            Shader.SetGlobalFloat(PS1ShaderIDs.DitherStrength, sourceProfile.DitherStrength);
            Shader.SetGlobalFloat(PS1ShaderIDs.ScanlineStrength, sourceProfile.ScanlineStrength);
            var vertexWarpingFactor = sourceProfile.VertexWarpingMode == PS1VertexWarpingMode.CameraMotion
                ? Mathf.Clamp01(cameraMotionWarpFactor)
                : 1f;
            Shader.SetGlobalFloat(PS1ShaderIDs.VertexSnap, sourceProfile.EnableVertexSnap ? sourceProfile.VertexSnap : 0f);
            Shader.SetGlobalFloat(PS1ShaderIDs.VertexWarpingStrength, sourceProfile.EnableVertexWarping ? sourceProfile.VertexWarpingStrength * vertexWarpingFactor : 0f);
            Shader.SetGlobalFloat(PS1ShaderIDs.VertexWarpingSpeed, sourceProfile.VertexWarpingSpeed);
            Shader.SetGlobalFloat(PS1ShaderIDs.UvWobbleStrength, sourceProfile.EnableTextureWobble ? sourceProfile.UvWobbleStrength : 0f);
            Shader.SetGlobalColor(PS1ShaderIDs.FogColor, sourceProfile.FogColor);
            Shader.SetGlobalFloat(PS1ShaderIDs.FogStart, sourceProfile.FogStart);
            Shader.SetGlobalFloat(PS1ShaderIDs.FogEnd, sourceProfile.FogEnd);
            Shader.SetGlobalFloat(PS1ShaderIDs.FogStrength, sourceProfile.FogStrength);
            Shader.SetGlobalFloat(PS1ShaderIDs.Time, Application.isPlaying ? Time.time : Time.realtimeSinceStartup);
        }

        public static float CalculateCameraMotionWarpFactor(
            Vector3 previousPosition,
            Quaternion previousRotation,
            Vector3 currentPosition,
            Quaternion currentRotation,
            float positionSensitivity,
            float rotationSensitivity)
        {
            return CalculateCameraMotionWarpFactor(
                previousPosition,
                previousRotation,
                currentPosition,
                currentRotation,
                positionSensitivity,
                rotationSensitivity,
                0f,
                1f,
                0f);
        }

        public static float CalculateCameraMotionWarpFactor(
            Vector3 previousPosition,
            Quaternion previousRotation,
            Vector3 currentPosition,
            Quaternion currentRotation,
            float positionSensitivity,
            float rotationSensitivity,
            float previousFactor,
            float deltaTime,
            float decaySpeed)
        {
            var safeDeltaTime = Mathf.Max(0.0001f, deltaTime);
            var positionSpeed = Vector3.Distance(previousPosition, currentPosition) / safeDeltaTime;
            var rotationSpeed = Quaternion.Angle(previousRotation, currentRotation) / safeDeltaTime;
            var targetFactor = Mathf.Clamp01(
                positionSpeed * Mathf.Max(0f, positionSensitivity) +
                rotationSpeed * Mathf.Max(0f, rotationSensitivity));
            var decayedFactor = Mathf.MoveTowards(
                Mathf.Clamp01(previousFactor),
                0f,
                Mathf.Max(0f, decaySpeed) * safeDeltaTime);
            return Mathf.Max(targetFactor, decayedFactor);
        }

        public static Camera ResolveCameraForMotion(Camera sourceCamera, Camera renderingCamera, bool isPlaying)
        {
            if (!isPlaying && renderingCamera != null)
            {
                return renderingCamera;
            }

            if (sourceCamera != null)
            {
                return sourceCamera;
            }

            if (renderingCamera != null)
            {
                return renderingCamera;
            }

            if (Camera.main != null)
            {
                return Camera.main;
            }

            return Camera.allCamerasCount > 0 ? Camera.allCameras[0] : null;
        }

        public void Apply()
        {
            ApplyProfile(profile, effectEnabled, cameraMotionWarpFactor);
        }

        public void SetEffectEnabled(bool enabled)
        {
            EffectEnabled = enabled;
        }

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            CaptureCurrentCameraPose();
            Apply();
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
        }

        private void Update()
        {
            if (!applyEveryFrame) return;

            if (Application.isPlaying)
            {
                // In play mode the warp factor is updated and the profile is applied from
                // OnBeginCameraRendering (once per rendered camera), so calling Apply() here too
                // only duplicated the same 20+ Shader.SetGlobal* calls every frame.
                return;
            }

            UpdateCameraMotionWarpFactor();
            Apply();
        }

        private void OnValidate()
        {
            Apply();
        }

        private Camera ResolveSourceCamera()
        {
            return ResolveCameraForMotion(sourceCamera, null, Application.isPlaying);
        }

        private void CaptureCurrentCameraPose()
        {
            var camera = ResolveSourceCamera();
            if (camera == null)
            {
                hasLastCameraPose = false;
                cameraMotionWarpFactor = 0f;
                return;
            }

            lastCameraPosition = camera.transform.position;
            lastCameraRotation = camera.transform.rotation;
            hasLastCameraPose = true;
            lastMotionSampleTime = GetCurrentTime();
            lastMotionCamera = camera;
            cameraMotionWarpFactor = 0f;
        }

        private void UpdateCameraMotionWarpFactor()
        {
            UpdateCameraMotionWarpFactor(null);
        }

        private void UpdateCameraMotionWarpFactor(Camera renderingCamera)
        {
            if (profile == null || profile.VertexWarpingMode != PS1VertexWarpingMode.CameraMotion)
            {
                cameraMotionWarpFactor = 1f;
                return;
            }

            var camera = ResolveCameraForMotion(sourceCamera, renderingCamera, Application.isPlaying);
            if (camera == null)
            {
                cameraMotionWarpFactor = 0f;
                hasLastCameraPose = false;
                lastMotionCamera = null;
                return;
            }

            if (!hasLastCameraPose || lastMotionCamera != camera)
            {
                lastCameraPosition = camera.transform.position;
                lastCameraRotation = camera.transform.rotation;
                lastMotionCamera = camera;
                lastMotionSampleTime = GetCurrentTime();
                hasLastCameraPose = true;
                cameraMotionWarpFactor = 0f;
                return;
            }

            cameraMotionWarpFactor = CalculateCameraMotionWarpFactor(
                lastCameraPosition,
                lastCameraRotation,
                camera.transform.position,
                camera.transform.rotation,
                profile.CameraMotionPositionSensitivity,
                profile.CameraMotionRotationSensitivity,
                cameraMotionWarpFactor,
                GetCameraMotionDeltaTime(),
                profile.CameraMotionDecaySpeed);
            lastCameraPosition = camera.transform.position;
            lastCameraRotation = camera.transform.rotation;
            lastMotionSampleTime = GetCurrentTime();
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera renderingCamera)
        {
            UpdateCameraMotionWarpFactor(renderingCamera);
            Apply();
        }

        private static float GetCurrentTime()
        {
            return Application.isPlaying ? Time.time : Time.realtimeSinceStartup;
        }

        private float GetCameraMotionDeltaTime()
        {
            var currentTime = GetCurrentTime();
            var deltaTime = currentTime - lastMotionSampleTime;
            if (deltaTime <= 0f)
            {
                deltaTime = Application.isPlaying ? Time.deltaTime : 1f / 60f;
            }

            return Mathf.Clamp(deltaTime, 1f / 240f, 0.1f);
        }
    }
}
