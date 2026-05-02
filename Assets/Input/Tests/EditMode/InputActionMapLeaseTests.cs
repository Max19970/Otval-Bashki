using NUnit.Framework;
using Otval.Input;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Otval.Input.Tests
{
    public sealed class InputActionMapLeaseTests
    {
        [Test]
        public void SharedMapStaysEnabledUntilLastLeaseIsDisposed()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = new InputActionMap("Player");
            map.AddAction("Look", binding: "<Mouse>/delta");
            asset.AddActionMap(map);

            try
            {
                InputActionMapLease firstLease = InputActionMapLease.Acquire(map);
                InputActionMapLease secondLease = InputActionMapLease.Acquire(map);

                Assert.That(map.enabled, Is.True);

                firstLease.Dispose();

                Assert.That(map.enabled, Is.True);

                secondLease.Dispose();

                Assert.That(map.enabled, Is.False);
            }
            finally
            {
                InputActionMapLease.ResetForTests();
                Object.DestroyImmediate(asset);
            }
        }
    }
}
