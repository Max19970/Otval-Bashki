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

        [Tooltip("The dialogue text content.")]
        [TextArea(2, 5)]
        public string text;

        [Tooltip("Characters per second for the typewriter effect. 0 = instant.")]
        [Min(0f)]
        public float typeSpeed = 40f;

        [Tooltip("Text animation effect applied to this line.")]
        public TextEffect effect = TextEffect.None;

        [Tooltip("Optional event fired when this line finishes displaying.")]
        public UnityEvent onLineFinished;
    }
}
