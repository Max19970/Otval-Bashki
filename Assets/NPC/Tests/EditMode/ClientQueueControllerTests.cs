using NUnit.Framework;
using Otval.Interaction;
using UnityEngine;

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

            public static ClientQueueFixture Create()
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
                catalog.SetForTests(new[] { body }, new[] { head }, new[] { body }, new[] { head });
                pool.SetForTests(catalog, NpcPrewarmMode.PoolOnly, 4, false);
                pool.Initialize();

                var coffee = ScriptableObject.CreateInstance<PickupItemDefinition>();
                coffee.SetForTests("coffee", new GameObject("Coffee"), Vector3.zero, Vector3.zero, Vector3.one, true, true);

                var queue = queueObject.AddComponent<ClientQueueController>();
                queue.SetForTests(pool, spawnPoint, exitPoint, slots, new[] { coffee }, 4);

                return new ClientQueueFixture(root, pool, queue, slots, new[] { body, head, coffee.HeldItemPrefab }, new[] { coffee });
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
