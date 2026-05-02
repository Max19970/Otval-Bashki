using NUnit.Framework;
using Otval.Interaction;
using UnityEngine;

namespace Otval.Interaction.Tests
{
    public sealed class InteractionRequestTests
    {
        [Test]
        public void RequestCarriesOnlyActorViewTargetPhaseAndTime()
        {
            var actor = new GameObject("Actor");
            var view = new GameObject("View").transform;
            var targetObject = new GameObject("Target");

            try
            {
                var target = targetObject.AddComponent<TestInteractionTarget>();
                var request = new InteractionRequest(actor, view, target, InteractionInputPhase.Performed, 12.5f);

                Assert.That(request.Actor, Is.SameAs(actor));
                Assert.That(request.ViewTransform, Is.SameAs(view));
                Assert.That(request.Target, Is.SameAs(target));
                Assert.That(request.Phase, Is.EqualTo(InteractionInputPhase.Performed));
                Assert.That(request.Time, Is.EqualTo(12.5f));
            }
            finally
            {
                Object.DestroyImmediate(targetObject);
                Object.DestroyImmediate(view.gameObject);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void PromptUsesDefinitionTextAndHoldMode()
        {
            var prompt = new InteractionPrompt("Coffee", "Hold E", InteractionMode.Hold, 0.75f);

            Assert.That(prompt.DisplayName, Is.EqualTo("Coffee"));
            Assert.That(prompt.ActionText, Is.EqualTo("Hold E"));
            Assert.That(prompt.Mode, Is.EqualTo(InteractionMode.Hold));
            Assert.That(prompt.HoldDuration, Is.EqualTo(0.75f));
        }

        private sealed class TestInteractionTarget : MonoBehaviour, IInteractionTarget
        {
            public bool CanInteract(in InteractionRequest request) => true;
            public InteractionPrompt GetPrompt(in InteractionRequest request) => InteractionPrompt.Empty;
            public void BeginInteraction(in InteractionRequest request) { }
            public void CancelInteraction(in InteractionRequest request) { }
            public void PerformInteraction(in InteractionRequest request) { }
        }
    }
}
