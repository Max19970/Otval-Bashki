using NUnit.Framework;
using Otval.Interaction;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.TestTools;

namespace Otval.Interaction.Tests
{
    public sealed class InteractionActionTests
    {
        [Test]
        public void PickupActionDisablesConfiguredObject()
        {
            var actor = new GameObject("Actor");
            var target = new GameObject("Target");

            try
            {
                var action = target.AddComponent<PickupItemAction>();
                action.SetObjectToDisableForTests(target);

                action.Execute(new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.Performed, 1f));

                Assert.That(target.activeSelf, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void PickupActionCreatesConfiguredItemInRightHandSocket()
        {
            var actor = new GameObject("Actor");
            var rightHandSocket = new GameObject("HeldItemSocket");
            var target = new GameObject("Target");
            var heldPrefab = new GameObject("Held Coffee Cup");
            var definition = ScriptableObject.CreateInstance<PickupItemDefinition>();

            try
            {
                rightHandSocket.transform.SetParent(actor.transform);
                definition.SetForTests("coffee-cup", heldPrefab, new Vector3(0.1f, -0.2f, 0.3f), new Vector3(0f, 90f, 0f), Vector3.one * 0.75f, true, true);
                var action = target.AddComponent<PickupItemAction>();
                action.SetDefinitionForTests(definition);
                action.SetRightHandSocketForTests(rightHandSocket.transform);
                action.SetDisableOriginalOnPickupForTests(false);

                action.Execute(new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.Performed, 1f));

                Assert.That(rightHandSocket.transform.childCount, Is.EqualTo(1));
                Transform heldItem = rightHandSocket.transform.GetChild(0);
                Assert.That(heldItem.name, Does.StartWith("Held Coffee Cup"));
                Assert.That(heldItem.localPosition, Is.EqualTo(new Vector3(0.1f, -0.2f, 0.3f)));
                Assert.That(Quaternion.Angle(heldItem.localRotation, Quaternion.Euler(0f, 90f, 0f)), Is.LessThan(0.01f));
                Assert.That(heldItem.localScale, Is.EqualTo(Vector3.one * 0.75f));
            }
            finally
            {
                Object.DestroyImmediate(definition);
                Object.DestroyImmediate(heldPrefab);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void PickupActionCanLeaveOriginalActiveForReusableSources()
        {
            var actor = new GameObject("Actor");
            var rightHandSocket = new GameObject("RightHandSocket");
            var target = new GameObject("Reusable Stack");
            var heldPrefab = new GameObject("Single Cup");
            var definition = ScriptableObject.CreateInstance<PickupItemDefinition>();

            try
            {
                rightHandSocket.transform.SetParent(actor.transform);
                definition.SetForTests("single-cup", heldPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                var action = target.AddComponent<PickupItemAction>();
                action.SetDefinitionForTests(definition);
                action.SetRightHandSocketForTests(rightHandSocket.transform);
                action.SetDisableOriginalOnPickupForTests(false);

                action.Execute(new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.Performed, 1f));

                Assert.That(target.activeSelf, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(definition);
                Object.DestroyImmediate(heldPrefab);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void PickupActionDoesNotExecuteWhenHandsAreOccupiedByDefault()
        {
            var actor = new GameObject("Actor");
            var rightHandSocket = new GameObject("RightHandSocket");
            var target = new GameObject("Reusable Stack");
            var firstPrefab = new GameObject("First Item");
            var secondPrefab = new GameObject("Second Item");
            var firstDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();
            var secondDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();

            try
            {
                rightHandSocket.transform.SetParent(actor.transform);
                firstDefinition.SetForTests("first", firstPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                secondDefinition.SetForTests("second", secondPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                var controller = actor.AddComponent<HeldItemController>();
                controller.SetSocketForTests(rightHandSocket.transform);
                controller.SetHeldItem(firstDefinition);

                var action = target.AddComponent<PickupItemAction>();
                action.SetDefinitionForTests(secondDefinition);
                action.SetHeldItemControllerForTests(controller);
                action.SetDisableOriginalOnPickupForTests(false);

                Assert.That(action.CanExecute(new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.None, 1f)), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(secondDefinition);
                Object.DestroyImmediate(firstDefinition);
                Object.DestroyImmediate(secondPrefab);
                Object.DestroyImmediate(firstPrefab);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void PickupCanExecuteDoesNotCreateHeldItemController()
        {
            var actor = new GameObject("Actor");
            var rightHandSocket = new GameObject("RightHandSocket");
            var target = new GameObject("Reusable Stack");
            var heldPrefab = new GameObject("Single Cup");
            var definition = ScriptableObject.CreateInstance<PickupItemDefinition>();

            try
            {
                rightHandSocket.transform.SetParent(actor.transform);
                definition.SetForTests("single-cup", heldPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                var action = target.AddComponent<PickupItemAction>();
                action.SetDefinitionForTests(definition);
                action.SetRightHandSocketForTests(rightHandSocket.transform);

                Assert.That(action.CanExecute(new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.None, 1f)), Is.True);
                Assert.That(actor.GetComponentInChildren<HeldItemController>(true), Is.Null);
                Assert.That(rightHandSocket.GetComponent<HeldItemController>(), Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(definition);
                Object.DestroyImmediate(heldPrefab);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void ToggleActionTogglesConfiguredObjects()
        {
            var actor = new GameObject("Actor");
            var target = new GameObject("Target");
            var toggled = new GameObject("Toggled");

            try
            {
                var action = target.AddComponent<ToggleGameObjectAction>();
                action.SetTargetsForTests(toggled);

                action.Execute(new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.Performed, 1f));

                Assert.That(toggled.activeSelf, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(toggled);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void InvokeUnityEventActionInvokesConfiguredEvent()
        {
            var actor = new GameObject("Actor");
            var target = new GameObject("Target");
            int count = 0;

            try
            {
                var action = target.AddComponent<InvokeUnityEventAction>();
                UnityEvent interactionEvent = new UnityEvent();
                interactionEvent.AddListener(() => count++);
                action.SetEventForTests(interactionEvent);

                action.Execute(new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.Performed, 1f));

                Assert.That(count, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void DebugLogActionWritesConfiguredMessage()
        {
            var actor = new GameObject("Actor");
            var target = new GameObject("Target");

            try
            {
                var action = target.AddComponent<DebugLogInteractionAction>();
                action.SetMessageForTests("Interaction debug test");

                LogAssert.Expect(LogType.Log, "Interaction debug test");

                action.Execute(new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.Performed, 1f));
            }
            finally
            {
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(actor);
            }
        }
    }
}
