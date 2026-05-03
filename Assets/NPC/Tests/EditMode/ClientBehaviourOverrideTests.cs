using NUnit.Framework;
using Otval.Interaction;
using UnityEngine;

namespace Otval.NPC.Tests
{
    public sealed class ClientBehaviourOverrideTests
    {
        [Test]
        public void ApplyingOverrideUsesSelectionStrategyToReplaceClientBrain()
        {
            ClientQueueControllerTests.ClientQueueFixture fixture = ClientQueueControllerTests.ClientQueueFixture.Create();
            LastClientQueueSelectionStrategy strategy = ScriptableObject.CreateInstance<LastClientQueueSelectionStrategy>();
            WaitForTimelineAfterOrderClientBrainProfile brainProfile = ScriptableObject.CreateInstance<WaitForTimelineAfterOrderClientBrainProfile>();
            ClientBehaviourOverrideProfile overrideProfile = ScriptableObject.CreateInstance<ClientBehaviourOverrideProfile>();

            try
            {
                fixture.Queue.TrySpawnClient();
                fixture.Queue.TrySpawnClient();
                overrideProfile.SetForTests(strategy, brainProfile);

                bool applied = fixture.Queue.ApplyBehaviourOverride(overrideProfile);

                Assert.That(applied, Is.True);
                Assert.That(fixture.Queue.Clients[0].CurrentBrainProfile, Is.Null);
                Assert.That(fixture.Queue.Clients[1].CurrentBrainProfile, Is.SameAs(brainProfile));
            }
            finally
            {
                Object.DestroyImmediate(overrideProfile);
                Object.DestroyImmediate(brainProfile);
                Object.DestroyImmediate(strategy);
                fixture.Destroy();
            }
        }

        [Test]
        public void QueueCanApplyConfiguredBehaviourOverrides()
        {
            ClientQueueControllerTests.ClientQueueFixture fixture = ClientQueueControllerTests.ClientQueueFixture.Create();
            LastClientQueueSelectionStrategy strategy = ScriptableObject.CreateInstance<LastClientQueueSelectionStrategy>();
            WaitForTimelineAfterOrderClientBrainProfile brainProfile = ScriptableObject.CreateInstance<WaitForTimelineAfterOrderClientBrainProfile>();
            ClientBehaviourOverrideProfile overrideProfile = ScriptableObject.CreateInstance<ClientBehaviourOverrideProfile>();

            try
            {
                fixture.Queue.TrySpawnClient();
                fixture.Queue.TrySpawnClient();
                overrideProfile.SetForTests(strategy, brainProfile);
                fixture.Queue.SetBehaviourOverridesForTests(overrideProfile);

                int appliedCount = fixture.Queue.ApplyConfiguredBehaviourOverrides();

                Assert.That(appliedCount, Is.EqualTo(1));
                Assert.That(fixture.Queue.Clients[1].CurrentBrainProfile, Is.SameAs(brainProfile));
            }
            finally
            {
                Object.DestroyImmediate(overrideProfile);
                Object.DestroyImmediate(brainProfile);
                Object.DestroyImmediate(strategy);
                fixture.Destroy();
            }
        }

        [Test]
        public void TimelineWaitBrainKeepsServedClientInQueueForCutsceneControl()
        {
            ClientQueueControllerTests.ClientQueueFixture fixture = ClientQueueControllerTests.ClientQueueFixture.Create();
            LastClientQueueSelectionStrategy strategy = ScriptableObject.CreateInstance<LastClientQueueSelectionStrategy>();
            WaitForTimelineAfterOrderClientBrainProfile brainProfile = ScriptableObject.CreateInstance<WaitForTimelineAfterOrderClientBrainProfile>();
            ClientBehaviourOverrideProfile overrideProfile = ScriptableObject.CreateInstance<ClientBehaviourOverrideProfile>();
            var actor = new GameObject("Player");
            var socket = new GameObject("PlayerHandSocket").transform;
            var heldPrefab = new GameObject("HeldCoffee");
            var heldDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();

            try
            {
                socket.SetParent(actor.transform);
                var heldItems = actor.AddComponent<HeldItemController>();
                heldItems.SetSocketForTests(socket);
                heldDefinition.SetForTests("coffee", heldPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                heldItems.SetHeldItem(heldDefinition);
                fixture.Queue.TrySpawnClient();
                ClientNpc client = fixture.Queue.Clients[0];
                client.transform.position = fixture.Slots[0].position;
                overrideProfile.SetForTests(strategy, brainProfile);
                fixture.Queue.ApplyBehaviourOverride(overrideProfile);

                var request = new InteractionRequest(actor, actor.transform, client, InteractionInputPhase.Performed, 1f);
                client.PerformInteraction(request);
                client.PerformInteraction(request);

                Assert.That(client.HasAcceptedOrder, Is.True);
                Assert.That(client.IsLeaving, Is.False);
                Assert.That(client.CanInteract(request), Is.False);
                Assert.That(fixture.Queue.ActiveClientCount, Is.EqualTo(1));
                Assert.That(fixture.Queue.TotalServedClientCount, Is.EqualTo(1));
                Assert.That(fixture.Queue.Clients[0], Is.SameAs(client));
            }
            finally
            {
                Object.DestroyImmediate(heldDefinition);
                Object.DestroyImmediate(heldPrefab);
                Object.DestroyImmediate(actor);
                Object.DestroyImmediate(overrideProfile);
                Object.DestroyImmediate(brainProfile);
                Object.DestroyImmediate(strategy);
                fixture.Destroy();
            }
        }
    }
}
