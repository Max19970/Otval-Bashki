using UnityEngine;

namespace Otval.Interaction
{
    public sealed class PickupItemAction : InteractionAction
    {
        [SerializeField] private string itemId;
        [SerializeField] private GameObject objectToDisable;

        public string ItemId => itemId;

        public override void Execute(in InteractionRequest request)
        {
            GameObject target = objectToDisable != null ? objectToDisable : gameObject;
            target.SetActive(false);
        }

#if UNITY_EDITOR
        public void SetObjectToDisableForTests(GameObject objectToDisable)
        {
            this.objectToDisable = objectToDisable;
        }
#endif
    }
}
