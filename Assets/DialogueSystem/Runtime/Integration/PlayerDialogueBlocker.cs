using UnityEngine;
using Otval.Events;
using Otval.Player;

namespace Otval.Dialogue.Integration
{
    /// <summary>
    /// Блокирует управление игроком и камерой во время диалога.
    /// Подписывается на глобальные события DialogueStartedEvent и DialogueEndedEvent.
    /// Можно повесить на самого игрока или на любой менеджер на сцене.
    /// </summary>
    public class PlayerDialogueBlocker : MonoBehaviour
    {
        [Header("Player References")]
        [Tooltip("Если не задано, попытается найти на этом же объекте или на сцене.")]
        [SerializeField] private FirstPersonController playerController;
        
        [Tooltip("Если не задано, попытается найти на этом же объекте или на сцене.")]
        [SerializeField] private FirstPersonCameraController cameraController;

        private System.IDisposable startSub;
        private System.IDisposable endSub;

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = GetComponent<FirstPersonController>();
                if (playerController == null)
                {
                    playerController = Object.FindAnyObjectByType<FirstPersonController>();
                }
            }

            if (cameraController == null)
            {
                cameraController = GetComponentInChildren<FirstPersonCameraController>();
                if (cameraController == null)
                {
                    cameraController = Object.FindAnyObjectByType<FirstPersonCameraController>();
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
            
            // На всякий случай разблокируем при отключении скрипта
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
