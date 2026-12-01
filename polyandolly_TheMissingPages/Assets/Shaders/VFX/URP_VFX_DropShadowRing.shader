Shader "PolyAndOlly/VFX/DropShadowRing"
{
    Properties
    {
        [MainTexture] _BaseMap("Drop Shadow & Ring Mask", 2D) = "white" {}
        _ShadowColor("Inner Shadow Color", Color) = (0.04, 0.06, 0.12, 0.45)
        _RingColor("Outer Target Ring Color", Color) = (0.25, 0.92, 1.0, 0.85)
        _GlobalAlpha("Global Opacity", Range(0.0, 1.0)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent-10"
            "IgnoreProjector" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest LEqual
        Offset -2, -2

        Pass
        {
            Name "DropShadowRing"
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
                float4 _BaseMap_ST;
                half4  _ShadowColor;
                half4  _RingColor;
                half   _GlobalAlpha;
            CBUFFER_END

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half mask = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a;
                float2 p = (input.uv - 0.5) * 2.0;
                float r = length(p);
                half isRing = smoothstep(0.75, 0.81, r);

                half4 col = lerp(_ShadowColor, _RingColor, isRing);
                half alpha = mask * col.a * input.color.a * _GlobalAlpha;
                return half4(col.rgb * input.color.rgb, saturate(alpha));
            }
            ENDHLSL
        }
    }
}
