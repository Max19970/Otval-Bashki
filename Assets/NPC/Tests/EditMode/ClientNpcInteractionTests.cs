using NUnit.Framework;
using Otval.Interaction;
using UnityEngine;

namespace Otval.NPC.Tests
{
    public sealed class ClientNpcInteractionTests
    {
        [Test]
        public void FirstInteractionRevealsRequestBubble()
        {
            var fixture = ClientInteractionFixture.Create("coffee", "coffee");

            try
            {
                fixture.Client.PerformInteraction(fixture.CreateRequest());

                Assert.That(fixture.Client.IsRequestRevealed, Is.True);
                Assert.That(fixture.Bubble.activeSelf, Is.True);
                Assert.That(fixture.Client.IsLeaving, Is.False);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void RevealedRequestBubbleShowsConfiguredIcon()
        {
            var fixture = ClientInteractionFixture.Create("coffee", "coffee");
            var texture = new Texture2D(1, 1);
            var icon = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), Vector2.one * 0.5f);
            var iconRenderer = fixture.Bubble.AddComponent<SpriteRenderer>();

            try
            {
                fixture.Client.SetRequestIconForTests(iconRenderer, icon);

                fixture.Client.PerformInteraction(fixture.CreateRequest());

                Assert.That(iconRenderer.sprite, Is.SameAs(icon));
            }
            finally
            {
                Object.DestroyImmediate(icon);
                Object.DestroyImmediate(texture);
                fixture.Destroy();
            }
        }

