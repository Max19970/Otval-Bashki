using NUnit.Framework;
using Otval.Interaction;
using UnityEngine;

namespace Otval.Interaction.Tests
{
    public sealed class InteractionTargetResolverTests
    {
        [Test]
        public void ResolverFindsInteractionTargetOnColliderParent()
        {
            var actor = new GameObject("Actor");
            var view = new GameObject("View").transform;
            var targetObject = new GameObject("Target");
            var child = GameObject.CreatePrimitive(PrimitiveType.Cube);

            try
            {
                view.position = Vector3.zero;
                view.rotation = Quaternion.identity;
                targetObject.transform.position = new Vector3(0f, 0f, 3f);
                child.transform.SetParent(targetObject.transform);
                child.transform.localPosition = Vector3.zero;
                var target = targetObject.AddComponent<TestInteractionTarget>();
                Physics.SyncTransforms();

                bool found = InteractionTargetResolver.TryResolve(view, actor, 5f, ~0, out InteractionTargetHit hit);

                Assert.That(found, Is.True);
                Assert.That(hit.Target, Is.SameAs(target));
                Assert.That(hit.Distance, Is.EqualTo(2.5f).Within(0.1f));
            }
            finally
            {
                Object.DestroyImmediate(child);
                Object.DestroyImmediate(targetObject);
                Object.DestroyImmediate(view.gameObject);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void FocusPointScoreImprovesWhenPointIsNearViewRay()
        {
            var view = new GameObject("View").transform;

            try
            {
                view.position = Vector3.zero;
                view.rotation = Quaternion.identity;

                float nearScore = InteractionTargetResolver.CalculateFocusScore(view, new Vector3(0.05f, 0f, 2f), 5f);
                float farScore = InteractionTargetResolver.CalculateFocusScore(view, new Vector3(1.5f, 0f, 2f), 5f);

                Assert.That(nearScore, Is.GreaterThan(farScore));
            }
            finally
            {
                Object.DestroyImmediate(view.gameObject);
            }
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
