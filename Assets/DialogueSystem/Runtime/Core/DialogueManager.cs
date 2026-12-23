using System;
using System.Collections;
using Otval.Events;
using UnityEngine;

namespace Otval.Dialogue
{
    /// <summary>
    /// Central manager for playing dialogue conversations.
    /// Handles typewriter effect, input for advancing lines, and publishing events.
    /// 
    /// This is NOT a singleton — attach it to a UI root or manager object.
    /// External systems listen via GameEventBus (DialogueStartedEvent, DialogueLineChangedEvent, DialogueEndedEvent).
    /// </summary>
    public class DialogueManager : MonoBehaviour
    {
        [Header("Settings")]
        [Tooltip("Default typing speed (chars/sec) if the line's typeSpeed is 0.")]
        [SerializeField, Min(1f)] private float defaultTypeSpeed = 40f;

        [Tooltip("Delay before the first character appears.")]
        [SerializeField, Min(0f)] private float lineStartDelay = 0.1f;

        /// <summary>Fired locally when a dialogue starts. Subscribe from UI scripts on the same object.</summary>
        public event Action<DialogueData> OnDialogueStarted;

        /// <summary>Fired locally when a new line is shown.</summary>
        public event Action<DialogueLine, int, int> OnLineChanged; // line, index, totalLines

        /// <summary>Fired locally when the typewriter finishes a line (full text visible).</summary>
        public event Action OnLineFullyDisplayed;

        /// <summary>Fired locally when the dialogue ends.</summary>
        public event Action OnDialogueEnded;

        /// <summary>Provides the currently-visible text each frame (for UI binding).</summary>
        public event Action<string> OnTextUpdated;

        public bool IsDialogueActive { get; private set; }
        public bool IsTyping { get; private set; }
        public DialogueData CurrentDialogue { get; private set; }
        public int CurrentLineIndex { get; private set; }
        public bool HasTypeSpeedOverride => CurrentTypeSpeedOverride > 0f;
        public float CurrentTypeSpeedOverride { get; private set; } = -1f;

        private DialogueLine currentLine;
        private Coroutine typewriterCoroutine;
        private string fullText;
        private string displayedText;
        private bool lineFinished;

        private void OnEnable()
        {
            GameLanguage.Changed += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            GameLanguage.Changed -= HandleLanguageChanged;
        }

        // ─────────────────── Public API ───────────────────

        /// <summary>
        /// Starts playing a dialogue. If another dialogue is active, it is ended first.
        /// </summary>
        public void StartDialogue(DialogueData dialogue)
        {
            StartDialogueInternal(dialogue, -1f);
        }

        /// <summary>
        /// Starts playing a dialogue with typewriter speed derived from a Timeline clip duration.
        /// </summary>
        public void StartDialogue(DialogueData dialogue, float typewriterDuration)
        {
            float typeSpeed = CalculateTypeSpeedForDuration(dialogue, typewriterDuration, defaultTypeSpeed);
            StartDialogueInternal(dialogue, typeSpeed);
        }

        public static float CalculateTypeSpeedForDuration(DialogueData dialogue, float typewriterDuration, float fallbackTypeSpeed)
        {
            float safeFallback = Mathf.Max(1f, fallbackTypeSpeed);
            if (dialogue == null || typewriterDuration <= 0f)
            {
                return safeFallback;
            }

            int characterCount = 0;
            int language = GameLanguage.Current;
            for (int i = 0; i < dialogue.LineCount; i++)
            {
                characterCount += dialogue.GetLine(i)?.GetLocalizedText(language)?.Length ?? 0;
            }

            if (characterCount <= 0)
            {
                return safeFallback;
            }

            return Mathf.Max(1f, characterCount / typewriterDuration);
        }

        private void StartDialogueInternal(DialogueData dialogue, float typeSpeedOverride)
        {
            if (dialogue == null || dialogue.LineCount == 0)
            {
                Debug.LogWarning("DialogueManager: Attempted to start null or empty dialogue.");
                return;
            }

            if (IsDialogueActive)
            {
                EndDialogue();
            }

            CurrentDialogue = dialogue;
            CurrentLineIndex = -1;
            CurrentTypeSpeedOverride = typeSpeedOverride;
            IsDialogueActive = true;

            OnDialogueStarted?.Invoke(dialogue);

            if (GameEventBus.IsInitialized)
            {
                GameEventBus.Publish(new DialogueStartedEvent(dialogue));
            }

            ShowNextLine();
        }

        /// <summary>
        /// Called by input: if typing → skip to full text; if line finished → advance.
        /// </summary>
        public void Continue()
        {
            if (!IsDialogueActive) return;

            if (IsTyping)
            {
                SkipTypewriter();
            }
            else if (lineFinished)
            {
                ShowNextLine();
            }
        }

