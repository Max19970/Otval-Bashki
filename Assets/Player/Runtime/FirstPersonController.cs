using UnityEngine;
using Otval.Input;
using UnityEngine.InputSystem;

namespace Otval.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        public enum CrouchBehaviour
        {
            Hold,
            Toggle
        }

        [Header("Input")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string playerMapName = "Player";
        [SerializeField] private string moveActionName = "Move";
        [SerializeField] private string jumpActionName = "Jump";
        [SerializeField] private string crouchActionName = "Crouch";
        [SerializeField] private string sprintActionName = "Sprint";

        [Header("Movement")]
        [SerializeField, Min(0f)] private float walkSpeed = 3.6f;
        [SerializeField, Min(0f)] private float sprintSpeed = 5.8f;
        [SerializeField, Min(0f)] private float crouchSpeed = 1.8f;
        [SerializeField, Min(0f)] private float groundAcceleration = 28f;
        [SerializeField, Min(0f)] private float airAcceleration = 7f;
        [SerializeField, Min(0f)] private float groundDeceleration = 34f;
        [SerializeField, Min(0f)] private float extraFallGravity = 22f;
        [SerializeField, Range(0f, 1f)] private float airControl = 0.45f;

        [Header("Jump")]
        [SerializeField, Min(0f)] private float jumpHeight = 1.15f;
        [SerializeField, Min(0f)] private float extraRiseGravity = 18f;
        [SerializeField] private bool allowJumpWhileCrouched;

        [Header("Crouch")]
        [SerializeField] private CrouchBehaviour crouchBehaviour = CrouchBehaviour.Hold;
        [SerializeField, Min(0.1f)] private float standingHeight = 1.8f;
        [SerializeField, Min(0.1f)] private float crouchingHeight = 1.1f;
        [SerializeField, Min(0f)] private float crouchTransitionSpeed = 8f;
        [SerializeField, Min(0.1f)] private float standingEyeHeight = 1.62f;
        [SerializeField, Min(0.1f)] private float crouchingEyeHeight = 1.02f;
        [SerializeField] private LayerMask obstructionMask = ~0;

        [Header("Grounding")]
        [SerializeField] private LayerMask groundMask = ~0;
        [SerializeField, Min(0.01f)] private float groundCheckRadius = 0.28f;
        [SerializeField, Min(0.01f)] private float groundCheckDistance = 0.18f;
        [SerializeField, Range(0f, 1f)] private float minimumGroundNormalY = 0.62f;

        public bool IsGrounded { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsInputBlocked { get; private set; }
        public float CrouchProgress { get; private set; }
        public float CurrentYaw => targetYaw;
        public float CurrentSpeed
        {
            get
            {
                Vector3 velocity = rigidbodyComponent != null ? rigidbodyComponent.linearVelocity : Vector3.zero;
                velocity.y = 0f;
                return velocity.magnitude;
            }
        }
        public float CurrentEyeHeight => Mathf.Lerp(standingEyeHeight, crouchingEyeHeight, CrouchProgress);

        private Rigidbody rigidbodyComponent;
        private CapsuleCollider capsuleCollider;
        private InputActionMap playerMap;
        private InputAction moveAction;
        private InputAction jumpAction;
        private InputAction crouchAction;
        private InputAction sprintAction;
        private InputActionMapLease inputLease;
        private Vector2 moveInput;
        private bool jumpQueued;
        private bool crouchToggleState;
        private float targetYaw;
        private Vector3 groundNormal = Vector3.up;
        private readonly RaycastHit[] groundHits = new RaycastHit[8];
        private readonly Collider[] standObstructionBuffer = new Collider[8];
        private static PhysicsMaterial frictionlessCapsuleMaterial;

        private void Reset()
        {
            rigidbodyComponent = GetComponent<Rigidbody>();
            capsuleCollider = GetComponent<CapsuleCollider>();
            ConfigureRigidbodyDefaults();
            ConfigureCapsule(standingHeight);
        }

        private void Awake()
        {
            rigidbodyComponent = GetComponent<Rigidbody>();
            capsuleCollider = GetComponent<CapsuleCollider>();
            ConfigureRigidbodyDefaults();
            standingHeight = Mathf.Max(standingHeight, capsuleCollider.radius * 2f);
            crouchingHeight = Mathf.Clamp(crouchingHeight, capsuleCollider.radius * 2f, standingHeight);
            standingEyeHeight = Mathf.Clamp(standingEyeHeight, 0.1f, standingHeight);
            crouchingEyeHeight = Mathf.Clamp(crouchingEyeHeight, 0.1f, crouchingHeight);
            ConfigureCapsule(capsuleCollider.height);
            targetYaw = transform.eulerAngles.y;
            ResolveInputActions();
        }

        private void OnEnable()
        {
            AcquireInputActions();
        }

        private void OnDisable()
        {
            ReleaseInputActions();
        }

        private void Update()
        {
            ReadMovementInput();
            ReadCrouchInput();
            ReadJumpInput();
        }

        private void FixedUpdate()
        {
            UpdateGroundedState();
            ApplyRotation();
            ApplyCrouch(Time.fixedDeltaTime);
            ApplyMovement(Time.fixedDeltaTime);
            ApplyJump();
            ApplyExtraGravity();
        }

        public void SetViewYaw(float yaw)
        {
            targetYaw = yaw;
        }

        public void SetInputBlocked(bool blocked)
        {
            if (IsInputBlocked == blocked)
            {
                return;
            }

            IsInputBlocked = blocked;

            if (blocked)
            {
                ClearInputState();
            }
        }

        private void ConfigureRigidbodyDefaults()
        {
            if (rigidbodyComponent == null)
            {
                return;
            }

            rigidbodyComponent.useGravity = true;
            rigidbodyComponent.interpolation = RigidbodyInterpolation.Interpolate;
            rigidbodyComponent.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rigidbodyComponent.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }

        private void ConfigureCapsule(float height)
        {
            if (capsuleCollider == null)
            {
                return;
            }

            capsuleCollider.height = height;
            capsuleCollider.center = Vector3.up * (height * 0.5f);
            capsuleCollider.radius = Mathf.Max(0.05f, capsuleCollider.radius);
            capsuleCollider.sharedMaterial = GetFrictionlessCapsuleMaterial();
        }

        private static PhysicsMaterial GetFrictionlessCapsuleMaterial()
        {
            if (frictionlessCapsuleMaterial != null)
            {
                return frictionlessCapsuleMaterial;
            }

            frictionlessCapsuleMaterial = new PhysicsMaterial("Player Frictionless Capsule")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            return frictionlessCapsuleMaterial;
        }

        private void ResolveInputActions()
        {
            bool wasAcquired = inputLease != null;
            ReleaseInputActions();

            if (inputActions == null)
            {
                return;
            }

            playerMap = inputActions.FindActionMap(playerMapName, false);
            moveAction = playerMap?.FindAction(moveActionName, false);
            jumpAction = playerMap?.FindAction(jumpActionName, false);
            crouchAction = playerMap?.FindAction(crouchActionName, false);
            sprintAction = playerMap?.FindAction(sprintActionName, false);

            if (wasAcquired)
            {
                AcquireInputActions();
            }
        }

        private void AcquireInputActions()
        {
            if (inputLease != null)
            {
                return;
            }

            inputLease = InputActionMapLease.Acquire(playerMap);
        }

        private void ReleaseInputActions()
        {
            inputLease?.Dispose();
            inputLease = null;
        }

        private void ReadMovementInput()
        {
            if (IsInputBlocked)
            {
                moveInput = Vector2.zero;
                return;
            }

            moveInput = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
            moveInput = Vector2.ClampMagnitude(moveInput, 1f);
        }

        private void ReadCrouchInput()
        {
            if (IsInputBlocked)
            {
                IsCrouching = false;
                crouchToggleState = false;
                return;
            }

            bool wantsCrouch = false;

            if (crouchAction != null)
            {
                if (crouchBehaviour == CrouchBehaviour.Toggle)
                {
                    if (crouchAction.WasPressedThisFrame())
                    {
                        crouchToggleState = !crouchToggleState;
                    }

                    wantsCrouch = crouchToggleState;
                }
                else
                {
                    wantsCrouch = crouchAction.IsPressed();
                }
            }

            if (!wantsCrouch && IsCrouching && !CanStand())
            {
                wantsCrouch = true;
                crouchToggleState = true;
            }

            IsCrouching = wantsCrouch;
        }

        private void ReadJumpInput()
        {
            if (IsInputBlocked)
            {
                jumpQueued = false;
                return;
            }

            if (jumpAction != null && jumpAction.WasPressedThisFrame())
            {
                jumpQueued = true;
            }
        }

        private void UpdateGroundedState()
        {
            IsGrounded = false;
            groundNormal = Vector3.up;
            Vector3 origin = transform.position + Vector3.up * (groundCheckRadius + 0.05f);
            int count = Physics.SphereCastNonAlloc(origin, groundCheckRadius, Vector3.down, groundHits, groundCheckDistance + 0.05f, groundMask, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = groundHits[i];

                if (hit.collider == null || hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                if (hit.normal.y >= minimumGroundNormalY)
                {
                    IsGrounded = true;
                    groundNormal = hit.normal;
                    return;
                }
            }
        }

        private void ApplyRotation()
        {
            rigidbodyComponent.MoveRotation(Quaternion.Euler(0f, targetYaw, 0f));
        }

        private void ApplyCrouch(float fixedDeltaTime)
        {
            float targetProgress = IsCrouching ? 1f : 0f;
            CrouchProgress = Mathf.MoveTowards(CrouchProgress, targetProgress, crouchTransitionSpeed * fixedDeltaTime);
            float height = Mathf.Lerp(standingHeight, crouchingHeight, CrouchProgress);
            ConfigureCapsule(height);
        }

        private void ApplyMovement(float fixedDeltaTime)
        {
            bool hasInput = moveInput.sqrMagnitude > 0.0001f;
            bool wantsSprint = !IsInputBlocked && sprintAction != null && sprintAction.IsPressed();
            IsSprinting = wantsSprint && !IsCrouching && moveInput.y > 0.1f && hasInput;
            float targetSpeed = IsCrouching ? crouchSpeed : IsSprinting ? sprintSpeed : walkSpeed;
            Vector3 inputDirection = transform.right * moveInput.x + transform.forward * moveInput.y;
            Vector3 desiredVelocity = inputDirection * targetSpeed;
            Vector3 currentVelocity = rigidbodyComponent.linearVelocity;
            Vector3 currentPlanarVelocity = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
            float acceleration = IsGrounded ? groundAcceleration : airAcceleration * airControl;

            if (!hasInput && IsGrounded)
            {
                acceleration = groundDeceleration;
            }

            Vector3 velocityDelta = desiredVelocity - currentPlanarVelocity;
            velocityDelta = Vector3.ClampMagnitude(velocityDelta, acceleration * fixedDeltaTime);

            if (IsGrounded)
            {
                velocityDelta = Vector3.ProjectOnPlane(velocityDelta, groundNormal);
            }

            rigidbodyComponent.AddForce(velocityDelta, ForceMode.VelocityChange);
        }

        private void ApplyJump()
        {
            if (!jumpQueued)
            {
                return;
            }

            bool canJump = IsGrounded && (!IsCrouching || allowJumpWhileCrouched);
            jumpQueued = false;

            if (!canJump)
            {
                return;
            }

            Vector3 velocity = rigidbodyComponent.linearVelocity;

            if (velocity.y < 0f)
            {
                velocity.y = 0f;
                rigidbodyComponent.linearVelocity = velocity;
            }

            float gravity = Mathf.Abs(Physics.gravity.y);
            float jumpVelocity = CalculateJumpVelocity(jumpHeight, gravity, extraRiseGravity);
            rigidbodyComponent.AddForce(Vector3.up * jumpVelocity, ForceMode.VelocityChange);
            IsGrounded = false;
        }

        private void ApplyExtraGravity()
        {
            if (IsGrounded)
            {
                return;
            }

            float extraGravity = rigidbodyComponent.linearVelocity.y > 0f ? extraRiseGravity : extraFallGravity;

            if (extraGravity > 0f)
            {
                rigidbodyComponent.AddForce(Vector3.down * extraGravity, ForceMode.Acceleration);
            }
        }

        public static float CalculateJumpVelocity(float jumpHeight, float gravity, float extraRiseGravity)
        {
            float effectiveGravity = Mathf.Max(0f, gravity) + Mathf.Max(0f, extraRiseGravity);
            return Mathf.Sqrt(Mathf.Max(0f, jumpHeight) * 2f * effectiveGravity);
        }

        private bool CanStand()
        {
            float radius = capsuleCollider.radius * 0.95f;
            float currentTopCenter = capsuleCollider.center.y + Mathf.Max(0f, capsuleCollider.height * 0.5f - radius);
            float standingTopCenter = standingHeight - radius;

            if (standingTopCenter <= currentTopCenter)
            {
                return true;
            }

            Vector3 bottom = transform.position + Vector3.up * currentTopCenter;
            Vector3 top = transform.position + Vector3.up * (standingHeight - radius);
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, standObstructionBuffer, obstructionMask, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider hit = standObstructionBuffer[i];

                if (hit != null && hit.transform != transform && !hit.transform.IsChildOf(transform))
                {
                    return false;
                }
            }

            return true;
        }

        private void ClearInputState()
        {
            moveInput = Vector2.zero;
            jumpQueued = false;
            crouchToggleState = false;
            IsSprinting = false;
        }
    }
}
