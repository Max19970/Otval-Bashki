using NUnit.Framework;
using Otval.Events;
using Otval.Interaction;
using UnityEngine;
using UnityEngine.TestTools;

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
                Assert.That(createdBubble.Find("RequestBubbleBackground"), Is.Not.Null);
                Assert.That(createdBubble.Find("RequestIcon"), Is.Not.Null);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void CreatedRequestBubbleHasOvalBackgroundAndSeparateIconRenderer()
        {
            var fixture = ClientInteractionFixture.Create("coffee", "coffee");
            var texture = new Texture2D(1, 1);
            var icon = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), Vector2.one * 0.5f);

            try
            {
                Object.DestroyImmediate(fixture.Bubble);
                fixture.Client.SetForTests(fixture.RequestedDefinition, fixture.Client.HandSocket, null, true, 0);
                fixture.Client.SetRequestIconForTests(null, icon);

                fixture.Client.PerformInteraction(fixture.CreateRequest());

                Transform createdBubble = fixture.Client.transform.Find("RequestBubble");
                Transform background = createdBubble.Find("RequestBubbleBackground");
                Transform iconObject = createdBubble.Find("RequestIcon");
                var backgroundRenderer = background.GetComponent<SpriteRenderer>();
                var iconRenderer = iconObject.GetComponent<SpriteRenderer>();

                Assert.That(background, Is.Not.Null);
                Assert.That(iconObject, Is.Not.Null);
                Assert.That(backgroundRenderer.sprite, Is.Not.Null);
                Assert.That(background.localScale.x, Is.GreaterThan(background.localScale.y));
                Assert.That(iconRenderer.sprite, Is.SameAs(icon));
                Assert.That(iconRenderer, Is.Not.SameAs(backgroundRenderer));
            }
            finally
            {
                Object.DestroyImmediate(icon);
                Object.DestroyImmediate(texture);
                fixture.Destroy();
            }
        }

        [Test]
        public void RevealedDrinkOrderWithoutConfiguredIconUsesGeneratedRecipeIcon()
        {
            var fixture = ClientInteractionFixture.Create("request_visual", "coffee_visual");

            try
            {
                Object.DestroyImmediate(fixture.Bubble);
                fixture.Client.SetForTests(
                    ClientOrderRequest.CreateDrink(ClientOrderKind.RafWithSyrup3, null, null),
                    fixture.Client.HandSocket,
                    null,
                    true,
                    0);

                fixture.Client.PerformInteraction(fixture.CreateRequest());

                Transform createdBubble = fixture.Client.transform.Find("RequestBubble");
                var iconRenderer = createdBubble.Find("RequestIcon").GetComponent<SpriteRenderer>();
                Assert.That(iconRenderer.sprite, Is.Not.Null);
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
        public void WrongDrinkOfferPublishesRejectedOfferEvent()
        {
            var fixture = ClientInteractionFixture.Create("request_visual", "wrong_visual");
            ClientDrinkOfferedEvent capturedEvent = null;
            var eventCount = 0;

            try
            {
                GameEventBus.Initialize(new R3EventBus());
                fixture.Client.SetForTests(
                    ClientOrderRequest.CreateDrink(ClientOrderKind.SimpleCoffee, fixture.RequestedDefinition, null),
                    fixture.Client.HandSocket,
                    fixture.Bubble,
                    true,
                    0);

                using (GameEventBus.Subscribe<ClientDrinkOfferedEvent>(gameEvent =>
                {
                    capturedEvent = gameEvent;
                    eventCount++;
                }))
                {
                    fixture.Client.PerformInteraction(fixture.CreateRequest());
                    fixture.Client.PerformInteraction(fixture.CreateRequest());
                }

                Assert.That(eventCount, Is.EqualTo(1));
                Assert.That(capturedEvent.Client, Is.SameAs(fixture.Client));
                Assert.That(capturedEvent.Actor, Is.SameAs(fixture.Actor));
                Assert.That(capturedEvent.IsCorrect, Is.False);
                Assert.That(capturedEvent.OfferedItemId, Is.EqualTo("wrong_visual"));
                Assert.That(fixture.Client.IsLeaving, Is.False);
            }
            finally
            {
                GameEventBus.Reset();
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
        public void MatchingDrinkStateCompletesClientEvenWhenHeldItemIdDiffersFromRequestVisual()
        {
            var fixture = ClientInteractionFixture.Create("request_visual", "coffee_visual");
            var cupPrefab = new GameObject("CupVisual");
            var coffeePrefab = new GameObject("CoffeeVisual");
            var lidPrefab = new GameObject("LidVisual");
            var cupDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();
            var coffeeDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();
            var lidDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();
            var catalog = ScriptableObject.CreateInstance<DrinkVisualCatalog>();

            try
            {
                cupDefinition.SetForTests("cup_visual", cupPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                coffeeDefinition.SetForTests("coffee_visual", coffeePrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                lidDefinition.SetForTests("coffee_lid_visual", lidPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                catalog.SetRulesForTests(
                    new DrinkVisualRule(1, true, false, false, false, DrinkSyrupMatch.Any, cupDefinition),
                    new DrinkVisualRule(2, true, false, true, false, DrinkSyrupMatch.Any, coffeeDefinition),
                    new DrinkVisualRule(3, true, true, true, false, DrinkSyrupMatch.Any, lidDefinition));
                fixture.PlayerHeldItems.SetDrinkVisualCatalogForTests(catalog);
                fixture.PlayerHeldItems.ClearHeldItem();
                Assert.That(fixture.PlayerHeldItems.TryApplyDrinkIngredient(DrinkIngredient.Cup), Is.True);
                Assert.That(fixture.PlayerHeldItems.TryApplyDrinkIngredient(DrinkIngredient.Coffee), Is.True);
                Assert.That(fixture.PlayerHeldItems.TryApplyDrinkIngredient(DrinkIngredient.Lid), Is.True);
                fixture.Client.SetForTests(
                    ClientOrderRequest.CreateDrink(ClientOrderKind.SimpleCoffee, fixture.RequestedDefinition, null),
                    fixture.Client.HandSocket,
                    fixture.Bubble,
                    true,
                    0);

                fixture.Client.PerformInteraction(fixture.CreateRequest());
                fixture.Client.PerformInteraction(fixture.CreateRequest());

                Assert.That(fixture.Client.IsLeaving, Is.True);
                Assert.That(fixture.Client.AcceptedItemId, Is.EqualTo("coffee_lid_visual"));
                Assert.That(fixture.PlayerHeldItems.CurrentDefinition, Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(lidDefinition);
                Object.DestroyImmediate(coffeeDefinition);
                Object.DestroyImmediate(cupDefinition);
                Object.DestroyImmediate(lidPrefab);
                Object.DestroyImmediate(coffeePrefab);
                Object.DestroyImmediate(cupPrefab);
                fixture.Destroy();
            }
        }

        [Test]
        public void CorrectDrinkOfferPublishesAcceptedOfferAndServedEvents()
        {
            var fixture = ClientInteractionFixture.Create("request_visual", "coffee_visual");
            var cupPrefab = new GameObject("CupVisual");
            var coffeePrefab = new GameObject("CoffeeVisual");
            var lidPrefab = new GameObject("LidVisual");
            var cupDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();
            var coffeeDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();
            var lidDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();
            var catalog = ScriptableObject.CreateInstance<DrinkVisualCatalog>();
            ClientDrinkOfferedEvent offerEvent = null;
            ClientOrderServedEvent servedEvent = null;

            try
            {
                GameEventBus.Initialize(new R3EventBus());
                cupDefinition.SetForTests("cup_visual", cupPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                coffeeDefinition.SetForTests("coffee_visual", coffeePrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                lidDefinition.SetForTests("coffee_lid_visual", lidPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                catalog.SetRulesForTests(
                    new DrinkVisualRule(1, true, false, false, false, DrinkSyrupMatch.Any, cupDefinition),
                    new DrinkVisualRule(2, true, false, true, false, DrinkSyrupMatch.Any, coffeeDefinition),
                    new DrinkVisualRule(3, true, true, true, false, DrinkSyrupMatch.Any, lidDefinition));
                fixture.PlayerHeldItems.SetDrinkVisualCatalogForTests(catalog);
                fixture.PlayerHeldItems.ClearHeldItem();
                fixture.PlayerHeldItems.TryApplyDrinkIngredient(DrinkIngredient.Cup);
                fixture.PlayerHeldItems.TryApplyDrinkIngredient(DrinkIngredient.Coffee);
                fixture.PlayerHeldItems.TryApplyDrinkIngredient(DrinkIngredient.Lid);
                fixture.Client.SetForTests(
                    ClientOrderRequest.CreateDrink(ClientOrderKind.SimpleCoffee, fixture.RequestedDefinition, null),
                    fixture.Client.HandSocket,
                    fixture.Bubble,
                    true,
                    0);

                using (GameEventBus.Subscribe<ClientDrinkOfferedEvent>(gameEvent => offerEvent = gameEvent))
                using (GameEventBus.Subscribe<ClientOrderServedEvent>(gameEvent => servedEvent = gameEvent))
                {
                    fixture.Client.PerformInteraction(fixture.CreateRequest());
                    fixture.Client.PerformInteraction(fixture.CreateRequest());
                }

                Assert.That(offerEvent, Is.Not.Null);
                Assert.That(offerEvent.IsCorrect, Is.True);
                Assert.That(offerEvent.OfferedDrinkState, Is.EqualTo(ClientOrderRecipe.CreateRequiredState(ClientOrderKind.SimpleCoffee)));
                Assert.That(servedEvent, Is.Not.Null);
                Assert.That(servedEvent.Client, Is.SameAs(fixture.Client));
                Assert.That(servedEvent.AcceptedItemId, Is.EqualTo("coffee_lid_visual"));
            }
            finally
            {
                GameEventBus.Reset();
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(lidDefinition);
                Object.DestroyImmediate(coffeeDefinition);
                Object.DestroyImmediate(cupDefinition);
                Object.DestroyImmediate(lidPrefab);
                Object.DestroyImmediate(coffeePrefab);
                Object.DestroyImmediate(cupPrefab);
                fixture.Destroy();
            }
        }

        [Test]
        public void ClientDrinkOfferConsoleLoggerWritesOfferResult()
        {
            var listener = new GameObject("Client Drink Offer Logger");
            var clientObject = new GameObject("Client");
            var actor = new GameObject("Player");

            try
            {
                GameEventBus.Initialize(new R3EventBus());
                listener.AddComponent<ClientDrinkOfferConsoleLogger>();
                var client = clientObject.AddComponent<ClientNpc>();
                var request = ClientOrderRequest.CreateDrink(ClientOrderKind.RafWithSyrup1, null, null);
                var offeredState = ClientOrderRecipe.CreateRequiredState(ClientOrderKind.SimpleCoffee);

                LogAssert.Expect(
                    LogType.Log,
                    "[ClientOffer] Result=Wrong | Client=Client | Actor=Player | Requested=RafWithSyrup1 | OfferedItem=bad_coffee | Cup=Yes | Coffee=Yes | Milk=No | Lid=Yes | Syrup=None");

                GameEventBus.Publish(new ClientDrinkOfferedEvent(client, null, actor, request, "bad_coffee", offeredState, false));
            }
            finally
            {
                GameEventBus.Reset();
                Object.DestroyImmediate(actor);
                Object.DestroyImmediate(clientObject);
                Object.DestroyImmediate(listener);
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

        [Test]
        public void SpawnedFrontClientCanBeResolvedAsInteractionTargetAtQueueSlot()
        {
            var fixture = ClientQueueControllerTests.ClientQueueFixture.Create();
            var actor = new GameObject("Player");
            var view = new GameObject("View").transform;

            try
            {
                fixture.Slots[0].position = new Vector3(0f, 0f, 2f);
                fixture.Queue.TrySpawnClient();
                ClientNpc client = fixture.Queue.Clients[0];
                client.transform.position = fixture.Slots[0].position;

                view.SetParent(actor.transform);
                view.position = new Vector3(0f, 1f, 0f);
                view.rotation = Quaternion.identity;
                Physics.SyncTransforms();

                bool found = InteractionTargetResolver.TryResolve(view, actor, 3f, ~0, out InteractionTargetHit hit);

                Assert.That(found, Is.True);
                Assert.That(hit.Target, Is.SameAs(client));
            }
            finally
            {
                Object.DestroyImmediate(actor);
                fixture.Destroy();
            }
        }

        [Test]
        public void AcceptedOrderImmediatelyReleasesQueueSlotForNextClient()
        {
            var fixture = ClientQueueControllerTests.ClientQueueFixture.Create();
            var actor = new GameObject("Player");
            var playerSocket = new GameObject("PlayerHandSocket").transform;
            var heldPrefab = new GameObject("HeldCoffee");
            var heldDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();

            try
            {
                fixture.Slots[0].position = Vector3.zero;
                fixture.Slots[1].position = new Vector3(2f, 0f, 0f);
                playerSocket.SetParent(actor.transform);
                var heldItems = actor.AddComponent<HeldItemController>();
                heldItems.SetSocketForTests(playerSocket);
                heldDefinition.SetForTests("coffee", heldPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                heldItems.SetHeldItem(heldDefinition);

                fixture.Queue.TrySpawnClient();
                fixture.Queue.TrySpawnClient();
                ClientNpc frontClient = fixture.Queue.Clients[0];
                ClientNpc nextClient = fixture.Queue.Clients[1];
                frontClient.transform.position = fixture.Slots[0].position;
                nextClient.transform.position = fixture.Slots[1].position;
                nextClient.SetMovementSpeedForTests(4f);
                nextClient.StartEnteringForTests();
                nextClient.TickForTests(0.016f);

                var request = new InteractionRequest(actor, actor.transform, frontClient, InteractionInputPhase.Performed, 1f);
                frontClient.PerformInteraction(request);
                frontClient.PerformInteraction(request);
                nextClient.TickForTests(0.25f);

                Assert.That(frontClient.IsLeaving, Is.True);
                Assert.That(fixture.Queue.ActiveClientCount, Is.EqualTo(1));
                Assert.That(nextClient.QueueIndex, Is.EqualTo(0));
                Assert.That(nextClient.TargetSlot, Is.EqualTo(fixture.Slots[0]));
                Assert.That(nextClient.transform.position.x, Is.LessThan(2f));
            }
            finally
            {
                Object.DestroyImmediate(actor);
                Object.DestroyImmediate(heldPrefab);
                Object.DestroyImmediate(heldDefinition);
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
