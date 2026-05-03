using System.Collections.Generic;
using Otval.Events;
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
        [SerializeField] private ClientOrderConfig orderConfig;
        [SerializeField] private ClientOrderOption[] orderOptions;
        [SerializeField] private PickupItemDefinition[] orderDefinitions;
        [SerializeField] private ClientSpawnOverrideProfile[] spawnOverrides;
        [SerializeField] private ClientBehaviourOverrideProfile[] behaviourOverrides;
        [SerializeField] private NpcSex clientSex = NpcSex.Any;
        [SerializeField, Min(1)] private int maxQueueSize = 4;
        [SerializeField, Min(1)] private int maxClientsPerLevel = 12;
        [SerializeField, Min(0f)] private float initialSpawnDelay;
        [SerializeField, Min(0.1f)] private float spawnInterval = 8f;
        [SerializeField] private bool spawnAutomatically = true;
        [SerializeField] private UnityEvent doorOpened;

        private readonly List<ClientNpc> clients = new();
        private readonly int[] assignedDrinkOrderCounts = new int[ClientOrderRecipe.KindCount];
        private float nextSpawnTime;
        private int totalSpawnedClientCount;
        private int totalServedClientCount;
        private bool levelCompletedPublished;

        public int ActiveClientCount => clients.Count;
        public int TotalSpawnedClientCount => totalSpawnedClientCount;
        public int TotalServedClientCount => totalServedClientCount;
        public IReadOnlyList<ClientNpc> Clients => clients;
        public ClientOrderConfig OrderConfig => orderConfig;
        public bool HasFreeSlot => clients.Count < EffectiveCapacity;
        public int MaxClientsPerLevel => EffectiveMaxClientsPerLevel;

        private int EffectiveCapacity => Mathf.Min(Mathf.Max(1, maxQueueSize), queueSlots != null ? queueSlots.Length : 0);
        private int EffectiveMaxClientsPerLevel => maxClientsPerLevel <= 0 ? int.MaxValue : maxClientsPerLevel;

        private void OnEnable()
        {
            nextSpawnTime = Time.time + initialSpawnDelay;
        }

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

            if (!ResolveOrder(out ClientOrderRequest orderRequest))
            {
                return false;
            }

            doorOpened?.Invoke();

            Vector3 spawnPosition = spawnPoint != null ? spawnPoint.position : transform.position;
            Quaternion spawnRotation = spawnPoint != null ? spawnPoint.rotation : transform.rotation;
            ClientSpawnOverrideProfile spawnOverride = ResolveSpawnOverride(clients.Count);
            GameObject npcObject = spawnOverride != null
                ? npcPool.RentRandom(spawnOverride.VariantFilter, spawnPosition, spawnRotation)
                : npcPool.RentRandom(clientSex, spawnPosition, spawnRotation);

            if (npcObject == null)
            {
                return false;
            }

            var client = npcObject.GetComponent<ClientNpc>();
            if (client == null)
            {
                client = npcObject.AddComponent<ClientNpc>();
            }

            clients.Add(client);
            int index = clients.Count - 1;
            client.Initialize(this, orderRequest, queueSlots[index], exitPoint, entryPathPoints, exitPathPoints, index, index == 0);
            spawnOverride?.ApplyModifiers(client);
            TrackAssignedOrder(orderRequest);
            totalSpawnedClientCount++;
            return true;
        }

        public void CompleteClientExit(ClientNpc client)
        {
            if (client == null)
            {
                return;
            }

            bool wasQueued = clients.Remove(client);

            npcPool.Return(client.gameObject);

            if (wasQueued)
            {
                RefreshQueueAssignments();
            }
        }

        public bool ApplyBehaviourOverride(ClientBehaviourOverrideProfile profile)
        {
            return profile != null && profile.TryApply(this);
        }

        public int ApplyConfiguredBehaviourOverrides()
        {
            if (behaviourOverrides == null)
            {
                return 0;
            }

            var appliedCount = 0;
            for (var i = 0; i < behaviourOverrides.Length; i++)
            {
                if (ApplyBehaviourOverride(behaviourOverrides[i]))
                {
                    appliedCount++;
                }
            }

            return appliedCount;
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

            if (clients.Remove(client))
            {
                RefreshQueueAssignments();
            }

            client.BeginExit();
            PublishLevelCompletedIfReady();
        }

        internal int RegisterClientServed(ClientNpc client)
        {
            totalServedClientCount++;
            return totalServedClientCount;
        }

        private bool CanSpawnClient()
        {
            return npcPool != null
                && HasFreeSlot
                && totalSpawnedClientCount < EffectiveMaxClientsPerLevel;
        }

        private bool ResolveOrder(out ClientOrderRequest orderRequest)
        {
            if (orderConfig != null
                && orderConfig.TryResolveOrder(totalSpawnedClientCount, EffectiveMaxClientsPerLevel, assignedDrinkOrderCounts, null, out orderRequest))
            {
                return true;
            }

            PickupItemDefinition orderDefinition = null;
            Sprite orderIcon = null;

            if (orderOptions != null)
            {
                for (var i = 0; i < orderOptions.Length; i++)
                {
                    if (orderOptions[i].IsValid)
                    {
                        orderDefinition = orderOptions[i].Item;
                        orderIcon = orderOptions[i].Icon;
                        orderRequest = ClientOrderRequest.CreateLegacy(orderDefinition, orderIcon);
                        return true;
                    }
                }
            }

            if (orderDefinitions != null)
            {
                for (var i = 0; i < orderDefinitions.Length; i++)
                {
                    if (orderDefinitions[i] != null)
                    {
                        orderRequest = ClientOrderRequest.CreateLegacy(orderDefinitions[i], null);
                        return true;
                    }
                }
            }

            orderRequest = default;
            return false;
        }

        private ClientSpawnOverrideProfile ResolveSpawnOverride(int queueIndex)
        {
            if (spawnOverrides == null)
            {
                return null;
            }

            for (var i = 0; i < spawnOverrides.Length; i++)
            {
                if (spawnOverrides[i] != null
                    && spawnOverrides[i].IsMatch(queueIndex, totalSpawnedClientCount, EffectiveMaxClientsPerLevel))
                {
                    return spawnOverrides[i];
                }
            }

            return null;
        }

        private void TrackAssignedOrder(ClientOrderRequest orderRequest)
        {
            if (!orderRequest.HasDrinkState || !ClientOrderRecipe.IsDefined(orderRequest.Kind))
            {
                return;
            }

            assignedDrinkOrderCounts[(int)orderRequest.Kind]++;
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
            initialSpawnDelay = 0f;
            maxClientsPerLevel = 12;
            totalSpawnedClientCount = 0;
            totalServedClientCount = 0;
            levelCompletedPublished = false;
            System.Array.Clear(assignedDrinkOrderCounts, 0, assignedDrinkOrderCounts.Length);
            spawnAutomatically = false;
        }

        public void SetOrderConfigForTests(ClientOrderConfig orderConfig)
        {
            this.orderConfig = orderConfig;
        }

        public void SetPathForTests(Transform[] entryPathPoints, Transform[] exitPathPoints)
        {
            this.entryPathPoints = entryPathPoints;
            this.exitPathPoints = exitPathPoints;
        }

        public void SetMaxClientsPerLevelForTests(int maxClientsPerLevel)
        {
            this.maxClientsPerLevel = Mathf.Max(1, maxClientsPerLevel);
        }

        public void SetBehaviourOverridesForTests(params ClientBehaviourOverrideProfile[] behaviourOverrides)
        {
            this.behaviourOverrides = behaviourOverrides;
        }

        public void SetSpawnOverridesForTests(params ClientSpawnOverrideProfile[] spawnOverrides)
        {
            this.spawnOverrides = spawnOverrides;
        }
#endif

        internal void PublishLevelCompletedIfReady()
        {
            if (levelCompletedPublished
                || HasBlockingActiveClients()
                || totalSpawnedClientCount < EffectiveMaxClientsPerLevel
                || totalServedClientCount < EffectiveMaxClientsPerLevel
                || !GameEventBus.IsInitialized)
            {
                return;
            }

            levelCompletedPublished = true;
            GameEventBus.Publish(new ClientLevelCompletedEvent(this, totalServedClientCount, EffectiveMaxClientsPerLevel));
        }

        private bool HasBlockingActiveClients()
        {
            for (var i = 0; i < clients.Count; i++)
            {
                if (clients[i] != null && !clients[i].IsTimelineControlled)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
