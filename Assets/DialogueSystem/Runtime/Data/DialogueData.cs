using UnityEngine;

namespace Otval.Dialogue
{
    /// <summary>
    /// ScriptableObject that holds a complete dialogue conversation.
    /// Create via Assets → Create → Otval/Dialogue/Dialogue Data.
    /// </summary>
    [CreateAssetMenu(menuName = "Otval/Dialogue/Dialogue Data", fileName = "NewDialogue")]
    public class DialogueData : ScriptableObject
    {
        [Tooltip("Unique identifier for this dialogue (used for tracking, conditions, etc.).")]
        [SerializeField] private string dialogueId;

        [Tooltip("All lines in this dialogue, played in order.")]
        [SerializeField] private DialogueLine[] lines;

        public string DialogueId => dialogueId;
        public DialogueLine[] Lines => lines;
        public int LineCount => lines != null ? lines.Length : 0;

        /// <summary>
        /// Returns the line at the given index, or null if out of range.
        /// </summary>
        public DialogueLine GetLine(int index)
        {
            if (lines == null || index < 0 || index >= lines.Length)
            {
                return null;
            }

            return lines[index];
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(dialogueId))
            {
                dialogueId = name;
            }
        }
#endif
    }
}
