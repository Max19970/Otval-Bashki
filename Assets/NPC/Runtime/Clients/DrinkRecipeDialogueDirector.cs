using System;
using Otval.Dialogue;
using Otval.Events;
using Otval.Interaction;
using UnityEngine;

namespace Otval.NPC
{
    [DisallowMultipleComponent]
    public sealed class DrinkRecipeDialogueDirector : MonoBehaviour
    {
        [SerializeField] private DialogueManager dialogueManager;
        [SerializeField] private DialogueData lavenderCoffeeDialogue;
        [SerializeField] private DialogueData lavenderRafDialogue;

        private IDisposable subscription;
        private bool playedLavenderCoffeeDialogue;
        private bool playedLavenderRafDialogue;

        private void OnEnable()
        {
            EnsureSubscribed();
        }

        private void Update()
        {
            EnsureSubscribed();
        }

        private void OnDisable()
        {
            subscription?.Dispose();
            subscription = null;
        }

        private void EnsureSubscribed()
        {
            if (subscription != null || !GameEventBus.IsInitialized)
            {
                return;
            }

            subscription = GameEventBus.Subscribe<DrinkStateChangedEvent>(HandleDrinkStateChanged);
        }

        private void HandleDrinkStateChanged(DrinkStateChangedEvent gameEvent)
        {
            DrinkState state = gameEvent.CurrentState;
            bool isLavenderCoffee = state.HasCup
                && state.HasCoffee
                && state.Syrup == DrinkSyrupKind.Syrup3
                && !state.HasMilk;

            if (isLavenderCoffee && !playedLavenderCoffeeDialogue)
            {
                playedLavenderCoffeeDialogue = true;
                StartConfiguredDialogue(lavenderCoffeeDialogue);
                return;
            }

            bool isLavenderRaf = state.HasCup
                && state.HasCoffee
                && state.Syrup == DrinkSyrupKind.Syrup3
                && state.HasMilk;

            if (isLavenderRaf && !playedLavenderRafDialogue)
            {
                playedLavenderRafDialogue = true;
                StartConfiguredDialogue(lavenderRafDialogue);
            }
        }

        private void StartConfiguredDialogue(DialogueData dialogue)
        {
            if (dialogue == null || !ResolveDialogueManager())
            {
                return;
            }

            dialogueManager.StartDialogue(dialogue);
        }

        private bool ResolveDialogueManager()
        {
            if (dialogueManager == null)
            {
                dialogueManager = FindAnyObjectByType<DialogueManager>();
            }

            if (dialogueManager != null)
            {
                return true;
            }

            Debug.LogError("DrinkRecipeDialogueDirector: No DialogueManager found.", this);
            return false;
        }

#if UNITY_EDITOR
        public void SetForTests(
            DialogueManager dialogueManager,
            DialogueData lavenderCoffeeDialogue,
            DialogueData lavenderRafDialogue)
        {
            this.dialogueManager = dialogueManager;
            this.lavenderCoffeeDialogue = lavenderCoffeeDialogue;
            this.lavenderRafDialogue = lavenderRafDialogue;
        }

        public void SubscribeForTests()
        {
            EnsureSubscribed();
        }
#endif
    }
}
