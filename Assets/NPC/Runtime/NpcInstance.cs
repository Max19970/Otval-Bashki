using System;
using UnityEngine;

namespace Otval.NPC
{
    public sealed class NpcInstance : MonoBehaviour
    {
        [SerializeField] private Transform bodyRoot;
        [SerializeField] private Transform headRoot;

        public bool HasVariant { get; private set; }
        public NpcVariantDefinition CurrentVariant { get; private set; }
        public GameObject BodyInstance { get; private set; }
        public GameObject HeadInstance { get; private set; }
        public bool IsRented { get; private set; }
        public Transform BodyRoot => EnsureRoot(ref bodyRoot, "Body");
        public Transform HeadRoot => EnsureRoot(ref headRoot, "Head");

        public void ApplyVariant(NpcVariantDefinition variant)
        {
            if (variant.BodyPrefab == null)
            {
                throw new ArgumentException("NPC variant requires a body prefab.", nameof(variant));
            }

            if (variant.HeadPrefab == null)
            {
                throw new ArgumentException("NPC variant requires a head prefab.", nameof(variant));
            }

            ClearVisuals();

            BodyInstance = InstantiatePart(variant.BodyPart, BodyRoot);
            HeadInstance = InstantiatePart(variant.HeadPart, HeadRoot);
            CurrentVariant = variant;
            HasVariant = true;
        }

        public void ClearVisuals()
        {
            ClearChildren(BodyRoot);
            ClearChildren(HeadRoot);
            BodyInstance = null;
            HeadInstance = null;
            HasVariant = false;
        }

        public void MarkRented()
        {
            IsRented = true;
            gameObject.SetActive(true);
        }

        public void MarkReturned()
        {
            IsRented = false;
            gameObject.SetActive(false);
        }

        private Transform EnsureRoot(ref Transform root, string rootName)
        {
            if (root != null)
            {
                return root;
            }

            var existing = transform.Find(rootName);
            if (existing != null)
            {
                root = existing;
                return root;
            }

            var rootObject = new GameObject(rootName);
            root = rootObject.transform;
            root.SetParent(transform, false);
            return root;
        }

        private static void ClearChildren(Transform parent)
        {
            for (var index = parent.childCount - 1; index >= 0; index--)
            {
                var child = parent.GetChild(index).gameObject;
                if (Application.isPlaying)
                {
                    Destroy(child);
                }
                else
                {
                    DestroyImmediate(child);
                }
            }
        }

        private static GameObject InstantiatePart(NpcPartDefinition part, Transform parent)
        {
            parent.localPosition = part.LocalPosition;
            parent.localRotation = Quaternion.Euler(part.LocalEulerAngles);
            parent.localScale = part.LocalScale;

            GameObject partObject = Instantiate(part.Prefab, parent, false);
            partObject.transform.localPosition = Vector3.zero;
            partObject.transform.localRotation = Quaternion.identity;
            partObject.transform.localScale = Vector3.one;
            return partObject;
        }
    }
}
