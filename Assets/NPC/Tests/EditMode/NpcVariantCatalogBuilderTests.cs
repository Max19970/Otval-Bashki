using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Otval.NPC.Tests
{
    public sealed class NpcVariantCatalogBuilderTests
    {
        [Test]
        public void BuildCreatesBodyHeadCombinationsWithinSameSex()
        {
            var catalog = ScriptableObject.CreateInstance<NpcPartCatalog>();
            var maleBodyA = new GameObject("MaleBodyA");
            var maleBodyB = new GameObject("MaleBodyB");
            var maleHead = new GameObject("MaleHead");
            var femaleBody = new GameObject("FemaleBody");
            var femaleHeadA = new GameObject("FemaleHeadA");
            var femaleHeadB = new GameObject("FemaleHeadB");

            try
            {
                catalog.SetForTests(
                    new[] { maleBodyA, maleBodyB },
                    new[] { maleHead },
                    new[] { femaleBody },
                    new[] { femaleHeadA, femaleHeadB });

                var variants = NpcVariantCatalogBuilder.Build(catalog, NpcSex.Any);

                Assert.That(variants, Has.Count.EqualTo(4));
                Assert.That(variants.Count(variant => variant.Sex == NpcSex.Male), Is.EqualTo(2));
                Assert.That(variants.Count(variant => variant.Sex == NpcSex.Female), Is.EqualTo(2));
                Assert.That(variants.Any(variant => variant.BodyPrefab == maleBodyA && variant.HeadPrefab == maleHead), Is.True);
                Assert.That(variants.Any(variant => variant.BodyPrefab == maleBodyB && variant.HeadPrefab == maleHead), Is.True);
                Assert.That(variants.Any(variant => variant.BodyPrefab == femaleBody && variant.HeadPrefab == femaleHeadA), Is.True);
                Assert.That(variants.Any(variant => variant.BodyPrefab == femaleBody && variant.HeadPrefab == femaleHeadB), Is.True);
                Assert.That(variants.Any(variant => variant.BodyPrefab == maleBodyA && variant.HeadPrefab == femaleHeadA), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(maleBodyA);
                Object.DestroyImmediate(maleBodyB);
                Object.DestroyImmediate(maleHead);
                Object.DestroyImmediate(femaleBody);
                Object.DestroyImmediate(femaleHeadA);
                Object.DestroyImmediate(femaleHeadB);
            }
        }

        [Test]
        public void BuildFiltersByRequestedSex()
        {
            var catalog = ScriptableObject.CreateInstance<NpcPartCatalog>();
            var maleBody = new GameObject("MaleBody");
            var maleHead = new GameObject("MaleHead");
            var femaleBody = new GameObject("FemaleBody");
            var femaleHead = new GameObject("FemaleHead");

            try
            {
                catalog.SetForTests(
                    new[] { maleBody },
                    new[] { maleHead },
                    new[] { femaleBody },
                    new[] { femaleHead });

                var variants = NpcVariantCatalogBuilder.Build(catalog, NpcSex.Female);

                Assert.That(variants, Has.Count.EqualTo(1));
                Assert.That(variants[0].Sex, Is.EqualTo(NpcSex.Female));
                Assert.That(variants[0].BodyPrefab, Is.EqualTo(femaleBody));
                Assert.That(variants[0].HeadPrefab, Is.EqualTo(femaleHead));
            }
            finally
            {
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(maleBody);
                Object.DestroyImmediate(maleHead);
                Object.DestroyImmediate(femaleBody);
                Object.DestroyImmediate(femaleHead);
            }
        }

        [Test]
        public void BuildSkipsSexWithMissingBodyOrHeadParts()
        {
            var catalog = ScriptableObject.CreateInstance<NpcPartCatalog>();
            var maleBody = new GameObject("MaleBody");
            var femaleHead = new GameObject("FemaleHead");

            try
            {
                catalog.SetForTests(
                    new[] { maleBody },
                    System.Array.Empty<GameObject>(),
                    System.Array.Empty<GameObject>(),
                    new[] { femaleHead });

                var variants = NpcVariantCatalogBuilder.Build(catalog, NpcSex.Any);

                Assert.That(variants, Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(maleBody);
                Object.DestroyImmediate(femaleHead);
            }
        }
    }
}
