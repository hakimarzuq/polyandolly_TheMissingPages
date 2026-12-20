Shader "PolyAndOlly/Ch2_WindSwayLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.93, 0.95, 0.97, 1.0)
        _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.16
        _WindAmp ("Wind Sway Amplitude (m)", Float) = 0.22
        _WindFreq ("Wind Sway Frequency", Float) = 2.4
        _WindFlutter ("High-Freq Cloth Flutter", Float) = 0.08
        _WindPinMode ("Pin Mode (0=UpY 1=HangDownY 2=AxisX 3=RadialXZ 4=RadialPt 5=SnowBunting 6=TentCanopy)", Float) = 0.0
        _WindMaskMin ("Pin Inner Dist (0-sway)", Float) = 0.05
        _WindMaskMax ("Pin Full Sway Dist", Float) = 1.50
        _WindAnchor ("Primary Anchor (xyz)", Vector) = (0, 0, 0, 0)
        _WindVerticalOnly ("Vertical Billow Weight (0..1)", Float) = 0.0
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
            float _WindAmp;
            float _WindFreq;
            float _WindFlutter;
            float _WindPinMode;
            float _WindMaskMin;
            float _WindMaskMax;
            float4 _WindAnchor;
            float _WindVerticalOnly;
        CBUFFER_END

        // Global uniforms driven by Ch2LivingSnowController
        float _Ch2WindTime;
        float4 _Ch2WindDir;
        float _Ch2WindStrength;

        float ComputeCh2PinMask(float3 p, out float isPlanarFlag)
        {
            isPlanarFlag = 0.0;
            float mask = 0.0;
            if (_WindPinMode < 0.5)
            {
                // 0: UpFromY (Camp hearth flames & snow reeds rooted near Y=0..0.3)
                mask = smoothstep(_WindMaskMin, _WindMaskMax, p.y - _WindAnchor.y);
            }
            else if (_WindPinMode < 1.5)
            {
                // 1: HangDownY (Lantern tassels or banners hanging down from rigid frame)
                isPlanarFlag = 1.0;
                mask = saturate(((_WindAnchor.y - p.y) - _WindMaskMin) / max(0.001, _WindMaskMax - _WindMaskMin));
            }
            else if (_WindPinMode < 2.5)
            {
                // 2: AxisX (Ch2_FrostBanner_Post vertical edge stitched at pole X=0.08)
                isPlanarFlag = 1.0;
                mask = saturate((abs(p.x - _WindAnchor.x) - _WindMaskMin) / max(0.001, _WindMaskMax - _WindMaskMin));
            }
            else if (_WindPinMode < 3.5)
            {
                // 3: RadialAxisY (SnowPine & Birch foliage tiers anchored to central trunk axis XZ)
                mask = smoothstep(_WindMaskMin, _WindMaskMax, length(p.xz - _WindAnchor.xz));
            }
            else if (_WindPinMode < 4.5)
            {
                // 4: RadialPoint (Branch foliage anchored to point anchor)
                mask = smoothstep(_WindMaskMin, _WindMaskMax, distance(p, _WindAnchor.xyz));
            }
            else if (_WindPinMode < 5.5)
            {
                // 5: SnowBunting (Ch2_SnowBunting_Line span=11.4m poles +/-5.7m, rope curve 5.30 - 2.20*t*(1-t))
                float t = saturate((p.x + 5.7) / 11.4);
                float yRope = 5.30 - 2.20 * t * (1.0 - t);
                float depth = (yRope - 0.05) - p.y;
                float polePin = 1.0 - smoothstep(5.15, 5.55, abs(p.x));
                mask = smoothstep(_WindMaskMin, _WindMaskMax, depth) * polePin;
            }
            else
            {
                // 6: TentCanopy (Ch2_ExpeditionTent_Snow: rigid timber beams Z=+/-1.65 & ground wool rug Y<0.25)
                float notRug = step(0.25, p.y);
                float dBeam = min(abs(p.z - 1.65), abs(p.z + 1.65));
                float roofMask = smoothstep(_WindMaskMin, _WindMaskMax, dBeam);
                mask = roofMask * notRug;
            }

            return isPlanarFlag > 0.5 ? mask : (mask * lerp(1.0, mask, 0.5));
        }

        float3 ApplyCh2Wind(float3 positionOS)
        {
            float isPlanarFlag;
            float mask = ComputeCh2PinMask(positionOS, isPlanarFlag);
            if (mask <= 0.0001) return positionOS;

            float3 wDir = length(_Ch2WindDir.xz) > 0.001 ? normalize(float3(_Ch2WindDir.x, 0.0, _Ch2WindDir.z)) : float3(1.0, 0.0, 0.3);
            float strength = _Ch2WindStrength > 0.001 ? _Ch2WindStrength : 0.78;
            float wTime = _Ch2WindTime > 0.0001 ? _Ch2WindTime : _Time.y;

            float3 worldOrigin = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
            float phase = (worldOrigin.x * 0.17 + worldOrigin.z * 0.13)
                        + (1.0 - isPlanarFlag) * (positionOS.x * 0.65 + positionOS.y * 0.35);

            float mainWave = sin(wTime * _WindFreq + phase) * 0.65 + sin(wTime * (_WindFreq * 0.43) + worldOrigin.z * 0.07) * 0.35;
            float flutter = sin(wTime * (_WindFreq * 3.1) + phase * 2.4 + (1.0 - isPlanarFlag) * (positionOS.z * 3.2)) * _WindFlutter;

            float hScale = 1.0 - _WindVerticalOnly * 0.75;
            float vScale = lerp(0.14, 0.85, _WindVerticalOnly);

            float3 sideWS = float3(-wDir.z, 0.0, wDir.x);
            float3 dispWS = wDir * ((0.35 + mainWave * 0.65) * _WindAmp * hScale * strength * mask)
                          + sideWS * (flutter * hScale * strength * mask)
                          + float3(0.0, mainWave * _WindAmp * vScale * strength * mask, 0.0);

            float3 dispOS = TransformWorldToObjectDir(dispWS, false);
            return positionOS + dispOS;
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
            #pragma multi_compile _ _SHADOWS_SOFT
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
                float  fogFactor  : TEXCOORD2;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 dispOS = ApplyCh2Wind(IN.positionOS.xyz);
                VertexPositionInputs posInputs = GetVertexPositionInputs(dispOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN, half facing : VFACE) : SV_Target
            {
                float3 N = normalize(IN.normalWS) * (facing >= 0.0 ? 1.0 : -1.0);
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half ndl = saturate(dot(N, mainLight.direction));
                half3 diffuse = _BaseColor.rgb * mainLight.color * (ndl * mainLight.shadowAttenuation);

                half3 amb = SampleSH(N) * _BaseColor.rgb * 1.15;
                half3 col = diffuse + amb + _EmissionColor.rgb;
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
            };

            Varyings ShadowVert(Attributes IN)
            {
                Varyings OUT;
                float3 dispOS = ApplyCh2Wind(IN.positionOS.xyz);
                float3 positionWS = TransformObjectToWorld(dispOS);
                float3 normalWS = TransformObjectToWorldNormal(IN.normalOS);
                positionWS = ApplyShadowBias(positionWS, normalWS, _LightDirection);
                OUT.positionCS = TransformWorldToHClip(positionWS);
                #if UNITY_REVERSED_Z
                    OUT.positionCS.z = min(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    OUT.positionCS.z = max(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return OUT;
            }

            half4 ShadowFrag(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
