using Otval.Events;
using Otval.Interaction;
using UnityEngine;

namespace Otval.NPC
{
    [DisallowMultipleComponent]
    public sealed class ClientNpc : MonoBehaviour, IInteractionTarget
    {
        private const string RequestBubbleName = "RequestBubble";
        private const string RequestBubbleBackgroundName = "RequestBubbleBackground";
        private const string RequestIconName = "RequestIcon";
        private static Sprite defaultRequestBubbleSprite;
        private static Sprite[] defaultDrinkOrderSprites;

        [SerializeField] private Transform handSocket;
        [SerializeField] private GameObject requestBubble;
        [SerializeField] private SpriteRenderer requestIconRenderer;
        [SerializeField] private float interactionDistance = 2.5f;
        [SerializeField, Min(0.01f)] private float moveSpeed = 1.5f;
        [SerializeField, Min(0.001f)] private float arriveDistance = 0.05f;
        [SerializeField] private Vector3 interactionColliderCenter = new Vector3(0f, 1f, 0f);
        [SerializeField, Min(0.01f)] private float interactionColliderRadius = 0.45f;
        [SerializeField, Min(0.01f)] private float interactionColliderHeight = 2f;
        [SerializeField] private Vector3 requestBubbleLocalPosition = new Vector3(0f, 2.1f, 0f);
        [SerializeField] private Vector3 requestVisualLocalScale = Vector3.one * 0.35f;

        private ClientQueueController queueController;
        private ClientOrderRequest requestedOrder;
        private PickupItemDefinition requestedDefinition;
        private Sprite requestedIcon;
        private GameObject requestVisualInstance;
        private bool isFrontClient;
        private float tickDeltaTime;
        private bool exitCompleted;
        private IClientBrain brain;
        private Transform[] entryPathPoints;
        private Transform[] exitPathPoints;
        private Transform[] queueRoute;
        private Transform[] exitRoute;
        private int queueRouteIndex;
        private int exitRouteIndex;

        public int QueueIndex { get; private set; } = -1;
        public Transform TargetSlot { get; private set; }
        public Transform ExitPoint { get; private set; }
        public Transform HandSocket => EnsureHandSocket();
        public bool IsRequestRevealed { get; private set; }
        public bool IsLeaving { get; private set; }
        public bool HasAcceptedOrder { get; private set; }
        public bool IsTimelineControlled { get; private set; }
        public ClientBrainProfile CurrentBrainProfile { get; private set; }
        public string AcceptedItemId { get; private set; } = string.Empty;
        public string RequestedItemId => requestedDefinition != null ? requestedDefinition.ItemId : string.Empty;

        private void Awake()
        {
            EnsureInteractionComponents();
            HideRequest();
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            brain?.FixedTick();
        }

        public void Initialize(
            ClientQueueController queueController,
            PickupItemDefinition requestedDefinition,
            Sprite requestedIcon,
            Transform targetSlot,
            Transform exitPoint,
            Transform[] entryPathPoints,
            Transform[] exitPathPoints,
            int queueIndex,
            bool isFrontClient)
        {
            Initialize(
                queueController,
                ClientOrderRequest.CreateLegacy(requestedDefinition, requestedIcon),
                targetSlot,
                exitPoint,
                entryPathPoints,
                exitPathPoints,
                queueIndex,
                isFrontClient);
        }

        public void Initialize(
            ClientQueueController queueController,
            ClientOrderRequest requestedOrder,
            Transform targetSlot,
            Transform exitPoint,
            Transform[] entryPathPoints,
            Transform[] exitPathPoints,
            int queueIndex,
            bool isFrontClient)
        {
            this.queueController = queueController;
            this.requestedOrder = requestedOrder;
            this.requestedDefinition = requestedOrder.Item;
            this.requestedIcon = requestedOrder.Icon;
            this.entryPathPoints = entryPathPoints;
            this.exitPathPoints = exitPathPoints;
            ExitPoint = exitPoint;
            TargetSlot = targetSlot;
            QueueIndex = queueIndex;
            this.isFrontClient = isFrontClient;
            AcceptedItemId = string.Empty;
            HasAcceptedOrder = false;
            IsTimelineControlled = false;
            IsLeaving = false;
            exitCompleted = false;
            EnsureInteractionComponents();
            HideRequest();
            BuildQueueRoute(true);
            SetBrain(null);
        }

