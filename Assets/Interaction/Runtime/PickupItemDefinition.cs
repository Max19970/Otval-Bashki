using UnityEngine;

namespace Otval.Interaction
{
    [CreateAssetMenu(menuName = "Otval/Interaction/Pickup Item Definition")]
    public sealed class PickupItemDefinition : ScriptableObject
    {
        [SerializeField] private string itemId;
        [SerializeField] private GameObject heldItemPrefab;
        [SerializeField] private Vector3 heldLocalPosition;
        [SerializeField] private Vector3 heldLocalEulerAngles;
        [SerializeField] private Vector3 heldLocalScale = Vector3.one;
        [SerializeField] private bool replaceExistingHeldItem = true;
        [SerializeField] private bool disableHeldItemColliders = true;

        public string ItemId => itemId;
        public GameObject HeldItemPrefab => heldItemPrefab;
        public Vector3 HeldLocalPosition => heldLocalPosition;
        public Vector3 HeldLocalEulerAngles => heldLocalEulerAngles;
        public Vector3 HeldLocalScale => heldLocalScale;
        public bool ReplaceExistingHeldItem => replaceExistingHeldItem;
        public bool DisableHeldItemColliders => disableHeldItemColliders;

        private void OnValidate()
        {
            if (heldLocalScale == Vector3.zero)
            {
                heldLocalScale = Vector3.one;
            }
        }

#if UNITY_EDITOR
        public void SetForTests(
            string itemId,
            GameObject heldItemPrefab,
            Vector3 heldLocalPosition,
            Vector3 heldLocalEulerAngles,
            Vector3 heldLocalScale,
            bool replaceExistingHeldItem,
            bool disableHeldItemColliders)
        {
            this.itemId = itemId;
            this.heldItemPrefab = heldItemPrefab;
            this.heldLocalPosition = heldLocalPosition;
            this.heldLocalEulerAngles = heldLocalEulerAngles;
            this.heldLocalScale = heldLocalScale;
            this.replaceExistingHeldItem = replaceExistingHeldItem;
            this.disableHeldItemColliders = disableHeldItemColliders;
        }
#endif
    }
}
