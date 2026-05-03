using System;
using Otval.Dialogue;
using Otval.Events;
using UnityEngine;

namespace Otval.NPC
{
    [DisallowMultipleComponent]
    public sealed class ClientLevelCompletedDialoguePlayer : MonoBehaviour
    {
        [SerializeField] private DialogueManager dialogueManager;
        [SerializeField] private DialogueData dialogue;

        private IDisposable subscription;

        private void OnEnable()
        {
            EnsureSubscribed();
        }

        private void Update()
        {
            EnsureSubscribed();
        }

        private void OnDisable()
        {
            subscription?.Dispose();
            subscription = null;
        }

        private void EnsureSubscribed()
        {
            if (subscription != null || !GameEventBus.IsInitialized)
            {
                return;
            }

            subscription = GameEventBus.Subscribe<ClientLevelCompletedEvent>(HandleLevelCompleted);
        }

        private void HandleLevelCompleted(ClientLevelCompletedEvent gameEvent)
        {
            if (dialogueManager == null)
            {
                dialogueManager = FindAnyObjectByType<DialogueManager>();
            }

            if (dialogueManager == null)
            {
                Debug.LogError("ClientLevelCompletedDialoguePlayer: No DialogueManager found.", this);
                return;
            }

            if (dialogue == null)
            {
                Debug.LogWarning("ClientLevelCompletedDialoguePlayer: No dialogue assigned.", this);
                return;
            }

            dialogueManager.StartDialogue(dialogue);
        }

#if UNITY_EDITOR
        public void SetForTests(DialogueManager dialogueManager, DialogueData dialogue)
        {
            this.dialogueManager = dialogueManager;
            this.dialogue = dialogue;
        }

        public void SubscribeForTests()
        {
            EnsureSubscribed();
        }
#endif
    }
}
