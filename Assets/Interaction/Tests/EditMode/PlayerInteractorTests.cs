using System.Reflection;
using NUnit.Framework;
using Otval.Interaction;
using UnityEngine;

namespace Otval.Interaction.Tests
{
    public sealed class PlayerInteractorTests
    {
        [TearDown]
        public void TearDown()
        {
            InteractionOutlineController.ClearImmediate();
        }

        [Test]
        public void SetCurrentTargetReassertsOutlineWhenTargetDidNotChange()
        {
            var actor = new GameObject("Actor");
            var targetObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var definition = ScriptableObject.CreateInstance<InteractableDefinition>();

            try
            {
                definition.SetForTests("cube", "Cube", "Use", InteractionMode.Press, 0f, 2f, 0, true);
                var interactor = actor.AddComponent<PlayerInteractor>();
                var interactable = targetObject.AddComponent<Interactable>();
                interactable.SetDefinitionForTests(definition);

                SetCurrentTarget(interactor, interactable);
                InteractionOutlineController.Step(1f, 0f);
                Assert.That(InteractionOutlineController.GetSnapshot().IsVisible, Is.True);

                InteractionOutlineController.ClearImmediate();
                SetCurrentTarget(interactor, interactable);
                InteractionOutlineController.Step(1f, 0f);

                Assert.That(InteractionOutlineController.GetSnapshot().IsVisible, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(definition);
                Object.DestroyImmediate(targetObject);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void SetInteractionBlockedClearsPromptAndTarget()
        {
            var interactorObject = new GameObject("Interactor");

            try
            {
                var interactor = interactorObject.AddComponent<PlayerInteractor>();

                interactor.SetInteractionBlocked(true);

                Assert.That(interactor.IsInteractionBlocked, Is.True);
                Assert.That(interactor.CurrentTarget, Is.Null);
                Assert.That(interactor.CurrentPrompt.DisplayName, Is.EqualTo(string.Empty));
                Assert.That(interactor.HoldProgress, Is.EqualTo(0f));
            }
            finally
            {
                Object.DestroyImmediate(interactorObject);
            }
        }

        private static void SetCurrentTarget(PlayerInteractor interactor, IInteractionTarget target)
        {
            MethodInfo method = typeof(PlayerInteractor).GetMethod("SetCurrentTarget", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);
            method.Invoke(interactor, new object[] { target });
        }
    }
}