        public void AssignQueuePosition(int queueIndex, Transform targetSlot, bool isFrontClient)
        {
            QueueIndex = queueIndex;
            TargetSlot = targetSlot;
            this.isFrontClient = isFrontClient;
            BuildQueueRoute(false);
        }

        public void BeginExit()
        {
            IsLeaving = true;
            IsTimelineControlled = false;
            HideRequest();
            BuildExitRoute();
        }

        public void SetBrain(ClientBrainProfile brainProfile)
        {
            CurrentBrainProfile = brainProfile;
            brain = brainProfile != null ? brainProfile.CreateBrain() : new DefaultClientBrain();
            brain.Initialize(this);
        }

        public void Tick(float deltaTime)
        {
            tickDeltaTime = Mathf.Max(0f, deltaTime);
            brain?.Tick(tickDeltaTime);
        }

        internal float TickDeltaTime => tickDeltaTime;
        internal bool HasReachedQueueSlot => TargetSlot == null || HasReached(TargetSlot);
        internal bool HasReachedExit => ExitPoint == null || HasReached(ExitPoint);

        public bool CanInteract(in InteractionRequest request)
        {
            bool withinDistance = request.Distance <= 0f || interactionDistance <= 0f || request.Distance <= interactionDistance;
            bool front = queueController == null ? isFrontClient : queueController.IsFrontClient(this);
            bool reachedRegister = TargetSlot == null || HasReachedQueueSlot;
            return isActiveAndEnabled && front && reachedRegister && !IsLeaving && !HasAcceptedOrder && requestedOrder.IsValid && withinDistance;
        }

        public InteractionPrompt GetPrompt(in InteractionRequest request)
        {
            if (!CanInteract(request))
            {
                return InteractionPrompt.Empty;
            }

            return IsRequestRevealed
                ? new InteractionPrompt("Client", "Give", InteractionMode.Press, 0f)
                : new InteractionPrompt("Client", "Ask", InteractionMode.Press, 0f);
        }

        public void BeginInteraction(in InteractionRequest request)
        {
        }

        public void CancelInteraction(in InteractionRequest request)
        {
        }

        public void PerformInteraction(in InteractionRequest request)
        {
            if (!CanInteract(request))
            {
                return;
            }

            if (!IsRequestRevealed)
            {
                ShowRequest();
                return;
            }

            TryAcceptHeldItem(request.Actor);
        }

        private bool TryAcceptHeldItem(GameObject actor)
        {
            HeldItemController heldItemController = HeldItemController.Resolve(actor, null);
            bool isCorrect = TryResolveAcceptedDefinition(heldItemController, out PickupItemDefinition acceptedDefinition);
            PublishDrinkOffered(actor, heldItemController, isCorrect);

            if (!isCorrect)
            {
                return false;
            }

            int servedCount = queueController != null ? queueController.RegisterClientServed(this) : 0;
            heldItemController.ClearHeldItem();
            AcceptedItemId = acceptedDefinition.ItemId;
            HasAcceptedOrder = true;
            AttachAcceptedItem(acceptedDefinition);
            PublishOrderServed(servedCount);
            brain?.HandleOrderAccepted();

            return true;
        }

        private bool TryResolveAcceptedDefinition(HeldItemController heldItemController, out PickupItemDefinition acceptedDefinition)
        {
            acceptedDefinition = null;

            if (heldItemController == null)
            {
                return false;
            }

            if (requestedOrder.HasDrinkState)
            {
                if (heldItemController.CurrentDefinition == null || heldItemController.CurrentDrinkState != requestedOrder.RequiredDrinkState)
                {
                    return false;
                }

                acceptedDefinition = heldItemController.CurrentDefinition;
                return true;
            }

            if (!heldItemController.HasItemId(RequestedItemId))
            {
                return false;
            }

            acceptedDefinition = heldItemController.CurrentDefinition;
            return acceptedDefinition != null;
        }

        private void PublishDrinkOffered(GameObject actor, HeldItemController heldItemController, bool isCorrect)
        {
            if (!GameEventBus.IsInitialized)
            {
                return;
            }

            string offeredItemId = heldItemController != null ? heldItemController.CurrentItemId : string.Empty;
            DrinkState offeredDrinkState = heldItemController != null ? heldItemController.CurrentDrinkState : DrinkState.Empty;
            GameEventBus.Publish(new ClientDrinkOfferedEvent(
                this,
                queueController,
                actor,
                requestedOrder,
                offeredItemId,
                offeredDrinkState,
                isCorrect));
        }

