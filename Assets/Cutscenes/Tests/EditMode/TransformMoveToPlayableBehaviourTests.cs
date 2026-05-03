using NUnit.Framework;
using Otval.Cutscenes;
using UnityEngine;
using UnityEngine.Playables;

namespace Otval.Cutscenes.Tests
{
    public sealed class TransformMoveToPlayableBehaviourTests
    {
        [Test]
        public void ApplyProgressMovesTargetFromStartToDestinationPosition()
        {
            var targetObject = new GameObject("Timeline Target");
            var destinationObject = new GameObject("Timeline Destination");

            try
            {
                targetObject.transform.position = new Vector3(2f, 3f, 4f);
                targetObject.transform.rotation = Quaternion.identity;
                destinationObject.transform.position = new Vector3(8f, -1f, 10f);
                destinationObject.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                var behaviour = new TransformMoveToPlayableBehaviour
                {
                    Target = targetObject.transform,
                    Destination = destinationObject.transform
                };

                behaviour.CaptureStartPosition();
                behaviour.ApplyProgress(0.5f);

                Assert.That(targetObject.transform.position, Is.EqualTo(new Vector3(5f, 1f, 7f)));
                Assert.That(Quaternion.Angle(targetObject.transform.rotation, Quaternion.Euler(0f, 45f, 0f)), Is.LessThan(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(destinationObject);
                Object.DestroyImmediate(targetObject);
            }
        }

        [Test]
        public void PlayableAssetCreatesBehaviourWithResolvedTargetAndDestination()
        {
            var targetObject = new GameObject("Timeline Target");
            var destinationObject = new GameObject("Timeline Destination");
            var resolverObject = new GameObject("Timeline Resolver");
            TransformMoveToPlayableAsset asset = null;
            PlayableGraph graph = PlayableGraph.Create("TransformMoveToPlayableAssetTests");

            try
            {
                var director = resolverObject.AddComponent<PlayableDirector>();
                asset = ScriptableObject.CreateInstance<TransformMoveToPlayableAsset>();
                asset.Target = new ExposedReference<Transform> { exposedName = "target" };
                asset.Destination = new ExposedReference<Transform> { exposedName = "destination" };
                director.SetReferenceValue("target", targetObject.transform);
                director.SetReferenceValue("destination", destinationObject.transform);
                graph.SetResolver(director);

                Playable playable = asset.CreatePlayable(graph, resolverObject);
                var behaviour = ((ScriptPlayable<TransformMoveToPlayableBehaviour>)playable).GetBehaviour();

                Assert.That(behaviour.Target, Is.SameAs(targetObject.transform));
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
                Object.DestroyImmediate(targetObject);
            }
        }
    }
}
