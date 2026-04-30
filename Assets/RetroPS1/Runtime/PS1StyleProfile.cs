using UnityEngine;

namespace Otval.RetroPS1
{
    [CreateAssetMenu(fileName = "PS1 Style Profile", menuName = "Otval/Retro PS1/Style Profile")]
    public sealed class PS1StyleProfile : ScriptableObject
    {
        private const int MinimumVirtualResolution = 64;
        private const int MinimumColorSteps = 2;
        private const float MinimumFogGap = 0.01f;

        [Header("Screen")]
        [SerializeField] private bool enablePostProcess = true;
        [SerializeField] private Vector2Int virtualResolution = new(320, 180);
        [SerializeField] private int colorSteps = 32;
        [SerializeField, Range(0f, 1f)] private float ditherStrength = 0.45f;
        [SerializeField, Range(0f, 1f)] private float scanlineStrength = 0.12f;

        [Header("Geometry and Materials")]
        [SerializeField] private bool enableVertexSnap = true;
        [SerializeField] private bool enableVertexWarping = true;
        [SerializeField] private bool enableTextureWobble = true;
        [SerializeField] private PS1VertexWarpingMode vertexWarpingMode = PS1VertexWarpingMode.Passive;
        [SerializeField, Min(0f)] private float vertexSnap = 0.006f;
        [SerializeField, Min(0f)] private float vertexWarpingStrength = 0.025f;
        [SerializeField, Min(0f)] private float vertexWarpingSpeed = 6f;
        [SerializeField, Min(0f)] private float cameraMotionPositionSensitivity = 4f;
        [SerializeField, Min(0f)] private float cameraMotionRotationSensitivity = 0.02f;
        [SerializeField, Min(0f)] private float cameraMotionDecaySpeed = 10f;
        [SerializeField, Range(0f, 1f)] private float uvWobbleStrength = 0.25f;

        [Header("Fog")]
        [SerializeField] private Color fogColor = new(0.07f, 0.08f, 0.1f, 1f);
        [SerializeField, Min(0f)] private float fogStart = 8f;
        [SerializeField, Min(0.01f)] private float fogEnd = 36f;
        [SerializeField, Range(0f, 1f)] private float fogStrength = 0.75f;

        public bool EnablePostProcess
        {
            get => enablePostProcess;
            set => enablePostProcess = value;
        }

        public Vector2Int VirtualResolution
        {
            get => virtualResolution;
            set => virtualResolution = value;
        }

        public int ColorSteps
        {
            get => colorSteps;
            set => colorSteps = value;
        }

        public float DitherStrength
        {
            get => ditherStrength;
            set => ditherStrength = value;
        }

        public float ScanlineStrength
        {
            get => scanlineStrength;
            set => scanlineStrength = value;
        }

        public bool EnableVertexSnap
        {
            get => enableVertexSnap;
            set => enableVertexSnap = value;
        }

        public bool EnableTextureWobble
        {
            get => enableTextureWobble;
            set => enableTextureWobble = value;
        }

        public bool EnableVertexWarping
        {
            get => enableVertexWarping;
            set => enableVertexWarping = value;
        }

        public PS1VertexWarpingMode VertexWarpingMode
        {
            get => vertexWarpingMode;
            set => vertexWarpingMode = value;
        }

        public float VertexSnap
        {
            get => vertexSnap;
            set => vertexSnap = value;
        }

        public float VertexWarpingStrength
        {
            get => vertexWarpingStrength;
            set => vertexWarpingStrength = value;
        }

        public float VertexWarpingSpeed
        {
            get => vertexWarpingSpeed;
            set => vertexWarpingSpeed = value;
        }

        public float CameraMotionPositionSensitivity
        {
            get => cameraMotionPositionSensitivity;
            set => cameraMotionPositionSensitivity = value;
        }

        public float CameraMotionRotationSensitivity
        {
            get => cameraMotionRotationSensitivity;
            set => cameraMotionRotationSensitivity = value;
        }

        public float CameraMotionDecaySpeed
        {
            get => cameraMotionDecaySpeed;
            set => cameraMotionDecaySpeed = value;
        }

        public float UvWobbleStrength
        {
            get => uvWobbleStrength;
            set => uvWobbleStrength = value;
        }

