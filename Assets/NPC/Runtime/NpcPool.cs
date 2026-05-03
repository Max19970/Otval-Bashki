using System.Collections.Generic;
using UnityEngine;

namespace Otval.NPC
{
    public sealed class NpcPool : MonoBehaviour
    {
        [SerializeField] private NpcPartCatalog catalog;
        [SerializeField] private NpcPrewarmMode prewarmMode = NpcPrewarmMode.PoolOnly;
        [SerializeField] private int initialPoolSize = 8;
        [SerializeField] private bool growWhenEmpty = true;

        private readonly List<NpcVariantDefinition> variants = new();
        private readonly List<NpcInstance> available = new();
        private readonly HashSet<NpcInstance> rented = new();
        private Transform poolRoot;
        private bool initialized;

        public IReadOnlyList<NpcVariantDefinition> Variants => variants;
        public Transform PoolRoot => EnsurePoolRoot();
        public int AvailableCount => available.Count;
        public int RentedCount => rented.Count;

        private void Awake()
        {
            if (catalog != null)
            {
                Initialize();
            }
        }

        public void Initialize()
        {
            if (initialized)
            {
                return;
            }

            initialized = true;
            variants.Clear();
            available.Clear();
            rented.Clear();

            if (catalog == null)
            {
                Debug.LogWarning("NPC pool has no part catalog assigned.", this);
                return;
            }

            variants.AddRange(NpcVariantCatalogBuilder.Build(catalog, NpcSex.Any));
            Prewarm();
        }

        public GameObject RentRandom(NpcSex sex, Vector3 position, Quaternion rotation)
        {
            Initialize();

            var candidates = GetVariantCandidates(sex);
            if (candidates.Count == 0)
            {
                return null;
            }

            var variant = candidates[Random.Range(0, candidates.Count)];
            return RentVariant(variant, position, rotation);
        }

        public GameObject RentRandom(NpcVariantFilterProfile filter, Vector3 position, Quaternion rotation)
        {
            Initialize();

            var candidates = GetVariantCandidates(filter);
            if (candidates.Count == 0)
            {
                return null;
            }

            var variant = candidates[Random.Range(0, candidates.Count)];
            return RentVariant(variant, position, rotation);
        }

        public GameObject RentVariant(NpcVariantDefinition variant, Vector3 position, Quaternion rotation)
        {
            Initialize();

            var instance = TakeAvailableInstance();
            if (instance == null)
            {
                if (!growWhenEmpty)
                {
                    return null;
                }

                instance = CreatePooledInstance();
                available.Remove(instance);
            }

            instance.transform.SetParent(null, true);
            instance.transform.SetPositionAndRotation(position, rotation);
            instance.ApplyVariant(variant);
            instance.MarkRented();
            rented.Add(instance);
            return instance.gameObject;
        }

        public void Return(GameObject npc)
        {
            if (npc == null || !npc.TryGetComponent(out NpcInstance instance))
            {
                return;
            }

            if (!rented.Remove(instance) && available.Contains(instance))
            {
                return;
            }

            instance.transform.SetParent(PoolRoot, false);
            instance.MarkReturned();
            if (!available.Contains(instance))
            {
                available.Add(instance);
            }
        }

        public void SetForTests(NpcPartCatalog partCatalog, NpcPrewarmMode mode, int poolSize, bool canGrow)
        {
            catalog = partCatalog;
            prewarmMode = mode;
            initialPoolSize = poolSize;
            growWhenEmpty = canGrow;
        }

        private void Prewarm()
        {
            switch (prewarmMode)
            {
                case NpcPrewarmMode.Lazy:
                    return;
                case NpcPrewarmMode.AllVariants:
                    foreach (var variant in variants)
                    {
                        var instance = CreatePooledInstance();
                        instance.ApplyVariant(variant);
                    }

                    return;
                default:
                    for (var index = 0; index < Mathf.Max(0, initialPoolSize); index++)
                    {
                        CreatePooledInstance();
                    }

                    return;
            }
        }

        private List<NpcVariantDefinition> GetVariantCandidates(NpcSex sex)
        {
            if (sex == NpcSex.Any)
            {
                return new List<NpcVariantDefinition>(variants);
            }

            var candidates = new List<NpcVariantDefinition>();
            foreach (var variant in variants)
            {
                if (variant.Sex == sex)
                {
                    candidates.Add(variant);
                }
            }

            return candidates;
        }

        private List<NpcVariantDefinition> GetVariantCandidates(NpcVariantFilterProfile filter)
        {
            if (filter == null)
            {
                return new List<NpcVariantDefinition>(variants);
            }

            var candidates = new List<NpcVariantDefinition>();
            foreach (var variant in variants)
            {
                if (filter.IsMatch(variant))
                {
                    candidates.Add(variant);
                }
            }

            return candidates;
        }

        private NpcInstance TakeAvailableInstance()
        {
            if (available.Count == 0)
            {
                return null;
            }

            var lastIndex = available.Count - 1;
            var instance = available[lastIndex];
            available.RemoveAt(lastIndex);
            return instance;
        }

        private NpcInstance CreatePooledInstance()
        {
            var instanceObject = new GameObject("NPC Instance");
            instanceObject.transform.SetParent(PoolRoot, false);
            var instance = instanceObject.AddComponent<NpcInstance>();
            instance.MarkReturned();
            available.Add(instance);
            return instance;
        }

        private Transform EnsurePoolRoot()
        {
            if (poolRoot != null)
            {
                return poolRoot;
            }

            var existing = transform.Find("NPC Pool Root");
            if (existing != null)
            {
                poolRoot = existing;
                return poolRoot;
            }

            var rootObject = new GameObject("NPC Pool Root");
            poolRoot = rootObject.transform;
            poolRoot.SetParent(transform, false);
            return poolRoot;
        }
    }
}
