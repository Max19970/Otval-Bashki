using UnityEngine;

namespace Otval.Dialogue
{
    /// <summary>
    /// Simple component that triggers a dialogue when something happens
    /// (e.g., interaction, trigger enter, manual call).
    /// Wire it up via UnityEvents or call Play() from code.
    /// </summary>
    public class DialogueTrigger : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DialogueManager dialogueManager;
        [SerializeField] private DialogueData dialogue;

        [Header("Options")]
        [Tooltip("If true, the dialogue can only be triggered once.")]
        [SerializeField] private bool oneShot = false;

        [Tooltip("If true, automatically plays the dialogue when the object starts.")]
        [SerializeField] private bool playOnStart = false;

        private bool hasPlayed;

        private void Start()
        {
            if (playOnStart)
            {
                Play();
            }
        }

        /// <summary>
        /// Plays the assigned dialogue. Safe to call from UnityEvents, InteractionActions, etc.
        /// </summary>
        public void Play()
        {
            if (oneShot && hasPlayed) return;

            if (dialogueManager == null)
            {
                dialogueManager = FindFirstObjectByType<DialogueManager>();

                if (dialogueManager == null)
                {
                    Debug.LogError("DialogueTrigger: No DialogueManager found in scene!");
                    return;
                }
            }

            if (dialogue == null)
            {
                Debug.LogWarning("DialogueTrigger: No DialogueData assigned!");
                return;
            }

            dialogueManager.StartDialogue(dialogue);
            hasPlayed = true;
        }

        /// <summary>
        /// Resets the one-shot flag so the dialogue can play again.
        /// </summary>
        public void ResetOneShot()
        {
            hasPlayed = false;
        }
    }
}
