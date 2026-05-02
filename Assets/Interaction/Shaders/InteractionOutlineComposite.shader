Shader "Otval/Interaction/Outline Composite"
{
    Properties
    {
        _OutlineMask ("Outline Mask", 2D) = "black" {}
        _SilhouetteMask ("Silhouette Mask", 2D) = "black" {}
        _SceneDepthTexture ("Scene Depth Texture", 2D) = "white" {}
        [HDR] _OutlineColor ("Outline Color", Color) = (1, 0.88, 0.35, 1)
        _OutlineWidth ("Outline Width", Range(0, 12)) = 3
        _OutlineIntensity ("Outline Intensity", Range(0, 1)) = 0
        _PulseStrength ("Pulse Strength", Range(0, 1)) = 0
        _PulsePhase ("Pulse Phase", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Overlay"
        }

        Pass
        {
            Name "Composite"
            ZTest Always
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                uint vertexID : SV_VertexID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_SilhouetteMask);
            SAMPLER(sampler_SilhouetteMask);

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
                float _OutlineIntensity;
                float _PulseStrength;
                float _PulsePhase;
                float4 _OutlineMask_TexelSize;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float2 uv = float2((input.vertexID << 1) & 2, input.vertexID & 2);
                output.positionCS = float4(uv * 2.0 - 1.0, 0.0, 1.0);
#if UNITY_UV_STARTS_AT_TOP
                output.positionCS.y = -output.positionCS.y;
#endif
                output.uv = uv;
                return output;
            }

            half SampleSilhouette(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_SilhouetteMask, sampler_SilhouetteMask, uv).r;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float silhouetteCenter = SampleSilhouette(input.uv);
                float width = max(0.0, _OutlineWidth);
                int radius = min(12, (int)ceil(width));
                float silhouetteEdge = 0.0;

                [loop]
                for (int y = -12; y <= 12; y++)
                {
                    [loop]
                    for (int x = -12; x <= 12; x++)
                    {
                        float2 offset = float2(x, y);
                        float distanceToCenter = length(offset);

                        if (distanceToCenter <= width && abs(x) <= radius && abs(y) <= radius)
                        {
                            float2 uv = input.uv + offset * _OutlineMask_TexelSize.xy;
                            silhouetteEdge = max(silhouetteEdge, SampleSilhouette(uv));
                        }
                    }
                }

                float outsideSilhouette = saturate(silhouetteEdge - silhouetteCenter);
                float outline = outsideSilhouette;
                float pulse = lerp(1.0, 0.5 + 0.5 * sin(_PulsePhase * 6.2831853), saturate(_PulseStrength));
                half alpha = outline * saturate(_OutlineIntensity) * pulse * _OutlineColor.a;
                return half4(_OutlineColor.rgb, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
