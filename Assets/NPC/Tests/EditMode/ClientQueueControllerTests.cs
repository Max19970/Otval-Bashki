using NUnit.Framework;
using Otval.Events;
using Otval.Interaction;
using UnityEngine;
using UnityEngine.TestTools;

namespace Otval.NPC.Tests
{
    public sealed class ClientQueueControllerTests
    {
        [Test]
        public void TrySpawnClientStopsAtConfiguredCapacity()
        {
            var fixture = ClientQueueFixture.Create();

            try
            {
                Assert.That(fixture.Queue.TrySpawnClient(), Is.True);
                Assert.That(fixture.Queue.TrySpawnClient(), Is.True);
                Assert.That(fixture.Queue.TrySpawnClient(), Is.True);
                Assert.That(fixture.Queue.TrySpawnClient(), Is.True);
                Assert.That(fixture.Queue.TrySpawnClient(), Is.False);

                Assert.That(fixture.Queue.ActiveClientCount, Is.EqualTo(4));
                Assert.That(fixture.Pool.RentedCount, Is.EqualTo(4));
                Assert.That(fixture.Queue.Clients[0].QueueIndex, Is.EqualTo(0));
                Assert.That(fixture.Queue.Clients[3].QueueIndex, Is.EqualTo(3));
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void CompletingFrontClientCompactsRemainingClients()
        {
            var fixture = ClientQueueFixture.Create();

            try
            {
                fixture.Queue.TrySpawnClient();
                fixture.Queue.TrySpawnClient();
                fixture.Queue.TrySpawnClient();
                ClientNpc frontClient = fixture.Queue.Clients[0];
                ClientNpc secondClient = fixture.Queue.Clients[1];
                ClientNpc thirdClient = fixture.Queue.Clients[2];

                fixture.Queue.CompleteClientExit(frontClient);

                Assert.That(fixture.Queue.ActiveClientCount, Is.EqualTo(2));
                Assert.That(fixture.Pool.RentedCount, Is.EqualTo(2));
                Assert.That(fixture.Pool.AvailableCount, Is.EqualTo(2));
                Assert.That(secondClient.QueueIndex, Is.EqualTo(0));
                Assert.That(thirdClient.QueueIndex, Is.EqualTo(1));
                Assert.That(secondClient.TargetSlot, Is.EqualTo(fixture.Slots[0]));
                Assert.That(thirdClient.TargetSlot, Is.EqualTo(fixture.Slots[1]));
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void TrySpawnClientUsesOrderFromScriptableConfig()
        {
            var fixture = ClientQueueFixture.CreateWithoutOrders();
            var teaPrefab = new GameObject("Tea");
            var tea = ScriptableObject.CreateInstance<PickupItemDefinition>();
            var config = ScriptableObject.CreateInstance<ClientOrderConfig>();

            try
            {
                tea.SetForTests("tea", teaPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                config.SetForTests(new[] { new ClientOrderOption(tea, null) });
                fixture.Queue.SetOrderConfigForTests(config);

                Assert.That(fixture.Queue.TrySpawnClient(), Is.True);
                Assert.That(fixture.Queue.Clients[0].RequestedItemId, Is.EqualTo("tea"));
            }
            finally
            {
                Object.DestroyImmediate(config);
                Object.DestroyImmediate(tea);
                Object.DestroyImmediate(teaPrefab);
                fixture.Destroy();
            }
        }

        [Test]
        public void TrySpawnClientStopsAfterConfiguredLevelClientLimit()
        {
            var fixture = ClientQueueFixture.Create();

            try
            {
                fixture.Queue.SetMaxClientsPerLevelForTests(2);

                Assert.That(fixture.Queue.TrySpawnClient(), Is.True);
                Assert.That(fixture.Queue.TrySpawnClient(), Is.True);
                Assert.That(fixture.Queue.TrySpawnClient(), Is.False);
                Assert.That(fixture.Queue.TotalSpawnedClientCount, Is.EqualTo(2));
                Assert.That(fixture.Queue.ActiveClientCount, Is.EqualTo(2));
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void SpawnOverrideCanForceFinalClientVariant()
        {
            var fixture = ClientQueueFixture.CreateWithTwoMaleHeads();
            var spawnOverride = ScriptableObject.CreateInstance<ClientSpawnOverrideProfile>();
            var finalClientCondition = ScriptableObject.CreateInstance<FinalClientSpawnCondition>();
            var variantFilter = ScriptableObject.CreateInstance<NpcVariantFilterProfile>();
            var sexCondition = ScriptableObject.CreateInstance<NpcSexVariantCondition>();
            var headCondition = ScriptableObject.CreateInstance<NpcHeadPartVariantCondition>();

            try
            {
                fixture.Queue.SetMaxClientsPerLevelForTests(2);
                sexCondition.SetForTests(NpcSex.Male);
                headCondition.SetPrefabForTests(fixture.MaleHeadB);
                variantFilter.SetConditionsForTests(sexCondition, headCondition);
                spawnOverride.SetForTests(variantFilter, finalClientCondition);
                fixture.Queue.SetSpawnOverridesForTests(spawnOverride);

                Assert.That(fixture.Queue.TrySpawnClient(), Is.True);
                Assert.That(fixture.Queue.TrySpawnClient(), Is.True);

                NpcInstance finalInstance = fixture.Queue.Clients[1].GetComponent<NpcInstance>();
                Assert.That(finalInstance.CurrentVariant.Sex, Is.EqualTo(NpcSex.Male));
                Assert.That(finalInstance.CurrentVariant.HeadPrefab, Is.SameAs(fixture.MaleHeadB));
            }
            finally
            {
                Object.DestroyImmediate(spawnOverride);
                Object.DestroyImmediate(finalClientCondition);
                Object.DestroyImmediate(variantFilter);
                Object.DestroyImmediate(sexCondition);
                Object.DestroyImmediate(headCondition);
                fixture.Destroy();
            }
        }

        [Test]
        public void ServingFinalClientPublishesLevelCompletedEvent()
        {
            var fixture = ClientQueueFixture.Create();
            var actor = new GameObject("Player");
            var socket = new GameObject("PlayerHandSocket").transform;
            var heldPrefab = new GameObject("HeldCoffee");
            var heldDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();
            ClientLevelCompletedEvent capturedEvent = null;

            try
            {
                GameEventBus.Initialize(new R3EventBus());
                socket.SetParent(actor.transform);
                var heldItems = actor.AddComponent<HeldItemController>();
                heldItems.SetSocketForTests(socket);
                heldDefinition.SetForTests("coffee", heldPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                heldItems.SetHeldItem(heldDefinition);
                fixture.Queue.SetMaxClientsPerLevelForTests(1);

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
                Assert.That(fixture.Queue.ActiveClientCount, Is.EqualTo(0));
            }
            finally
            {
                GameEventBus.Reset();
                Object.DestroyImmediate(heldDefinition);
                Object.DestroyImmediate(heldPrefab);
                Object.DestroyImmediate(actor);
                fixture.Destroy();
            }
        }

        [Test]
        public void ClientLevelProgressConsoleLoggerWritesServedAndCompletedEvents()
        {
            var listener = new GameObject("Client Level Progress Logger");
            var queueObject = new GameObject("ClientQueue");
            var clientObject = new GameObject("Client");

            try
            {
                GameEventBus.Initialize(new R3EventBus());
                listener.AddComponent<ClientLevelProgressConsoleLogger>();
                var queue = queueObject.AddComponent<ClientQueueController>();
                var client = clientObject.AddComponent<ClientNpc>();
                var request = ClientOrderRequest.CreateDrink(ClientOrderKind.CoffeeWithMilk, null, null);

                LogAssert.Expect(
                    LogType.Log,
                    "[ClientOrder] Served | Client=Client | Requested=CoffeeWithMilk | AcceptedItem=coffee_milk | Served=2/3");
                LogAssert.Expect(
                    LogType.Log,
                    "[ClientLevel] Completed | Served=3/3");

                GameEventBus.Publish(new ClientOrderServedEvent(client, queue, request, "coffee_milk", 2, 3));
                GameEventBus.Publish(new ClientLevelCompletedEvent(queue, 3, 3));
            }
            finally
            {
                GameEventBus.Reset();
                Object.DestroyImmediate(clientObject);
                Object.DestroyImmediate(queueObject);
                Object.DestroyImmediate(listener);
            }
        }

        internal sealed class ClientQueueFixture
        {
            private readonly GameObject[] parts;
            private readonly PickupItemDefinition[] orders;

            private ClientQueueFixture(
                GameObject root,
                NpcPool pool,
                ClientQueueController queue,
                Transform[] slots,
                GameObject[] parts,
                PickupItemDefinition[] orders)
            {
                Root = root;
                Pool = pool;
                Queue = queue;
                Slots = slots;
                this.parts = parts;
                this.orders = orders;
            }

            public GameObject Root { get; }
            public NpcPool Pool { get; }
            public ClientQueueController Queue { get; }
            public Transform[] Slots { get; }
            public GameObject MaleHeadB => parts.Length > 2 ? parts[2] : null;

            public static ClientQueueFixture Create()
            {
                return Create(true);
            }

            public static ClientQueueFixture CreateWithTwoMaleHeads()
            {
                return Create(true, true);
            }

            public static ClientQueueFixture CreateWithoutOrders()
            {
                return Create(false);
            }

            private static ClientQueueFixture Create(bool includeDefaultOrder)
            {
                return Create(includeDefaultOrder, false);
            }

            private static ClientQueueFixture Create(bool includeDefaultOrder, bool twoMaleHeads)
            {
                var root = new GameObject("Client Queue Fixture");
                var poolObject = new GameObject("NpcPool");
                poolObject.transform.SetParent(root.transform);
                var queueObject = new GameObject("ClientQueue");
                queueObject.transform.SetParent(root.transform);
                var spawnPoint = new GameObject("SpawnPoint").transform;
                var exitPoint = new GameObject("ExitPoint").transform;
                spawnPoint.SetParent(root.transform);
                exitPoint.SetParent(root.transform);

                var slots = new Transform[4];
                for (var i = 0; i < slots.Length; i++)
                {
                    slots[i] = new GameObject("QueueSlot" + i).transform;
                    slots[i].SetParent(root.transform);
                    slots[i].position = new Vector3(i, 0f, 0f);
                }

                var pool = poolObject.AddComponent<NpcPool>();
                var catalog = ScriptableObject.CreateInstance<NpcPartCatalog>();
                var body = new GameObject("Body");
                var head = new GameObject("Head");
                var secondHead = new GameObject("SecondHead");
                catalog.SetForTests(new[] { body }, twoMaleHeads ? new[] { head, secondHead } : new[] { head }, new[] { body }, new[] { head });
                pool.SetForTests(catalog, NpcPrewarmMode.PoolOnly, 4, false);
                pool.Initialize();

                PickupItemDefinition coffee = null;
                GameObject coffeePrefab = null;

                if (includeDefaultOrder)
                {
                    coffee = ScriptableObject.CreateInstance<PickupItemDefinition>();
                    coffeePrefab = new GameObject("Coffee");
                    coffee.SetForTests("coffee", coffeePrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                }

                var queue = queueObject.AddComponent<ClientQueueController>();
                queue.SetForTests(pool, spawnPoint, exitPoint, slots, includeDefaultOrder ? new[] { coffee } : System.Array.Empty<PickupItemDefinition>(), 4);

                return new ClientQueueFixture(
                    root,
                    pool,
                    queue,
                    slots,
                    includeDefaultOrder ? new[] { body, head, secondHead, coffeePrefab } : new[] { body, head, secondHead },
                    includeDefaultOrder ? new[] { coffee } : System.Array.Empty<PickupItemDefinition>());
            }

            public void Destroy()
            {
                Object.DestroyImmediate(Root);

                for (var i = 0; i < parts.Length; i++)
                {
                    Object.DestroyImmediate(parts[i]);
                }

                for (var i = 0; i < orders.Length; i++)
                {
                    Object.DestroyImmediate(orders[i]);
                }
            }
        }
    }
}
