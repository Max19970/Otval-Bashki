using System;
using Otval.Interaction;
using Otval.Player;
using UnityEngine;

namespace Otval.Cutscenes
{
    [DisallowMultipleComponent]
    public sealed class PlayerControlLock : MonoBehaviour, IPlayerControlLock
    {
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private FirstPersonCameraController cameraController;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private bool clearPlanarVelocityOnLock = true;

        public bool IsLocked => lockCount > 0;
        public bool ClearPlanarVelocityOnLock
        {
            get => clearPlanarVelocityOnLock;
            set => clearPlanarVelocityOnLock = value;
        }

        private int lockCount;

        private void Reset()
        {
            ResolveReferences();
        }

        private void Awake()
        {
            ResolveReferences();
        }

        public IDisposable Acquire()
        {
            if (lockCount == 0)
            {
                ApplyLockedState(true);
            }

            lockCount++;
            return new Token(this);
        }

        private void Release()
        {
            if (lockCount <= 0)
            {
                return;
            }

            lockCount--;

            if (lockCount == 0)
            {
                ApplyLockedState(false);
            }
        }

        private void ApplyLockedState(bool locked)
        {
            ResolveReferences();

            playerController?.SetInputBlocked(locked);
            cameraController?.SetLookBlocked(locked);
            playerInteractor?.SetInteractionBlocked(locked);

            if (locked && clearPlanarVelocityOnLock && playerController != null)
            {
                Rigidbody rigidbodyComponent = playerController.GetComponent<Rigidbody>();

                if (rigidbodyComponent != null)
                {
                    Vector3 velocity = rigidbodyComponent.linearVelocity;
                    velocity.x = 0f;
                    velocity.z = 0f;
                    rigidbodyComponent.linearVelocity = velocity;
                }
            }
        }

        private void ResolveReferences()
        {
            if (playerController == null)
            {
                playerController = GetComponentInParent<FirstPersonController>();
            }

            if (cameraController == null)
            {
                cameraController = GetComponentInChildren<FirstPersonCameraController>(true);
            }

            if (playerInteractor == null)
            {
                playerInteractor = GetComponentInChildren<PlayerInteractor>(true);
            }
        }

#if UNITY_EDITOR
        public void SetReferencesForTests(FirstPersonController playerController, FirstPersonCameraController cameraController, PlayerInteractor playerInteractor)
        {
            this.playerController = playerController;
            this.cameraController = cameraController;
            this.playerInteractor = playerInteractor;
        }
#endif

        private sealed class Token : IDisposable
        {
            private PlayerControlLock owner;

            public Token(PlayerControlLock owner)
            {
                this.owner = owner;
            }

            public void Dispose()
            {
                if (owner == null)
                {
                    return;
                }

                owner.Release();
                owner = null;
            }
        }
    }
}
