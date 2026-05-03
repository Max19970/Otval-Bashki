using NUnit.Framework;
using Otval.Events;
using Otval.Interaction;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Otval.NPC.Tests
{
    public sealed class ClientSpawnModifierTests
    {
        [Test]
        public void SpawnOverrideCanReplaceSpawnedClientBrain()
        {
            ClientQueueControllerTests.ClientQueueFixture fixture = ClientQueueControllerTests.ClientQueueFixture.Create();
            var spawnOverride = ScriptableObject.CreateInstance<ClientSpawnOverrideProfile>();
            var finalClientCondition = ScriptableObject.CreateInstance<FinalClientSpawnCondition>();
            var brainProfile = ScriptableObject.CreateInstance<WaitForTimelineAfterOrderClientBrainProfile>();
            var brainModifier = ScriptableObject.CreateInstance<ClientBrainSpawnModifier>();

            try
            {
                fixture.Queue.SetMaxClientsPerLevelForTests(1);
                brainModifier.SetForTests(brainProfile);
                spawnOverride.SetForTests(null, new ClientSpawnCondition[] { finalClientCondition }, brainModifier);
                fixture.Queue.SetSpawnOverridesForTests(spawnOverride);

                Assert.That(fixture.Queue.TrySpawnClient(), Is.True);

                Assert.That(fixture.Queue.Clients[0].CurrentBrainProfile, Is.SameAs(brainProfile));
            }
            finally
            {
                Object.DestroyImmediate(brainModifier);
                Object.DestroyImmediate(brainProfile);
                Object.DestroyImmediate(finalClientCondition);
                Object.DestroyImmediate(spawnOverride);
                fixture.Destroy();
            }
        }

        [Test]
        public void SpawnedClientWithTimelineWaitBrainStaysAfterAcceptedOrder()
        {
            ClientQueueControllerTests.ClientQueueFixture fixture = ClientQueueControllerTests.ClientQueueFixture.Create();
            var spawnOverride = ScriptableObject.CreateInstance<ClientSpawnOverrideProfile>();
            var finalClientCondition = ScriptableObject.CreateInstance<FinalClientSpawnCondition>();
            var brainProfile = ScriptableObject.CreateInstance<WaitForTimelineAfterOrderClientBrainProfile>();
            var brainModifier = ScriptableObject.CreateInstance<ClientBrainSpawnModifier>();
            var actor = new GameObject("Player");
            var socket = new GameObject("PlayerHandSocket").transform;
            var heldPrefab = new GameObject("HeldCoffee");
            var heldDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();

            try
            {
                fixture.Queue.SetMaxClientsPerLevelForTests(1);
                brainModifier.SetForTests(brainProfile);
                spawnOverride.SetForTests(null, new ClientSpawnCondition[] { finalClientCondition }, brainModifier);
                fixture.Queue.SetSpawnOverridesForTests(spawnOverride);
                socket.SetParent(actor.transform);
                var heldItems = actor.AddComponent<HeldItemController>();
                heldItems.SetSocketForTests(socket);
                heldDefinition.SetForTests("coffee", heldPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                heldItems.SetHeldItem(heldDefinition);

                Assert.That(fixture.Queue.TrySpawnClient(), Is.True);
                ClientNpc client = fixture.Queue.Clients[0];
                client.transform.position = fixture.Slots[0].position;
                var request = new InteractionRequest(actor, actor.transform, client, InteractionInputPhase.Performed, 1f);
                client.PerformInteraction(request);
                client.PerformInteraction(request);

                Assert.That(client.HasAcceptedOrder, Is.True);
                Assert.That(client.IsLeaving, Is.False);
                Assert.That(fixture.Queue.ActiveClientCount, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(heldDefinition);
                Object.DestroyImmediate(heldPrefab);
                Object.DestroyImmediate(actor);
                Object.DestroyImmediate(brainModifier);
                Object.DestroyImmediate(brainProfile);
                Object.DestroyImmediate(finalClientCondition);
                Object.DestroyImmediate(spawnOverride);
                fixture.Destroy();
            }
        }

        [Test]
        public void TimelineControlledFinalClientPublishesLevelCompletedEventWhenOrderAccepted()
        {
            ClientQueueControllerTests.ClientQueueFixture fixture = ClientQueueControllerTests.ClientQueueFixture.Create();
            var spawnOverride = ScriptableObject.CreateInstance<ClientSpawnOverrideProfile>();
            var finalClientCondition = ScriptableObject.CreateInstance<FinalClientSpawnCondition>();
            var brainProfile = ScriptableObject.CreateInstance<WaitForTimelineAfterOrderClientBrainProfile>();
            var brainModifier = ScriptableObject.CreateInstance<ClientBrainSpawnModifier>();
            var actor = new GameObject("Player");
            var socket = new GameObject("PlayerHandSocket").transform;
            var heldPrefab = new GameObject("HeldCoffee");
            var heldDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();
            ClientLevelCompletedEvent capturedEvent = null;

            try
            {
                GameEventBus.Initialize(new R3EventBus());
                fixture.Queue.SetMaxClientsPerLevelForTests(1);
                brainModifier.SetForTests(brainProfile);
                spawnOverride.SetForTests(null, new ClientSpawnCondition[] { finalClientCondition }, brainModifier);
                fixture.Queue.SetSpawnOverridesForTests(spawnOverride);
                socket.SetParent(actor.transform);
                var heldItems = actor.AddComponent<HeldItemController>();
                heldItems.SetSocketForTests(socket);
                heldDefinition.SetForTests("coffee", heldPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                heldItems.SetHeldItem(heldDefinition);

                using (GameEventBus.Subscribe<ClientLevelCompletedEvent>(gameEvent => capturedEvent = gameEvent))
                {
                    Assert.That(fixture.Queue.TrySpawnClient(), Is.True);
                    ClientNpc client = fixture.Queue.Clients[0];
                    client.transform.position = fixture.Slots[0].position;
                    var request = new InteractionRequest(actor, actor.transform, client, InteractionInputPhase.Performed, 1f);
                    client.PerformInteraction(request);
                    client.PerformInteraction(request);
                }

                Assert.That(capturedEvent, Is.Not.Null);
                Assert.That(capturedEvent.QueueController, Is.SameAs(fixture.Queue));
                Assert.That(capturedEvent.TotalServedClients, Is.EqualTo(1));
                Assert.That(capturedEvent.MaxClientsPerLevel, Is.EqualTo(1));
                Assert.That(fixture.Queue.ActiveClientCount, Is.EqualTo(1));
                Assert.That(fixture.Queue.Clients[0].IsLeaving, Is.False);
            }
            finally
            {
                GameEventBus.Reset();
                Object.DestroyImmediate(heldDefinition);
                Object.DestroyImmediate(heldPrefab);
                Object.DestroyImmediate(actor);
                Object.DestroyImmediate(brainModifier);
                Object.DestroyImmediate(brainProfile);
                Object.DestroyImmediate(finalClientCondition);
                Object.DestroyImmediate(spawnOverride);
                fixture.Destroy();
            }
        }

        [Test]
        public void AnimatorSpawnModifierAddsAnimatorWithConfiguredController()
        {
            ClientQueueControllerTests.ClientQueueFixture fixture = ClientQueueControllerTests.ClientQueueFixture.Create();
            var spawnOverride = ScriptableObject.CreateInstance<ClientSpawnOverrideProfile>();
            var finalClientCondition = ScriptableObject.CreateInstance<FinalClientSpawnCondition>();
            var animatorModifier = ScriptableObject.CreateInstance<ClientAnimatorSpawnModifier>();
            const string controllerPath = "Assets/NPC/Tests/EditMode/TempClientSpawnAnimator.controller";
            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

            try
            {
                fixture.Queue.SetMaxClientsPerLevelForTests(1);
                animatorModifier.SetForTests(controller);
                spawnOverride.SetForTests(null, new ClientSpawnCondition[] { finalClientCondition }, animatorModifier);
                fixture.Queue.SetSpawnOverridesForTests(spawnOverride);

                Assert.That(fixture.Queue.TrySpawnClient(), Is.True);

                Animator animator = fixture.Queue.Clients[0].GetComponent<Animator>();
                Assert.That(animator, Is.Not.Null);
                Assert.That(animator.runtimeAnimatorController, Is.SameAs(controller));
            }
            finally
            {
                AssetDatabase.DeleteAsset(controllerPath);
                Object.DestroyImmediate(animatorModifier);
                Object.DestroyImmediate(finalClientCondition);
                Object.DestroyImmediate(spawnOverride);
                fixture.Destroy();
            }
        }
    }
}
