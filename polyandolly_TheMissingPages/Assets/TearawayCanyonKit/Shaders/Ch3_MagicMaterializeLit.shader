Shader "PolyAndOlly/Ch3_MagicMaterializeLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.87, 0.61, 0.34, 1.0)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.16
        _Metallic ("Metallic", Range(0, 1)) = 0.0
        _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)

        _RevealProgress ("Reveal Progress", Range(0, 1)) = 1.0
        _RevealMinY ("Reveal Min World Y", Float) = 0.0
        _RevealMaxY ("Reveal Max World Y", Float) = 20.0
        _EdgeColor ("Magic Edge Color", Color) = (1.0, 0.86, 0.42, 1.0)
        _EdgeColor2 ("Magic Edge Color 2", Color) = (0.18, 0.92, 0.86, 1.0)
        _EdgeWidth ("Magic Edge Width (m)", Range(0.1, 4.0)) = 1.35
        _EdgeIntensity ("Magic Edge Intensity", Range(0.0, 6.0)) = 3.2
        _ChargeGlow ("Whole-Object Charge Glow", Range(0, 1)) = 0.0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogCoord : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Smoothness;
                float _Metallic;
                half4 _EmissionColor;
                float _RevealProgress;
                float _RevealMinY;
                float _RevealMaxY;
                half4 _EdgeColor;
                half4 _EdgeColor2;
                float _EdgeWidth;
                float _EdgeIntensity;
                float _ChargeGlow;
            CBUFFER_END

            float hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = posInputs.positionCS;
                o.positionWS = posInputs.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float span = max(0.5, _RevealMaxY - _RevealMinY);
                float sweepY = lerp(_RevealMinY - _EdgeWidth * 0.5, _RevealMaxY + _EdgeWidth * 0.6, _RevealProgress);

                // Subtle organic wave along cut plane so reveal feels magical, not a robotic laser scan
                float wave = sin(input.positionWS.x * 0.85 + _Time.y * 5.0) * 0.35 + cos(input.positionWS.z * 0.72 - _Time.y * 4.2) * 0.35;
                float cutHeight = sweepY + wave * (1.0 - step(0.995, _RevealProgress));
                float distBelow = cutHeight - input.positionWS.y;

                if (_RevealProgress < 0.995)
                {
                    clip(distBelow);
                }

                // Simple clean URP Lambert + SH lighting matching Mat_Ch3_* flat-shaded style
                float3 N = normalize(input.normalWS);
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float ndl = saturate(dot(N, mainLight.direction));
                float atten = mainLight.shadowAttenuation * mainLight.distanceAttenuation;

                half3 ambient = SampleSH(N);
                half3 diffuse = _BaseColor.rgb * (ambient + mainLight.color * ndl * atten);
                half3 col = diffuse + _EmissionColor.rgb;

                // Radiant golden-turquoise magic edge band right under the growth frontier
                if (_RevealProgress < 0.995 && distBelow < _EdgeWidth)
                {
                    float edgeT = 1.0 - saturate(distBelow / max(0.05, _EdgeWidth));
                    edgeT = pow(edgeT, 1.5);
                    float shimmer = 0.75 + 0.25 * sin(input.positionWS.x * 4.5 + input.positionWS.z * 3.8 + _Time.y * 14.0);
                    float sparkle = step(0.86, hash31(floor(input.positionWS * 3.2) + floor(_Time.y * 12.0)));
                    half3 edgeCol = lerp(_EdgeColor2.rgb, _EdgeColor.rgb, saturate(edgeT * 1.15 + 0.15 * sin(input.positionWS.y * 2.0)));
                    col += edgeCol * (_EdgeIntensity * edgeT * shimmer + sparkle * edgeT * 1.8);
                }

                // Whole-object anticipation charge glow (for raw blocks about to transform!)
                if (_ChargeGlow > 0.001)
                {
                    float pulse = 0.78 + 0.22 * sin(_Time.y * 18.0 + input.positionWS.y * 1.4);
                    half3 chargeTint = lerp(_EdgeColor.rgb, _EdgeColor2.rgb, 0.5 + 0.5 * sin(_Time.y * 9.0 + input.positionWS.x * 0.4));
                    col = lerp(col, chargeTint * (1.55 * pulse), saturate(_ChargeGlow * 0.78));
                }

                col = MixFog(col, input.fogCoord);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Lit"
}