        /// <summary>
        /// Shows the previous line (instantly, no typewriter). Useful for "go back" UI button.
        /// </summary>
        public void ShowPreviousLine()
        {
            if (!IsDialogueActive || CurrentLineIndex <= 0) return;

            CurrentLineIndex -= 2; // Will be incremented by ShowNextLine
            ShowNextLine();
        }

        /// <summary>
        /// Forcefully ends the current dialogue.
        /// </summary>
        public void EndDialogue()
        {
            if (!IsDialogueActive) return;

            StopTypewriter();

            var dialogue = CurrentDialogue;
            ResetState();

            OnDialogueEnded?.Invoke();

            if (GameEventBus.IsInitialized)
            {
                GameEventBus.Publish(new DialogueEndedEvent(dialogue));
            }
        }

        // ─────────────────── Internal Logic ───────────────────

        private void ShowNextLine()
        {
            StopTypewriter();

            CurrentLineIndex++;

            if (CurrentLineIndex >= CurrentDialogue.LineCount)
            {
                EndDialogue();
                return;
            }

            currentLine = CurrentDialogue.GetLine(CurrentLineIndex);
            fullText = currentLine?.GetLocalizedText(GameLanguage.Current) ?? string.Empty;
            displayedText = string.Empty;
            lineFinished = false;
            IsTyping = true;

            OnLineChanged?.Invoke(currentLine, CurrentLineIndex, CurrentDialogue.LineCount);

            if (GameEventBus.IsInitialized)
            {
                GameEventBus.Publish(new DialogueLineChangedEvent(CurrentDialogue, CurrentLineIndex, currentLine));
            }

            typewriterCoroutine = StartCoroutine(TypewriterRoutine(0, true));
        }

        private void HandleLanguageChanged(int language)
        {
            if (!IsDialogueActive || currentLine == null)
            {
                return;
            }

            string localized = currentLine.GetLocalizedText(language) ?? string.Empty;
            if (localized == fullText)
            {
                return;
            }

            fullText = localized;

            if (lineFinished || !IsTyping)
            {
                displayedText = fullText;
                OnTextUpdated?.Invoke(displayedText);
                return;
            }

            int shown = Mathf.Clamp(displayedText != null ? displayedText.Length : 0, 0, fullText.Length);
            StopTypewriter();
            IsTyping = true;
            displayedText = fullText.Substring(0, shown);
            OnTextUpdated?.Invoke(displayedText);

            if (shown >= fullText.Length)
            {
                FinishLine();
                return;
            }

            typewriterCoroutine = StartCoroutine(TypewriterRoutine(shown, false));
        }

        private IEnumerator TypewriterRoutine(int startIndex, bool includeStartDelay)
        {
            if (includeStartDelay && lineStartDelay > 0f)
            {
                OnTextUpdated?.Invoke(string.Empty);
                yield return new WaitForSeconds(lineStartDelay);
            }

            float speed = ResolveTypeSpeed();
            float delay = 1f / speed;

            for (int i = startIndex; i < fullText.Length; i++)
            {
                displayedText = fullText.Substring(0, i + 1);
                OnTextUpdated?.Invoke(displayedText);
                yield return new WaitForSeconds(delay);
            }

            FinishLine();
        }

        private void SkipTypewriter()
        {
            StopTypewriter();
            displayedText = fullText;
            OnTextUpdated?.Invoke(displayedText);
            FinishLine();
        }

        private void FinishLine()
        {
            IsTyping = false;
            lineFinished = true;
            typewriterCoroutine = null;

            OnLineFullyDisplayed?.Invoke();
            currentLine?.onLineFinished?.Invoke();
        }

        private float ResolveTypeSpeed()
        {
            if (HasTypeSpeedOverride)
            {
                return CurrentTypeSpeedOverride;
            }

            return currentLine != null && currentLine.typeSpeed > 0f
                ? currentLine.typeSpeed
                : defaultTypeSpeed;
        }

        private void StopTypewriter()
        {
            if (typewriterCoroutine != null)
            {
                StopCoroutine(typewriterCoroutine);
                typewriterCoroutine = null;
            }

            IsTyping = false;
        }

        private void ResetState()
        {
            IsDialogueActive = false;
            IsTyping = false;
            lineFinished = false;
            CurrentDialogue = null;
            CurrentLineIndex = -1;
            CurrentTypeSpeedOverride = -1f;
            currentLine = null;
            fullText = string.Empty;
            displayedText = string.Empty;
        }
    }
}