        [Test]
        public void RequestBubbleIsCreatedWhenNpcHasNoConfiguredBubble()
        {
            var fixture = ClientInteractionFixture.Create("coffee", "coffee");

            try
            {
                Object.DestroyImmediate(fixture.Bubble);
                fixture.Client.SetForTests(fixture.RequestedDefinition, fixture.Client.HandSocket, null, true, 0);

                fixture.Client.PerformInteraction(fixture.CreateRequest());

                Transform createdBubble = fixture.Client.transform.Find("RequestBubble");
                Assert.That(createdBubble, Is.Not.Null);
                Assert.That(createdBubble.gameObject.activeSelf, Is.True);
                Assert.That(createdBubble.childCount, Is.EqualTo(1));
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void WrongHeldItemIdDoesNotCompleteClient()
        {
            var fixture = ClientInteractionFixture.Create("coffee", "tea");

            try
            {
                fixture.Client.PerformInteraction(fixture.CreateRequest());
                fixture.Client.PerformInteraction(fixture.CreateRequest());

                Assert.That(fixture.Client.IsLeaving, Is.False);
                Assert.That(fixture.PlayerHeldItems.CurrentItemId, Is.EqualTo("tea"));
                Assert.That(fixture.Client.AcceptedItemId, Is.Empty);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void MatchingHeldItemIdCompletesClientAndClearsPlayerHand()
        {
            var fixture = ClientInteractionFixture.Create("coffee", "coffee");

            try
            {
                fixture.Client.PerformInteraction(fixture.CreateRequest());
                fixture.Client.PerformInteraction(fixture.CreateRequest());

                Assert.That(fixture.Client.IsLeaving, Is.True);
                Assert.That(fixture.Client.AcceptedItemId, Is.EqualTo("coffee"));
                Assert.That(fixture.Client.HandSocket.childCount, Is.EqualTo(1));
                Assert.That(fixture.PlayerHeldItems.CurrentDefinition, Is.Null);
                Assert.That(fixture.Bubble.activeSelf, Is.False);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void OnlyFrontClientCanInteract()
        {
            var fixture = ClientQueueControllerTests.ClientQueueFixture.Create();

            try
            {
                fixture.Queue.TrySpawnClient();
                fixture.Queue.TrySpawnClient();

                var actor = new GameObject("Player");
                var requestToFront = new InteractionRequest(actor, actor.transform, fixture.Queue.Clients[0], InteractionInputPhase.None, 1f);
                var requestToSecond = new InteractionRequest(actor, actor.transform, fixture.Queue.Clients[1], InteractionInputPhase.None, 1f);

                Assert.That(fixture.Queue.Clients[0].CanInteract(requestToFront), Is.True);
                Assert.That(fixture.Queue.Clients[1].CanInteract(requestToSecond), Is.False);

                Object.DestroyImmediate(actor);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void FrontClientCannotInteractBeforeReachingQueueSlot()
        {
            var fixture = ClientQueueControllerTests.ClientQueueFixture.Create();

            try
            {
                fixture.Queue.TrySpawnClient();
                var actor = new GameObject("Player");
                ClientNpc client = fixture.Queue.Clients[0];
                fixture.Slots[0].position = new Vector3(3f, 0f, 0f);
                client.transform.position = Vector3.zero;
                var request = new InteractionRequest(actor, actor.transform, client, InteractionInputPhase.None, 1f);

                Assert.That(client.CanInteract(request), Is.False);

                client.transform.position = fixture.Slots[0].position;

                Assert.That(client.CanInteract(request), Is.True);

                Object.DestroyImmediate(actor);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        private sealed class ClientInteractionFixture
        {
            private readonly GameObject requestedPrefab;
            private readonly GameObject heldPrefab;

            private ClientInteractionFixture(
                GameObject root,
                GameObject actor,
                ClientNpc client,
                GameObject bubble,
                HeldItemController playerHeldItems,
                GameObject requestedPrefab,
                GameObject heldPrefab,
                PickupItemDefinition requestedDefinition,
                PickupItemDefinition heldDefinition)
            {
                Root = root;
                Actor = actor;
                Client = client;
                Bubble = bubble;
                PlayerHeldItems = playerHeldItems;
                this.requestedPrefab = requestedPrefab;
                this.heldPrefab = heldPrefab;
                RequestedDefinition = requestedDefinition;
                HeldDefinition = heldDefinition;
            }

            public GameObject Root { get; }
            public GameObject Actor { get; }
            public ClientNpc Client { get; }
            public GameObject Bubble { get; }
            public HeldItemController PlayerHeldItems { get; }
            public PickupItemDefinition RequestedDefinition { get; }
            public PickupItemDefinition HeldDefinition { get; }

            public static ClientInteractionFixture Create(string requestedItemId, string heldItemId)
            {
                var root = new GameObject("Client Interaction Fixture");
                var actor = new GameObject("Player");
                actor.transform.SetParent(root.transform);

                var playerSocket = new GameObject("PlayerHandSocket").transform;
                playerSocket.SetParent(actor.transform);
                var playerHeldItems = actor.AddComponent<HeldItemController>();
                playerHeldItems.SetSocketForTests(playerSocket);

                var clientObject = new GameObject("Client");
                clientObject.transform.SetParent(root.transform);
                var handSocket = new GameObject("ClientHandSocket").transform;
                handSocket.SetParent(clientObject.transform);
                var bubble = new GameObject("RequestBubble");
                bubble.transform.SetParent(clientObject.transform);

                var requestedPrefab = new GameObject("RequestedPrefab");
                var heldPrefab = new GameObject("HeldPrefab");
                var requestedDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();
                var heldDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();
                requestedDefinition.SetForTests(requestedItemId, requestedPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                heldDefinition.SetForTests(heldItemId, heldPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                playerHeldItems.SetHeldItem(heldDefinition);

                var client = clientObject.AddComponent<ClientNpc>();
                client.SetForTests(requestedDefinition, handSocket, bubble, true, 0);

                return new ClientInteractionFixture(root, actor, client, bubble, playerHeldItems, requestedPrefab, heldPrefab, requestedDefinition, heldDefinition);
            }

            public InteractionRequest CreateRequest()
            {
                return new InteractionRequest(Actor, Actor.transform, Client, InteractionInputPhase.Performed, 1f);
            }

            public void Destroy()
            {
                Object.DestroyImmediate(Root);
                Object.DestroyImmediate(requestedPrefab);
                Object.DestroyImmediate(heldPrefab);
                Object.DestroyImmediate(RequestedDefinition);
                Object.DestroyImmediate(HeldDefinition);
            }
        }
    }
}