        private void PublishOrderServed(int servedCount)
        {
            if (!GameEventBus.IsInitialized)
            {
                return;
            }

            int maxClientsPerLevel = queueController != null ? queueController.MaxClientsPerLevel : 0;
            GameEventBus.Publish(new ClientOrderServedEvent(
                this,
                queueController,
                requestedOrder,
                AcceptedItemId,
                servedCount,
                maxClientsPerLevel));
        }

        private void AttachAcceptedItem(PickupItemDefinition definition)
        {
            Transform socket = EnsureHandSocket();

            for (var i = socket.childCount - 1; i >= 0; i--)
            {
                DestroyRuntimeObject(socket.GetChild(i).gameObject);
            }

            if (definition == null || definition.HeldItemPrefab == null)
            {
                return;
            }

            GameObject itemObject = Instantiate(definition.HeldItemPrefab, socket);
            itemObject.transform.localPosition = definition.HeldLocalPosition;
            itemObject.transform.localRotation = Quaternion.Euler(definition.HeldLocalEulerAngles);
            itemObject.transform.localScale = definition.HeldLocalScale;
        }

        private void ShowRequest()
        {
            IsRequestRevealed = true;
            PublishOrderRevealed();

            GameObject bubble = EnsureRequestBubble();
            bubble.SetActive(true);

            SpriteRenderer iconRenderer = EnsureRequestIconRenderer(bubble);

            if (iconRenderer != null)
            {
                iconRenderer.sprite = requestedIcon != null || requestedDefinition != null
                    ? requestedIcon
                    : GetDefaultDrinkOrderSprite(requestedOrder);
            }

            if (requestedIcon == null && requestedDefinition != null)
            {
                EnsureRequestVisual(bubble.transform);
            }
        }

        private void PublishOrderRevealed()
        {
            if (!GameEventBus.IsInitialized)
            {
                return;
            }

            GameEventBus.Publish(new ClientOrderRevealedEvent(this, queueController, requestedOrder));
        }

        private void HideRequest()
        {
            IsRequestRevealed = false;

            if (requestBubble != null)
            {
                requestBubble.SetActive(false);
            }

            if (requestIconRenderer != null)
            {
                requestIconRenderer.sprite = null;
            }

            ClearRequestVisual();
        }

        private Transform EnsureHandSocket()
        {
            if (handSocket != null)
            {
                return handSocket;
            }

            var existing = transform.Find("ClientHandSocket");
            if (existing != null)
            {
                handSocket = existing;
                return handSocket;
            }

            var socketObject = new GameObject("ClientHandSocket");
            handSocket = socketObject.transform;
            handSocket.SetParent(transform, false);
            return handSocket;
        }

        private GameObject EnsureRequestBubble()
        {
            if (requestBubble != null)
            {
                EnsureRequestBubbleVisuals(requestBubble);
                return requestBubble;
            }

            var existing = transform.Find(RequestBubbleName);
            if (existing != null)
            {
                requestBubble = existing.gameObject;
                EnsureRequestBubbleVisuals(requestBubble);
                return requestBubble;
            }

            requestBubble = new GameObject(RequestBubbleName);
            requestBubble.transform.SetParent(transform, false);
            requestBubble.transform.localPosition = requestBubbleLocalPosition;
            EnsureRequestBubbleVisuals(requestBubble);
            return requestBubble;
        }

        private void EnsureInteractionComponents()
        {
            if (GetComponent<Collider>() == null)
            {
                var capsule = gameObject.AddComponent<CapsuleCollider>();
                capsule.isTrigger = true;
                capsule.center = interactionColliderCenter;
                capsule.radius = interactionColliderRadius;
                capsule.height = interactionColliderHeight;
                capsule.direction = 1;
            }

            if (GetComponent<InteractionFocusPoint>() == null)
            {
                gameObject.AddComponent<InteractionFocusPoint>();
            }

            if (GetComponent<InteractionOutlineTarget>() == null)
            {
                gameObject.AddComponent<InteractionOutlineTarget>();
            }
        }

        private void EnsureRequestBubbleVisuals(GameObject bubble)
        {
            if (bubble == null)
            {
                return;
            }

            Transform background = bubble.transform.Find(RequestBubbleBackgroundName);
            if (background == null)
            {
                var backgroundObject = new GameObject(RequestBubbleBackgroundName);
                background = backgroundObject.transform;
                background.SetParent(bubble.transform, false);
                background.localScale = new Vector3(1.45f, 0.85f, 1f);
            }

            var backgroundRenderer = background.GetComponent<SpriteRenderer>();
            if (backgroundRenderer == null)
            {
                backgroundRenderer = background.gameObject.AddComponent<SpriteRenderer>();
            }

            backgroundRenderer.sprite = GetDefaultRequestBubbleSprite();
            backgroundRenderer.color = new Color(1f, 1f, 1f, 0.95f);
            backgroundRenderer.sortingOrder = 0;

            EnsureRequestIconRenderer(bubble);
        }

