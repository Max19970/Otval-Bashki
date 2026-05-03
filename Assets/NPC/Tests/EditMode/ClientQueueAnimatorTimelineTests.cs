using NUnit.Framework;
using UnityEngine;
using UnityEngine.Playables;

namespace Otval.NPC.Tests
{
    public sealed class ClientQueueAnimatorTimelineTests
    {
        [Test]
        public void FirstSelectionStrategyReturnsFrontQueuedClient()
        {
            ClientQueueControllerTests.ClientQueueFixture fixture = ClientQueueControllerTests.ClientQueueFixture.Create();
            FirstClientQueueSelectionStrategy strategy = ScriptableObject.CreateInstance<FirstClientQueueSelectionStrategy>();

            try
            {
                fixture.Queue.TrySpawnClient();
                fixture.Queue.TrySpawnClient();
                fixture.Queue.TrySpawnClient();

                ClientNpc selected = strategy.SelectClient(fixture.Queue);

                Assert.That(selected, Is.SameAs(fixture.Queue.Clients[0]));
            }
            finally
            {
                Object.DestroyImmediate(strategy);
                fixture.Destroy();
            }
        }

        [Test]
        public void FirstMatchingSelectionStrategyUsesConfiguredConditions()
        {
            ClientQueueControllerTests.ClientQueueFixture fixture = ClientQueueControllerTests.ClientQueueFixture.Create();
            FirstMatchingClientQueueSelectionStrategy strategy = ScriptableObject.CreateInstance<FirstMatchingClientQueueSelectionStrategy>();
            ClientQueueIndexSelectionCondition condition = ScriptableObject.CreateInstance<ClientQueueIndexSelectionCondition>();

            try
            {
                fixture.Queue.TrySpawnClient();
                fixture.Queue.TrySpawnClient();
                fixture.Queue.TrySpawnClient();
                condition.SetForTests(1, 1);
                strategy.SetConditionsForTests(condition);

                ClientNpc selected = strategy.SelectClient(fixture.Queue);

                Assert.That(selected, Is.SameAs(fixture.Queue.Clients[1]));
            }
            finally
            {
                Object.DestroyImmediate(condition);
                Object.DestroyImmediate(strategy);
                fixture.Destroy();
            }
        }

        [Test]
        public void AnimatorPlayableBehaviourSelectsClientAndAnimatorFromQueue()
        {
            ClientQueueControllerTests.ClientQueueFixture fixture = ClientQueueControllerTests.ClientQueueFixture.Create();
            LastClientQueueSelectionStrategy strategy = ScriptableObject.CreateInstance<LastClientQueueSelectionStrategy>();

            try
            {
                fixture.Queue.TrySpawnClient();
                fixture.Queue.TrySpawnClient();
                Animator animator = fixture.Queue.Clients[1].gameObject.AddComponent<Animator>();
                var behaviour = new ClientQueueAnimatorPlayableBehaviour
                {
                    Queue = fixture.Queue,
                    SelectionStrategy = strategy,
                    AnimatorStateName = "Wave",
                    LayerIndex = 0
                };

                behaviour.SelectClientForPlayback();

                Assert.That(behaviour.SelectedClient, Is.SameAs(fixture.Queue.Clients[1]));
                Assert.That(behaviour.SelectedAnimator, Is.SameAs(animator));
                Assert.That(behaviour.AnimatorStateName, Is.EqualTo("Wave"));
            }
            finally
            {
                Object.DestroyImmediate(strategy);
                fixture.Destroy();
            }
        }

        [Test]
        public void PlayableAssetCreatesBehaviourWithResolvedQueueStrategyAndAnimatorState()
        {
            ClientQueueControllerTests.ClientQueueFixture fixture = ClientQueueControllerTests.ClientQueueFixture.Create();
            var resolverObject = new GameObject("Timeline Resolver");
            LastClientQueueSelectionStrategy strategy = ScriptableObject.CreateInstance<LastClientQueueSelectionStrategy>();
            ClientQueueAnimatorPlayableAsset asset = null;
            PlayableGraph graph = PlayableGraph.Create("ClientQueueAnimatorPlayableAssetTests");

            try
            {
                var director = resolverObject.AddComponent<PlayableDirector>();
                asset = ScriptableObject.CreateInstance<ClientQueueAnimatorPlayableAsset>();
                asset.Queue = new ExposedReference<ClientQueueController> { exposedName = "queue" };
                asset.SelectionStrategy = strategy;
                asset.AnimatorStateName = "Wave";
                asset.LayerIndex = 1;
                director.SetReferenceValue("queue", fixture.Queue);
                graph.SetResolver(director);

                Playable playable = asset.CreatePlayable(graph, resolverObject);
                var behaviour = ((ScriptPlayable<ClientQueueAnimatorPlayableBehaviour>)playable).GetBehaviour();

                Assert.That(behaviour.Queue, Is.SameAs(fixture.Queue));
                Assert.That(behaviour.SelectionStrategy, Is.SameAs(strategy));
                Assert.That(behaviour.AnimatorStateName, Is.EqualTo("Wave"));
                Assert.That(behaviour.LayerIndex, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(asset);
                Object.DestroyImmediate(strategy);

                if (graph.IsValid())
                {
                    graph.Destroy();
                }

                Object.DestroyImmediate(resolverObject);
                fixture.Destroy();
            }
        }
    }
}
