using System;
using UnityEngine;
using Otval.Cutscenes;
using Otval.Events;
using Otval.Player;

namespace Otval.Dialogue.Integration
{
    /// <summary>
    /// Блокирует управление игроком и камерой во время диалога.
    /// Подписывается на глобальные события DialogueStartedEvent и DialogueEndedEvent.
    /// Использует ref-counted PlayerControlLock, если он есть в сцене, чтобы не конфликтовать с паузой и катсценами.
    /// </summary>
    public class PlayerDialogueBlocker : MonoBehaviour
    {
        [Header("Player References")]
        [Tooltip("Если не задано, попытается найти на этом же объекте или на сцене.")]
        [SerializeField] private FirstPersonController playerController;

        [Tooltip("Если не задано, попытается найти на этом же объекте или на сцене.")]
        [SerializeField] private FirstPersonCameraController cameraController;

        [Tooltip("Опциональная ссылка на PlayerControlLock (ищется автоматически на этом объекте или в сцене).")]
        [SerializeField] private PlayerControlLock playerControlLock;

        private IDisposable startSub;
        private IDisposable endSub;
        private IDisposable controlLockToken;
        private bool fallbackBlocked;

        private void Awake()
        {
            if (playerControlLock == null)
            {
                playerControlLock = GetComponent<PlayerControlLock>();
                if (playerControlLock == null)
                {
                    playerControlLock = UnityEngine.Object.FindAnyObjectByType<PlayerControlLock>();
                }
            }

            if (playerController == null)
            {
                playerController = GetComponent<FirstPersonController>();
                if (playerController == null)
                {
                    playerController = UnityEngine.Object.FindAnyObjectByType<FirstPersonController>();
                }
            }

            if (cameraController == null)
            {
                cameraController = GetComponentInChildren<FirstPersonCameraController>();
                if (cameraController == null)
                {
                    cameraController = UnityEngine.Object.FindAnyObjectByType<FirstPersonCameraController>();
                }
            }
        }

        private void OnEnable()
        {
            if (GameEventBus.IsInitialized)
            {
                startSub = GameEventBus.Subscribe<DialogueStartedEvent>(OnDialogueStarted);
                endSub = GameEventBus.Subscribe<DialogueEndedEvent>(OnDialogueEnded);
            }
        }

        private void OnDisable()
        {
            startSub?.Dispose();
            endSub?.Dispose();

            startSub = null;
            endSub = null;

            UnblockPlayer();
        }

        private void OnDialogueStarted(DialogueStartedEvent evt)
        {
            BlockPlayer();
        }

        private void OnDialogueEnded(DialogueEndedEvent evt)
        {
            UnblockPlayer();
        }

        private void BlockPlayer()
        {
            if (playerControlLock != null)
            {
                if (controlLockToken == null)
                {
                    controlLockToken = playerControlLock.Acquire();
                }

                return;
            }

            fallbackBlocked = true;

            if (playerController != null)
            {
                playerController.SetInputBlocked(true);
            }

            if (cameraController != null)
            {
                cameraController.SetLookBlocked(true);
            }
        }

        private void UnblockPlayer()
        {
            if (controlLockToken != null)
            {
                controlLockToken.Dispose();
                controlLockToken = null;
            }

            if (!fallbackBlocked)
            {
                return;
            }

            fallbackBlocked = false;

            if (playerController != null)
            {
                playerController.SetInputBlocked(false);
            }

            if (cameraController != null)
            {
                cameraController.SetLookBlocked(false);
            }
        }
    }
}
