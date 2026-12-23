using System;
using UnityEngine;
using UnityEngine.Events;

namespace Otval.Dialogue
{
    /// <summary>
    /// A single line of dialogue within a conversation.
    /// Stores speaker info, text content, and presentation settings.
    /// </summary>
    [Serializable]
    public class DialogueLine
    {
        [Tooltip("Name displayed as the speaker of this line.")]
        public string speakerName;

        [Tooltip("Optional English speaker name (falls back to speakerName when empty).")]
        public string englishSpeakerName;

        [Tooltip("The dialogue text content.")]
        [TextArea(2, 5)]
        public string text;

        [Tooltip("Optional English dialogue text (falls back to text when empty).")]
        [TextArea(2, 5)]
        public string englishText;

        [Tooltip("Characters per second for the typewriter effect. 0 = instant.")]
        [Min(0f)]
        public float typeSpeed = 40f;

        [Tooltip("Text animation effect applied to this line.")]
        public TextEffect effect = TextEffect.None;

        [Tooltip("Optional event fired when this line finishes displaying.")]
        public UnityEvent onLineFinished;

        public string GetLocalizedSpeakerName(int language)
        {
            if (language == 1 && !string.IsNullOrEmpty(englishSpeakerName))
            {
                return englishSpeakerName;
            }

            return speakerName;
        }

        public string GetLocalizedText(int language)
        {
            if (language == 1 && !string.IsNullOrEmpty(englishText))
            {
                return englishText;
            }

            return text;
        }
    }
}
