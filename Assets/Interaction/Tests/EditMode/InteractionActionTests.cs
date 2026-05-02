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
