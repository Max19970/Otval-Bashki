using NUnit.Framework;
using System.Reflection;
using UnityEngine;

namespace Otval.Player.Tests
{
    public sealed class FirstPersonCameraControllerTests
    {
        [Test]
        public void CalculateFigureEightOffsetUsesHorizontalOnceAndVerticalTwicePerCycle()
        {
            Vector3 offset = FirstPersonCameraController.CalculateFigureEightOffset(Mathf.PI * 0.25f, 0.4f, 0.25f);

            Assert.That(offset.x, Is.EqualTo(0.2828427f).Within(0.0001f));
            Assert.That(offset.y, Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(offset.z, Is.EqualTo(0f));
        }

        [Test]
        public void CalculateFigureEightOffsetReturnsToCenterAtHalfCycle()
        {
            Vector3 offset = FirstPersonCameraController.CalculateFigureEightOffset(Mathf.PI, 0.4f, 0.25f);

            Assert.That(offset.x, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(offset.y, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(offset.z, Is.EqualTo(0f));
        }

        [Test]
        public void CanStandIgnoresFloorBelowPlayer()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var player = new GameObject("Player");

            try
            {
                floor.transform.position = new Vector3(0f, -0.05f, 0f);
                floor.transform.localScale = new Vector3(10f, 0.1f, 10f);

                var capsule = player.AddComponent<CapsuleCollider>();
                capsule.radius = 0.32f;
                capsule.height = 1.1f;
                capsule.center = Vector3.up * 0.55f;

                var controller = player.AddComponent<FirstPersonController>();
                SetPrivateField(controller, "capsuleCollider", capsule);
                SetPrivateField(controller, "standingHeight", 1.8f);
                SetPrivateField(controller, "obstructionMask", new LayerMask { value = ~0 });
                Physics.SyncTransforms();

                bool canStand = InvokeCanStand(controller);

                Assert.That(canStand, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(floor);
            }
        }

        [Test]
        public void CalculateJumpVelocityUsesRiseGravityForSnappierAscent()
        {
            float velocity = FirstPersonController.CalculateJumpVelocity(1.15f, 9.81f, 18f);

            Assert.That(velocity, Is.GreaterThan(7.9f));
            Assert.That(velocity, Is.LessThan(8.1f));
        }

        [Test]
        public void ConfigureCapsuleAssignsFrictionlessMaterial()
        {
            var player = new GameObject("Player");

            try
            {
                var capsule = player.AddComponent<CapsuleCollider>();
                var controller = player.AddComponent<FirstPersonController>();
                SetPrivateField(controller, "capsuleCollider", capsule);
                InvokeConfigureCapsule(controller, 1.8f);

                Assert.That(capsule.sharedMaterial, Is.Not.Null);
                Assert.That(capsule.sharedMaterial.dynamicFriction, Is.EqualTo(0f));
                Assert.That(capsule.sharedMaterial.staticFriction, Is.EqualTo(0f));
                Assert.That(capsule.sharedMaterial.frictionCombine, Is.EqualTo(PhysicsMaterialCombine.Minimum));
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }

        private static bool InvokeCanStand(FirstPersonController controller)
        {
            MethodInfo method = typeof(FirstPersonController).GetMethod("CanStand", BindingFlags.Instance | BindingFlags.NonPublic);
            return (bool)method.Invoke(controller, null);
        }

        private static void InvokeConfigureCapsule(FirstPersonController controller, float height)
        {
            MethodInfo method = typeof(FirstPersonController).GetMethod("ConfigureCapsule", BindingFlags.Instance | BindingFlags.NonPublic);
            method.Invoke(controller, new object[] { height });
        }

        private static void SetPrivateField<T>(FirstPersonController controller, string fieldName, T value)
        {
            FieldInfo field = typeof(FirstPersonController).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            field.SetValue(controller, value);
        }
    }
}
