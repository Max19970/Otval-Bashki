using System.Collections.Generic;
using UnityEngine;

namespace Otval.NPC
{
    [DisallowMultipleComponent]
    public sealed class NpcVariantPreviewSpawner : MonoBehaviour
    {
        [SerializeField] private NpcPartCatalog catalog;
        [SerializeField] private NpcSex sex = NpcSex.Any;
        [SerializeField, Min(0.01f)] private float spacing = 1.5f;
        [SerializeField] private Vector3 rowDirection = Vector3.right;
        [SerializeField] private Vector3 previewLocalEulerAngles;
        [SerializeField] private bool spawnOnStart;

        private Transform previewRoot;

        public Transform PreviewRoot => EnsurePreviewRoot();

        private void Start()
        {
            if (spawnOnStart)
            {
                SpawnAll();
            }
        }

        [ContextMenu("Spawn All Variants")]
        public int SpawnAll()
        {
            ClearPreview();

            if (catalog == null)
            {
                Debug.LogWarning("NPC variant preview spawner has no catalog assigned.", this);
                return 0;
            }

            IReadOnlyList<NpcVariantDefinition> variants = NpcVariantCatalogBuilder.Build(catalog, sex);
            Vector3 direction = ResolveRowDirection();

            for (var i = 0; i < variants.Count; i++)
            {
                var variantObject = new GameObject(CreateVariantName(variants[i], i));
                variantObject.transform.SetParent(PreviewRoot, false);
                variantObject.transform.localPosition = direction * spacing * i;
                variantObject.transform.localRotation = Quaternion.Euler(previewLocalEulerAngles);

                var instance = variantObject.AddComponent<NpcInstance>();
                instance.ApplyVariant(variants[i]);
            }

            return variants.Count;
        }

        [ContextMenu("Clear Preview")]
        public void ClearPreview()
        {
            Transform root = EnsurePreviewRoot();

            for (var i = root.childCount - 1; i >= 0; i--)
            {
                DestroyPreviewObject(root.GetChild(i).gameObject);
            }
        }

        private Transform EnsurePreviewRoot()
        {
            if (previewRoot != null)
            {
                return previewRoot;
            }

            var existing = transform.Find("NPC Variant Preview Root");
            if (existing != null)
            {
                previewRoot = existing;
                return previewRoot;
            }

            var rootObject = new GameObject("NPC Variant Preview Root");
            previewRoot = rootObject.transform;
            previewRoot.SetParent(transform, false);
            return previewRoot;
        }

        private Vector3 ResolveRowDirection()
        {
            if (rowDirection.sqrMagnitude <= 0.0001f)
            {
                return Vector3.right;
            }

            return rowDirection.normalized;
        }

        private static string CreateVariantName(NpcVariantDefinition variant, int index)
        {
            return $"NPC Variant {index:00} {variant.Sex} B{variant.BodyIndex} H{variant.HeadIndex}";
        }

        private static void DestroyPreviewObject(Object target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }

#if UNITY_EDITOR
        public void SetForTests(NpcPartCatalog catalog, NpcSex sex, float spacing, Vector3 rowDirection)
        {
            this.catalog = catalog;
            this.sex = sex;
            this.spacing = Mathf.Max(0.01f, spacing);
            this.rowDirection = rowDirection;
            spawnOnStart = false;
        }
#endif
    }
}
