using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Otval.Input
{
    public sealed class InputActionMapLease : IDisposable
    {
        private static readonly Dictionary<InputActionMap, int> LeaseCounts = new Dictionary<InputActionMap, int>();

        private InputActionMap map;
        private bool disposed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            ResetLeaseCounts();
        }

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

        private static void ResetLeaseCounts()
        {
            var leasedMaps = new List<InputActionMap>(LeaseCounts.Keys);

            for (var i = 0; i < leasedMaps.Count; i++)
            {
                leasedMaps[i]?.Disable();
            }

            LeaseCounts.Clear();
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
            ResetLeaseCounts();
        }
#endif
    }
}