        public Color FogColor
        {
            get => fogColor;
            set => fogColor = value;
        }

        public float FogStart
        {
            get => fogStart;
            set => fogStart = value;
        }

        public float FogEnd
        {
            get => fogEnd;
            set => fogEnd = value;
        }

        public float FogStrength
        {
            get => fogStrength;
            set => fogStrength = value;
        }

        public static PS1StyleProfile CreateDefaultPcProfile()
        {
            var profile = CreateInstance<PS1StyleProfile>();
            profile.enablePostProcess = true;
            profile.virtualResolution = new Vector2Int(320, 180);
            profile.colorSteps = 32;
            profile.ditherStrength = 0.45f;
            profile.scanlineStrength = 0.12f;
            profile.enableVertexSnap = true;
            profile.enableVertexWarping = true;
            profile.enableTextureWobble = true;
            profile.vertexWarpingMode = PS1VertexWarpingMode.Passive;
            profile.vertexSnap = 0.006f;
            profile.vertexWarpingStrength = 0.025f;
            profile.vertexWarpingSpeed = 6f;
            profile.cameraMotionPositionSensitivity = 4f;
            profile.cameraMotionRotationSensitivity = 0.02f;
            profile.cameraMotionDecaySpeed = 10f;
            profile.uvWobbleStrength = 0.25f;
            profile.fogColor = new Color(0.07f, 0.08f, 0.1f, 1f);
            profile.fogStart = 8f;
            profile.fogEnd = 36f;
            profile.fogStrength = 0.75f;
            profile.Validate();
            return profile;
        }

        public static PS1StyleProfile CreateMobileSafeProfile()
        {
            var profile = CreateInstance<PS1StyleProfile>();
            profile.enablePostProcess = true;
            profile.virtualResolution = new Vector2Int(426, 240);
            profile.colorSteps = 48;
            profile.ditherStrength = 0.25f;
            profile.scanlineStrength = 0.08f;
            profile.enableVertexSnap = true;
            profile.enableVertexWarping = true;
            profile.enableTextureWobble = true;
            profile.vertexWarpingMode = PS1VertexWarpingMode.Passive;
            profile.vertexSnap = 0.004f;
            profile.vertexWarpingStrength = 0.012f;
            profile.vertexWarpingSpeed = 4f;
            profile.cameraMotionPositionSensitivity = 3f;
            profile.cameraMotionRotationSensitivity = 0.015f;
            profile.cameraMotionDecaySpeed = 12f;
            profile.uvWobbleStrength = 0.15f;
            profile.fogColor = new Color(0.07f, 0.08f, 0.1f, 1f);
            profile.fogStart = 10f;
            profile.fogEnd = 42f;
            profile.fogStrength = 0.65f;
            profile.Validate();
            return profile;
        }

        public void Validate()
        {
            virtualResolution = new Vector2Int(
                Mathf.Max(MinimumVirtualResolution, virtualResolution.x),
                Mathf.Max(MinimumVirtualResolution, virtualResolution.y));
            colorSteps = Mathf.Max(MinimumColorSteps, colorSteps);
            ditherStrength = Mathf.Clamp01(ditherStrength);
            scanlineStrength = Mathf.Clamp01(scanlineStrength);
            vertexSnap = Mathf.Max(0f, vertexSnap);
            vertexWarpingStrength = Mathf.Max(0f, vertexWarpingStrength);
            vertexWarpingSpeed = Mathf.Max(0f, vertexWarpingSpeed);
            cameraMotionPositionSensitivity = Mathf.Max(0f, cameraMotionPositionSensitivity);
            cameraMotionRotationSensitivity = Mathf.Max(0f, cameraMotionRotationSensitivity);
            cameraMotionDecaySpeed = Mathf.Max(0f, cameraMotionDecaySpeed);
            uvWobbleStrength = Mathf.Clamp01(uvWobbleStrength);
            fogStart = Mathf.Max(0f, fogStart);
            fogEnd = Mathf.Max(fogStart + MinimumFogGap, fogEnd);
            fogStrength = Mathf.Clamp01(fogStrength);
            fogColor.a = 1f;
        }

        private void OnValidate()
        {
            Validate();
        }
    }
}
