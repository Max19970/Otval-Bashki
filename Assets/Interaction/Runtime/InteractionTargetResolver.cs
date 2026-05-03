using UnityEngine;

namespace Otval.Interaction
{
    public static class InteractionTargetResolver
    {
        private const float MinimumFocusScore = 0.01f;

        public static bool TryResolve(Transform viewTransform, GameObject actor, float maxDistance, LayerMask layerMask, out InteractionTargetHit hit)
        {
            hit = default;

            if (viewTransform == null || maxDistance <= 0f)
            {
                return false;
            }

            if (TryResolveRaycast(viewTransform, actor, maxDistance, layerMask, out hit))
            {
                return true;
            }

            return TryResolveFocusPoint(viewTransform, actor, maxDistance, out hit);
        }

        public static float CalculateFocusScore(Transform viewTransform, Vector3 point, float maxDistance)
        {
            if (viewTransform == null || maxDistance <= 0f)
            {
                return 0f;
            }

            Vector3 toPoint = point - viewTransform.position;
            float forwardDistance = Vector3.Dot(viewTransform.forward, toPoint);

            if (forwardDistance <= 0f || forwardDistance > maxDistance)
            {
                return 0f;
            }

            Vector3 closestPointOnRay = viewTransform.position + viewTransform.forward * forwardDistance;
            float lateralDistance = Vector3.Distance(point, closestPointOnRay);
            float lateralScore = Mathf.Clamp01(1f - lateralDistance);
            float distanceScore = Mathf.Clamp01(1f - forwardDistance / maxDistance);
            return lateralScore * 0.8f + distanceScore * 0.2f;
        }

        private static bool TryResolveRaycast(Transform viewTransform, GameObject actor, float maxDistance, LayerMask layerMask, out InteractionTargetHit hit)
        {
            hit = default;

            if (!Physics.Raycast(viewTransform.position, viewTransform.forward, out RaycastHit raycastHit, maxDistance, layerMask, QueryTriggerInteraction.Collide))
            {
                return false;
            }

            if (!TryGetTargetFromCollider(raycastHit.collider, out IInteractionTarget target))
            {
                return false;
            }

            var request = new InteractionRequest(actor, viewTransform, target, InteractionInputPhase.None, Time.time, raycastHit.distance, raycastHit.point);

            if (!target.CanInteract(request))
            {
                return false;
            }

            hit = new InteractionTargetHit(target, raycastHit.distance, raycastHit.point, 1f);
            return true;
        }

        private static bool TryResolveFocusPoint(Transform viewTransform, GameObject actor, float maxDistance, out InteractionTargetHit hit)
        {
            hit = default;
            float bestScore = 0f;
            Collider[] colliders = Physics.OverlapSphere(viewTransform.position, maxDistance, ~0, QueryTriggerInteraction.Collide);

            for (var i = 0; i < colliders.Length; i++)
            {
                InteractionFocusPoint focusPoint = colliders[i] != null ? colliders[i].GetComponentInParent<InteractionFocusPoint>() : null;

                if (focusPoint == null || !focusPoint.isActiveAndEnabled || !focusPoint.TryGetTarget(out IInteractionTarget target))
                {
                    continue;
                }

                float distance = Vector3.Distance(viewTransform.position, focusPoint.transform.position);
                var request = new InteractionRequest(actor, viewTransform, target, InteractionInputPhase.None, Time.time, distance, focusPoint.transform.position);

                if (!target.CanInteract(request))
                {
                    continue;
                }

                float baseScore = CalculateFocusScore(viewTransform, focusPoint.transform.position, maxDistance);
                float score = baseScore + Mathf.Clamp01(focusPoint.FocusRadius);

                if (score <= MinimumFocusScore || score <= bestScore)
                {
                    continue;
                }

                bestScore = score;
                hit = new InteractionTargetHit(target, distance, focusPoint.transform.position, score);
            }

            return hit.Target != null;
        }

        private static bool TryGetTargetFromCollider(Collider hitCollider, out IInteractionTarget target)
        {
            target = null;

            if (hitCollider == null)
            {
                return false;
            }

            if (Interactable.TryGetRegisteredTarget(hitCollider, out target))
            {
                return true;
            }

            target = hitCollider.GetComponentInParent<IInteractionTarget>();
            return target != null;
        }
    }
}
