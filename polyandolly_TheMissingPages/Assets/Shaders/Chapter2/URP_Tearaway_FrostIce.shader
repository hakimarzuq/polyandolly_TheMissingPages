Shader "PolyAndOlly/Tearaway_FrostIce"
{
    Properties
    {
        [Header(Glacier Ice Facet Palette)]
        _IceLightColor ("Ice Light Facet Color", Color) = (0.76, 0.94, 0.99, 1.0)
        _IceMidColor ("Ice Mid Facet Color", Color) = (0.44, 0.82, 0.94, 1.0)
        _IceDeepColor ("Ice Deep Facet Color", Color) = (0.22, 0.62, 0.82, 1.0)
        _ShoreFrostColor ("Shoreline Snow Frost Color", Color) = (0.93, 0.96, 1.00, 1.0)

        [Header(Crystalline Facets and Cracks)]
        _CrystalScale ("Voronoi Crystal Scale", Float) = 0.24
        _CrackStrength ("Internal Crack Highlight", Range(0.0, 1.0)) = 0.26
        _ShoreNoiseScale ("Shore Frost Breakup Scale", Float) = 0.18
        _FacetContrast ("Facet Color Contrast", Range(0.0, 1.0)) = 0.85

        [Header(Ice Specular and Tearaway Shade)]
        _Smoothness ("Ice Smoothness", Range(0.0, 1.0)) = 0.82
        _SpecularPower ("Specular Tightness", Float) = 64.0
        _SpecularStrength ("Specular Brightness", Range(0.0, 2.0)) = 0.72
        _FresnelColor ("Ice Fresnel Rim Color", Color) = (0.88, 0.97, 1.0, 1.0)
        _FresnelPower ("Fresnel Power", Float) = 3.2
        _ShadowTint ("Indigo Shadow Tint", Color) = (0.27, 0.23, 0.41, 1.0)
        _ShadowTintStrength ("Shadow Tint Strength", Range(0.0, 1.0)) = 0.34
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
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                half4  color      : COLOR;
                float  fogFactor  : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _IceLightColor;
                half4 _IceMidColor;
                half4 _IceDeepColor;
                half4 _ShoreFrostColor;
                half4 _FresnelColor;
                half4 _ShadowTint;
                float _CrystalScale;
                float _CrackStrength;
                float _ShoreNoiseScale;
                float _FacetContrast;
                float _Smoothness;
                float _SpecularPower;
                float _SpecularStrength;
                float _FresnelPower;
                float _ShadowTintStrength;
            CBUFFER_END

            float2 Hash22(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.xx + p3.yz) * p3.zy);
            }

            float ValueNoise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash22(i).x;
                float b = Hash22(i + float2(1.0, 0.0)).x;
                float c = Hash22(i + float2(0.0, 1.0)).x;
                float d = Hash22(i + float2(1.0, 1.0)).x;
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // Returns (distance_to_center, edge_distance, cell_id_hash)
            float3 VoronoiIce(float2 p)
            {
                float2 n = floor(p);
                float2 f = frac(p);
                float md1 = 8.0;
                float md2 = 8.0;
                float cellId = 0.0;

                [unroll]
                for (int j = -1; j <= 1; j++)
                {
                    [unroll]
                    for (int i = -1; i <= 1; i++)
                    {
                        float2 g = float2(i, j);
                        float2 o = Hash22(n + g);
                        float2 r = g + o - f;
                        float d = dot(r, r);
                        if (d < md1)
                        {
                            md2 = md1;
                            md1 = d;
                            cellId = o.x;
                        }
                        else if (d < md2)
                        {
                            md2 = d;
                        }
                    }
                }
                float d1 = sqrt(md1);
                float d2 = sqrt(md2);
                return float3(d1, d2 - d1, cellId);
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs vIn = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs nIn = GetVertexNormalInputs(input.normalOS);

                output.positionCS = vIn.positionCS;
                output.positionWS = vIn.positionWS;
                output.normalWS = nIn.normalWS;
                output.color = input.color;
                output.fogFactor = ComputeFogFactor(vIn.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 worldXZ = input.positionWS;
                float3 voriA = VoronoiIce(worldXZ.xz * _CrystalScale);
                float3 voriB = VoronoiIce(worldXZ.xz * (_CrystalScale * 2.15) + float2(7.3, 11.9));

                // Combine per-triangle vertex color facet G with subtle world-space crystal cell tint
                float facetSeed = lerp(0.5, saturate(input.color.g * 0.82 + voriA.z * 0.18), _FacetContrast);
                half3 iceLowMid = lerp(_IceDeepColor.rgb, _IceMidColor.rgb, saturate(facetSeed * 2.0));
                half3 iceFacetCol = lerp(iceLowMid, _IceLightColor.rgb, saturate((facetSeed - 0.5) * 2.0));

                // Subtle crystalline fracture lines along Voronoi cell boundaries
                float crackLine = 1.0 - smoothstep(0.015, 0.085, voriA.y);
                float microCrack = 1.0 - smoothstep(0.01, 0.055, voriB.y);
                float crackMask = saturate(crackLine * 0.72 + microCrack * 0.40) * _CrackStrength;
                iceFacetCol = lerp(iceFacetCol, _IceLightColor.rgb * 1.08h, crackMask);

                // Shoreline snowy frost breakup driven by vertex color R + world noise
                float shoreNoise = ValueNoise2D(worldXZ.xz * _ShoreNoiseScale) * 0.45
                                 + ValueNoise2D(worldXZ.xz * (_ShoreNoiseScale * 2.7)) * 0.55;
                float frostMask = smoothstep(0.18, 0.82, input.color.r + (shoreNoise - 0.45) * 0.35);
                half3 albedo = lerp(iceFacetCol, _ShoreFrostColor.rgb, frostMask);

                // Micro-facet normal perturbation (zero wavy distortion — crisp solid ice)
                float2 cellOffset = Hash22(floor(worldXZ.xz * _CrystalScale) + voriA.z) - 0.5;
                float3 N = normalize(input.normalWS + float3(cellOffset.x * 0.055, 0.0, cellOffset.y * 0.055));
                float3 V = normalize(GetWorldSpaceViewDir(worldXZ));

                float4 shadowCoord = TransformWorldToShadowCoord(worldXZ);
                Light mainLight = GetMainLight(shadowCoord);
                float NdotL = saturate(dot(N, mainLight.direction));
                float litFactor = NdotL * mainLight.shadowAttenuation;

                // Crisp icy diffuse + Tearaway indigo shadow tint
                half3 ambient = SampleSH(N) * 0.52h;
                half3 shadowTintCol = lerp(albedo, albedo * _ShadowTint.rgb * 1.45h, _ShadowTintStrength);
                half3 litCol = albedo * (mainLight.color * litFactor + ambient);
                half3 baseShaded = lerp(shadowTintCol * (ambient + 0.38h), litCol, saturate(litFactor * 0.85 + 0.15));

                // Sharp icy specular + Fresnel rim (toned down on frosted snow shore)
                float3 H = normalize(mainLight.direction + V);
                float spec = pow(saturate(dot(N, H)), _SpecularPower) * _SpecularStrength * (1.0 - frostMask * 0.78) * mainLight.shadowAttenuation;
                float fresnel = pow(1.0 - saturate(dot(N, V)), _FresnelPower) * (1.0 - frostMask * 0.65);

                half3 finalRGB = baseShaded + mainLight.color * spec + _FresnelColor.rgb * (fresnel * 0.32h);
                finalRGB = MixFog(finalRGB, input.fogFactor);
                return half4(finalRGB, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
