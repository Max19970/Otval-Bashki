using UnityEngine;

namespace Otval.RetroPS1
{
    public static class PS1ShaderIDs
    {
        public static readonly int EffectEnabled = Shader.PropertyToID("_PS1EffectEnabled");
        public static readonly int VirtualResolution = Shader.PropertyToID("_PS1VirtualResolution");
        public static readonly int ColorSteps = Shader.PropertyToID("_PS1ColorSteps");
        public static readonly int DitherStrength = Shader.PropertyToID("_PS1DitherStrength");
        public static readonly int ScanlineStrength = Shader.PropertyToID("_PS1ScanlineStrength");
        public static readonly int VertexSnap = Shader.PropertyToID("_PS1VertexSnap");
        public static readonly int VertexWarpingStrength = Shader.PropertyToID("_PS1VertexWarpingStrength");
        public static readonly int VertexWarpingSpeed = Shader.PropertyToID("_PS1VertexWarpingSpeed");
        public static readonly int UvWobbleStrength = Shader.PropertyToID("_PS1UvWobbleStrength");
        public static readonly int FogColor = Shader.PropertyToID("_PS1FogColor");
        public static readonly int FogStart = Shader.PropertyToID("_PS1FogStart");
        public static readonly int FogEnd = Shader.PropertyToID("_PS1FogEnd");
        public static readonly int FogStrength = Shader.PropertyToID("_PS1FogStrength");
        public static readonly int Time = Shader.PropertyToID("_PS1Time");
    }
}
