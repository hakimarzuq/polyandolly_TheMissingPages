Shader "PolyAndOlly/DreamyIslandSkybox"
{
    Properties
    {
        [Header(Sky Gradient)]
        _ZenithColor ("Zenith Color (Top)", Color) = (0.10, 0.12, 0.30, 1.0)
        _MidSkyColor ("Mid Sky Color", Color) = (0.42, 0.32, 0.58, 1.0)
        _HorizonUpperColor ("Horizon Upper Glow", Color) = (0.90, 0.54, 0.65, 1.0)
        _HorizonColor ("Horizon Core Glow", Color) = (1.0, 0.76, 0.54, 1.0)
        _NadirColor ("Nadir / Below Clouds", Color) = (0.22, 0.23, 0.46, 1.0)

        [Header(Sun Halo and Mist)]
        _SunColor ("Sun Core & Halo Color", Color) = (1.0, 0.88, 0.68, 1.0)
        _SunDirection ("Sun Direction (Normalized)", Vector) = (0.50, 0.40, 0.76, 0.0)
        _SunSize ("Sun Disc Size", Range(0.005, 0.15)) = 0.032
        _SunHaloIntensity ("Sun Halo Intensity", Range(0.0, 3.0)) = 0.85
        _HorizonGlowWidth ("Horizon Band Softness", Range(0.05, 0.6)) = 0.24

        [Header(Dreamy Starlight and Clouds)]
        _StarIntensity ("Starfield Intensity", Range(0.0, 2.5)) = 1.25
        _StarDensity ("Starfield Cell Density", Range(20.0, 180.0)) = 85.0
        _CloudTint ("Soft Cloud Band Tint", Color) = (0.76, 0.62, 0.84, 1.0)
        _CloudOpacity ("Soft Cloud Band Opacity", Range(0.0, 1.0)) = 0.34
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            Name "DreamySkybox"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 viewDir    : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _MidSkyColor;
                half4 _HorizonUpperColor;
                half4 _HorizonColor;
                half4 _NadirColor;
                half4 _SunColor;
                float4 _SunDirection;
                float _SunSize;
                float _SunHaloIntensity;
                float _HorizonGlowWidth;
                float _StarIntensity;
                float _StarDensity;
                half4 _CloudTint;
                float _CloudOpacity;
            CBUFFER_END

            float hash31(float3 p)
            {
                p = frac(p * float3(443.8975, 397.2973, 491.1871));
                p += dot(p.zxy, p.yxz + 19.19);
                return frac(p.x * p.y * p.z);
            }

            float noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash31(float3(i.x, i.y, 0.0));
                float b = hash31(float3(i.x + 1.0, i.y, 0.0));
                float c = hash31(float3(i.x, i.y + 1.0, 0.0));
                float d = hash31(float3(i.x + 1.0, i.y + 1.0, 0.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbmClouds(float2 uv)
            {
                float v = 0.0;
                v += 0.55 * noise2D(uv);
                v += 0.30 * noise2D(uv * 2.13 + float2(4.2, 1.7));
                v += 0.15 * noise2D(uv * 4.41 + float2(-2.5, 6.1));
                return v;
            }

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.viewDir = input.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.viewDir);
                float y = dir.y;

                // 1. Multi-stop vertical dreamy sky gradient
                float tHorizon = saturate(y / max(0.05, _HorizonGlowWidth));
                float tMid = saturate((y - 0.10) / 0.42);
                float tZenith = saturate((y - 0.38) / 0.60);

                half3 skyUpper = lerp(_HorizonColor.rgb, _HorizonUpperColor.rgb, smoothstep(0.0, 1.0, tHorizon));
                skyUpper = lerp(skyUpper, _MidSkyColor.rgb, smoothstep(0.0, 1.0, tMid));
                skyUpper = lerp(skyUpper, _ZenithColor.rgb, smoothstep(0.0, 1.0, tZenith));

                float tBelow = saturate((-y) / 0.32);
                half3 skyBelow = lerp(_HorizonColor.rgb, _CloudTint.rgb * 0.85h, smoothstep(0.0, 0.45, tBelow));
                skyBelow = lerp(skyBelow, _NadirColor.rgb, smoothstep(0.30, 1.0, tBelow));

                half3 col = lerp(skyBelow, skyUpper, smoothstep(-0.04, 0.05, y));

                // 2. Two-layer sunset-lit painterly cloud banks & below-horizon cloud sea
                float3 sunDir = normalize(_SunDirection.xyz);
                float sunDot = saturate(dot(dir, sunDir));

                float2 cloudUV1 = dir.xz / (abs(y) + 0.22);
                float2 drift1 = float2(_Time.y * 0.004, _Time.y * 0.0015);
                float nBase = fbmClouds(cloudUV1 * 1.15 + drift1);
                float nDetail = fbmClouds(cloudUV1 * 2.45 + float2(7.3 - _Time.y * 0.003, 2.1));
                float nOffset = fbmClouds((cloudUV1 + sunDir.xz * 0.085) * 1.15 + drift1);

                float cloudShape = smoothstep(0.42, 0.78, nBase * 0.72 + nDetail * 0.34);
                float cloudBand = smoothstep(-0.08, 0.06, y) * smoothstep(0.58, 0.08, y);
                float cloudLit = saturate(0.42 + (nBase - nOffset) * 3.4 + pow(sunDot, 2.0) * 0.65);

                half3 cloudShadowCol = lerp(_CloudTint.rgb * 0.74h, _MidSkyColor.rgb * 0.98h, 0.45h);
                half3 cloudHighlightCol = lerp(_HorizonUpperColor.rgb, _SunColor.rgb, 0.56h);
                half3 cloudCol = lerp(cloudShadowCol, cloudHighlightCol, cloudLit);
                col = lerp(col, cloudCol, cloudShape * cloudBand * saturate(_CloudOpacity * 1.95h));

                // Soft below-horizon valley mist ribbons
                float2 valleyUV = dir.xz / (abs(y) + 0.30);
                float vCloud = fbmClouds(valleyUV * 1.65 + float2(_Time.y * 0.003, 1.4));
                float vMask = smoothstep(0.42, 0.78, vCloud) * smoothstep(0.08, -0.06, y) * smoothstep(-0.62, -0.10, y);
                half3 valleyCol = _CloudTint.rgb * 0.88h + _HorizonColor.rgb * 0.24h;
                col = lerp(col, valleyCol, vMask * saturate(_CloudOpacity * 1.35h));

                // 3. Soft glowing sunset sun disc, wide atmospheric halo & crepuscular ray shimmer
                float3 sunRight = normalize(cross(float3(0.0, 1.0, 0.0), sunDir) + float3(0.0001, 0.0, 0.0));
                float3 sunUp = cross(sunDir, sunRight);
                float rayAng = atan2(dot(dir, sunUp), dot(dir, sunRight));
                float rayShimmer = 0.5 + 0.5 * (sin(rayAng * 7.0 + 1.1) * 0.6 + cos(rayAng * 11.0 - 0.6) * 0.4);
                float crepuscular = pow(sunDot, 3.4) * rayShimmer * 0.20 * _SunHaloIntensity;

                float sunHalo = pow(sunDot, 5.5) * 0.45 * _SunHaloIntensity + pow(sunDot, 26.0) * 0.72 * _SunHaloIntensity + crepuscular;
                float sunDisc = smoothstep(1.0 - _SunSize * 0.15, 1.0 - _SunSize * 0.03, sunDot);
                col += _SunColor.rgb * (sunHalo + sunDisc * 1.35h);

                // 4. Procedural twinkling starfield in upper sky (zenith -> midsky)
                float starRegion = smoothstep(0.08, 0.48, y);
                if (starRegion > 0.001 && _StarIntensity > 0.001)
                {
                    float3 starCell = floor(dir * _StarDensity);
                    float rnd = hash31(starCell);
                    if (rnd > 0.968)
                    {
                        float3 cellCenter = normalize(starCell + 0.5);
                        float d = length(dir - cellCenter) * _StarDensity;
                        float sparkle = smoothstep(0.32, 0.03, d);
                        float twinkle = 0.65 + 0.35 * sin(_Time.y * (1.8 + rnd * 4.5) + rnd * 62.8);
                        half3 starCol = lerp(half3(0.85, 0.92, 1.0), half3(1.0, 0.92, 0.68), frac(rnd * 37.0));
                        col += starCol * (sparkle * twinkle * starRegion * _StarIntensity);
                    }
                }

                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
