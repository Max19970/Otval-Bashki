using NUnit.Framework;
using Otval.Dialogue;
using Otval.Events;
using Otval.Interaction;
using UnityEngine;

namespace Otval.NPC.Tests
{
    public sealed class DrinkRecipeDialogueDirectorTests
    {
        [Test]
        public void LavenderCoffeeAndLavenderRafStatesStartConfiguredDialoguesOnce()
        {
            var managerObject = new GameObject("Dialogue Manager");
            var directorObject = new GameObject("Drink Recipe Dialogue Director");
            DialogueData lavenderCoffeeDialogue = null;
            DialogueData lavenderRafDialogue = null;

            try
            {
                GameEventBus.Initialize(new R3EventBus());
                var manager = managerObject.AddComponent<DialogueManager>();
                lavenderCoffeeDialogue = DialogueData.CreateTransient("lavender-coffee", CreateLine("ВЫ", "Лаванда."));
                lavenderRafDialogue = DialogueData.CreateTransient("lavender-raf", CreateLine("ВЫ", "Хит."));
                var director = directorObject.AddComponent<DrinkRecipeDialogueDirector>();
                director.SetForTests(manager, lavenderCoffeeDialogue, lavenderRafDialogue);
                director.SubscribeForTests();

                GameEventBus.Publish(new DrinkStateChangedEvent(null, DrinkIngredient.Syrup3, DrinkState.Empty, CreateDrinkState(hasMilk: false)));
                Assert.That(manager.CurrentDialogue, Is.SameAs(lavenderCoffeeDialogue));

                GameEventBus.Publish(new DrinkStateChangedEvent(null, DrinkIngredient.Milk, DrinkState.Empty, CreateDrinkState(hasMilk: true)));
                Assert.That(manager.CurrentDialogue, Is.SameAs(lavenderRafDialogue));

                manager.EndDialogue();
                GameEventBus.Publish(new DrinkStateChangedEvent(null, DrinkIngredient.Milk, DrinkState.Empty, CreateDrinkState(hasMilk: true)));
                Assert.That(manager.IsDialogueActive, Is.False);
            }
            finally
            {
                GameEventBus.Reset();
                Object.DestroyImmediate(lavenderCoffeeDialogue);
                Object.DestroyImmediate(lavenderRafDialogue);
                Object.DestroyImmediate(directorObject);
                Object.DestroyImmediate(managerObject);
            }
        }

        private static DrinkState CreateDrinkState(bool hasMilk)
        {
            var state = DrinkState.Empty;
            state.TryApply(DrinkIngredient.Cup);
            state.TryApply(DrinkIngredient.Coffee);
            state.TryApply(DrinkIngredient.Syrup3);

            if (hasMilk)
            {
                state.TryApply(DrinkIngredient.Milk);
            }

            return state;
        }

        private static DialogueLine CreateLine(string speaker, string text)
        {
            return new DialogueLine
            {
                speakerName = speaker,
                text = text,
                typeSpeed = 20f,
                effect = TextEffect.None
            };
        }
    }
}
