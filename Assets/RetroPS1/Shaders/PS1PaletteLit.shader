Shader "Otval/Retro PS1/Palette Lit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _EmissionMap ("Emission Map", 2D) = "black" {}
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _LightingStrength ("Lighting Strength", Range(0, 1)) = 0.55
        _PS1GeometryStrength ("PS1 Geometry Strength", Range(0, 1)) = 1
        _PS1FogMultiplier ("PS1 Fog Multiplier", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_EmissionMap);
            SAMPLER(sampler_EmissionMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _EmissionColor;
                float _LightingStrength;
                float _PS1GeometryStrength;
                float _PS1FogMultiplier;
            CBUFFER_END

            float _PS1VertexSnap;
            float _PS1VertexWarpingStrength;
            float _PS1VertexWarpingSpeed;
            float4 _PS1FogColor;
            float _PS1FogStart;
            float _PS1FogEnd;
            float _PS1FogStrength;
            float _PS1Time;

            float Hash11(float value)
            {
                return frac(sin(value) * 43758.5453123);
            }

            float4 SnapClipPosition(float4 positionCS)
            {
                float snap = _PS1VertexSnap * saturate(_PS1GeometryStrength);
                if (snap <= 0.0)
                {
                    return positionCS;
                }

                float snapFade = saturate((positionCS.w - 0.25) / 1.25);
                float snapSize = snap * snapFade;
                if (snapSize <= 0.00001)
                {
                    return positionCS;
                }

                float2 ndc = positionCS.xy / max(0.0001, positionCS.w);
                ndc = floor(ndc / snapSize + 0.5) * snapSize;
                positionCS.xy = ndc * positionCS.w;
                return positionCS;
            }

            float3 WarpWorldPosition(float3 positionOS, float3 positionWS, float clipW)
            {
                float strength = _PS1VertexWarpingStrength * saturate(_PS1GeometryStrength);
                if (strength <= 0.0)
                {
                    return positionWS;
                }

                float warpFade = saturate((clipW - 0.25) / 1.25);
                if (warpFade <= 0.00001)
                {
                    return positionWS;
                }

                float3 objectOriginWS = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
                float objectSeed = dot(objectOriginWS, float3(0.1031, 0.11369, 0.13787));
                float vertexSeed = dot(positionOS, float3(12.9898, 78.233, 37.719)) + objectSeed * 19.19;
                float objectOffset = Hash11(objectSeed + 4.7) * 8.0;
                float objectAmplitude = lerp(0.75, 1.25, Hash11(objectSeed + 17.0));
                float vertexAmplitude = lerp(0.65, 1.35, Hash11(vertexSeed + 31.0));
                float speed = max(0.0, _PS1VertexWarpingSpeed);
                float steppedTime = floor((_PS1Time * speed + objectOffset) * 8.0) / 8.0;
                float3 jitter = float3(
                    sin(vertexSeed + steppedTime * lerp(0.71, 1.29, Hash11(objectSeed + 1.0))),
                    sin(vertexSeed * 1.37 + steppedTime * lerp(0.83, 1.47, Hash11(objectSeed + 2.0)) + 2.1) * 0.6,
                    sin(vertexSeed * 1.91 + steppedTime * lerp(0.67, 1.21, Hash11(objectSeed + 3.0)) + 4.2));
                return positionWS + jitter * (strength * warpFade * objectAmplitude * vertexAmplitude);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs basePositionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                float3 warpedPositionWS = WarpWorldPosition(input.positionOS.xyz, basePositionInputs.positionWS, basePositionInputs.positionCS.w);

                output.positionCS = SnapClipPosition(TransformWorldToHClip(warpedPositionWS));
                output.positionWS = warpedPositionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                half3 emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv).rgb * _EmissionColor.rgb;

                Light mainLight = GetMainLight();
                half ndotl = saturate(dot(normalize(input.normalWS), mainLight.direction));
                half3 lit = albedo.rgb * lerp(1.0h, ndotl * mainLight.color, _LightingStrength);
                lit += emission;

                float distanceToCamera = distance(GetCameraPositionWS(), input.positionWS);
                float fogRange = max(0.01, _PS1FogEnd - _PS1FogStart);
                float fogFactor = saturate((distanceToCamera - _PS1FogStart) / fogRange)
                    * _PS1FogStrength
                    * saturate(_PS1FogMultiplier);
                lit = lerp(lit, _PS1FogColor.rgb, fogFactor);

                return half4(lit, albedo.a);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