        private SpriteRenderer EnsureRequestIconRenderer(GameObject bubble)
        {
            if (requestIconRenderer != null)
            {
                return requestIconRenderer;
            }

            if (bubble == null)
            {
                return null;
            }

            Transform iconTransform = bubble.transform.Find(RequestIconName);
            if (iconTransform == null)
            {
                var iconObject = new GameObject(RequestIconName);
                iconTransform = iconObject.transform;
                iconTransform.SetParent(bubble.transform, false);
                iconTransform.localScale = Vector3.one * 0.55f;
            }

            requestIconRenderer = iconTransform.GetComponent<SpriteRenderer>();
            if (requestIconRenderer == null)
            {
                requestIconRenderer = iconTransform.gameObject.AddComponent<SpriteRenderer>();
            }

            requestIconRenderer.sortingOrder = 1;
            return requestIconRenderer;
        }

        private static Sprite GetDefaultRequestBubbleSprite()
        {
            if (defaultRequestBubbleSprite != null)
            {
                return defaultRequestBubbleSprite;
            }

            const int width = 64;
            const int height = 32;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            Color clear = Color.clear;
            Color fill = Color.white;
            Color border = new Color(0.12f, 0.1f, 0.08f, 1f);

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    float normalizedX = (x + 0.5f - width * 0.5f) / (width * 0.5f - 1f);
                    float normalizedY = (y + 0.5f - height * 0.5f) / (height * 0.5f - 1f);
                    float ellipse = normalizedX * normalizedX + normalizedY * normalizedY;

                    if (ellipse > 1f)
                    {
                        texture.SetPixel(x, y, clear);
                    }
                    else if (ellipse > 0.82f)
                    {
                        texture.SetPixel(x, y, border);
                    }
                    else
                    {
                        texture.SetPixel(x, y, fill);
                    }
                }
            }

