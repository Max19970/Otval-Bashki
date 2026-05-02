using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Otval.Dialogue
{
    /// <summary>
    /// Binds the DialogueManager output to UI elements.
    /// Handles panel visibility, speaker name, text content, portrait, and continue indicator.
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DialogueManager dialogueManager;

        [Header("UI Elements")]
        [SerializeField] private CanvasGroup dialoguePanel;
        [SerializeField] private TextMeshProUGUI speakerNameText;
        [SerializeField] private TextMeshProUGUI dialogueText;
        [SerializeField] private Image portraitImage;
        [SerializeField] private GameObject continueIndicator;

        [Header("Text Animation")]
        [SerializeField] private TextAnimator textAnimator;

        [Header("Actor Profiles")]
        [Tooltip("Actor profiles for portrait & color lookup by speaker name.")]
        [SerializeField] private List<ActorProfile> actorProfiles = new List<ActorProfile>();

        [Header("Panel Transition")]
        [SerializeField] private float fadeSpeed = 8f;

        private Dictionary<string, ActorProfile> profileLookup;
        private float targetAlpha;
        private bool panelVisible;

        private void Awake()
        {
            BuildProfileLookup();
            SetPanelVisible(false, true);
        }

        private void OnEnable()
        {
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
            // Speaker name
            if (speakerNameText != null)
            {
                speakerNameText.text = line.speakerName;
            }

            // Portrait & name color from actor profile
            ActorProfile profile = FindProfile(line.speakerName);

            if (portraitImage != null)
            {
                if (profile != null && profile.Portrait != null)
                {
                    portraitImage.sprite = profile.Portrait;
                    portraitImage.gameObject.SetActive(true);
                }
                else
                {
                    portraitImage.gameObject.SetActive(false);
                }
            }

            if (speakerNameText != null && profile != null)
            {
                speakerNameText.color = profile.NameColor;
            }

            // Text effect
            if (textAnimator != null)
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
            SetPanelVisible(false, false);
        }

        // ─────────────────── Helpers ───────────────────

        private void SetPanelVisible(bool visible, bool instant)
        {
            panelVisible = visible;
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

        private void BuildProfileLookup()
        {
            profileLookup = new Dictionary<string, ActorProfile>();

            foreach (var profile in actorProfiles)
            {
                if (profile != null && !string.IsNullOrEmpty(profile.ActorName))
                {
                    profileLookup[profile.ActorName] = profile;
                }
            }
        }

        private ActorProfile FindProfile(string speakerName)
        {
            if (string.IsNullOrEmpty(speakerName) || profileLookup == null) return null;
            profileLookup.TryGetValue(speakerName, out ActorProfile profile);
            return profile;
        }
    }
}
