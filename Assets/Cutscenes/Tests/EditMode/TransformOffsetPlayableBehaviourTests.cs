using NUnit.Framework;
using Otval.Cutscenes;
using UnityEngine;
using UnityEngine.Playables;

namespace Otval.Cutscenes.Tests
{
    public sealed class TransformOffsetPlayableBehaviourTests
    {
        [Test]
        public void ApplyProgressMovesTargetFromStartToOffsetPosition()
        {
            var targetObject = new GameObject("Timeline Target");

            try
            {
                targetObject.transform.position = new Vector3(2f, 3f, 4f);
                var behaviour = new TransformOffsetPlayableBehaviour
                {
                    Target = targetObject.transform,
                    Offset = new Vector3(6f, -2f, 4f)
                };

                behaviour.CaptureStartPosition();
                behaviour.ApplyProgress(0.5f);

                Assert.That(targetObject.transform.position, Is.EqualTo(new Vector3(5f, 2f, 6f)));
            }
            finally
            {
                Object.DestroyImmediate(targetObject);
            }
        }

        [Test]
        public void PlayableAssetCreatesBehaviourWithResolvedTargetAndOffset()
        {
            var targetObject = new GameObject("Timeline Target");
            var resolverObject = new GameObject("Timeline Resolver");
            TransformOffsetPlayableAsset asset = null;
            PlayableGraph graph = PlayableGraph.Create("TransformOffsetPlayableAssetTests");

            try
            {
                var director = resolverObject.AddComponent<PlayableDirector>();
                asset = ScriptableObject.CreateInstance<TransformOffsetPlayableAsset>();
                asset.Target = new ExposedReference<Transform> { exposedName = "target" };
                asset.Offset = new Vector3(1f, 2f, 3f);
                director.SetReferenceValue("target", targetObject.transform);
                graph.SetResolver(director);

                Playable playable = asset.CreatePlayable(graph, resolverObject);
                var behaviour = ((ScriptPlayable<TransformOffsetPlayableBehaviour>)playable).GetBehaviour();

                Assert.That(behaviour.Target, Is.SameAs(targetObject.transform));
                Assert.That(behaviour.Offset, Is.EqualTo(new Vector3(1f, 2f, 3f)));
            }
            finally
            {
                Object.DestroyImmediate(asset);

                if (graph.IsValid())
                {
                    graph.Destroy();
                }

                Object.DestroyImmediate(resolverObject);
                Object.DestroyImmediate(targetObject);
            }
        }
    }
}
