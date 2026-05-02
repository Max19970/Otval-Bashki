using NUnit.Framework;
using Otval.Interaction;
using UnityEngine;

namespace Otval.Interaction.Tests
{
    public sealed class InteractableTests
    {
        [Test]
        public void InteractableUsesDefinitionPrompt()
        {
            var definition = ScriptableObject.CreateInstance<InteractableDefinition>();
            var targetObject = new GameObject("Target");
            var actor = new GameObject("Actor");

            try
            {
                definition.SetForTests("coffee", "Coffee", "Drink", InteractionMode.Press, 0f, 2f, 0, true);
                var interactable = targetObject.AddComponent<Interactable>();
                interactable.SetDefinitionForTests(definition);

                InteractionPrompt prompt = interactable.GetPrompt(CreateRequest(actor, interactable));

                Assert.That(prompt.DisplayName, Is.EqualTo("Coffee"));
                Assert.That(prompt.ActionText, Is.EqualTo("Drink"));
                Assert.That(prompt.Mode, Is.EqualTo(InteractionMode.Press));
            }
            finally
            {
                Object.DestroyImmediate(actor);
                Object.DestroyImmediate(targetObject);
                Object.DestroyImmediate(definition);
            }
        }

        [Test]
        public void NonRepeatableInteractableStopsAfterFirstPerform()
        {
            var definition = ScriptableObject.CreateInstance<InteractableDefinition>();
            var targetObject = new GameObject("Target");
            var actor = new GameObject("Actor");

            try
            {
                definition.SetForTests("pickup", "Money", "Pick up", InteractionMode.Press, 0f, 2f, 0, false);
                var interactable = targetObject.AddComponent<Interactable>();
                interactable.SetDefinitionForTests(definition);
                var action = targetObject.AddComponent<CountingAction>();
                InteractionRequest request = CreateRequest(actor, interactable);

                interactable.PerformInteraction(request);
                interactable.PerformInteraction(request);

                Assert.That(action.ExecuteCount, Is.EqualTo(1));
                Assert.That(interactable.CanInteract(request), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(actor);
                Object.DestroyImmediate(targetObject);
                Object.DestroyImmediate(definition);
            }
        }

        [Test]
        public void InteractableExecutesOnlyActionsThatCanExecute()
        {
            var definition = ScriptableObject.CreateInstance<InteractableDefinition>();
            var targetObject = new GameObject("Target");
            var actor = new GameObject("Actor");

            try
            {
                definition.SetForTests("button", "Button", "Press", InteractionMode.Press, 0f, 2f, 0, true);
                var interactable = targetObject.AddComponent<Interactable>();
                interactable.SetDefinitionForTests(definition);
                var allowed = targetObject.AddComponent<CountingAction>();
                var blocked = targetObject.AddComponent<CountingAction>();
                blocked.AllowExecute = false;

                interactable.PerformInteraction(CreateRequest(actor, interactable));

                Assert.That(allowed.ExecuteCount, Is.EqualTo(1));
                Assert.That(blocked.ExecuteCount, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(actor);
                Object.DestroyImmediate(targetObject);
                Object.DestroyImmediate(definition);
            }
        }

        [Test]
        public void InteractableRejectsRequestsBeyondDefinitionDistance()
        {
            var definition = ScriptableObject.CreateInstance<InteractableDefinition>();
            var targetObject = new GameObject("Target");
            var actor = new GameObject("Actor");

            try
            {
                definition.SetForTests("door", "Door", "Open", InteractionMode.Press, 0f, 2f, 0, true);
                var interactable = targetObject.AddComponent<Interactable>();
                interactable.SetDefinitionForTests(definition);
                var request = new InteractionRequest(actor, actor.transform, interactable, InteractionInputPhase.None, 1f, 3f, Vector3.forward * 3f);

                Assert.That(interactable.CanInteract(request), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(actor);
                Object.DestroyImmediate(targetObject);
                Object.DestroyImmediate(definition);
            }
        }

        private static InteractionRequest CreateRequest(GameObject actor, IInteractionTarget target)
        {
            return new InteractionRequest(actor, actor.transform, target, InteractionInputPhase.Performed, 1f);
        }

        private sealed class CountingAction : InteractionAction
        {
            public int ExecuteCount { get; private set; }
            public bool AllowExecute { get; set; } = true;

            public override bool CanExecute(in InteractionRequest request) => AllowExecute;

            public override void Execute(in InteractionRequest request)
            {
                ExecuteCount++;
            }
        }
    }
}
