using NUnit.Framework;
using UnityEngine;

namespace Otval.NPC.Tests
{
    public sealed class NpcVariantPreviewSpawnerTests
    {
        [Test]
        public void SpawnAllCreatesEveryVariantInSingleRow()
        {
            var fixture = PreviewFixture.Create();

            try
            {
                fixture.Catalog.SetForTests(
                    new[] { fixture.MaleBodyA, fixture.MaleBodyB },
                    new[] { fixture.MaleHead },
                    new[] { fixture.FemaleBody },
                    new[] { fixture.FemaleHead });
                fixture.Spawner.SetForTests(fixture.Catalog, NpcSex.Any, 2f, Vector3.right);

                int spawnedCount = fixture.Spawner.SpawnAll();

                Assert.That(spawnedCount, Is.EqualTo(3));
                Assert.That(fixture.Spawner.PreviewRoot.childCount, Is.EqualTo(3));
                Assert.That(fixture.Spawner.PreviewRoot.GetChild(0).localPosition, Is.EqualTo(Vector3.zero));
                Assert.That(fixture.Spawner.PreviewRoot.GetChild(1).localPosition, Is.EqualTo(Vector3.right * 2f));
                Assert.That(fixture.Spawner.PreviewRoot.GetChild(2).localPosition, Is.EqualTo(Vector3.right * 4f));
                Assert.That(fixture.Spawner.PreviewRoot.GetChild(0).GetComponent<NpcInstance>(), Is.Not.Null);
                Assert.That(fixture.Spawner.PreviewRoot.GetChild(1).GetComponent<NpcInstance>(), Is.Not.Null);
                Assert.That(fixture.Spawner.PreviewRoot.GetChild(2).GetComponent<NpcInstance>(), Is.Not.Null);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void SpawnAllClearsPreviousPreviewBeforeRespawning()
        {
            var fixture = PreviewFixture.Create();

            try
            {
                fixture.Catalog.SetForTests(
                    new[] { fixture.MaleBodyA, fixture.MaleBodyB },
                    new[] { fixture.MaleHead },
                    new[] { fixture.FemaleBody },
                    new[] { fixture.FemaleHead });
                fixture.Spawner.SetForTests(fixture.Catalog, NpcSex.Male, 1f, Vector3.forward);

                fixture.Spawner.SpawnAll();
                Transform firstPreviewRoot = fixture.Spawner.PreviewRoot;
                fixture.Spawner.SpawnAll();

                Assert.That(fixture.Spawner.PreviewRoot, Is.SameAs(firstPreviewRoot));
                Assert.That(fixture.Spawner.PreviewRoot.childCount, Is.EqualTo(2));
                Assert.That(fixture.Spawner.PreviewRoot.GetChild(0).localPosition, Is.EqualTo(Vector3.zero));
                Assert.That(fixture.Spawner.PreviewRoot.GetChild(1).localPosition, Is.EqualTo(Vector3.forward));
            }
            finally
            {
                fixture.Destroy();
            }
        }

        private sealed class PreviewFixture
        {
            private PreviewFixture(
                GameObject root,
                NpcVariantPreviewSpawner spawner,
                NpcPartCatalog catalog,
                GameObject maleBodyA,
                GameObject maleBodyB,
                GameObject maleHead,
                GameObject femaleBody,
                GameObject femaleHead)
            {
                Root = root;
                Spawner = spawner;
                Catalog = catalog;
                MaleBodyA = maleBodyA;
                MaleBodyB = maleBodyB;
                MaleHead = maleHead;
                FemaleBody = femaleBody;
                FemaleHead = femaleHead;
            }

            public GameObject Root { get; }
            public NpcVariantPreviewSpawner Spawner { get; }
            public NpcPartCatalog Catalog { get; }
            public GameObject MaleBodyA { get; }
            public GameObject MaleBodyB { get; }
            public GameObject MaleHead { get; }
            public GameObject FemaleBody { get; }
            public GameObject FemaleHead { get; }

            public static PreviewFixture Create()
            {
                var root = new GameObject("PreviewSpawner");
                var spawner = root.AddComponent<NpcVariantPreviewSpawner>();
                var catalog = ScriptableObject.CreateInstance<NpcPartCatalog>();
                var maleBodyA = new GameObject("MaleBodyA");
                var maleBodyB = new GameObject("MaleBodyB");
                var maleHead = new GameObject("MaleHead");
                var femaleBody = new GameObject("FemaleBody");
                var femaleHead = new GameObject("FemaleHead");
                return new PreviewFixture(root, spawner, catalog, maleBodyA, maleBodyB, maleHead, femaleBody, femaleHead);
            }

            public void Destroy()
            {
                Object.DestroyImmediate(Root);
                Object.DestroyImmediate(Catalog);
                Object.DestroyImmediate(MaleBodyA);
                Object.DestroyImmediate(MaleBodyB);
                Object.DestroyImmediate(MaleHead);
                Object.DestroyImmediate(FemaleBody);
                Object.DestroyImmediate(FemaleHead);
            }
        }
    }
}
