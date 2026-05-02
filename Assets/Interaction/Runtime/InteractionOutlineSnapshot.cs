using UnityEngine;

namespace Otval.Interaction
{
    public readonly struct InteractionOutlineSnapshot
    {
        public InteractionOutlineSnapshot(
            Renderer[] renderers,
            Material outlineMaterial,
            Color color,
            float width,
            float intensity,
            float pulseStrength,
            float pulsePhase)
        {
            Renderers = renderers ?? System.Array.Empty<Renderer>();
            OutlineMaterial = outlineMaterial;
            Color = color;
            Width = Mathf.Max(0f, width);
            Intensity = Mathf.Clamp01(intensity);
            PulseStrength = Mathf.Clamp01(pulseStrength);
            PulsePhase = pulsePhase;
        }

        public Renderer[] Renderers { get; }
        public Material OutlineMaterial { get; }
        public Color Color { get; }
        public float Width { get; }
        public float Intensity { get; }
        public float PulseStrength { get; }
        public float PulsePhase { get; }
        public bool IsVisible => Intensity > 0.0001f && Renderers.Length > 0;
    }
}
