using Otval.Interaction;
using UnityEngine;

namespace Otval.Dialogue
{
    /// <summary>
    /// InteractionAction that starts a dialogue when the player interacts with an Interactable.
    /// Add this as a sibling/child of an Interactable component.
    /// </summary>
    public class StartDialogueAction : InteractionAction
    {
        [SerializeField] private DialogueManager dialogueManager;
        [SerializeField] private DialogueData dialogue;

        [Tooltip("If true, the dialogue can only be triggered once via interaction.")]
        [SerializeField] private bool oneShot;

        private bool hasPlayed;

        public override bool CanExecute(in InteractionRequest request)
        {
            return base.CanExecute(request) && !(oneShot && hasPlayed);
        }

        public override void Execute(in InteractionRequest request)
        {
            if (dialogueManager == null)
            {
                dialogueManager = FindFirstObjectByType<DialogueManager>();
            }

            if (dialogueManager == null)
            {
                Debug.LogError("StartDialogueAction: No DialogueManager found!");
                return;
            }

            if (dialogue == null)
            {
                Debug.LogWarning("StartDialogueAction: No DialogueData assigned!");
                return;
            }

            dialogueManager.StartDialogue(dialogue);
            hasPlayed = true;
        }
    }
}
