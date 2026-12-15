Shader "PolyAndOlly/Ch3_WindSwayLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.86, 0.22, 0.19, 1.0)
        _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.18
        _WindAmp ("Wind Sway Amplitude (m)", Float) = 0.22
        _WindFreq ("Wind Sway Frequency", Float) = 2.4
        _WindFlutter ("High-Freq Cloth Flutter", Float) = 0.08
        _WindPinMode ("Pin Mode (0=UpY 1=DownY 2=AxisX 3=RadY 4=RadPt 5=Rope 6=Tent 7=Hub3)", Float) = 0.0
        _WindMaskMin ("Pin Inner Dist (0-sway)", Float) = 0.05
        _WindMaskMax ("Pin Full Sway Dist", Float) = 1.50
        _WindAnchor ("Primary Anchor (xyz)", Vector) = (0, 0, 0, 0)
        _WindHub0 ("Branch Hub 0 (xz)", Vector) = (0, 0, 0, 0)
        _WindHub1 ("Branch Hub 1 (xz)", Vector) = (0, 0, 0, 0)
        _WindHub2 ("Branch Hub 2 (xz)", Vector) = (0, 0, 0, 0)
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
            float4 _WindHub0;
            float4 _WindHub1;
            float4 _WindHub2;
            float _WindVerticalOnly;
        CBUFFER_END

        // Global uniforms driven by Ch3CanyonWindController
        float _Ch3WindTime;
        float4 _Ch3WindDir;
        float _Ch3WindStrength;

        float ComputePinMask(float3 p, out float isPlanarFlag)
        {
            isPlanarFlag = 0.0;
            float mask = 0.0;
            if (_WindPinMode < 0.5)
            {
                // 0: UpFromY (Shrub roots at Y=0, Campfire log base at Y=0.24)
                mask = smoothstep(_WindMaskMin, _WindMaskMax, p.y - _WindAnchor.y);
            }
            else if (_WindPinMode < 1.5)
            {
                // 1: HangDownY (Gateway lintel underside Y=0, CPBanner crossbar Y=3.28, Lantern cap Y=3.21)
                // Linear affine hinge so thin gold emblems stay 100% coplanar with coarse low-poly banners!
                isPlanarFlag = 1.0;
                mask = saturate(((_WindAnchor.y - p.y) - _WindMaskMin) / max(0.001, _WindMaskMax - _WindMaskMin));
            }
            else if (_WindPinMode < 2.5)
            {
                // 2: AxisX (PennantBanner vertical edge stitched to cedar pole X=0.08)
                // Linear affine hinge so raised gold emblem NEVER Z-clips through the 2-triangle flag!
                isPlanarFlag = 1.0;
                mask = saturate((abs(p.x - _WindAnchor.x) - _WindMaskMin) / max(0.001, _WindMaskMax - _WindMaskMin));
            }
            else if (_WindPinMode < 3.5)
            {
                // 3: RadialAxisY (DryPine foliage tiers anchored to vertical trunk axis XZ)
                mask = smoothstep(_WindMaskMin, _WindMaskMax, length(p.xz - _WindAnchor.xz));
            }
            else if (_WindPinMode < 4.5)
            {
                // 4: RadialPoint (DatePalm fronds anchored to curved trunk crown collar XYZ)
                mask = smoothstep(_WindMaskMin, _WindMaskMax, distance(p, _WindAnchor.xyz));
            }
            else if (_WindPinMode < 5.5)
            {
                // 5: BuntingRope (exact parabolic rope yRope(x) + twin poles pinned)
                float t = saturate((p.x + 4.2) / 8.4);
                float yRope = 5.22 - 2.16 * t * (1.0 - t);
                float depth = (yRope - 0.02) - p.y;
                float polePin = 1.0 - smoothstep(3.82, 4.16, abs(p.x));
                mask = smoothstep(_WindMaskMin, _WindMaskMax, depth) * polePin;
            }
            else if (_WindPinMode < 6.5)
            {
                // 6: TentCanopy (2 rigid beams Z=±1.65, 4 corner poles/finials pinned, ground rug Y<0.25 rigid)
                float notRug = step(0.25, p.y);
                float dBeam = min(abs(p.z - 1.65), abs(p.z + 1.65));
                float roofMask = smoothstep(_WindMaskMin, _WindMaskMax, dBeam);
                float valMask = smoothstep(0.0, 0.22, max(0.0, abs(p.z) - 1.72));
                mask = max(roofMask * step(abs(p.z), 1.72), valMask) * notRug;
            }
            else
            {
                // 7: MultiHubXZ (AcaciaTree canopy anchored to 3 exact branch tips)
                float d0 = length(p.xz - _WindHub0.xz);
                float d1 = length(p.xz - _WindHub1.xz);
                float d2 = length(p.xz - _WindHub2.xz);
                mask = smoothstep(_WindMaskMin, _WindMaskMax, min(d0, min(d1, d2)));
            }

            // Cantilever stiffness curve on organic/3D meshes; exact linear hinge on planar low-poly flags
            return isPlanarFlag > 0.5 ? mask : (mask * lerp(1.0, mask, 0.5));
        }

        float3 ApplyCh3Wind(float3 positionOS)
        {
            float isPlanarFlag;
            float mask = ComputePinMask(positionOS, isPlanarFlag);
            if (mask <= 0.0001) return positionOS;

            float3 wDir = length(_Ch3WindDir.xz) > 0.001 ? normalize(float3(_Ch3WindDir.x, 0.0, _Ch3WindDir.z)) : float3(1.0, 0.0, 0.0);
            float strength = _Ch3WindStrength > 0.001 ? _Ch3WindStrength : 0.72;
            float wTime = _Ch3WindTime > 0.0001 ? _Ch3WindTime : _Time.y;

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
                float3 dispOS = ApplyCh3Wind(IN.positionOS.xyz);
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

                // Match trilight-style warm sky / violet canyon bounce ambient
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
                float3 dispOS = ApplyCh3Wind(IN.positionOS.xyz);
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
