Shader "PolyAndOlly/Ch4_SkyOceanVista"
{
    Properties
    {
        _DeepColor ("Deep Ocean Color", Color) = (0.09, 0.24, 0.42, 1.0)
        _ShallowColor ("Mid Ocean Teal", Color) = (0.16, 0.38, 0.56, 1.0)
        _SkyReflectColor ("Sunset Sky Reflect", Color) = (0.98, 0.78, 0.58, 1.0)
        _HorizonColor ("Horizon Melt Color", Color) = (0.92, 0.80, 0.68, 1.0)
        _SunSpecColor ("Golden Sun Specular", Color) = (1.0, 0.90, 0.64, 1.0)
        _SunDirection ("Sun Direction (Normalized)", Vector) = (-0.448, 0.301, 0.842, 0.0)
        _WaveScale ("Wave Tiling", Range(0.005, 0.12)) = 0.032
        _WaveSpeed ("Wave Speed", Range(0.05, 2.0)) = 0.42
        _SpecPower ("Sun Path Tightness", Range(8.0, 256.0)) = 64.0
        _SpecIntensity ("Sun Path Intensity", Range(0.0, 4.0)) = 2.1
        _FadeStart ("Horizon Melt Start Radius", Range(150.0, 900.0)) = 420.0
        _FadeEnd ("Horizon Melt End Radius", Range(300.0, 1400.0)) = 820.0
    }

    SubShader
    {
        Tags { "Queue"="Transparent-25" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Back
        ZWrite On

        Pass
        {
            Name "SkyOceanVista"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 posWS      : TEXCOORD0;
                float  fogCoord   : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShallowColor;
                half4 _SkyReflectColor;
                half4 _HorizonColor;
                half4 _SunSpecColor;
                float4 _SunDirection;
                float _WaveScale;
                float _WaveSpeed;
                float _SpecPower;
                float _SpecIntensity;
                float _FadeStart;
                float _FadeEnd;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.53);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(hash21(i), hash21(i + float2(1, 0)), f.x),
                    lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), f.x),
                    f.y
                );
            }

            float waveHeight(float2 xz, float t)
            {
                float w1 = vnoise(xz * _WaveScale + float2(t * 0.45, t * 0.30));
                float w2 = vnoise(xz * (_WaveScale * 2.35) + float2(-t * 0.60, t * 0.52) + 17.3);
                float w3 = vnoise(xz * (_WaveScale * 5.10) + float2(t * 0.85, -t * 0.70) + 41.7);
                return w1 * 0.55 + w2 * 0.30 + w3 * 0.15;
            }

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs vpi = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = vpi.positionCS;
                o.posWS = vpi.positionWS;
                o.fogCoord = ComputeFogFactor(vpi.positionCS.z);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float2 xz = input.posWS.xz;

                // Finite-difference stylized wave normal
                float eps = 1.6;
                float hC = waveHeight(xz, t);
                float hX = waveHeight(xz + float2(eps, 0.0), t);
                float hZ = waveHeight(xz + float2(0.0, eps), t);
                float3 nWS = normalize(float3((hC - hX) * 1.45, 1.0, (hC - hZ) * 1.45));

                float3 viewDir = normalize(_WorldSpaceCameraPos - input.posWS);
                float3 sunDir = normalize(_SunDirection.xyz);

                // Fresnel grazing sunset reflection
                float ndotv = saturate(dot(nWS, viewDir));
                float fresnel = pow(1.0 - ndotv, 3.2);

                // Subtle wave crest foam sparkles
                float crest = smoothstep(0.68, 0.88, hC);

                // Blazing golden sun specular path shimmering across the water!
                float3 halfVec = normalize(sunDir + viewDir);
                float specTight = pow(saturate(dot(nWS, halfVec)), _SpecPower);
                float specBroad = pow(saturate(dot(nWS, halfVec)), _SpecPower * 0.16) * 0.42;
                float sunShimmer = (specTight + specBroad) * _SpecIntensity;

                half3 baseOcean = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(hC * 1.15));
                half3 col = lerp(baseOcean, _SkyReflectColor.rgb, saturate(fresnel * 0.52));
                col += _SunSpecColor.rgb * (sunShimmer + crest * 0.22);

                // Smooth radial horizon melt + alpha fade -> 100% ZERO visible square ocean edges!
                float distFromCenter = length(xz - float2(0.0, 210.0));
                float radialMelt = smoothstep(_FadeStart, _FadeEnd, distFromCenter);
                col = lerp(col, _HorizonColor.rgb, radialMelt * 0.85);
                col = MixFog(col, input.fogCoord);
                float edgeAlpha = 1.0 - smoothstep(_FadeStart + 120.0, _FadeEnd + 30.0, distFromCenter);
                return half4(col, saturate(edgeAlpha));
            }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Lit"
}
