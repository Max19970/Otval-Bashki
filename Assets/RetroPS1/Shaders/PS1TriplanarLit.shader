Shader "Otval/Retro PS1/Triplanar Lit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        [Normal] _NormalMap ("Normal Map", 2D) = "bump" {}
        _NormalStrength ("Normal Strength", Range(0, 2)) = 1
        _MOSMap ("MOS Map (R Metallic, G Occlusion, A Smoothness)", 2D) = "white" {}
        _Metallic ("Metallic", Range(0, 1)) = 0
        _Smoothness ("Smoothness", Range(0, 1)) = 0.45
        _OcclusionStrength ("Occlusion Strength", Range(0, 1)) = 1
        _EmissionMap ("Emission Map", 2D) = "black" {}
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)

        _TriplanarScale ("Triplanar Scale", Range(0.01, 64)) = 1
        _BlendSharpness ("Blend Sharpness", Range(1, 16)) = 4
        _TriplanarFilterStrength ("Triplanar Filter Strength", Range(0, 1)) = 0.35
        _ProjectionOffset ("Projection Offset", Vector) = (0, 0, 0, 0)

        _PS1GeometryStrength ("PS1 Geometry Strength", Range(0, 1)) = 1
        [Toggle] _PS1TextureWobbleEnabled ("Enable PS1 Texture Wobble", Float) = 0
        _PS1TextureWobbleStrength ("PS1 Texture Wobble Strength", Range(0, 1)) = 0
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 shadowCoord : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);
            TEXTURE2D(_MOSMap);
            SAMPLER(sampler_MOSMap);
            TEXTURE2D(_EmissionMap);
            SAMPLER(sampler_EmissionMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _NormalStrength;
                half _Metallic;
                half _Smoothness;
                half _OcclusionStrength;
                half4 _EmissionColor;
                float _TriplanarScale;
                float _BlendSharpness;
                float _TriplanarFilterStrength;
                float4 _ProjectionOffset;
                float _PS1GeometryStrength;
                float _PS1TextureWobbleEnabled;
                float _PS1TextureWobbleStrength;
                float _PS1FogMultiplier;
            CBUFFER_END

            float _PS1VertexSnap;
            float _PS1VertexWarpingStrength;
            float _PS1VertexWarpingSpeed;
            float _PS1UvWobbleStrength;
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

            float3 GetTriplanarWeights(float3 normalWS)
            {
                float3 weights = pow(abs(normalize(normalWS)), max(1.0, _BlendSharpness));
                return weights / max(0.0001, weights.x + weights.y + weights.z);
            }

            float3 GetProjectedPosition(float3 positionWS)
            {
                float wobble = sin((positionWS.x + positionWS.y + positionWS.z + _PS1Time) * 11.0);
                float wobbleAmount = 0.0025
                    * _PS1UvWobbleStrength
                    * saturate(_PS1TextureWobbleStrength)
                    * step(0.5, _PS1TextureWobbleEnabled);
                return positionWS * max(0.01, _TriplanarScale) + _ProjectionOffset.xyz + wobble.xxx * wobbleAmount;
            }

            float2 MirrorUV(float2 uv, float axisSign)
            {
                return axisSign < 0.0 ? float2(-uv.x, uv.y) : uv;
            }

            half4 SampleFootprintFiltered(TEXTURE2D_PARAM(textureName, samplerName), float2 uv)
            {
                float filterStrength = saturate(_TriplanarFilterStrength);
                float2 dx = ddx(uv) * filterStrength * 0.5;
                float2 dy = ddy(uv) * filterStrength * 0.5;
                half4 center = SAMPLE_TEXTURE2D(textureName, samplerName, uv);

                if (filterStrength <= 0.0001)
                {
                    return center;
                }

                half4 diagonalAverage =
                    SAMPLE_TEXTURE2D(textureName, samplerName, uv + dx + dy) +
                    SAMPLE_TEXTURE2D(textureName, samplerName, uv + dx - dy) +
                    SAMPLE_TEXTURE2D(textureName, samplerName, uv - dx + dy) +
                    SAMPLE_TEXTURE2D(textureName, samplerName, uv - dx - dy);
                return center * 0.5h + diagonalAverage * 0.125h;
            }

            half4 SampleTriplanarColor(TEXTURE2D_PARAM(textureName, samplerName), float3 projectedPosition, float3 normalWS, float3 weights)
            {
                half4 xSample = SampleFootprintFiltered(TEXTURE2D_ARGS(textureName, samplerName), MirrorUV(projectedPosition.zy, normalWS.x));
                half4 ySample = SampleFootprintFiltered(TEXTURE2D_ARGS(textureName, samplerName), MirrorUV(projectedPosition.xz, normalWS.y));
                half4 zSample = SampleFootprintFiltered(TEXTURE2D_ARGS(textureName, samplerName), MirrorUV(projectedPosition.xy, -normalWS.z));
                return xSample * weights.x + ySample * weights.y + zSample * weights.z;
            }

            half3 SampleTriplanarNormal(float3 projectedPosition, float3 normalWS, float3 weights)
            {
                half3 xNormal = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, MirrorUV(projectedPosition.zy, normalWS.x)), _NormalStrength);
                half3 yNormal = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, MirrorUV(projectedPosition.xz, normalWS.y)), _NormalStrength);
                half3 zNormal = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, MirrorUV(projectedPosition.xy, -normalWS.z)), _NormalStrength);

                half3 worldX = half3(xNormal.z * sign(normalWS.x), xNormal.y, xNormal.x);
                half3 worldY = half3(yNormal.x, yNormal.z * sign(normalWS.y), yNormal.y);
                half3 worldZ = half3(zNormal.x, zNormal.y, zNormal.z * sign(normalWS.z));
                half3 blended = normalize(worldX * weights.x + worldY * weights.y + worldZ * weights.z);
                return normalize(lerp(normalize(normalWS), blended, saturate(_NormalStrength)));
            }

            half3 ApplySingleLight(Light lightData, half3 albedo, half3 normalWS, half3 viewDirectionWS, half metallic, half smoothness)
            {
                half lightAttenuation = lightData.distanceAttenuation * lightData.shadowAttenuation;
                half ndotl = saturate(dot(normalWS, lightData.direction));
                half3 diffuse = albedo * lightData.color * ndotl;

                half3 halfDirection = SafeNormalize(lightData.direction + viewDirectionWS);
                half specularPower = exp2(lerp(4.0h, 11.0h, smoothness));
                half specularTerm = pow(saturate(dot(normalWS, halfDirection)), specularPower) * smoothness;
                half3 specularColor = lerp(0.04h.xxx, albedo, metallic);
                half3 specular = specularColor * lightData.color * specularTerm;

                return (diffuse + specular) * lightAttenuation;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs basePositionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                float3 warpedPositionWS = WarpWorldPosition(input.positionOS.xyz, basePositionInputs.positionWS, basePositionInputs.positionCS.w);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = SnapClipPosition(TransformWorldToHClip(warpedPositionWS));
                output.positionWS = warpedPositionWS;
                output.normalWS = normalInputs.normalWS;
                output.shadowCoord = TransformWorldToShadowCoord(warpedPositionWS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 baseNormalWS = normalize(input.normalWS);
                half3 weights = GetTriplanarWeights(baseNormalWS);
                float3 projectedPosition = GetProjectedPosition(input.positionWS);

                half4 baseSample = SampleTriplanarColor(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), projectedPosition, baseNormalWS, weights) * _BaseColor;
                half4 mosSample = SampleTriplanarColor(TEXTURE2D_ARGS(_MOSMap, sampler_MOSMap), projectedPosition, baseNormalWS, weights);
                half4 emissionSample = SampleTriplanarColor(TEXTURE2D_ARGS(_EmissionMap, sampler_EmissionMap), projectedPosition, baseNormalWS, weights);

                half metallic = saturate(_Metallic * mosSample.r);
                half occlusion = lerp(1.0h, mosSample.g, _OcclusionStrength);
                half smoothness = saturate(_Smoothness * mosSample.a);
                half3 normalWS = SampleTriplanarNormal(projectedPosition, baseNormalWS, weights);
                half3 viewDirectionWS = SafeNormalize(GetCameraPositionWS() - input.positionWS);

                half3 ambient = SampleSH(normalWS) * baseSample.rgb * occlusion;
                Light mainLight = GetMainLight(input.shadowCoord);
                half3 color = ambient + ApplySingleLight(mainLight, baseSample.rgb, normalWS, viewDirectionWS, metallic, smoothness);

#if defined(_ADDITIONAL_LIGHTS)
                uint additionalLightsCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(additionalLightsCount)
                    Light lightData = GetAdditionalLight(lightIndex, input.positionWS);
                    color += ApplySingleLight(lightData, baseSample.rgb, normalWS, viewDirectionWS, metallic, smoothness);
                LIGHT_LOOP_END
#endif

                color += emissionSample.rgb * _EmissionColor.rgb;

                float distanceToCamera = distance(GetCameraPositionWS(), input.positionWS);
                float ps1FogRange = max(0.01, _PS1FogEnd - _PS1FogStart);
                float ps1FogFactor = saturate((distanceToCamera - _PS1FogStart) / ps1FogRange)
                    * _PS1FogStrength
                    * saturate(_PS1FogMultiplier);
                color = lerp(color, _PS1FogColor.rgb, ps1FogFactor);
                color = MixFog(color, input.fogFactor);

                return half4(color, baseSample.a);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
