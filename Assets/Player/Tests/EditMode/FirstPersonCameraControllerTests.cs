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
        public void CountFigureEightFootstepEventsDetectsLowerBobPoint()
        {
            int count = FirstPersonCameraController.CountFigureEightFootstepEvents(Mathf.PI * 0.7f, Mathf.PI * 0.8f);

            Assert.That(count, Is.EqualTo(1));
        }

        [Test]
        public void CountFigureEightFootstepEventsDetectsLowerBobPointAfterPhaseWrap()
        {
            int count = FirstPersonCameraController.CountFigureEightFootstepEvents(Mathf.PI * 1.7f, Mathf.PI * 0.05f);

            Assert.That(count, Is.EqualTo(1));
        }

        [Test]
        public void FootstepEventIncludesMovementState()
        {
            var player = new GameObject("Player");
            var camera = new GameObject("Camera");

            try
            {
                var playerController = player.AddComponent<FirstPersonController>();
                var cameraController = camera.AddComponent<FirstPersonCameraController>();
                FirstPersonCameraController.FootstepEvent received = default;
                bool invoked = false;
                cameraController.Footstep += footstep =>
                {
                    received = footstep;
                    invoked = true;
                };

                SetPrivateField(cameraController, "playerController", playerController);
                SetPrivateField(cameraController, "currentBobFrequency", 2.35f);
                SetBackingField(playerController, "IsSprinting", true);
                SetBackingField(playerController, "IsCrouching", false);
                InvokeDispatchFootsteps(cameraController, Mathf.PI * 0.7f, Mathf.PI * 0.8f);

                Assert.That(invoked, Is.True);
                Assert.That(received.IsLeftStep, Is.True);
                Assert.That(received.IsSprinting, Is.True);
                Assert.That(received.IsCrouching, Is.False);
                Assert.That(received.BobFrequency, Is.EqualTo(2.35f));
            }
            finally
            {
                Object.DestroyImmediate(camera);
                Object.DestroyImmediate(player);
            }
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
        public void SetInputBlockedClearsQueuedMovementState()
        {
            var player = new GameObject("Player");

            try
            {
                var controller = player.AddComponent<FirstPersonController>();
                SetPrivateField(controller, "moveInput", Vector2.one);
                SetPrivateField(controller, "jumpQueued", true);

                controller.SetInputBlocked(true);

                Assert.That(controller.IsInputBlocked, Is.True);
                Assert.That(GetPrivateField<Vector2>(controller, "moveInput"), Is.EqualTo(Vector2.zero));
                Assert.That(GetPrivateField<bool>(controller, "jumpQueued"), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void SetLookBlockedUpdatesLookBlockedState()
        {
            var camera = new GameObject("Camera");

            try
            {
                var cameraController = camera.AddComponent<FirstPersonCameraController>();

                cameraController.SetLookBlocked(true);

                Assert.That(cameraController.IsLookBlocked, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(camera);
            }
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

        private static void InvokeDispatchFootsteps(FirstPersonCameraController controller, float previousPhase, float currentPhase)
        {
            MethodInfo method = typeof(FirstPersonCameraController).GetMethod("DispatchFootsteps", BindingFlags.Instance | BindingFlags.NonPublic);
            method.Invoke(controller, new object[] { previousPhase, currentPhase });
        }

        private static void SetPrivateField<T>(FirstPersonCameraController controller, string fieldName, T value)
        {
            FieldInfo field = typeof(FirstPersonCameraController).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            field.SetValue(controller, value);
        }

        private static void SetPrivateField<T>(FirstPersonController controller, string fieldName, T value)
        {
            FieldInfo field = typeof(FirstPersonController).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            field.SetValue(controller, value);
        }

        private static T GetPrivateField<T>(FirstPersonController controller, string fieldName)
        {
            FieldInfo field = typeof(FirstPersonController).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            return (T)field.GetValue(controller);
        }

        private static void SetBackingField<T>(FirstPersonController controller, string propertyName, T value)
        {
            FieldInfo field = typeof(FirstPersonController).GetField($"<{propertyName}>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
            field.SetValue(controller, value);
        }
    }
}
