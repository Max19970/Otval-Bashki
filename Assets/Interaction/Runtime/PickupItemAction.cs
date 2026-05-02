using UnityEngine;

namespace Otval.Interaction
{
    public sealed class PickupItemAction : InteractionAction
    {
        [SerializeField] private PickupItemDefinition definition;
        [SerializeField] private HeldItemController heldItemController;
        [SerializeField] private Transform rightHandSocket;
        [SerializeField] private bool requireEmptyHands = true;
        [SerializeField] private bool disableOriginalOnPickup = true;
        [SerializeField] private GameObject objectToDisable;

        public string ItemId => definition != null ? definition.ItemId : string.Empty;

        public override bool CanExecute(in InteractionRequest request)
        {
            if (!base.CanExecute(request))
            {
                return false;
            }

            if (!requireEmptyHands)
            {
                return true;
            }

            HeldItemController controller = heldItemController != null
                ? heldItemController
                : HeldItemController.Resolve(request.Actor, rightHandSocket);

            return controller == null || controller.CurrentDefinition == null;
        }

        public override void Execute(in InteractionRequest request)
        {
            bool pickedUp = TryCreateHeldItem(request);

            if (!pickedUp && definition != null && definition.HeldItemPrefab != null)
            {
                return;
            }

            if (disableOriginalOnPickup)
            {
                GameObject target = objectToDisable != null ? objectToDisable : gameObject;
                target.SetActive(false);
            }
        }

        private bool TryCreateHeldItem(in InteractionRequest request)
        {
            if (definition == null || definition.HeldItemPrefab == null)
            {
                return false;
            }

            HeldItemController controller = heldItemController != null
                ? heldItemController
                : HeldItemController.GetOrCreate(request.Actor, rightHandSocket);

            if (controller == null)
            {
                Debug.LogWarning($"Pickup item '{name}' has no held item controller or right hand socket assigned.", this);
                return false;
            }

            return controller.SetHeldItem(definition);
        }

#if UNITY_EDITOR
        public void SetObjectToDisableForTests(GameObject objectToDisable)
        {
            this.objectToDisable = objectToDisable;
        }

        public void SetDefinitionForTests(PickupItemDefinition definition)
        {
            this.definition = definition;
        }

        public void SetHeldItemControllerForTests(HeldItemController heldItemController)
        {
            this.heldItemController = heldItemController;
        }

        public void SetRightHandSocketForTests(Transform rightHandSocket)
        {
            this.rightHandSocket = rightHandSocket;
        }

        public void SetRequireEmptyHandsForTests(bool requireEmptyHands)
        {
            this.requireEmptyHands = requireEmptyHands;
        }

        public void SetDisableOriginalOnPickupForTests(bool disableOriginalOnPickup)
        {
            this.disableOriginalOnPickup = disableOriginalOnPickup;
        }
#endif
    }
}
