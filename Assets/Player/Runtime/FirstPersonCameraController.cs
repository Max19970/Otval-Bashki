using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Otval.Player
{
    [DisallowMultipleComponent]
    public sealed class FirstPersonCameraController : MonoBehaviour
    {
        [System.Serializable]
        public struct BobProfile
        {
            [Min(0f)] public float HorizontalAmplitude;
            [Min(0f)] public float VerticalAmplitude;
            [Min(0f)] public float Frequency;
        }

        [Header("References")]
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private Transform cameraTarget;
        [SerializeField] private CinemachineCamera cinemachineCamera;
        [SerializeField] private InputActionAsset inputActions;

        [Header("Input")]
        [SerializeField] private string playerMapName = "Player";
        [SerializeField] private string lookActionName = "Look";

        [Header("Look")]
        [SerializeField, Min(0f)] private float mouseSensitivity = 0.08f;
        [SerializeField, Min(0f)] private float gamepadLookSensitivity = 160f;
        [SerializeField, Range(1f, 89f)] private float maxPitch = 82f;
        [SerializeField, Min(0f)] private float targetPositionSmoothing = 18f;
        [SerializeField] private bool lockCursorOnEnable = true;

        [Header("Figure-Eight Bobbing")]
        [SerializeField] private BobProfile idleBob = new BobProfile { HorizontalAmplitude = 0f, VerticalAmplitude = 0f, Frequency = 0f };
        [SerializeField] private BobProfile walkBob = new BobProfile { HorizontalAmplitude = 0.035f, VerticalAmplitude = 0.025f, Frequency = 1.6f };
        [SerializeField] private BobProfile sprintBob = new BobProfile { HorizontalAmplitude = 0.055f, VerticalAmplitude = 0.038f, Frequency = 2.35f };
        [SerializeField] private BobProfile crouchBob = new BobProfile { HorizontalAmplitude = 0.02f, VerticalAmplitude = 0.014f, Frequency = 1.15f };
        [SerializeField, Min(0f)] private float bobBlendSpeed = 9f;

        public float Yaw => yaw;
        public float Pitch => pitch;

        private InputActionMap playerMap;
        private InputAction lookAction;
        private float yaw;
        private float pitch;
        private float bobPhase;
        private float currentBobHorizontalAmplitude;
        private float currentBobVerticalAmplitude;
        private float currentBobFrequency;
        private Vector3 cameraBaseLocalPosition;
        private Vector3 targetPositionVelocity;

        private void Reset()
        {
            playerController = GetComponentInParent<FirstPersonController>();
            cameraTarget = transform;
            cinemachineCamera = GetComponentInChildren<CinemachineCamera>();
        }

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = GetComponentInParent<FirstPersonController>();
            }

            if (cameraTarget == null)
            {
                cameraTarget = transform;
            }

            if (cinemachineCamera == null)
            {
                cinemachineCamera = GetComponentInChildren<CinemachineCamera>();
            }

            yaw = playerController != null ? playerController.CurrentYaw : transform.eulerAngles.y;
            pitch = cinemachineCamera != null ? NormalizeAngle(cinemachineCamera.transform.localEulerAngles.x) : NormalizeAngle(cameraTarget.localEulerAngles.x);
            cameraBaseLocalPosition = cameraTarget != null ? cameraTarget.localPosition : Vector3.zero;
            ResolveInputActions();
            ConfigureCinemachine();
        }

        private void OnEnable()
        {
            playerMap?.Enable();

            if (lockCursorOnEnable)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void OnDisable()
        {
            playerMap?.Disable();

            if (lockCursorOnEnable)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void LateUpdate()
        {
            float deltaTime = Time.deltaTime;
            HandleLook(deltaTime);
            UpdateCameraTarget(deltaTime);
        }

        private void ResolveInputActions()
        {
            if (inputActions == null)
            {
                return;
            }

            playerMap = inputActions.FindActionMap(playerMapName, false);
            lookAction = playerMap?.FindAction(lookActionName, false);
        }

        private void ConfigureCinemachine()
        {
            if (cinemachineCamera != null)
            {
                cinemachineCamera.Follow = null;
                cinemachineCamera.LookAt = null;
            }

            if (cinemachineCamera == null)
            {
                return;
            }

            var legacyNoise = cinemachineCamera.GetComponent<CinemachineBasicMultiChannelPerlin>();

            if (legacyNoise != null)
            {
                legacyNoise.AmplitudeGain = 0f;
                legacyNoise.FrequencyGain = 0f;
                legacyNoise.enabled = false;
            }
        }

        private void HandleLook(float deltaTime)
        {
            if (lookAction == null)
            {
                return;
            }

            Vector2 look = lookAction.ReadValue<Vector2>();
            bool mouseInput = lookAction.activeControl != null && lookAction.activeControl.device is Mouse;
            float sensitivity = mouseInput ? mouseSensitivity : gamepadLookSensitivity * deltaTime;
            yaw += look.x * sensitivity;
            pitch = Mathf.Clamp(pitch - look.y * sensitivity, -maxPitch, maxPitch);

            if (playerController != null)
            {
                playerController.SetViewYaw(yaw);
            }
        }

        private void UpdateCameraTarget(float deltaTime)
        {
            if (cameraTarget == null || playerController == null)
            {
                return;
            }

            Vector3 targetLocalPosition = Vector3.up * playerController.CurrentEyeHeight;
            float smoothTime = Mathf.Max(0.0001f, 1f / Mathf.Max(0.0001f, targetPositionSmoothing));
            cameraBaseLocalPosition = Vector3.SmoothDamp(cameraBaseLocalPosition, targetLocalPosition, ref targetPositionVelocity, smoothTime, Mathf.Infinity, deltaTime);
            cameraTarget.localPosition = cameraBaseLocalPosition + UpdateFigureEightBobbing(deltaTime);
            cameraTarget.localRotation = Quaternion.identity;

            if (cinemachineCamera != null)
            {
                cinemachineCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
        }

        private Vector3 UpdateFigureEightBobbing(float deltaTime)
        {
            BobProfile targetBob = SelectBobProfile();
            float blend = 1f - Mathf.Exp(-bobBlendSpeed * deltaTime);
            currentBobHorizontalAmplitude = Mathf.Lerp(currentBobHorizontalAmplitude, targetBob.HorizontalAmplitude, blend);
            currentBobVerticalAmplitude = Mathf.Lerp(currentBobVerticalAmplitude, targetBob.VerticalAmplitude, blend);
            currentBobFrequency = Mathf.Lerp(currentBobFrequency, targetBob.Frequency, blend);

            if (currentBobFrequency > 0.0001f)
            {
                bobPhase = Mathf.Repeat(bobPhase + currentBobFrequency * Mathf.PI * 2f * deltaTime, Mathf.PI * 2f);
            }

            return CalculateFigureEightOffset(bobPhase, currentBobHorizontalAmplitude, currentBobVerticalAmplitude);
        }

        private BobProfile SelectBobProfile()
        {
            if (!playerController.IsGrounded || playerController.CurrentSpeed <= 0.05f)
            {
                return idleBob;
            }

            if (playerController.IsCrouching)
            {
                return crouchBob;
            }

            return playerController.IsSprinting ? sprintBob : walkBob;
        }

        public static Vector3 CalculateFigureEightOffset(float phase, float horizontalAmplitude, float verticalAmplitude)
        {
            return new Vector3(
                Mathf.Sin(phase) * horizontalAmplitude,
                Mathf.Sin(phase * 2f) * verticalAmplitude,
                0f);
        }

        private static float NormalizeAngle(float angle)
        {
            angle %= 360f;

            if (angle > 180f)
            {
                angle -= 360f;
            }

            return angle;
        }
    }
}
