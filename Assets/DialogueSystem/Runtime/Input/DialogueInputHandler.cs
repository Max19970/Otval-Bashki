using UnityEngine;
using UnityEngine.InputSystem;

namespace Otval.Dialogue
{
    /// <summary>
    /// Reads input and calls DialogueManager.Continue().
    /// Uses Unity InputSystem — configure the action in the inspector or assign a default key.
    /// </summary>
    public class DialogueInputHandler : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DialogueManager dialogueManager;

        [Header("Input")]
        [Tooltip("InputActionAsset containing the dialogue input action.")]
        [SerializeField] private InputActionAsset inputActions;

        [Tooltip("Action map containing the dialogue actions.")]
        [SerializeField] private string actionMapName = "UI";

        [Tooltip("Action name for advancing dialogue (continue / skip).")]
        [SerializeField] private string continueActionName = "Submit";

        [Tooltip("Action name for going back one line (optional).")]
        [SerializeField] private string backActionName = "";

        [Header("Mouse")]
        [Tooltip("If true, left mouse button click also advances/skips dialogue.")]
        [SerializeField] private bool useMouseClick = true;

        private InputActionMap actionMap;
        private InputAction continueAction;
        private InputAction backAction;

        private void Awake()
        {
            ResolveActions();
        }

        private void OnEnable()
        {
            if (actionMap != null && !actionMap.enabled)
            {
                actionMap.Enable();
            }
        }

        private void OnDisable()
        {
            // Don't disable the action map here — other systems might use it.
        }

        private void Update()
        {
            if (dialogueManager == null || !dialogueManager.IsDialogueActive) return;
            if (Time.timeScale <= 0f) return;

            bool shouldContinue = false;

            if (continueAction != null && continueAction.WasPressedThisFrame())
            {
                shouldContinue = true;
            }

            if (useMouseClick && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                shouldContinue = true;
            }

            if (shouldContinue)
            {
                dialogueManager.Continue();
            }

            if (backAction != null && backAction.WasPressedThisFrame())
            {
                dialogueManager.ShowPreviousLine();
            }
        }

        private void ResolveActions()
        {
            if (inputActions == null) return;

            actionMap = inputActions.FindActionMap(actionMapName, false);
            if (actionMap == null)
            {
                Debug.LogWarning($"DialogueInputHandler: Action map '{actionMapName}' not found.");
                return;
            }

            continueAction = actionMap.FindAction(continueActionName, false);
            if (continueAction == null)
            {
                Debug.LogWarning($"DialogueInputHandler: Action '{continueActionName}' not found in map '{actionMapName}'.");
            }

            if (!string.IsNullOrEmpty(backActionName))
            {
                backAction = actionMap.FindAction(backActionName, false);
            }
        }
    }
}
