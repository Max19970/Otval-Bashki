using UnityEngine;

namespace Otval.Dialogue
{
    /// <summary>
    /// Defines visual identity of a dialogue speaker (portrait, name color, etc.).
    /// Link this to DialogueLines via speaker name matching.
    /// </summary>
    [CreateAssetMenu(menuName = "Otval/Dialogue/Actor Profile", fileName = "NewActor")]
    public class ActorProfile : ScriptableObject
    {
        [Tooltip("The speaker name this profile maps to (must match DialogueLine.speakerName).")]
        [SerializeField] private string actorName;

        [Tooltip("Portrait sprite displayed during dialogue.")]
        [SerializeField] private Sprite portrait;

        [Tooltip("Color used for the speaker's name label.")]
        [SerializeField] private Color nameColor = Color.white;

        public string ActorName => actorName;
        public Sprite Portrait => portrait;
        public Color NameColor => nameColor;

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(actorName))
            {
                actorName = name;
            }
        }
#endif
    }
}
