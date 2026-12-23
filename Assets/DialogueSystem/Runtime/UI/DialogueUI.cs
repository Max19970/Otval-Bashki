using Otval.Events;
using TMPro;
using UnityEngine;

namespace Otval.Dialogue
{
    /// <summary>
    /// Binds the DialogueManager output to UI elements.
    /// Handles panel visibility, speaker name, text content, and continue indicator.
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DialogueManager dialogueManager;

        [Header("UI Elements")]
        [SerializeField] private CanvasGroup dialoguePanel;
        [SerializeField] private TextMeshProUGUI speakerNameText;
        [SerializeField] private TextMeshProUGUI dialogueText;
        [SerializeField] private GameObject continueIndicator;

        [Header("Text Animation")]
        [SerializeField] private TextAnimator textAnimator;

        [Header("Panel Transition")]
        [SerializeField] private float fadeSpeed = 8f;

        private float targetAlpha;
        private DialogueLine activeLine;

        private void Awake()
        {
            SetPanelVisible(false, true);
        }

        private void OnEnable()
        {
            GameLanguage.Changed += HandleLanguageChanged;

            if (dialogueManager == null)
            {
                Debug.LogError("DialogueUI: DialogueManager reference is not assigned!");
                return;
            }

            dialogueManager.OnDialogueStarted += HandleDialogueStarted;
            dialogueManager.OnLineChanged += HandleLineChanged;
            dialogueManager.OnTextUpdated += HandleTextUpdated;
            dialogueManager.OnLineFullyDisplayed += HandleLineFullyDisplayed;
            dialogueManager.OnDialogueEnded += HandleDialogueEnded;
        }

        private void OnDisable()
        {
            GameLanguage.Changed -= HandleLanguageChanged;

            if (dialogueManager == null) return;

            dialogueManager.OnDialogueStarted -= HandleDialogueStarted;
            dialogueManager.OnLineChanged -= HandleLineChanged;
            dialogueManager.OnTextUpdated -= HandleTextUpdated;
            dialogueManager.OnLineFullyDisplayed -= HandleLineFullyDisplayed;
            dialogueManager.OnDialogueEnded -= HandleDialogueEnded;
        }

        private void Update()
        {
            // Smooth fade transition
            if (dialoguePanel != null && !Mathf.Approximately(dialoguePanel.alpha, targetAlpha))
            {
                dialoguePanel.alpha = Mathf.MoveTowards(dialoguePanel.alpha, targetAlpha, fadeSpeed * Time.deltaTime);

                if (Mathf.Approximately(dialoguePanel.alpha, 0f))
                {
                    dialoguePanel.gameObject.SetActive(false);
                }
            }
        }

        // ─────────────────── Event Handlers ───────────────────

        private void HandleDialogueStarted(DialogueData dialogue)
        {
            SetPanelVisible(true, false);
        }

        private void HandleLineChanged(DialogueLine line, int index, int total)
        {
            activeLine = line;

            // Speaker name
            if (speakerNameText != null)
            {
                speakerNameText.text = line != null ? line.GetLocalizedSpeakerName(GameLanguage.Current) : string.Empty;
            }

            // Text effect
            if (textAnimator != null && line != null)
            {
                textAnimator.SetEffect(line.effect);
            }

            // Hide continue indicator while typing
            if (continueIndicator != null)
            {
                continueIndicator.SetActive(false);
            }

            // Clear text
            if (dialogueText != null)
            {
                dialogueText.text = string.Empty;
            }
        }

        private void HandleLanguageChanged(int language)
        {
            if (activeLine != null && speakerNameText != null)
            {
                speakerNameText.text = activeLine.GetLocalizedSpeakerName(language);
            }
        }

        private void HandleTextUpdated(string text)
        {
            if (dialogueText != null)
            {
                dialogueText.text = text;
            }
        }

        private void HandleLineFullyDisplayed()
        {
            if (continueIndicator != null)
            {
                continueIndicator.SetActive(true);
            }
        }

        private void HandleDialogueEnded()
        {
            activeLine = null;
            SetPanelVisible(false, false);
        }

        // ─────────────────── Helpers ───────────────────

        private void SetPanelVisible(bool visible, bool instant)
        {
            targetAlpha = visible ? 1f : 0f;

            if (dialoguePanel == null) return;

            if (instant)
            {
                dialoguePanel.alpha = targetAlpha;
                dialoguePanel.gameObject.SetActive(visible);
            }
            else if (visible)
            {
                dialoguePanel.gameObject.SetActive(true);
            }

            dialoguePanel.interactable = visible;
            dialoguePanel.blocksRaycasts = visible;
        }
    }
}
