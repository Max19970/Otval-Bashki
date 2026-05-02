using UnityEngine;

namespace Otval.Interaction
{
    [DisallowMultipleComponent]
    public sealed class InteractionOutlineTarget : MonoBehaviour
    {
        [SerializeField] private bool includeChildren = true;
        [SerializeField] private Renderer[] explicitRenderers;
        [SerializeField] private Material outlineMaterial;
        [SerializeField] private Color color = new Color(1f, 0.88f, 0.35f, 1f);
        [SerializeField, Min(0f)] private float width = 3f;
        [SerializeField, Min(0.001f)] private float fadeInDuration = 0.12f;
        [SerializeField, Min(0.001f)] private float fadeOutDuration = 0.18f;
        [SerializeField, Range(0f, 1f)] private float pulseStrength = 0.18f;
        [SerializeField, Min(0f)] private float pulseSpeed = 2f;

        public Color Color => color;
        public Material OutlineMaterial => outlineMaterial;
        public float Width => width;
        public float FadeInDuration => fadeInDuration;
        public float FadeOutDuration => fadeOutDuration;
        public float PulseStrength => pulseStrength;
        public float PulseSpeed => pulseSpeed;

        public Renderer[] GetRenderers()
        {
            if (explicitRenderers != null && explicitRenderers.Length > 0)
            {
                return FilterRenderers(explicitRenderers);
            }

            Renderer[] renderers = includeChildren
                ? GetComponentsInChildren<Renderer>(true)
                : GetComponents<Renderer>();
            return FilterRenderers(renderers);
        }

        private static Renderer[] FilterRenderers(Renderer[] source)
        {
            if (source == null || source.Length == 0)
            {
                return System.Array.Empty<Renderer>();
            }

            var count = 0;

            for (var i = 0; i < source.Length; i++)
            {
                if (source[i] != null)
                {
                    count++;
                }
            }

            if (count == source.Length)
            {
                return source;
            }

            var filtered = new Renderer[count];
            var index = 0;

            for (var i = 0; i < source.Length; i++)
            {
                if (source[i] != null)
                {
                    filtered[index] = source[i];
                    index++;
                }
            }

            return filtered;
        }

#if UNITY_EDITOR
        public void SetStyleForTests(Color color, float width, float pulseStrength, float pulseSpeed)
        {
            this.color = color;
            this.width = width;
            this.pulseStrength = pulseStrength;
            this.pulseSpeed = pulseSpeed;
        }

        public void SetMaterialForTests(Material material)
        {
            outlineMaterial = material;
        }

        public void SetTimingsForTests(float fadeInDuration, float fadeOutDuration)
        {
            this.fadeInDuration = Mathf.Max(0.001f, fadeInDuration);
            this.fadeOutDuration = Mathf.Max(0.001f, fadeOutDuration);
        }
#endif

        private void OnValidate()
        {
            width = Mathf.Max(0f, width);
            fadeInDuration = Mathf.Max(0.001f, fadeInDuration);
            fadeOutDuration = Mathf.Max(0.001f, fadeOutDuration);
            pulseStrength = Mathf.Clamp01(pulseStrength);
            pulseSpeed = Mathf.Max(0f, pulseSpeed);
        }
    }
}
