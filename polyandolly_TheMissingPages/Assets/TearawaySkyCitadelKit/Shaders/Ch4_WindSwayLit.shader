Shader "PolyAndOlly/Ch4_WindSwayLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.14, 0.34, 0.72, 1.0)
        _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.22
        _Metallic ("Metallic", Range(0, 1)) = 0.0
        _WindAmp ("Wind Sway Amplitude (m)", Float) = 0.32
        _WindFreq ("Wind Sway Frequency", Float) = 3.2
        _WindFlutter ("High-Freq Ripple", Float) = 0.14
        _WindPinMode ("Pin Mode (0=UpY 1=HangDownY 2=PennantAxisX 3=TreeRadialY)", Float) = 2.0
        _WindMaskMin ("Pin Rigid Zone (m)", Float) = 0.08
        _WindMaskMax ("Pin Full Sway Dist (m)", Float) = 2.60
        _WindAnchor ("Anchor Point (xyz)", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _EmissionColor;
            half _Smoothness;
            half _Metallic;
            float _WindAmp;
            float _WindFreq;
            float _WindFlutter;
            float _WindPinMode;
            float _WindMaskMin;
            float _WindMaskMax;
            float4 _WindAnchor;
        CBUFFER_END

        // Global uniforms driven by Ch4LivingSkyController (with automatic _Time.y fallback in Edit Mode!)
        float _Ch4WindTime;
        float4 _Ch4WindDir;
        float _Ch4WindStrength;

        float3 ApplyCh4Wind(float3 positionOS)
        {
            float wTime = _Ch4WindTime > 0.0001 ? _Ch4WindTime : _Time.y;
            float strength = _Ch4WindStrength > 0.001 ? _Ch4WindStrength : 0.85;
            float3 wDir = length(_Ch4WindDir.xz) > 0.001
                ? normalize(float3(_Ch4WindDir.x, 0.0, _Ch4WindDir.z))
                : normalize(float3(0.45, 0.0, -0.89));

            float3 worldOrigin = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
            float phase = worldOrigin.x * 0.13 + worldOrigin.z * 0.11 + worldOrigin.y * 0.05;

            if (_WindPinMode > 1.5 && _WindPinMode < 2.5)
            {
                // Mode 2: PennantAxisX (Multi-segment flag stitched at X = _WindAnchor.x -> silky travelling wave in local Z + subtle Y!)
                float d = abs(positionOS.x - _WindAnchor.x);
                float mask = saturate((d - _WindMaskMin) / max(0.01, _WindMaskMax - _WindMaskMin));
                if (mask <= 0.0001) return positionOS;
                float smoothMask = mask * (0.55 + 0.45 * mask);
                float wave1 = sin(wTime * _WindFreq - d * 1.35 + phase);
                float wave2 = sin(wTime * (_WindFreq * 2.15) - d * 2.70 + phase * 1.7);
                float lateralZ = (wave1 * 0.72 + wave2 * 0.28) * _WindAmp * strength * smoothMask;
                float liftY = (sin(wTime * (_WindFreq * 0.85) - d * 0.9 + phase) * _WindFlutter) * strength * smoothMask;
                return positionOS + float3(0.0, liftY, lateralZ);
            }
            else if (_WindPinMode > 0.5 && _WindPinMode < 1.5)
            {
                // Mode 1: HangDownY (Vertical hanging banner pinned at crossbar Y = _WindAnchor.y, or Hanging Sky Vines at Y=0!)
                float d = _WindAnchor.y - positionOS.y;
                float mask = saturate((d - _WindMaskMin) / max(0.01, _WindMaskMax - _WindMaskMin));
                if (mask <= 0.0001) return positionOS;
                float smoothMask = mask * (0.5 + 0.5 * mask);
                float wave1 = sin(wTime * _WindFreq - d * 1.2 + phase);
                float wave2 = sin(wTime * (_WindFreq * 2.2) - d * 2.4 + phase * 1.4);
                // Billow softly outward in local Z (banner normal) + gentle world-wind sway
                float billowZ = (0.30 + 0.70 * wave1 + wave2 * 0.25) * _WindAmp * strength * smoothMask;
                float swayX = wave2 * _WindFlutter * strength * smoothMask;
                return positionOS + float3(swayX, 0.0, billowZ);
            }
            else
            {
                float mask = 0.0;
                if (_WindPinMode < 0.5)
                {
                    // Mode 0: UpFromY (Grass tufts & flower shrubs rooted at Y = 0)
                    mask = smoothstep(_WindMaskMin, _WindMaskMax, positionOS.y - _WindAnchor.y);
                }
                else
                {
                    // Mode 3: TreeRadialY (Pine/Birch canopies — trunk Y < _WindAnchor.y & trunk axis XZ rigid!)
                    float hMask = smoothstep(_WindAnchor.y, _WindAnchor.y + 1.4, positionOS.y);
                    float rMask = smoothstep(_WindMaskMin, _WindMaskMax, length(positionOS.xz));
                    mask = hMask * rMask;
                }
                if (mask <= 0.0001) return positionOS;

                float mainWave = sin(wTime * _WindFreq + phase + positionOS.x * 0.6) * 0.65
                               + sin(wTime * (_WindFreq * 0.45) + worldOrigin.z * 0.08) * 0.35;
                float flutter = sin(wTime * (_WindFreq * 2.7) + phase * 2.1 + positionOS.z * 2.5) * _WindFlutter;
                float3 sideWS = float3(-wDir.z, 0.0, wDir.x);
                float3 dispWS = wDir * ((0.25 + mainWave * 0.75) * _WindAmp * strength * mask)
                              + sideWS * (flutter * strength * mask);
                float3 dispOS = TransformWorldToObjectDir(dispWS, false);
                return positionOS + dispOS;
            }
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float  fogCoord   : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 displacedOS = ApplyCh4Wind(input.positionOS.xyz);
                VertexPositionInputs vpi = GetVertexPositionInputs(displacedOS);
                VertexNormalInputs vni = GetVertexNormalInputs(input.normalOS);

                output.positionCS = vpi.positionCS;
                output.positionWS = vpi.positionWS;
                output.normalWS = vni.normalWS;
                output.fogCoord = ComputeFogFactor(vpi.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                // Double-sided translucent cloth/foliage wrap shading so backlit golden flags glow richly!
                float ndotl = dot(normalWS, mainLight.direction);
                float wrap = saturate((abs(ndotl) * 0.72 + 0.28));
                float atten = mainLight.distanceAttenuation * lerp(0.55, 1.0, mainLight.shadowAttenuation);

                // Warm golden sunlit rim backlight on thin cloth & leaves
                float backlit = pow(saturate(dot(-viewDirWS, mainLight.direction)), 2.4) * 0.26;
                half3 ambient = SampleSH(normalWS) * 0.92;
                half3 direct = mainLight.color * (wrap * atten + backlit);

                // Simple additional point lights support (bridge lanterns!)
                #ifdef _ADDITIONAL_LIGHTS
                uint addCount = GetAdditionalLightsCount();
                for (uint li = 0u; li < addCount; li++)
                {
                    Light addL = GetAdditionalLight(li, input.positionWS);
                    float aNdotL = saturate(abs(dot(normalWS, addL.direction)) * 0.8 + 0.2);
                    direct += addL.color * (aNdotL * addL.distanceAttenuation);
                }
                #endif

                half3 col = _BaseColor.rgb * (ambient + direct) + _EmissionColor.rgb;
                col = MixFog(col, input.fogCoord);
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
            Cull Off

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                float3 displacedOS = ApplyCh4Wind(input.positionOS.xyz);
                float3 posWS = TransformObjectToWorld(displacedOS);
                float3 nWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    output.positionCS.z = min(output.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    output.positionCS.z = max(output.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Lit"
}
