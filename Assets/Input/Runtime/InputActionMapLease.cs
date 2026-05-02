using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace Otval.Input
{
    public sealed class InputActionMapLease : IDisposable
    {
        private static readonly Dictionary<InputActionMap, int> LeaseCounts = new Dictionary<InputActionMap, int>();

        private InputActionMap map;
        private bool disposed;

        private InputActionMapLease(InputActionMap map)
        {
            this.map = map;
        }

        public static InputActionMapLease Acquire(InputActionMap map)
        {
            if (map == null)
            {
                return null;
            }

            if (LeaseCounts.TryGetValue(map, out int count))
            {
                LeaseCounts[map] = count + 1;
            }
            else
            {
                map.Enable();
                LeaseCounts.Add(map, 1);
            }

            return new InputActionMapLease(map);
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;

            if (map == null)
            {
                return;
            }

            if (!LeaseCounts.TryGetValue(map, out int count))
            {
                map = null;
                return;
            }

            if (count <= 1)
            {
                LeaseCounts.Remove(map);
                map.Disable();
            }
            else
            {
                LeaseCounts[map] = count - 1;
            }

            map = null;
        }

#if UNITY_EDITOR
        public static void ResetForTests()
        {
            foreach (InputActionMap leasedMap in LeaseCounts.Keys)
            {
                leasedMap.Disable();
            }

            LeaseCounts.Clear();
        }
#endif
    }
}
