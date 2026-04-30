Shader "Hidden/Otval/PS1FullScreen"
{
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
        }

        ZWrite Off
        Cull Off
        ZTest Always

        Pass
        {
            Name "PS1 Full Screen"

            HLSLPROGRAM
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
                float2 texcoord : TEXCOORD0;
            };

            TEXTURE2D(_BlitTexture);

            float _PS1EffectEnabled;
            float4 _PS1VirtualResolution;
            float _PS1ColorSteps;
            float _PS1DitherStrength;
            float _PS1ScanlineStrength;

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.texcoord = float2((input.vertexID << 1) & 2, input.vertexID & 2);
                output.positionCS = float4(output.texcoord * 2.0 - 1.0, 0.0, 1.0);
#if UNITY_UV_STARTS_AT_TOP
                output.texcoord.y = 1.0 - output.texcoord.y;
#endif
                return output;
            }

            float Bayer4(float2 pixel)
            {
                uint x = (uint)pixel.x & 3u;
                uint y = (uint)pixel.y & 3u;
                uint index = x + y * 4u;
                const float values[16] =
                {
                    0.0,  8.0,  2.0, 10.0,
                    12.0, 4.0, 14.0,  6.0,
                    3.0, 11.0,  1.0,  9.0,
                    15.0, 7.0, 13.0,  5.0
                };
                return values[index] / 16.0;
            }

            float3 Quantize(float3 color, float steps)
            {
                float safeSteps = max(2.0, steps);
                return floor(saturate(color) * (safeSteps - 1.0) + 0.5) / (safeSteps - 1.0);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 virtualResolution = max(_PS1VirtualResolution.xy, float2(64.0, 64.0));
                float2 pixel = floor(input.texcoord * virtualResolution);
                float2 uv = (pixel + 0.5) / virtualResolution;
                float4 color = SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, uv);

                if (_PS1EffectEnabled < 0.5)
                {
                    return color;
                }

                float dither = (Bayer4(pixel) - 0.5) * _PS1DitherStrength / max(2.0, _PS1ColorSteps);
                color.rgb = Quantize(color.rgb + dither.xxx, _PS1ColorSteps);

                float scanline = 1.0 - (step(0.5, frac(pixel.y * 0.5)) * _PS1ScanlineStrength);
                color.rgb *= scanline;

                float2 centered = input.texcoord * 2.0 - 1.0;
                float vignette = saturate(1.0 - dot(centered, centered) * 0.16);
                color.rgb *= lerp(1.0, vignette, 0.35);

                return color;
            }
            ENDHLSL
        }
    }
}
