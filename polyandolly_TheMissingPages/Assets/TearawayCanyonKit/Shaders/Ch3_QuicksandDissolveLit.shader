Shader "PolyAndOlly/Ch3_QuicksandDissolveLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.87, 0.61, 0.34, 1.0)
        _EdgeColor ("Dissolve Edge Color", Color) = (0.38, 0.20, 0.11, 1.0)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.12
        _MeltAmount ("Melt Amount (0=Solid, 1=Gone)", Range(0, 1)) = 0.0
        _EdgeWidth ("Crumble Edge Width", Range(0.01, 0.25)) = 0.11
        _NoiseScale ("Grain Noise Scale", Float) = 2.6
        _RadialBias ("Outer-Rim-First Bias", Range(0, 1)) = 0.48
        _SlabHalfRadius ("Approx Slab Half-Size (XZ)", Float) = 2.5
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Cull Back

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _EdgeColor;
            half _Smoothness;
            float _MeltAmount;
            float _EdgeWidth;
            float _NoiseScale;
            float _RadialBias;
            float _SlabHalfRadius;
        CBUFFER_END

        float Hash31(float3 p)
        {
            p = frac(p * 0.1031);
            p += dot(p, p.yzx + 33.33);
            return frac((p.x + p.y) * p.z);
        }

        float ValueNoise3D(float3 p)
        {
            float3 i = floor(p);
            float3 f = frac(p);
            f = f * f * (3.0 - 2.0 * f);

            float n000 = Hash31(i + float3(0, 0, 0));
            float n100 = Hash31(i + float3(1, 0, 0));
            float n010 = Hash31(i + float3(0, 1, 0));
            float n110 = Hash31(i + float3(1, 1, 0));
            float n001 = Hash31(i + float3(0, 0, 1));
            float n101 = Hash31(i + float3(1, 0, 1));
            float n011 = Hash31(i + float3(0, 1, 1));
            float n111 = Hash31(i + float3(1, 1, 1));

            float nx00 = lerp(n000, n100, f.x);
            float nx10 = lerp(n010, n110, f.x);
            float nx01 = lerp(n001, n101, f.x);
            float nx11 = lerp(n011, n111, f.x);
            float nxy0 = lerp(nx00, nx10, f.y);
            float nxy1 = lerp(nx01, nx11, f.y);
            return lerp(nxy0, nxy1, f.z);
        }

        float SampleMeltMask(float3 posOS)
        {
            float nCoarse = ValueNoise3D(posOS * _NoiseScale);
            float nFine = ValueNoise3D(posOS * (_NoiseScale * 3.1) + 7.3);
            float n = nCoarse * 0.72 + nFine * 0.28;
            // Erode from outer rim inward so slab looks like crumbling sand melting off a chasm!
            float rimDist = saturate(max(abs(posOS.x), abs(posOS.z)) / max(0.5, _SlabHalfRadius));
            float mask = n * (1.0 - _RadialBias) + (1.0 - rimDist) * _RadialBias;
            return mask;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 posOS      : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.posOS = IN.positionOS.xyz;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float diff = SampleMeltMask(IN.posOS) - (_MeltAmount * 1.06 - 0.03);
                clip(diff);

                float edgeFactor = (_MeltAmount > 0.005) ? (1.0 - smoothstep(0.0, _EdgeWidth, diff)) : 0.0;
                half3 albedo = lerp(_BaseColor.rgb, _EdgeColor.rgb, edgeFactor * 0.85);
                // Subtle darkening as slab turns soft/crumbling
                albedo *= lerp(1.0, 0.72, saturate(_MeltAmount * 0.85));

                float3 N = normalize(IN.normalWS);
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half ndl = saturate(dot(N, mainLight.direction));
                half3 diffuse = albedo * mainLight.color * (ndl * mainLight.shadowAttenuation);
                half3 amb = SampleSH(N) * albedo * 1.15;
                half3 col = diffuse + amb;
                col = MixFog(col, IN.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 posOS      : TEXCOORD0;
            };

            Varyings ShadowVert(Attributes IN)
            {
                Varyings OUT;
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(IN.normalOS);
                positionWS = ApplyShadowBias(positionWS, normalWS, _LightDirection);
                OUT.positionCS = TransformWorldToHClip(positionWS);
                #if UNITY_REVERSED_Z
                    OUT.positionCS.z = min(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    OUT.positionCS.z = max(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                OUT.posOS = IN.positionOS.xyz;
                return OUT;
            }

            half4 ShadowFrag(Varyings IN) : SV_Target
            {
                float diff = SampleMeltMask(IN.posOS) - (_MeltAmount * 1.06 - 0.03);
                clip(diff);
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
