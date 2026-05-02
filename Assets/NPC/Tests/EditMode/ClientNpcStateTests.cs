using NUnit.Framework;
using UnityEngine;

namespace Otval.NPC.Tests
{
    public sealed class ClientNpcStateTests
    {
        [Test]
        public void ClientMovesTowardAssignedQueueSlot()
        {
            var fixture = ClientQueueControllerTests.ClientQueueFixture.Create();

            try
            {
                fixture.Queue.TrySpawnClient();
                ClientNpc client = fixture.Queue.Clients[0];
                client.transform.position = Vector3.zero;
                fixture.Slots[0].position = new Vector3(2f, 0f, 0f);
                client.SetMovementSpeedForTests(4f);
                client.StartEnteringForTests();

                client.TickForTests(0.25f);

                Assert.That(client.transform.position.x, Is.GreaterThan(0f));
                Assert.That(client.transform.position.x, Is.LessThanOrEqualTo(1f));
                Assert.That(client.IsLeaving, Is.False);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void ClientMovementKeepsCurrentHeightWhenQueueSlotHasDifferentY()
        {
            var fixture = ClientQueueControllerTests.ClientQueueFixture.Create();

            try
            {
                fixture.Queue.TrySpawnClient();
                ClientNpc client = fixture.Queue.Clients[0];
                client.transform.position = new Vector3(0f, 1.25f, 0f);
                fixture.Slots[0].position = new Vector3(0f, 9f, 2f);
                client.SetMovementSpeedForTests(4f);
                client.StartEnteringForTests();

                client.TickForTests(0.25f);

                Assert.That(client.transform.position.y, Is.EqualTo(1.25f));
                Assert.That(client.transform.position.z, Is.GreaterThan(0f));
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void ClientFollowsEntryPathBeforeQueueSlot()
        {
            var fixture = ClientQueueControllerTests.ClientQueueFixture.Create();
            var entryPointObject = new GameObject("EntryPoint");

            try
            {
                Transform entryPoint = entryPointObject.transform;
                entryPoint.SetParent(fixture.Root.transform);
                entryPoint.position = new Vector3(0f, 0f, 2f);
                fixture.Slots[0].position = new Vector3(2f, 0f, 2f);
                fixture.Queue.SetPathForTests(new[] { entryPoint }, System.Array.Empty<Transform>());

                fixture.Queue.TrySpawnClient();
                ClientNpc client = fixture.Queue.Clients[0];
                client.transform.position = Vector3.zero;
                client.SetMovementSpeedForTests(1f);
                client.StartEnteringForTests();

                client.TickForTests(1f);

                Assert.That(client.transform.position.x, Is.EqualTo(0f).Within(0.001f));
                Assert.That(client.transform.position.z, Is.EqualTo(1f).Within(0.001f));
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void ClientFacesCurrentPathTargetWhileMoving()
        {
            var fixture = ClientQueueControllerTests.ClientQueueFixture.Create();
            var entryPointObject = new GameObject("EntryPoint");

            try
            {
                Transform entryPoint = entryPointObject.transform;
                entryPoint.SetParent(fixture.Root.transform);
                entryPoint.position = new Vector3(0f, 0f, 2f);
                fixture.Queue.SetPathForTests(new[] { entryPoint }, System.Array.Empty<Transform>());

                fixture.Queue.TrySpawnClient();
                ClientNpc client = fixture.Queue.Clients[0];
                client.transform.position = Vector3.zero;
                client.transform.rotation = Quaternion.identity;
                client.SetMovementSpeedForTests(1f);
                client.StartEnteringForTests();

                client.TickForTests(0.25f);

                Assert.That(Vector3.Dot(client.transform.forward, Vector3.forward), Is.GreaterThan(0.99f));
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void ClientUsesQueueSlotRotationOnlyAfterReachingSlot()
        {
            var fixture = ClientQueueControllerTests.ClientQueueFixture.Create();

            try
            {
                fixture.Slots[0].position = new Vector3(0f, 0f, 2f);
                fixture.Slots[0].rotation = Quaternion.Euler(0f, 90f, 0f);
                fixture.Queue.TrySpawnClient();
                ClientNpc client = fixture.Queue.Clients[0];
                client.transform.position = Vector3.zero;
                client.transform.rotation = Quaternion.identity;
                client.SetMovementSpeedForTests(1f);
                client.StartEnteringForTests();

                client.TickForTests(0.25f);

                Assert.That(Vector3.Dot(client.transform.forward, Vector3.forward), Is.GreaterThan(0.99f));

                client.TickForTests(5f);

                Assert.That(Vector3.Dot(client.transform.forward, Vector3.right), Is.GreaterThan(0.99f));
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void LeavingClientMovesToExitAndReturnsToPool()
        {
            var fixture = ClientQueueControllerTests.ClientQueueFixture.Create();

            try
            {
                fixture.Queue.TrySpawnClient();
                ClientNpc client = fixture.Queue.Clients[0];
                client.transform.position = Vector3.zero;
                client.SetMovementSpeedForTests(4f);
                client.BeginExit();
                client.TickForTests(1f);

                Assert.That(fixture.Queue.ActiveClientCount, Is.EqualTo(0));
                Assert.That(fixture.Pool.RentedCount, Is.EqualTo(0));
                Assert.That(fixture.Pool.AvailableCount, Is.EqualTo(4));
            }
            finally
            {
                fixture.Destroy();
            }
        }
    }
}
