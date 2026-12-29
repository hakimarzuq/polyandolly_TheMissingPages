Shader "PolyAndOlly/VFX/TelekinesisBeam"
{
    Properties
    {
        [HDR] _CoreColor("Core Beam Color", Color) = (0.35, 2.2, 2.5, 1)
        [HDR] _EdgeColor("Outer Ribbon Color", Color) = (0.15, 0.9, 1.8, 1)
        _NoiseMap("Flow Noise", 2D) = "white" {}
        _ScrollSpeed("Energy Flow Speed", Float) = 2.8
        _PulseFreq("Pulse Frequency", Float) = 6.0
        _WaveAmp("Vertex Ribbon Wobble", Range(0.0, 0.25)) = 0.04
        _CoreWidth("Core Sharpness", Range(1.0, 8.0)) = 3.2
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

        Blend SrcAlpha One
        Cull Off
        ZWrite Off
        ZTest LEqual

        Pass
        {
            Name "TelekinesisRibbon"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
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
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _NoiseMap_ST;
                half4  _CoreColor;
                half4  _EdgeColor;
                float  _ScrollSpeed;
                float  _PulseFreq;
                float  _WaveAmp;
                float  _CoreWidth;
            CBUFFER_END

            TEXTURE2D(_NoiseMap);
            SAMPLER(sampler_NoiseMap);

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 posOS = input.positionOS.xyz;
                float env = sin(saturate(input.uv.x) * 3.14159265);
                posOS.y += sin(input.uv.x * 10.0 - _Time.y * _PulseFreq) * _WaveAmp * env;

                VertexPositionInputs posInputs = GetVertexPositionInputs(posOS);
                output.positionCS = posInputs.positionCS;
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float2 uv1 = input.uv * _NoiseMap_ST.xy + float2(-_Time.y * _ScrollSpeed, 0.0);
                float2 uv2 = input.uv * (_NoiseMap_ST.xy * 1.7) + float2(-_Time.y * _ScrollSpeed * 1.45, 0.37);
                half n1 = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, uv1).r;
                half n2 = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, uv2).r;
                half flow = saturate(n1 * 0.6h + n2 * 0.4h);

                // Cross-section falloff (uv.y = 0..1 across LineRenderer width)
                half distFromCenter = abs(input.uv.y - 0.5h) * 2.0h;
                half edgeMask = saturate(1.0h - distFromCenter);
                edgeMask = pow(edgeMask, 1.35h);

                half coreMask = pow(edgeMask, (half)_CoreWidth);
                half endFade = smoothstep(0.0, 0.025, input.uv.x) * smoothstep(1.0, 0.975, input.uv.x);
                half pulse = 0.85h + 0.15h * sin(_Time.y * _PulseFreq - input.uv.x * 8.0);

                half3 col = lerp(_EdgeColor.rgb, _CoreColor.rgb, coreMask) * (0.65h + flow * 0.75h) * pulse * input.color.rgb;
                half alpha = saturate(edgeMask * (0.45h + flow * 0.65h) * endFade * input.color.a);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
