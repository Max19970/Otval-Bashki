using NUnit.Framework;
using Otval.Cutscenes;
using UnityEngine;
using UnityEngine.Playables;

namespace Otval.Cutscenes.Tests
{
    public sealed class TransformFirstChildMoveToPlayableBehaviourTests
    {
        [Test]
        public void ApplyProgressMovesFirstChildFromStartToDestinationPosition()
        {
            var parentObject = new GameObject("Timeline Target Parent");
            var childObject = new GameObject("Timeline First Child");
            var secondChildObject = new GameObject("Timeline Second Child");
            var destinationObject = new GameObject("Timeline Destination");

            try
            {
                childObject.transform.SetParent(parentObject.transform);
                secondChildObject.transform.SetParent(parentObject.transform);
                childObject.transform.position = new Vector3(2f, 3f, 4f);
                childObject.transform.rotation = Quaternion.identity;
                secondChildObject.transform.position = new Vector3(-3f, -4f, -5f);
                secondChildObject.transform.rotation = Quaternion.Euler(0f, -30f, 0f);
                destinationObject.transform.position = new Vector3(8f, -1f, 10f);
                destinationObject.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                var behaviour = new TransformFirstChildMoveToPlayableBehaviour
                {
                    TargetParent = parentObject.transform,
                    Destination = destinationObject.transform
                };

                behaviour.CaptureStartPosition();
                behaviour.ApplyProgress(0.5f);

                Assert.That(childObject.transform.position, Is.EqualTo(new Vector3(5f, 1f, 7f)));
                Assert.That(Quaternion.Angle(childObject.transform.rotation, Quaternion.Euler(0f, 45f, 0f)), Is.LessThan(0.001f));
                Assert.That(secondChildObject.transform.position, Is.EqualTo(new Vector3(-3f, -4f, -5f)));
                Assert.That(Quaternion.Angle(secondChildObject.transform.rotation, Quaternion.Euler(0f, -30f, 0f)), Is.LessThan(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(destinationObject);
                Object.DestroyImmediate(parentObject);
            }
        }

        [Test]
        public void PlayableAssetCreatesBehaviourWithResolvedTargetParentAndDestination()
        {
            var parentObject = new GameObject("Timeline Target Parent");
            var destinationObject = new GameObject("Timeline Destination");
            var resolverObject = new GameObject("Timeline Resolver");
            TransformFirstChildMoveToPlayableAsset asset = null;
            PlayableGraph graph = PlayableGraph.Create("TransformFirstChildMoveToPlayableAssetTests");

            try
            {
                var director = resolverObject.AddComponent<PlayableDirector>();
                asset = ScriptableObject.CreateInstance<TransformFirstChildMoveToPlayableAsset>();
                asset.TargetParent = new ExposedReference<Transform> { exposedName = "targetParent" };
                asset.Destination = new ExposedReference<Transform> { exposedName = "destination" };
                director.SetReferenceValue("targetParent", parentObject.transform);
                director.SetReferenceValue("destination", destinationObject.transform);
                graph.SetResolver(director);

                Playable playable = asset.CreatePlayable(graph, resolverObject);
                var behaviour = ((ScriptPlayable<TransformFirstChildMoveToPlayableBehaviour>)playable).GetBehaviour();

                Assert.That(behaviour.TargetParent, Is.SameAs(parentObject.transform));
                Assert.That(behaviour.Destination, Is.SameAs(destinationObject.transform));
            }
            finally
            {
                Object.DestroyImmediate(asset);

                if (graph.IsValid())
                {
                    graph.Destroy();
                }

                Object.DestroyImmediate(resolverObject);
                Object.DestroyImmediate(destinationObject);
                Object.DestroyImmediate(parentObject);
            }
        }
    }
}
