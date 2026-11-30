Shader "PolyAndOlly/Tearaway_JunglePaper"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Cardboard Albedo (Grain)", 2D) = "white" {}
        [Toggle(_NORMALMAP)] _EnableNormalMap("Enable Normal Map", Float) = 1.0
        _BumpMap("Cardboard Normal Map", 2D) = "bump" {}
        _BumpScale("Normal Scale", Float) = 0.65

        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.16
        _Metallic("Metallic", Range(0.0, 1.0)) = 0.0

        [Header(Tearaway Jungle Shade)]
        _ShadowTint("Indigo Shadow Tint", Color) = (0.20, 0.18, 0.38, 1.0)
        _ShadowTintStrength("Shadow Tint Strength", Range(0.0, 1.0)) = 0.42
        _Translucency("Paper Translucency", Range(0.0, 1.0)) = 0.25
        _EdgeColor("Cut Paper Edge Highlight", Color) = (1.0, 0.96, 0.85, 1.0)
        _EdgeStrength("Edge Rim Strength", Range(0.0, 0.5)) = 0.14

        [Header(Anti Stretch Triplanar Settings)]
        _Tiling("Tiling Frequency (per meter)", Float) = 1.25
        _BlendSharpness("Triplanar Blend Sharpness", Range(1.0, 16.0)) = 4.0
        [KeywordEnum(Local, World)] _Space("Projection Space (Local: Follows Object, World: Seamless)", Float) = 0.0

        // Blending state
        [HideInInspector] _Surface("__surface", Float) = 0.0
        [HideInInspector] _Blend("__blend", Float) = 0.0
        [HideInInspector] _Cull("__cull", Float) = 2.0
        [HideInInspector] _ZWrite("__zw", Float) = 1.0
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

            #pragma shader_feature_local _NORMALMAP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float3 normalOS     : NORMAL;
                float4 tangentOS    : TANGENT;
                float2 uv           : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS   : SV_POSITION;
                float3 positionWS   : TEXCOORD0;
                float3 normalWS     : TEXCOORD1;
                float3 positionOS   : TEXCOORD3;
                float3 normalOS     : TEXCOORD4;
                float3 worldScale   : TEXCOORD5;
                float  fogFactor    : TEXCOORD6;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BumpMap_ST;
                half4  _BaseColor;
                half4  _ShadowTint;
                half4  _EdgeColor;
                half   _Smoothness;
                half   _Metallic;
                half   _BumpScale;
                half   _ShadowTintStrength;
                half   _Translucency;
                half   _EdgeStrength;
                float  _Tiling;
                float  _BlendSharpness;
                float  _Space;
            CBUFFER_END

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                output.positionCS = vertexInput.positionCS;
                output.positionWS = vertexInput.positionWS;
                output.normalWS = normalInput.normalWS;
                output.positionOS = input.positionOS.xyz;
                output.normalOS = input.normalOS;

                float scaleX = length(float3(unity_ObjectToWorld[0].x, unity_ObjectToWorld[1].x, unity_ObjectToWorld[2].x));
                float scaleY = length(float3(unity_ObjectToWorld[0].y, unity_ObjectToWorld[1].y, unity_ObjectToWorld[2].y));
                float scaleZ = length(float3(unity_ObjectToWorld[0].z, unity_ObjectToWorld[1].z, unity_ObjectToWorld[2].z));
                output.worldScale = float3(scaleX, scaleY, scaleZ);

                output.fogFactor = ComputeFogFactor(vertexInput.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 safeScale = max(abs(input.worldScale), float3(0.0001, 0.0001, 0.0001));
                float3 projPos;
                float3 projNormal;

                if (_Space > 0.5)
                {
                    projPos = input.positionWS;
                    projNormal = normalize(input.normalWS);
                }
                else
                {
                    projPos = input.positionOS * safeScale;
                    projNormal = normalize(input.normalOS / safeScale);
                }

                float3 blendWeights = pow(abs(projNormal), _BlendSharpness);
                blendWeights /= max(0.0001, (blendWeights.x + blendWeights.y + blendWeights.z));

                float2 uvX = projPos.zy * _Tiling;
                float2 uvY = projPos.xz * _Tiling;
                float2 uvZ = projPos.xy * _Tiling;

                half4 colX = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvX);
                half4 colY = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvY);
                half4 colZ = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvZ);
                half3 paperGrain = (colX.rgb * blendWeights.x + colY.rgb * blendWeights.y + colZ.rgb * blendWeights.z);
                // Crisp tactile cardboard/grass grain relief
                half3 albedoRGB = _BaseColor.rgb * lerp(half3(1.0, 1.0, 1.0), paperGrain, 0.38h);

                half3 finalNormalWS;
                #if defined(_NORMALMAP)
                    half3 tnormX = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvX), _BumpScale);
                    half3 tnormY = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvY), _BumpScale);
                    half3 tnormZ = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvZ), _BumpScale);

                    half3 signNorm = sign(projNormal);
                    half3 normX = half3(tnormX.z * signNorm.x, tnormX.y, -tnormX.x * signNorm.x);
                    half3 normY = half3(tnormY.x, tnormY.z * signNorm.y, tnormY.y);
                    half3 normZ = half3(tnormZ.x * signNorm.z, tnormZ.y, tnormZ.z * signNorm.z);

                    half3 blendedNormal = normalize(normX * blendWeights.x + normY * blendWeights.y + normZ * blendWeights.z);

                    if (_Space > 0.5)
                        finalNormalWS = blendedNormal;
                    else
                        finalNormalWS = normalize(mul((float3x3)unity_ObjectToWorld, blendedNormal / safeScale));
                #else
                    finalNormalWS = normalize(input.normalWS);
                #endif

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = finalNormalWS;
                inputData.viewDirectionWS = viewDirWS;
                inputData.shadowCoord = shadowCoord;
                inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
                inputData.bakedGI = SampleSH(finalNormalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedoRGB;
                surfaceData.alpha = _BaseColor.a;
                surfaceData.metallic = _Metallic;
                surfaceData.smoothness = _Smoothness;
                surfaceData.normalTS = half3(0, 0, 1);
                surfaceData.occlusion = 1.0;

                half4 pbrCol = UniversalFragmentPBR(inputData, surfaceData);

                // Sample URP Screen Space Ambient Occlusion so crevices, bushes & character feet keep deep contact shadows
                half aoIndirect = 1.0h;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(inputData.normalizedScreenSpaceUV);
                    aoIndirect = aoFactor.indirectAmbientOcclusion;
                #endif

                // Realistic twilight shadow depth blended with Tearaway indigo hue (preserving readable relief + contact AO!)
                half NdotL = saturate(dot(finalNormalWS, mainLight.direction));
                half litMask = saturate(NdotL * mainLight.shadowAttenuation);
                half softShadow = smoothstep(0.03h, 0.28h, litMask);
                half3 atmosphericShadow = lerp(albedoRGB * (_ShadowTint.rgb * 1.15h), _ShadowTint.rgb * 0.52h + albedoRGB * 0.48h, 0.48h);
                atmosphericShadow *= lerp(0.62h, 1.0h, aoIndirect);
                half3 indigoShade = lerp(pbrCol.rgb, lerp(pbrCol.rgb * 0.96h, atmosphericShadow, 0.58h), _ShadowTintStrength);
                half3 styledColor = lerp(indigoShade, pbrCol.rgb, softShadow);

                // Soft twilight wrap & Subsurface Paper Translucency (backlit leaves, petals, grass)
                half backLight = saturate(dot(viewDirWS, -mainLight.direction));
                half wrapSun = saturate(NdotL * 0.5h + 0.5h);
                half sunReach = lerp(0.18h, 1.0h, softShadow);
                half3 transGlow = albedoRGB * mainLight.color * ((pow(backLight, 2.4h) * 0.90h + wrapSun * 0.14h) * _Translucency * sunReach);
                styledColor += transGlow;

                // Crisp golden rim highlight along sunlit edges
                half fresnel = pow(1.0h - saturate(dot(finalNormalWS, viewDirWS)), 2.6h);
                styledColor += _EdgeColor.rgb * (fresnel * _EdgeStrength * (0.14h + 0.86h * softShadow) * aoIndirect);

                // Low-elevation atmospheric valley haze & golden sunset in-scattering (keeps distant island silhouettes dark & sharp!)
                float camDist = length(_WorldSpaceCameraPos.xyz - input.positionWS);
                float distFade = saturate((camDist - 55.0) / 260.0);
                float lowHeightBoost = saturate((8.0 - input.positionWS.y) / 28.0);
                float sunInscatter = pow(saturate(dot(-viewDirWS, mainLight.direction)), 4.0);
                half3 valleyMistCol = lerp(unity_FogColor.rgb, mainLight.color * 1.02h, 0.18h + 0.52h * sunInscatter);
                half heightFogAmt = saturate(distFade * (0.10h + 0.75h * lowHeightBoost));
                styledColor = MixFog(styledColor, inputData.fogCoord);
                styledColor = lerp(styledColor, valleyMistCol, heightFogAmt * 0.22h);
                return half4(styledColor, _BaseColor.a);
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
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment

            #pragma shader_feature_local _NORMALMAP
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
