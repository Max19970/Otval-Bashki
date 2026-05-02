Shader "Otval/Interaction/Outline Glow Composite"
{
    Properties
    {
        _OutlineMask ("Outline Mask", 2D) = "black" {}
        _SilhouetteMask ("Silhouette Mask", 2D) = "black" {}
        _SceneDepthTexture ("Scene Depth Texture", 2D) = "white" {}
        [HDR] _OutlineColor ("Outline Color", Color) = (1, 0.88, 0.35, 1)
        [HDR] _GlowColor ("Glow Color", Color) = (1, 0.72, 0.18, 0.5)
        _OutlineWidth ("Outline Width", Range(0, 12)) = 3
        _GlowWidth ("Glow Width", Range(0, 24)) = 8
        _OutlineIntensity ("Outline Intensity", Range(0, 1)) = 0
        _GlowIntensity ("Glow Intensity", Range(0, 2)) = 0.65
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
                half4 _GlowColor;
                float _OutlineWidth;
                float _GlowWidth;
                float _OutlineIntensity;
                float _GlowIntensity;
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
                float outlineWidth = max(0.0, _OutlineWidth);
                float glowWidth = max(0.0, _GlowWidth);
                float outerWidth = min(24.0, outlineWidth + glowWidth);
                int radius = min(24, (int)ceil(outerWidth));
                float coreSilhouetteEdge = 0.0;
                float glowSilhouetteEdge = 0.0;
                float glowFalloff = 0.0;

                [loop]
                for (int y = -24; y <= 24; y++)
                {
                    [loop]
                    for (int x = -24; x <= 24; x++)
                    {
                        float2 offset = float2(x, y);
                        float distanceToCenter = length(offset);

                        if (distanceToCenter <= outerWidth && abs(x) <= radius && abs(y) <= radius)
                        {
                            float2 uv = input.uv + offset * _OutlineMask_TexelSize.xy;
                            float silhouette = SampleSilhouette(uv);
                            float glowRange = max(0.001, glowWidth);
                            float sampleGlowFalloff = saturate(1.0 - max(0.0, distanceToCenter - outlineWidth) / glowRange);

                            glowFalloff = max(glowFalloff, silhouette * sampleGlowFalloff);
                            glowSilhouetteEdge = max(glowSilhouetteEdge, silhouette);

                            if (distanceToCenter <= outlineWidth)
                            {
                                coreSilhouetteEdge = max(coreSilhouetteEdge, silhouette);
                            }
                        }
                    }
                }

                float outsideCore = saturate(coreSilhouetteEdge - silhouetteCenter);
                float outsideGlow = saturate(glowSilhouetteEdge - silhouetteCenter) * glowFalloff;
                float pulse = lerp(1.0, 0.5 + 0.5 * sin(_PulsePhase * 6.2831853), saturate(_PulseStrength));
                float coreAlpha = outsideCore * saturate(_OutlineIntensity) * pulse * _OutlineColor.a;
                float glowAlpha = outsideGlow * saturate(_OutlineIntensity) * saturate(_GlowIntensity) * pulse * _GlowColor.a;
                float alpha = saturate(max(coreAlpha, glowAlpha));
                half3 color = lerp(_GlowColor.rgb, _OutlineColor.rgb, saturate(coreAlpha));
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
