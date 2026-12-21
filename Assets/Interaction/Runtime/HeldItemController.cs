using Otval.Events;
using UnityEngine;

namespace Otval.Interaction
{
    [DisallowMultipleComponent]
    public sealed class HeldItemController : MonoBehaviour
    {
        [SerializeField] private Transform socket;
        [SerializeField] private DrinkVisualCatalog drinkVisualCatalog;
        [SerializeField, Min(0f)] private float dropForwardOffset = 0.6f;
        [SerializeField] private float dropUpOffset = -0.15f;
        [SerializeField, Min(0f)] private float dropImpulse = 2f;

        public PickupItemDefinition CurrentDefinition { get; private set; }
        public GameObject CurrentItemObject { get; private set; }
        public DrinkState CurrentDrinkState { get; private set; } = DrinkState.Empty;
        public string CurrentItemId => CurrentDefinition != null ? CurrentDefinition.ItemId : string.Empty;
        public Transform Socket => socket;

        private void Reset()
        {
            socket = transform;
        }

        public bool SetHeldItem(PickupItemDefinition definition)
        {
            return SetHeldItem(definition, true);
        }

        public bool TryApplyDrinkIngredient(DrinkIngredient ingredient)
        {
            DrinkState nextState = CurrentDrinkState;

            if (!nextState.TryApply(ingredient))
            {
                return false;
            }

            PickupItemDefinition definition = drinkVisualCatalog != null
                ? drinkVisualCatalog.Resolve(nextState)
                : null;

            if (definition == null || !SetHeldItem(definition, false))
            {
                return false;
            }

            DrinkState previousState = CurrentDrinkState;
            CurrentDrinkState = nextState;
            PublishDrinkStateChanged(ingredient, previousState, nextState);
            return true;
        }

        private bool SetHeldItem(PickupItemDefinition definition, bool resetDrinkState)
        {
            if (definition == null || definition.HeldItemPrefab == null || socket == null)
            {
                return false;
            }

            if (definition.ReplaceExistingHeldItem)
            {
                ClearHeldItem();
            }
            else if (CurrentItemObject != null)
            {
                return false;
            }

            GameObject heldItemObject = Instantiate(definition.HeldItemPrefab, socket);
            heldItemObject.transform.localPosition = definition.HeldLocalPosition;
            heldItemObject.transform.localRotation = Quaternion.Euler(definition.HeldLocalEulerAngles);
            heldItemObject.transform.localScale = definition.HeldLocalScale;

            HeldItem heldItem = heldItemObject.GetComponent<HeldItem>();

            if (heldItem == null)
            {
                heldItem = heldItemObject.AddComponent<HeldItem>();
            }

            heldItem.Initialize(definition);
            PrepareHeldItem(heldItemObject, definition);

            CurrentDefinition = definition;
            CurrentItemObject = heldItemObject;

            if (resetDrinkState)
            {
                CurrentDrinkState = DrinkState.Empty;
            }

            return true;
        }

        public void ClearHeldItem()
        {
            if (socket != null)
            {
                for (int i = socket.childCount - 1; i >= 0; i--)
                {
                    DestroyHeldObject(socket.GetChild(i).gameObject);
                }
            }

            CurrentDefinition = null;
            CurrentItemObject = null;
            CurrentDrinkState = DrinkState.Empty;
        }

        public bool DropHeldItem(Transform dropOrigin)
        {
            if (CurrentItemObject == null)
            {
                return false;
            }

            Transform origin = dropOrigin != null ? dropOrigin : socket;
            Vector3 forward = origin != null ? origin.forward : transform.forward;
            Vector3 up = origin != null ? origin.up : Vector3.up;
            GameObject droppedItem = CurrentItemObject;

            CurrentDefinition = null;
            CurrentItemObject = null;
            CurrentDrinkState = DrinkState.Empty;

            droppedItem.transform.SetParent(null, true);

            if (origin != null)
            {
                droppedItem.transform.position = origin.position + forward.normalized * dropForwardOffset + up.normalized * dropUpOffset;
            }

            EnsureDropPhysics(droppedItem);
            RestoreDroppedItem(droppedItem, forward);
            return true;
        }

        public bool HasItemId(string itemId)
        {
            return !string.IsNullOrWhiteSpace(itemId) && CurrentItemId == itemId;
        }

        public static HeldItemController Resolve(GameObject actor, Transform fallbackSocket)
        {
            if (actor != null)
            {
                HeldItemController controller = actor.GetComponentInChildren<HeldItemController>(true);

                if (controller != null)
                {
                    return controller;
                }
            }

            if (fallbackSocket == null)
            {
                return null;
            }

            return fallbackSocket.GetComponentInParent<HeldItemController>();
        }

        public static HeldItemController GetOrCreate(GameObject actor, Transform fallbackSocket)
        {
            HeldItemController controller = Resolve(actor, fallbackSocket);

            if (controller != null)
            {
                return controller;
            }

            if (fallbackSocket == null)
            {
                return null;
            }

            controller = fallbackSocket.gameObject.AddComponent<HeldItemController>();
            controller.socket = fallbackSocket;
            return controller;
        }

        private static void PrepareHeldItem(GameObject heldItemObject, PickupItemDefinition definition)
        {
            if (!definition.DisableHeldItemColliders)
            {
                return;
            }

            Collider[] colliders = heldItemObject.GetComponentsInChildren<Collider>(true);

            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = false;
            }

            Rigidbody[] rigidbodies = heldItemObject.GetComponentsInChildren<Rigidbody>(true);

            for (int i = 0; i < rigidbodies.Length; i++)
            {
                rigidbodies[i].isKinematic = true;
                rigidbodies[i].detectCollisions = false;
            }
        }

        private static void EnsureDropPhysics(GameObject droppedItem)
        {
            if (droppedItem.GetComponent<BoxCollider>() == null)
            {
                droppedItem.AddComponent<BoxCollider>();
            }

            if (droppedItem.GetComponent<Rigidbody>() == null)
            {
                droppedItem.AddComponent<Rigidbody>();
            }
        }

        private void RestoreDroppedItem(GameObject droppedItem, Vector3 forward)
        {
            Collider[] colliders = droppedItem.GetComponentsInChildren<Collider>(true);

            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = true;
            }

            Rigidbody[] rigidbodies = droppedItem.GetComponentsInChildren<Rigidbody>(true);

            for (int i = 0; i < rigidbodies.Length; i++)
            {
                rigidbodies[i].isKinematic = false;
                rigidbodies[i].detectCollisions = true;

                if (dropImpulse > 0f)
                {
                    rigidbodies[i].AddForce(forward.normalized * dropImpulse, ForceMode.Impulse);
                }
            }
        }

        private static void DestroyHeldObject(Object target)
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

        private void PublishDrinkStateChanged(DrinkIngredient ingredient, DrinkState previousState, DrinkState currentState)
        {
            if (!GameEventBus.IsInitialized || previousState == currentState)
            {
                return;
            }

            GameEventBus.Publish(new DrinkStateChangedEvent(this, ingredient, previousState, currentState));
        }

#if UNITY_EDITOR
        public void SetSocketForTests(Transform socket)
        {
            this.socket = socket;
        }

        public void SetDrinkVisualCatalogForTests(DrinkVisualCatalog drinkVisualCatalog)
        {
            this.drinkVisualCatalog = drinkVisualCatalog;
        }

        public void SetDropSettingsForTests(float forwardOffset, float upOffset, float impulse)
        {
            dropForwardOffset = forwardOffset;
            dropUpOffset = upOffset;
            dropImpulse = impulse;
        }
#endif
    }
}