            texture.Apply(false, true);
            defaultRequestBubbleSprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), Vector2.one * 0.5f, 32f);
            defaultRequestBubbleSprite.hideFlags = HideFlags.HideAndDontSave;
            return defaultRequestBubbleSprite;
        }

        private static Sprite GetDefaultDrinkOrderSprite(ClientOrderRequest order)
        {
            if (!order.HasDrinkState || !ClientOrderRecipe.IsDefined(order.Kind))
            {
                return null;
            }

            defaultDrinkOrderSprites ??= new Sprite[ClientOrderRecipe.KindCount];
            int index = (int)order.Kind;

            if (defaultDrinkOrderSprites[index] != null)
            {
                return defaultDrinkOrderSprites[index];
            }

            defaultDrinkOrderSprites[index] = CreateDefaultDrinkOrderSprite(order.RequiredDrinkState);
            return defaultDrinkOrderSprites[index];
        }

        private static Sprite CreateDefaultDrinkOrderSprite(DrinkState state)
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            ClearTexture(texture, Color.clear);
            FillRect(texture, 9, 6, 23, 23, new Color(0.93f, 0.88f, 0.78f, 1f));
            FillRect(texture, 11, 8, 21, 17, new Color(0.16f, 0.08f, 0.03f, 1f));

            if (state.HasMilk)
            {
                FillRect(texture, 11, 17, 21, 21, new Color(0.96f, 0.94f, 0.82f, 1f));
            }

            Color syrupColor = GetSyrupIconColor(state.Syrup);

            if (state.Syrup != DrinkSyrupKind.None)
            {
                FillRect(texture, 14, 9, 18, 21, syrupColor);
                FillRect(texture, 12, 19, 20, 21, syrupColor);
            }

            if (state.HasLid)
            {
                FillRect(texture, 7, 23, 25, 26, new Color(0.86f, 0.86f, 0.82f, 1f));
                FillRect(texture, 12, 26, 20, 28, new Color(0.86f, 0.86f, 0.82f, 1f));
            }

            DrawRect(texture, 8, 5, 24, 24, new Color(0.08f, 0.07f, 0.06f, 1f));
            texture.Apply(false, true);

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, 32f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Color GetSyrupIconColor(DrinkSyrupKind syrup)
        {
            switch (syrup)
            {
                case DrinkSyrupKind.Syrup1:
                    return new Color(0.74f, 0.15f, 0.2f, 1f);
                case DrinkSyrupKind.Syrup2:
                    return new Color(0.18f, 0.35f, 0.78f, 1f);
                case DrinkSyrupKind.Syrup3:
                    return new Color(0.78f, 0.52f, 0.14f, 1f);
                default:
                    return Color.clear;
            }
        }

        private static void ClearTexture(Texture2D texture, Color color)
        {
            for (var y = 0; y < texture.height; y++)
            {
                for (var x = 0; x < texture.width; x++)
                {
                    texture.SetPixel(x, y, color);
                }
            }
        }

        private static void FillRect(Texture2D texture, int minX, int minY, int maxX, int maxY, Color color)
        {
            for (var y = minY; y < maxY; y++)
            {
                for (var x = minX; x < maxX; x++)
                {
                    texture.SetPixel(x, y, color);
                }
            }
        }

        private static void DrawRect(Texture2D texture, int minX, int minY, int maxX, int maxY, Color color)
        {
            for (var x = minX; x < maxX; x++)
            {
                texture.SetPixel(x, minY, color);
                texture.SetPixel(x, maxY - 1, color);
            }

            for (var y = minY; y < maxY; y++)
            {
                texture.SetPixel(minX, y, color);
                texture.SetPixel(maxX - 1, y, color);
            }
        }

        private void EnsureRequestVisual(Transform bubbleTransform)
        {
            if (requestVisualInstance != null || requestedDefinition == null || requestedDefinition.HeldItemPrefab == null)
            {
                return;
            }

            requestVisualInstance = Instantiate(requestedDefinition.HeldItemPrefab, bubbleTransform);
            requestVisualInstance.transform.localPosition = Vector3.zero;
            requestVisualInstance.transform.localRotation = Quaternion.identity;
            requestVisualInstance.transform.localScale = requestVisualLocalScale;
            DisablePhysics(requestVisualInstance);
        }

        private void ClearRequestVisual()
        {
            if (requestVisualInstance == null)
            {
                return;
            }

            DestroyRuntimeObject(requestVisualInstance);
            requestVisualInstance = null;
        }

        private static void DisablePhysics(GameObject target)
        {
            Collider[] colliders = target.GetComponentsInChildren<Collider>(true);
            for (var i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = false;
            }

            Rigidbody[] rigidbodies = target.GetComponentsInChildren<Rigidbody>(true);
            for (var i = 0; i < rigidbodies.Length; i++)
            {
                rigidbodies[i].isKinematic = true;
                rigidbodies[i].detectCollisions = false;
            }
        }

        internal void MoveTowardQueueSlot()
        {
            if (MoveAlongRoute(queueRoute, ref queueRouteIndex, tickDeltaTime, true))
            {
                FaceQueueSlotForward();
            }
        }

        internal void MoveTowardExit()
        {
            MoveAlongRoute(exitRoute, ref exitRouteIndex, tickDeltaTime, true);

            if (!exitCompleted && HasReachedExit)
            {
                exitCompleted = true;
                queueController?.CompleteClientExit(this);
            }
        }

        private void BuildQueueRoute(bool includeEntryPath)
        {
            queueRoute = BuildRoute(includeEntryPath ? entryPathPoints : null, TargetSlot);
            queueRouteIndex = 0;
        }

        private void BuildExitRoute()
        {
            exitRoute = BuildRoute(exitPathPoints, ExitPoint);
            exitRouteIndex = 0;
        }

        private static Transform[] BuildRoute(Transform[] pathPoints, Transform finalTarget)
        {
            int count = finalTarget != null ? 1 : 0;

            if (pathPoints != null)
            {
                for (var i = 0; i < pathPoints.Length; i++)
                {
                    if (pathPoints[i] != null)
                    {
                        count++;
                    }
                }
            }

            if (count == 0)
            {
                return System.Array.Empty<Transform>();
            }

            var route = new Transform[count];
            var routeIndex = 0;

            if (pathPoints != null)
            {
                for (var i = 0; i < pathPoints.Length; i++)
                {
                    if (pathPoints[i] != null)
                    {
                        route[routeIndex] = pathPoints[i];
                        routeIndex++;
                    }
                }
            }

            if (finalTarget != null)
            {
                route[routeIndex] = finalTarget;
            }

            return route;
        }

        private bool MoveAlongRoute(Transform[] route, ref int routeIndex, float deltaTime, bool applyFinalTargetRotation)
        {
            if (route == null || routeIndex >= route.Length)
            {
                return true;
            }

            float remainingDistance = Mathf.Max(0f, deltaTime) * moveSpeed;

            while (routeIndex < route.Length)
            {
                Transform target = route[routeIndex];
                if (target == null)
                {
                    routeIndex++;
                    continue;
                }

                Vector3 current = transform.position;
                Vector3 targetPosition = new Vector3(target.position.x, current.y, target.position.z);
                Vector3 toTarget = targetPosition - current;
                float distance = toTarget.magnitude;
                bool finalTarget = routeIndex == route.Length - 1;

                if (distance <= arriveDistance)
                {
                    routeIndex++;

                    if (finalTarget)
                    {
                        if (applyFinalTargetRotation)
                        {
                            FaceTargetForwardOnXZ(target);
                        }

                        return true;
                    }

                    continue;
                }

                FacePosition(targetPosition);

                if (remainingDistance <= 0f)
                {
                    return false;
                }

                if (remainingDistance >= distance)
                {
                    transform.position = targetPosition;
                    remainingDistance -= distance;
                    routeIndex++;

                    if (finalTarget)
                    {
                        if (applyFinalTargetRotation)
                        {
                            FaceTargetForwardOnXZ(target);
                        }

                        return true;
                    }

                    continue;
                }

                transform.position = current + toTarget.normalized * remainingDistance;
                return false;
            }

            return true;
        }

        internal void FaceQueueSlotForward()
        {
            if (TargetSlot != null)
            {
                FaceTargetForwardOnXZ(TargetSlot);
            }
        }

        private void FaceTargetForwardOnXZ(Transform target)
        {
            if (target == null)
            {
                return;
            }

            Vector3 direction = target.forward;
            direction.y = 0f;

            if (direction.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        }

        private void FacePosition(Vector3 targetPosition)
        {
            Vector3 direction = targetPosition - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        }

        private bool HasReached(Transform target)
        {
            if (target == null)
            {
                return false;
            }

            var current = transform.position;
            var targetPosition = new Vector3(target.position.x, current.y, target.position.z);
            return Vector3.Distance(current, targetPosition) <= arriveDistance;
        }

        internal void LeaveQueueAfterAcceptedOrder()
        {
            if (queueController != null)
            {
                queueController.NotifyClientLeaving(this);
            }
            else
            {
                BeginExit();
            }
        }

        internal void EnterTimelineControlAfterAcceptedOrder()
        {
            IsTimelineControlled = true;
            HideRequest();
            queueController?.PublishLevelCompletedIfReady();
        }

        private static void DestroyRuntimeObject(Object target)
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
        public void SetForTests(
            PickupItemDefinition requestedDefinition,
            Transform handSocket,
            GameObject requestBubble,
            bool isFrontClient,
            int queueIndex)
        {
            SetForTests(ClientOrderRequest.CreateLegacy(requestedDefinition, null), handSocket, requestBubble, isFrontClient, queueIndex);
        }

        public void SetForTests(
            ClientOrderRequest requestedOrder,
            Transform handSocket,
            GameObject requestBubble,
            bool isFrontClient,
            int queueIndex)
        {
            this.requestedOrder = requestedOrder;
            requestedDefinition = requestedOrder.Item;
            this.handSocket = handSocket;
            this.requestBubble = requestBubble;
            requestedIcon = requestedOrder.Icon;
            AssignQueuePosition(queueIndex, null, isFrontClient);
            HideRequest();
            HasAcceptedOrder = false;
            AcceptedItemId = string.Empty;
            IsLeaving = false;
            IsTimelineControlled = false;
            SetBrain(null);
        }

        public void SetRequestIconForTests(SpriteRenderer requestIconRenderer, Sprite requestedIcon)
        {
            this.requestIconRenderer = requestIconRenderer;
            this.requestedIcon = requestedIcon;
        }

        public void SetMovementSpeedForTests(float moveSpeed)
        {
            this.moveSpeed = Mathf.Max(0.01f, moveSpeed);
        }

        public void StartEnteringForTests()
        {
            BuildQueueRoute(true);
            SetBrain(CurrentBrainProfile);
        }

        public void TickForTests(float deltaTime)
        {
            Tick(deltaTime);
        }
#endif
    }
}
