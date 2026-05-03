using NUnit.Framework;
using UnityEngine;

namespace Otval.NPC.Tests
{
    public sealed class NpcPoolTests
    {
        [Test]
        public void PoolOnlyPrewarmsConfiguredInstanceCount()
        {
            var fixture = NpcPoolFixture.Create(twoMaleVariants: true);

            try
            {
                fixture.Pool.SetForTests(fixture.Catalog, NpcPrewarmMode.PoolOnly, 1, true);
                fixture.Pool.Initialize();

                Assert.That(fixture.Pool.Variants, Has.Count.EqualTo(3));
                Assert.That(fixture.Pool.AvailableCount, Is.EqualTo(1));
                Assert.That(fixture.Pool.RentedCount, Is.EqualTo(0));
                Assert.That(fixture.Pool.PoolRoot.childCount, Is.EqualTo(1));
                Assert.That(fixture.Pool.PoolRoot.GetChild(0).gameObject.activeSelf, Is.False);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void AllVariantsPrewarmsOneInstancePerGeneratedVariant()
        {
            var fixture = NpcPoolFixture.Create(twoMaleVariants: true);

            try
            {
                fixture.Pool.SetForTests(fixture.Catalog, NpcPrewarmMode.AllVariants, 0, true);
                fixture.Pool.Initialize();

                Assert.That(fixture.Pool.Variants, Has.Count.EqualTo(3));
                Assert.That(fixture.Pool.AvailableCount, Is.EqualTo(3));
                Assert.That(fixture.Pool.PoolRoot.childCount, Is.EqualTo(3));
                Assert.That(fixture.Pool.PoolRoot.GetChild(0).GetComponent<NpcInstance>().HasVariant, Is.True);
                Assert.That(fixture.Pool.PoolRoot.GetChild(1).GetComponent<NpcInstance>().HasVariant, Is.True);
                Assert.That(fixture.Pool.PoolRoot.GetChild(2).GetComponent<NpcInstance>().HasVariant, Is.True);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void RentRandomActivatesPositionsAndAppliesMatchingVariant()
        {
            var fixture = NpcPoolFixture.Create(twoMaleVariants: false);

            try
            {
                fixture.Pool.SetForTests(fixture.Catalog, NpcPrewarmMode.PoolOnly, 1, true);
                fixture.Pool.Initialize();
                var position = new Vector3(3f, 1f, -2f);
                var rotation = Quaternion.Euler(0f, 45f, 0f);

                var rented = fixture.Pool.RentRandom(NpcSex.Male, position, rotation);
                var instance = rented.GetComponent<NpcInstance>();

                Assert.That(rented, Is.Not.Null);
                Assert.That(rented.activeSelf, Is.True);
                Assert.That(rented.transform.position, Is.EqualTo(position));
                Assert.That(Quaternion.Angle(rented.transform.rotation, rotation), Is.LessThan(0.01f));
                Assert.That(instance.IsRented, Is.True);
                Assert.That(instance.HasVariant, Is.True);
                Assert.That(instance.CurrentVariant.Sex, Is.EqualTo(NpcSex.Male));
                Assert.That(fixture.Pool.AvailableCount, Is.EqualTo(0));
                Assert.That(fixture.Pool.RentedCount, Is.EqualTo(1));
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void ReturnDisablesRentedNpcAndMakesItAvailableAgain()
        {
            var fixture = NpcPoolFixture.Create(twoMaleVariants: false);

            try
            {
                fixture.Pool.SetForTests(fixture.Catalog, NpcPrewarmMode.PoolOnly, 1, true);
                fixture.Pool.Initialize();
                var rented = fixture.Pool.RentRandom(NpcSex.Male, Vector3.one, Quaternion.identity);

                fixture.Pool.Return(rented);

                Assert.That(rented.activeSelf, Is.False);
                Assert.That(rented.transform.parent, Is.EqualTo(fixture.Pool.PoolRoot));
                Assert.That(rented.GetComponent<NpcInstance>().IsRented, Is.False);
                Assert.That(fixture.Pool.AvailableCount, Is.EqualTo(1));
                Assert.That(fixture.Pool.RentedCount, Is.EqualTo(0));
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void RentRandomReturnsNullWhenPoolIsEmptyAndGrowthIsDisabled()
        {
            var fixture = NpcPoolFixture.Create(twoMaleVariants: false);

            try
            {
                fixture.Pool.SetForTests(fixture.Catalog, NpcPrewarmMode.PoolOnly, 1, false);
                fixture.Pool.Initialize();

                var first = fixture.Pool.RentRandom(NpcSex.Male, Vector3.zero, Quaternion.identity);
                var second = fixture.Pool.RentRandom(NpcSex.Male, Vector3.zero, Quaternion.identity);

                Assert.That(first, Is.Not.Null);
                Assert.That(second, Is.Null);
                Assert.That(fixture.Pool.AvailableCount, Is.EqualTo(0));
                Assert.That(fixture.Pool.RentedCount, Is.EqualTo(1));
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void LazyModeCreatesNoInstancesUntilRentAndCanGrowOnDemand()
        {
            var fixture = NpcPoolFixture.Create(twoMaleVariants: false);

            try
            {
                fixture.Pool.SetForTests(fixture.Catalog, NpcPrewarmMode.Lazy, 5, true);
                fixture.Pool.Initialize();

                Assert.That(fixture.Pool.AvailableCount, Is.EqualTo(0));
                Assert.That(fixture.Pool.PoolRoot.childCount, Is.EqualTo(0));

                var rented = fixture.Pool.RentRandom(NpcSex.Female, Vector3.zero, Quaternion.identity);

                Assert.That(rented, Is.Not.Null);
                Assert.That(rented.GetComponent<NpcInstance>().CurrentVariant.Sex, Is.EqualTo(NpcSex.Female));
                Assert.That(fixture.Pool.AvailableCount, Is.EqualTo(0));
                Assert.That(fixture.Pool.RentedCount, Is.EqualTo(1));
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void RentRandomWithFilterAppliesRequiredSexAndHeadPrefab()
        {
            var fixture = NpcPoolFixture.Create(twoMaleVariants: true);
            var filter = ScriptableObject.CreateInstance<NpcVariantFilterProfile>();
            var sexCondition = ScriptableObject.CreateInstance<NpcSexVariantCondition>();
            var headCondition = ScriptableObject.CreateInstance<NpcHeadPartVariantCondition>();

            try
            {
                fixture.Pool.SetForTests(fixture.Catalog, NpcPrewarmMode.PoolOnly, 1, true);
                fixture.Pool.Initialize();
                sexCondition.SetForTests(NpcSex.Male);
                headCondition.SetPrefabForTests(fixture.MaleHeadB);
                filter.SetConditionsForTests(sexCondition, headCondition);

                GameObject rented = fixture.Pool.RentRandom(filter, Vector3.zero, Quaternion.identity);
                NpcInstance instance = rented.GetComponent<NpcInstance>();

                Assert.That(rented, Is.Not.Null);
                Assert.That(instance.CurrentVariant.Sex, Is.EqualTo(NpcSex.Male));
                Assert.That(instance.CurrentVariant.HeadPrefab, Is.SameAs(fixture.MaleHeadB));
            }
            finally
            {
                Object.DestroyImmediate(filter);
                Object.DestroyImmediate(headCondition);
                Object.DestroyImmediate(sexCondition);
                fixture.Destroy();
            }
        }

        private sealed class NpcPoolFixture
        {
            private readonly GameObject[] parts;

            private NpcPoolFixture(GameObject root, NpcPool pool, NpcPartCatalog catalog, GameObject[] parts)
            {
                Root = root;
                Pool = pool;
                Catalog = catalog;
                this.parts = parts;
            }

            public GameObject Root { get; }
            public NpcPool Pool { get; }
            public NpcPartCatalog Catalog { get; }
            public GameObject MaleHeadB => parts[2];

            public static NpcPoolFixture Create(bool twoMaleVariants)
            {
                var root = new GameObject("NpcPool");
                var pool = root.AddComponent<NpcPool>();
                var catalog = ScriptableObject.CreateInstance<NpcPartCatalog>();
                var maleBody = new GameObject("MaleBody");
                var maleHeadA = new GameObject("MaleHeadA");
                var maleHeadB = new GameObject("MaleHeadB");
                var femaleBody = new GameObject("FemaleBody");
                var femaleHead = new GameObject("FemaleHead");
                var maleHeads = twoMaleVariants ? new[] { maleHeadA, maleHeadB } : new[] { maleHeadA };
                catalog.SetForTests(new[] { maleBody }, maleHeads, new[] { femaleBody }, new[] { femaleHead });

                return new NpcPoolFixture(root, pool, catalog, new[] { maleBody, maleHeadA, maleHeadB, femaleBody, femaleHead });
            }

            public void Destroy()
            {
                Object.DestroyImmediate(Root);
                Object.DestroyImmediate(Catalog);
                foreach (var part in parts)
                {
                    Object.DestroyImmediate(part);
                }
            }
        }
    }
}
