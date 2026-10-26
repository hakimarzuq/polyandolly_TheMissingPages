Shader "Universal Render Pipeline/Custom/VolumetricTractorBeam"
{
    Properties
    {
        [HDR] _BaseColor ("Beam Base Color", Color) = (0.15, 0.85, 1.0, 0.45)
        [HDR] _CoreColor ("Beam Core Color", Color) = (0.75, 1.0, 1.0, 0.85)
        _FresnelPower ("Fresnel Softness", Range(0.5, 6.0)) = 2.2
        _GradientFalloff ("Vertical Falloff Power", Range(0.2, 4.0)) = 0.8
        _WaveSpeed ("Energy Wave Speed", Range(0.0, 10.0)) = 2.5
        _WaveFrequency ("Energy Wave Frequency", Range(0.5, 25.0)) = 6.0
        _WaveIntensity ("Energy Wave Intensity", Range(0.0, 1.0)) = 0.35
    }

    SubShader
    {
        Tags 
        { 
            "RenderType" = "Transparent" 
            "Queue" = "Transparent" 
            "RenderPipeline" = "UniversalPipeline" 
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _CoreColor;
                float _FresnelPower;
                float _GradientFalloff;
                float _WaveSpeed;
                float _WaveFrequency;
                float _WaveIntensity;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.normalWS = normalInputs.normalWS;
                output.uv = input.uv;

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 viewDirWS = normalize(GetCameraPositionWS() - input.positionWS);
                float3 normalWS = normalize(input.normalWS);

                // 1. Fresnel Edge Softening (looks volumetric and airy from side, hollow from center)
                float NdotV = abs(dot(normalWS, viewDirWS));
                float fresnel = pow(1.0 - saturate(NdotV), _FresnelPower);

                // 2. Vertical Height Gradient (uv.y: 1.0 at UFO emitter top, 0.0 at ground)
                float vertHeight = saturate(input.uv.y);
                float vertFade = pow(vertHeight * 0.75 + 0.25, _GradientFalloff);

                // 3. Sci-Fi Pulsing Energy Waves
                float wave = sin(input.uv.y * _WaveFrequency - _Time.y * _WaveSpeed) * 0.5 + 0.5;
                float waveFactor = wave * _WaveIntensity;

                // 4. Color and Alpha compositing
                half3 beamColor = lerp(_BaseColor.rgb, _CoreColor.rgb, saturate(fresnel * 0.7 + waveFactor * 0.5));
                float alpha = saturate((_BaseColor.a * (fresnel * 0.65 + 0.35) + waveFactor) * vertFade);

                return half4(beamColor * alpha, alpha);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
