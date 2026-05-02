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
        public void ApplyVariantUsesConfiguredPartTransformsOnBodyAndHeadRoots()
        {
            var root = new GameObject("NPC");
            var bodyPrefab = new GameObject("BodyPrefab");
            var headPrefab = new GameObject("HeadPrefab");

            try
            {
                var bodyPart = new NpcPartDefinition(
                    bodyPrefab,
                    new Vector3(0.1f, 0.2f, 0.3f),
                    new Vector3(0f, 45f, 0f),
                    new Vector3(1f, 2f, 3f));
                var headPart = new NpcPartDefinition(
                    headPrefab,
                    new Vector3(0.4f, 0.5f, 0.6f),
                    new Vector3(10f, 20f, 30f),
                    Vector3.one * 0.5f);
                var instance = root.AddComponent<NpcInstance>();
                var variant = new NpcVariantDefinition(NpcSex.Male, bodyPart, headPart, 0, 1);

                instance.ApplyVariant(variant);

                Assert.That(instance.BodyRoot.localPosition, Is.EqualTo(bodyPart.LocalPosition));
                Assert.That(Quaternion.Angle(instance.BodyRoot.localRotation, Quaternion.Euler(bodyPart.LocalEulerAngles)), Is.LessThan(0.01f));
                Assert.That(instance.BodyRoot.localScale, Is.EqualTo(bodyPart.LocalScale));
                Assert.That(instance.HeadRoot.localPosition, Is.EqualTo(headPart.LocalPosition));
                Assert.That(Quaternion.Angle(instance.HeadRoot.localRotation, Quaternion.Euler(headPart.LocalEulerAngles)), Is.LessThan(0.01f));
                Assert.That(instance.HeadRoot.localScale, Is.EqualTo(headPart.LocalScale));
                Assert.That(instance.BodyInstance.transform.localPosition, Is.EqualTo(Vector3.zero));
                Assert.That(Quaternion.Angle(instance.BodyInstance.transform.localRotation, Quaternion.identity), Is.LessThan(0.01f));
                Assert.That(instance.BodyInstance.transform.localScale, Is.EqualTo(Vector3.one));
                Assert.That(instance.HeadInstance.transform.localPosition, Is.EqualTo(Vector3.zero));
                Assert.That(Quaternion.Angle(instance.HeadInstance.transform.localRotation, Quaternion.identity), Is.LessThan(0.01f));
                Assert.That(instance.HeadInstance.transform.localScale, Is.EqualTo(Vector3.one));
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
