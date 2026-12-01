Shader "PolyAndOlly/VFX/StylizedShockRing"
{
    Properties
    {
        [MainColor] _BaseColor("Tint Color", Color) = (1, 1, 1, 1)
        [HDR] _EmissionColor("HDR Glow", Color) = (1.3, 1.3, 1.3, 1)
        [MainTexture] _BaseMap("Ring Texture", 2D) = "white" {}
        _NoiseMap("Wobble Noise", 2D) = "gray" {}
        _WobbleAmp("Radial Wobble Amplitude", Range(0.0, 0.15)) = 0.025
        _ScrollSpeed("Noise Scroll Speed", Float) = 1.8
        _AdditiveBoost("Additive Glow Blend", Range(0.0, 1.0)) = 0.35
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest LEqual

        Pass
        {
            Name "ShockRingUnlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float2 noiseUv    : TEXCOORD1;
                half4  color      : COLOR;
                float  fogFactor  : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _NoiseMap_ST;
                half4  _BaseColor;
                half4  _EmissionColor;
                half   _WobbleAmp;
                float  _ScrollSpeed;
                half   _AdditiveBoost;
            CBUFFER_END

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NoiseMap);
            SAMPLER(sampler_NoiseMap);

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.noiseUv = TRANSFORM_TEX(input.uv, _NoiseMap) + float2(_Time.y * _ScrollSpeed * 0.25, -_Time.y * _ScrollSpeed * 0.15);
                output.color = input.color;
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half n = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, input.noiseUv).r - 0.5h;
                float2 centered = input.uv - 0.5;
                float2 uv = input.uv + centered * (n * _WobbleAmp * 2.0h);

                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
                half4 tint = _BaseColor * input.color;
                half alpha = saturate(tex.a * tint.a);

                half3 rgb = tex.rgb * tint.rgb * _EmissionColor.rgb * (1.0h + _AdditiveBoost);
                rgb = MixFog(rgb, input.fogFactor);
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
}
