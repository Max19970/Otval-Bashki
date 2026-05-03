using NUnit.Framework;
using Otval.Interaction;
using Otval.Player;
using UnityEngine;

namespace Otval.Cutscenes.Tests
{
    public sealed class PlayerControlLockTests
    {
        [Test]
        public void AcquireBlocksControlsUntilLastTokenIsDisposed()
        {
            var player = new GameObject("Player");
            var camera = new GameObject("Camera");
            var interaction = new GameObject("Interaction");

            try
            {
                var controller = player.AddComponent<FirstPersonController>();
                var cameraController = camera.AddComponent<FirstPersonCameraController>();
                var interactor = interaction.AddComponent<PlayerInteractor>();
                var controlLock = player.AddComponent<PlayerControlLock>();
                controlLock.SetReferencesForTests(controller, cameraController, interactor);

                System.IDisposable first = controlLock.Acquire();
                System.IDisposable second = controlLock.Acquire();

                Assert.That(controller.IsInputBlocked, Is.True);
                Assert.That(cameraController.IsLookBlocked, Is.True);
                Assert.That(interactor.IsInteractionBlocked, Is.True);

                first.Dispose();

                Assert.That(controller.IsInputBlocked, Is.True);
                Assert.That(cameraController.IsLookBlocked, Is.True);
                Assert.That(interactor.IsInteractionBlocked, Is.True);

                second.Dispose();

                Assert.That(controller.IsInputBlocked, Is.False);
                Assert.That(cameraController.IsLookBlocked, Is.False);
                Assert.That(interactor.IsInteractionBlocked, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(interaction);
                Object.DestroyImmediate(camera);
                Object.DestroyImmediate(player);
            }
        }
    }
}
