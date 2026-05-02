using System;
using UnityEngine;

namespace Otval.NPC
{
    [Serializable]
    public struct NpcPartDefinition
    {
        [SerializeField] private GameObject prefab;
        [SerializeField] private Vector3 localPosition;
        [SerializeField] private Vector3 localEulerAngles;
        [SerializeField] private Vector3 localScale;

        public NpcPartDefinition(GameObject prefab)
            : this(prefab, Vector3.zero, Vector3.zero, Vector3.one)
        {
        }

        public NpcPartDefinition(GameObject prefab, Vector3 localPosition, Vector3 localEulerAngles, Vector3 localScale)
        {
            this.prefab = prefab;
            this.localPosition = localPosition;
            this.localEulerAngles = localEulerAngles;
            this.localScale = localScale == Vector3.zero ? Vector3.one : localScale;
        }

        public GameObject Prefab => prefab;
        public Vector3 LocalPosition => localPosition;
        public Vector3 LocalEulerAngles => localEulerAngles;
        public Vector3 LocalScale => localScale == Vector3.zero ? Vector3.one : localScale;
        public bool IsValid => prefab != null;

        public static NpcPartDefinition FromPrefab(GameObject prefab)
        {
            return new NpcPartDefinition(prefab);
        }
    }
}
