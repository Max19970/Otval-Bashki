using System.Collections.Generic;
using Otval.Interaction;
using UnityEngine;
using UnityEngine.Events;

namespace Otval.NPC
{
    [DisallowMultipleComponent]
    public sealed class ClientQueueController : MonoBehaviour
    {
        [SerializeField] private NpcPool npcPool;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Transform exitPoint;
        [SerializeField] private Transform[] entryPathPoints;
        [SerializeField] private Transform[] exitPathPoints;
        [SerializeField] private Transform[] queueSlots = new Transform[4];
        [SerializeField] private ClientOrderOption[] orderOptions;
        [SerializeField] private PickupItemDefinition[] orderDefinitions;
        [SerializeField] private NpcSex clientSex = NpcSex.Any;
        [SerializeField, Min(1)] private int maxQueueSize = 4;
        [SerializeField, Min(0.1f)] private float spawnInterval = 8f;
        [SerializeField] private bool spawnAutomatically = true;
        [SerializeField] private UnityEvent doorOpened;

        private readonly List<ClientNpc> clients = new();
        private float nextSpawnTime;

        public int ActiveClientCount => clients.Count;
        public IReadOnlyList<ClientNpc> Clients => clients;
        public bool HasFreeSlot => clients.Count < EffectiveCapacity;

        private int EffectiveCapacity => Mathf.Min(Mathf.Max(1, maxQueueSize), queueSlots != null ? queueSlots.Length : 0);

        private void Update()
        {
            if (!spawnAutomatically || Time.time < nextSpawnTime)
            {
                return;
            }

            if (TrySpawnClient())
            {
                nextSpawnTime = Time.time + spawnInterval;
            }
        }

        public bool TrySpawnClient()
        {
            if (!CanSpawnClient())
            {
                return false;
            }

            doorOpened?.Invoke();

            Vector3 spawnPosition = spawnPoint != null ? spawnPoint.position : transform.position;
            Quaternion spawnRotation = spawnPoint != null ? spawnPoint.rotation : transform.rotation;
            GameObject npcObject = npcPool.RentRandom(clientSex, spawnPosition, spawnRotation);

            if (npcObject == null)
            {
                return false;
            }

            ResolveOrder(out PickupItemDefinition orderDefinition, out Sprite orderIcon);

            var client = npcObject.GetComponent<ClientNpc>();
            if (client == null)
            {
                client = npcObject.AddComponent<ClientNpc>();
            }

            clients.Add(client);
            int index = clients.Count - 1;
            client.Initialize(this, orderDefinition, orderIcon, queueSlots[index], exitPoint, entryPathPoints, exitPathPoints, index, index == 0);
            return true;
        }

        public void CompleteClientExit(ClientNpc client)
        {
            if (client == null)
            {
                return;
            }

            if (!clients.Remove(client))
            {
                return;
            }

            npcPool.Return(client.gameObject);
            RefreshQueueAssignments();
        }

        internal bool IsFrontClient(ClientNpc client)
        {
            return clients.Count > 0 && clients[0] == client;
        }

        internal void NotifyClientLeaving(ClientNpc client)
        {
            if (client == null)
            {
                return;
            }

            client.BeginExit();
        }

        private bool CanSpawnClient()
        {
            return npcPool != null
                && HasFreeSlot
                && ResolveOrderDefinition() != null;
        }

        private PickupItemDefinition ResolveOrderDefinition()
        {
            ResolveOrder(out PickupItemDefinition orderDefinition, out _);
            return orderDefinition;
        }

        private void ResolveOrder(out PickupItemDefinition orderDefinition, out Sprite orderIcon)
        {
            if (orderDefinitions == null || orderDefinitions.Length == 0)
            {
                orderDefinition = null;
                orderIcon = null;
            }
            else
            {
                orderDefinition = null;
                orderIcon = null;
            }

            if (orderOptions != null)
            {
                for (var i = 0; i < orderOptions.Length; i++)
                {
                    if (orderOptions[i].Item != null)
                    {
                        orderDefinition = orderOptions[i].Item;
                        orderIcon = orderOptions[i].Icon;
                        return;
                    }
                }
            }

            if (orderDefinitions == null)
            {
                return;
            }

            for (var i = 0; i < orderDefinitions.Length; i++)
            {
                if (orderDefinitions[i] != null)
                {
                    orderDefinition = orderDefinitions[i];
                    return;
                }
            }
        }

        private void RefreshQueueAssignments()
        {
            for (var i = 0; i < clients.Count; i++)
            {
                clients[i].AssignQueuePosition(i, queueSlots[i], i == 0);
            }
        }

#if UNITY_EDITOR
        public void SetForTests(
            NpcPool npcPool,
            Transform spawnPoint,
            Transform exitPoint,
            Transform[] queueSlots,
            PickupItemDefinition[] orderDefinitions,
            int maxQueueSize)
        {
            this.npcPool = npcPool;
            this.spawnPoint = spawnPoint;
            this.exitPoint = exitPoint;
            this.queueSlots = queueSlots;
            this.orderDefinitions = orderDefinitions;
            this.maxQueueSize = maxQueueSize;
            spawnAutomatically = false;
        }

        public void SetPathForTests(Transform[] entryPathPoints, Transform[] exitPathPoints)
        {
            this.entryPathPoints = entryPathPoints;
            this.exitPathPoints = exitPathPoints;
        }
#endif
    }
}
