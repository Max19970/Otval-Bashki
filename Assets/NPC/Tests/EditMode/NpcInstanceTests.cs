using NUnit.Framework;
using UnityEngine;

namespace Otval.NPC.Tests
{
    public sealed class NpcInstanceTests
    {
        [Test]
        public void ApplyVariantInstantiatesBodyAndHeadUnderStableContainers()
        {
            var root = new GameObject("NPC");
            var bodyPrefab = new GameObject("BodyPrefab");
            var headPrefab = new GameObject("HeadPrefab");

            try
            {
                var instance = root.AddComponent<NpcInstance>();
                var variant = new NpcVariantDefinition(NpcSex.Male, bodyPrefab, headPrefab, 2, 3);

                instance.ApplyVariant(variant);

                Assert.That(instance.HasVariant, Is.True);
                Assert.That(instance.CurrentVariant.Sex, Is.EqualTo(NpcSex.Male));
                Assert.That(instance.BodyRoot.name, Is.EqualTo("Body"));
                Assert.That(instance.HeadRoot.name, Is.EqualTo("Head"));
                Assert.That(instance.BodyInstance, Is.Not.Null);
                Assert.That(instance.HeadInstance, Is.Not.Null);
                Assert.That(instance.BodyInstance.transform.parent, Is.EqualTo(instance.BodyRoot));
                Assert.That(instance.HeadInstance.transform.parent, Is.EqualTo(instance.HeadRoot));
                Assert.That(instance.BodyInstance.name, Does.StartWith("BodyPrefab"));
                Assert.That(instance.HeadInstance.name, Does.StartWith("HeadPrefab"));
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(bodyPrefab);
                Object.DestroyImmediate(headPrefab);
            }
        }

        [Test]
        public void ApplyVariantClearsPreviouslyInstantiatedParts()
        {
            var root = new GameObject("NPC");
            var firstBody = new GameObject("FirstBody");
            var firstHead = new GameObject("FirstHead");
            var secondBody = new GameObject("SecondBody");
            var secondHead = new GameObject("SecondHead");

            try
            {
                var instance = root.AddComponent<NpcInstance>();
                instance.ApplyVariant(new NpcVariantDefinition(NpcSex.Male, firstBody, firstHead, 0, 0));
                var oldBody = instance.BodyInstance;
                var oldHead = instance.HeadInstance;

                instance.ApplyVariant(new NpcVariantDefinition(NpcSex.Female, secondBody, secondHead, 1, 1));

                Assert.That(oldBody == null, Is.True);
                Assert.That(oldHead == null, Is.True);
                Assert.That(instance.BodyRoot.childCount, Is.EqualTo(1));
                Assert.That(instance.HeadRoot.childCount, Is.EqualTo(1));
                Assert.That(instance.BodyInstance.name, Does.StartWith("SecondBody"));
                Assert.That(instance.HeadInstance.name, Does.StartWith("SecondHead"));
                Assert.That(instance.CurrentVariant.Sex, Is.EqualTo(NpcSex.Female));
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(firstBody);
                Object.DestroyImmediate(firstHead);
                Object.DestroyImmediate(secondBody);
                Object.DestroyImmediate(secondHead);
            }
        }

        [Test]
        public void MarkRentedAndReturnedTrackRentedStateAndActiveObject()
        {
            var root = new GameObject("NPC");

            try
            {
                var instance = root.AddComponent<NpcInstance>();
                root.SetActive(false);

                instance.MarkRented();

                Assert.That(instance.IsRented, Is.True);
                Assert.That(root.activeSelf, Is.True);

                instance.MarkReturned();

                Assert.That(instance.IsRented, Is.False);
                Assert.That(root.activeSelf, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
