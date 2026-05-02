using Otval.Events;
using UnityEngine;

namespace Otval.Interaction
{
    [DisallowMultipleComponent]
    public sealed class HeldItemController : MonoBehaviour
    {
        [SerializeField] private Transform socket;
        [SerializeField] private DrinkVisualCatalog drinkVisualCatalog;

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
#endif
    }
}
