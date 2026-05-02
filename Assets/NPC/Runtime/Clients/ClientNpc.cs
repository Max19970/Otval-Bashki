using Otval.Interaction;
using Otval.StateMachine;
using UnityEngine;

namespace Otval.NPC
{
    [DisallowMultipleComponent]
    public sealed class ClientNpc : MonoBehaviour, IInteractionTarget
    {
        [SerializeField] private Transform handSocket;
        [SerializeField] private GameObject requestBubble;
        [SerializeField] private SpriteRenderer requestIconRenderer;
        [SerializeField] private float interactionDistance = 2.5f;
        [SerializeField, Min(0.01f)] private float moveSpeed = 1.5f;
        [SerializeField, Min(0.001f)] private float arriveDistance = 0.05f;
        [SerializeField] private Vector3 requestBubbleLocalPosition = new Vector3(0f, 2.1f, 0f);
        [SerializeField] private Vector3 requestVisualLocalScale = Vector3.one * 0.35f;

        private readonly Otval.StateMachine.StateMachine stateMachine = new();
        private ClientQueueController queueController;
        private PickupItemDefinition requestedDefinition;
        private Sprite requestedIcon;
        private GameObject requestVisualInstance;
        private bool isFrontClient;
        private float tickDeltaTime;
        private bool exitCompleted;
        private ClientEnterState enterState;
        private ClientWaitState waitState;
        private ClientExitState exitState;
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
        public string AcceptedItemId { get; private set; } = string.Empty;
        public string RequestedItemId => requestedDefinition != null ? requestedDefinition.ItemId : string.Empty;

        private void Awake()
        {
            HideRequest();
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            stateMachine.FixedUpdate();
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
            this.queueController = queueController;
            this.requestedDefinition = requestedDefinition;
            this.requestedIcon = requestedIcon;
            this.entryPathPoints = entryPathPoints;
            this.exitPathPoints = exitPathPoints;
            ExitPoint = exitPoint;
            TargetSlot = targetSlot;
            QueueIndex = queueIndex;
            this.isFrontClient = isFrontClient;
            AcceptedItemId = string.Empty;
            IsLeaving = false;
            exitCompleted = false;
            HideRequest();
            BuildQueueRoute(true);
            ConfigureStateMachine();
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
            HideRequest();
            BuildExitRoute();
        }

        public void Tick(float deltaTime)
        {
            tickDeltaTime = Mathf.Max(0f, deltaTime);
            stateMachine.Update();
        }

        internal float TickDeltaTime => tickDeltaTime;
        internal bool HasReachedQueueSlot => TargetSlot == null || HasReached(TargetSlot);
        internal bool HasReachedExit => ExitPoint == null || HasReached(ExitPoint);

        public bool CanInteract(in InteractionRequest request)
        {
            bool withinDistance = request.Distance <= 0f || interactionDistance <= 0f || request.Distance <= interactionDistance;
            bool front = queueController == null ? isFrontClient : queueController.IsFrontClient(this);
            bool reachedRegister = TargetSlot == null || HasReachedQueueSlot;
            return isActiveAndEnabled && front && reachedRegister && !IsLeaving && requestedDefinition != null && withinDistance;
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

            if (heldItemController == null || !heldItemController.HasItemId(RequestedItemId))
            {
                return false;
            }

            PickupItemDefinition acceptedDefinition = heldItemController.CurrentDefinition;
            heldItemController.ClearHeldItem();
            AcceptedItemId = acceptedDefinition.ItemId;
            AttachAcceptedItem(acceptedDefinition);

            if (queueController != null)
            {
                queueController.NotifyClientLeaving(this);
            }
            else
            {
                BeginExit();
            }

            return true;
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

            GameObject bubble = EnsureRequestBubble();
            bubble.SetActive(true);

            if (requestedIcon != null && requestIconRenderer == null)
            {
                requestIconRenderer = bubble.GetComponent<SpriteRenderer>();
                if (requestIconRenderer == null)
                {
                    requestIconRenderer = bubble.AddComponent<SpriteRenderer>();
                }
            }

            if (requestIconRenderer != null)
            {
                requestIconRenderer.sprite = requestedIcon;
            }

            if (requestedIcon == null)
            {
                EnsureRequestVisual(bubble.transform);
            }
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
                return requestBubble;
            }

            var existing = transform.Find("RequestBubble");
            if (existing != null)
            {
                requestBubble = existing.gameObject;
                return requestBubble;
            }

            requestBubble = new GameObject("RequestBubble");
            requestBubble.transform.SetParent(transform, false);
            requestBubble.transform.localPosition = requestBubbleLocalPosition;
            return requestBubble;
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

        private void ConfigureStateMachine()
        {
            enterState = new ClientEnterState(this);
            waitState = new ClientWaitState(this);
            exitState = new ClientExitState(this);
            stateMachine.AddTransition(enterState, waitState, new FuncPredicate(() => HasReachedQueueSlot));
            stateMachine.AddAnyTransition(exitState, new FuncPredicate(() => IsLeaving));
            stateMachine.SetState(enterState);
        }

        internal void MoveTowardQueueSlot()
        {
            if (MoveAlongRoute(queueRoute, ref queueRouteIndex, tickDeltaTime, true))
            {
                ApplyQueueSlotRotation();
            }
        }

        internal void MoveTowardExit()
        {
            MoveAlongRoute(exitRoute, ref exitRouteIndex, tickDeltaTime, false);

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
                            transform.rotation = target.rotation;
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
                            transform.rotation = target.rotation;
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

        private void ApplyQueueSlotRotation()
        {
            if (TargetSlot != null)
            {
                transform.rotation = TargetSlot.rotation;
            }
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
            this.requestedDefinition = requestedDefinition;
            this.handSocket = handSocket;
            this.requestBubble = requestBubble;
            requestedIcon = null;
            AssignQueuePosition(queueIndex, null, isFrontClient);
            HideRequest();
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
            ConfigureStateMachine();
        }

        public void TickForTests(float deltaTime)
        {
            Tick(deltaTime);
        }
#endif
    }
}
