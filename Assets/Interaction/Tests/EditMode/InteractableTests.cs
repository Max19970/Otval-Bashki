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
        public void InteractableSkipsAllActionsWhenDrinkIngredientAlreadyApplied()
        {
            var definition = ScriptableObject.CreateInstance<InteractableDefinition>();
            var cupDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();
            var catalog = ScriptableObject.CreateInstance<DrinkVisualCatalog>();
            var heldPrefab = new GameObject("Held Cup");
            var targetObject = new GameObject("Cup Stack");
            var actor = new GameObject("Actor");
            var socket = new GameObject("RightHandSocket");

            try
            {
                socket.transform.SetParent(actor.transform);
                definition.SetForTests("cup-stack", "Cup Stack", "Take", InteractionMode.Press, 0f, 2f, 0, true);
                cupDefinition.SetForTests("cup", heldPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                catalog.SetRulesForTests(
                    new DrinkVisualRule(1, true, false, false, false, DrinkSyrupMatch.Any, cupDefinition));

                var controller = actor.AddComponent<HeldItemController>();
                controller.SetSocketForTests(socket.transform);
                controller.SetDrinkVisualCatalogForTests(catalog);
                Assert.That(controller.TryApplyDrinkIngredient(DrinkIngredient.Cup), Is.True);

                var interactable = targetObject.AddComponent<Interactable>();
                interactable.SetDefinitionForTests(definition);
                var ingredientAction = targetObject.AddComponent<ApplyDrinkIngredientAction>();
                ingredientAction.SetIngredientForTests(DrinkIngredient.Cup);
                ingredientAction.SetHeldItemControllerForTests(controller);
                var siblingAction = targetObject.AddComponent<CountingAction>();

                interactable.PerformInteraction(CreateRequest(actor, interactable));

                Assert.That(siblingAction.ExecuteCount, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(socket);
                Object.DestroyImmediate(actor);
                Object.DestroyImmediate(targetObject);
                Object.DestroyImmediate(heldPrefab);
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(cupDefinition);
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

        [Test]
        public void ResolverFindsInteractableThroughAdditionalCollider()
        {
            var definition = ScriptableObject.CreateInstance<InteractableDefinition>();
            var targetObject = new GameObject("Target");
            var externalColliderObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var actor = new GameObject("Actor");
            var view = new GameObject("View").transform;

            try
            {
                definition.SetForTests("fridge", "Fridge", "Open", InteractionMode.Press, 0f, 5f, 0, true);
                view.position = Vector3.zero;
                view.rotation = Quaternion.identity;
                externalColliderObject.transform.position = new Vector3(0f, 0f, 3f);
                Collider additionalCollider = externalColliderObject.GetComponent<Collider>();

                var interactable = targetObject.AddComponent<Interactable>();
                interactable.SetDefinitionForTests(definition);
                interactable.SetAdditionalCollidersForTests(additionalCollider);
                Physics.SyncTransforms();
                var request = new InteractionRequest(actor, view, interactable, InteractionInputPhase.None, 1f, 2.5f, Vector3.forward * 2.5f);

                Assert.That(additionalCollider, Is.Not.Null);
                Assert.That(Physics.Raycast(view.position, view.forward, out RaycastHit raycastHit, 5f, ~0, QueryTriggerInteraction.Collide), Is.True);
                Assert.That(raycastHit.collider, Is.SameAs(additionalCollider));
                Assert.That(interactable.CanInteract(request), Is.True);

                bool found = InteractionTargetResolver.TryResolve(view, actor, 5f, ~0, out InteractionTargetHit hit);

                Assert.That(found, Is.True);
                Assert.That(hit.Target, Is.SameAs(interactable));
            }
            finally
            {
                Object.DestroyImmediate(view.gameObject);
                Object.DestroyImmediate(actor);
                Object.DestroyImmediate(externalColliderObject);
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
