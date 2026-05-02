using UnityEngine;

namespace Otval.Interaction
{
    public static class InteractionOutlineController
    {
        private static InteractionOutlineTarget activeTarget;
        private static InteractionOutlineTarget fadingTarget;
        private static float intensity;
        private static float pulsePhase;
        private static float fadeOutStartIntensity;
        private static float fadeOutElapsed;

        public static float Intensity => intensity;

        public static void SetActiveTarget(InteractionOutlineTarget target)
        {
            PruneDestroyedTargets();

            if (activeTarget == target)
            {
                return;
            }

            if (target != null)
            {
                activeTarget = target;
                fadingTarget = target;
                fadeOutStartIntensity = 0f;
                fadeOutElapsed = 0f;
                return;
            }

            if (activeTarget != null)
            {
                fadeOutStartIntensity = intensity;
                fadeOutElapsed = 0f;
            }

            activeTarget = null;
        }

        public static void Step(float deltaTime, float time)
        {
            PruneDestroyedTargets();
            deltaTime = Mathf.Max(0f, deltaTime);
            InteractionOutlineTarget target = activeTarget != null ? activeTarget : fadingTarget;

            if (target == null)
            {
                intensity = 0f;
                pulsePhase = 0f;
                return;
            }

            if (activeTarget != null)
            {
                intensity = Mathf.Clamp01(intensity + deltaTime / Mathf.Max(0.001f, target.FadeInDuration));
            }
            else
            {
                fadeOutElapsed += deltaTime;
                intensity = Mathf.Lerp(fadeOutStartIntensity, 0f, Mathf.Clamp01(fadeOutElapsed / Mathf.Max(0.001f, target.FadeOutDuration)));
            }

            pulsePhase = time * target.PulseSpeed;

            if (activeTarget == null && intensity <= 0f)
            {
                fadingTarget = null;
                pulsePhase = 0f;
            }
        }

        public static InteractionOutlineSnapshot GetSnapshot()
        {
            PruneDestroyedTargets();
            InteractionOutlineTarget target = activeTarget != null ? activeTarget : fadingTarget;

            if (target == null)
            {
                return default;
            }

            return new InteractionOutlineSnapshot(
                target.GetRenderers(),
                target.OutlineMaterial,
                target.Color,
                target.Width,
                intensity,
                target.PulseStrength,
                pulsePhase);
        }

        public static void ClearImmediate()
        {
            activeTarget = null;
            fadingTarget = null;
            intensity = 0f;
            pulsePhase = 0f;
            fadeOutStartIntensity = 0f;
            fadeOutElapsed = 0f;
        }

        private static void PruneDestroyedTargets()
        {
            if (activeTarget == null)
            {
                activeTarget = null;
            }

            if (fadingTarget == null)
            {
                fadingTarget = null;
            }
        }
    }
}
