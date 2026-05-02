Shader "Otval/Interaction/Outline Mask"
{
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        struct Attributes
        {
            float4 positionOS : POSITION;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
        };

        float _PS1VertexSnap;
        float _PS1VertexWarpingStrength;
        float _PS1VertexWarpingSpeed;
        float _PS1Time;

        float Hash11(float value)
        {
            return frac(sin(value) * 43758.5453123);
        }

        float4 SnapClipPosition(float4 positionCS)
        {
            if (_PS1VertexSnap <= 0.0)
            {
                return positionCS;
            }

            float snapFade = saturate((positionCS.w - 0.25) / 1.25);
            float snapSize = _PS1VertexSnap * snapFade;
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
            if (_PS1VertexWarpingStrength <= 0.0)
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
            return positionWS + jitter * (_PS1VertexWarpingStrength * warpFade * objectAmplitude * vertexAmplitude);
        }

        Varyings Vert(Attributes input)
        {
            Varyings output;
            VertexPositionInputs basePositionInputs = GetVertexPositionInputs(input.positionOS.xyz);
            float3 warpedPositionWS = WarpWorldPosition(input.positionOS.xyz, basePositionInputs.positionWS, basePositionInputs.positionCS.w);

            output.positionCS = SnapClipPosition(TransformWorldToHClip(warpedPositionWS));
            return output;
        }

        half4 Frag(Varyings input) : SV_Target
        {
            return half4(1.0h, 1.0h, 1.0h, 1.0h);
        }
        ENDHLSL

        Pass
        {
            Name "Mask"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            ZTest LEqual
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }

        Pass
        {
            Name "Silhouette"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            ZTest Always
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }

    FallBack Off
}
