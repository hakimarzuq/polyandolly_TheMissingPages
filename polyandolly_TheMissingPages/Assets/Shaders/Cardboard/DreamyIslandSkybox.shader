Shader "PolyAndOlly/DreamyIslandSkybox"
{
    Properties
    {
        [Header(Sky Gradient)]
        _ZenithColor ("Zenith Color (Top)", Color) = (0.10, 0.09, 0.30, 1.0)
        _MidSkyColor ("Mid Sky Color", Color) = (0.48, 0.27, 0.54, 1.0)
        _HorizonUpperColor ("Horizon Upper Glow", Color) = (0.98, 0.50, 0.56, 1.0)
        _HorizonColor ("Horizon Core Glow", Color) = (1.0, 0.76, 0.48, 1.0)
        _NadirColor ("Nadir / Below Clouds", Color) = (0.28, 0.22, 0.46, 1.0)

        [Header(Sun Halo and Mist)]
        _SunColor ("Sun Core & Halo Color", Color) = (1.0, 0.88, 0.62, 1.0)
        _SunDirection ("Sun Direction (Normalized)", Vector) = (0.41, 0.36, 0.84, 0.0)
        _SunSize ("Sun Disc Size", Range(0.005, 0.15)) = 0.042
        _SunHaloIntensity ("Sun Halo Intensity", Range(0.0, 3.0)) = 1.35
        _HorizonGlowWidth ("Horizon Band Softness", Range(0.05, 0.6)) = 0.34

        [Header(Volumetric Cumulus Clouds and Starlight)]
        _StarIntensity ("Starfield Intensity", Range(0.0, 2.5)) = 1.75
        _StarDensity ("Starfield Cell Density", Range(20.0, 180.0)) = 96.0
        _CloudTint ("Cloud Shadow Belly Color", Color) = (0.46, 0.24, 0.44, 1.0)
        _CloudOpacity ("Cumulus Cloud Coverage", Range(0.0, 1.0)) = 0.78
        _NebulaColor ("Twilight Nebula Accent", Color) = (0.28, 0.76, 0.98, 1.0)
        _NebulaStrength ("Nebula Band Strength", Range(0.0, 1.5)) = 0.58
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
                half4 _NebulaColor;
                float _NebulaStrength;
            CBUFFER_END

            float hash31(float3 p)
            {
                p = frac(p * float3(443.8975, 397.2973, 491.1871));
                p += dot(p.zxy, p.yxz + 19.19);
                return frac(p.x * p.y * p.z);
            }

            float3 hash33(float3 p)
            {
                p = float3(
                    dot(p, float3(127.1, 311.7, 74.7)),
                    dot(p, float3(269.5, 183.3, 246.1)),
                    dot(p, float3(113.5, 271.9, 124.6))
                );
                return frac(sin(p) * 43758.5453123);
            }

            float noise3D(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                float n000 = hash31(i + float3(0, 0, 0));
                float n100 = hash31(i + float3(1, 0, 0));
                float n010 = hash31(i + float3(0, 1, 0));
                float n110 = hash31(i + float3(1, 1, 0));
                float n001 = hash31(i + float3(0, 0, 1));
                float n101 = hash31(i + float3(1, 0, 1));
                float n011 = hash31(i + float3(0, 1, 1));
                float n111 = hash31(i + float3(1, 1, 1));
                return lerp(
                    lerp(lerp(n000, n100, f.x), lerp(n010, n110, f.x), f.y),
                    lerp(lerp(n001, n101, f.x), lerp(n011, n111, f.x), f.y),
                    f.z
                );
            }

            // Inverted Worley cellular noise produces sculpted cauliflower cumulus lobes
            float worleyCumulus(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                float minDist = 1.0;
                [unroll]
                for (int z = -1; z <= 1; z++)
                {
                    [unroll]
                    for (int y = -1; y <= 1; y++)
                    {
                        [unroll]
                        for (int x = -1; x <= 1; x++)
                        {
                            float3 neighbor = float3(x, y, z);
                            float3 rnd = hash33(i + neighbor);
                            float3 diff = neighbor + rnd - f;
                            minDist = min(minDist, dot(diff, diff));
                        }
                    }
                }
                return 1.0 - saturate(sqrt(minDist));
            }

            float fbm3(float3 p)
            {
                float v = 0.0;
                v += 0.55 * noise3D(p);
                v += 0.30 * noise3D(p * 2.07 + float3(13.1, 7.4, 5.2));
                v += 0.15 * noise3D(p * 4.19 + float3(-4.2, 19.7, 11.3));
                return v;
            }

            // Volumetric cumulus density with crisp sculpted cauliflower lobes
            float SampleCumulusDensity(float3 samplePos, float heightBand, float peakLimit)
            {
                float3 drift = float3(_Time.y * 0.018, 0.0, _Time.y * 0.009);
                float3 q = samplePos + drift;

                float macroShape = fbm3(q * 1.25);
                float lobes = worleyCumulus(q * 2.45);
                float finePuffs = worleyCumulus(q * 5.20 + float3(2.1, -1.3, 4.7));

                // Tall cauliflower cumulus towers bounded cleanly by horizontal tower ridge height
                float localBand = saturate(heightBand / max(0.18, peakLimit));
                float vEnvelope = smoothstep(0.0, 0.12, heightBand) * smoothstep(1.0, 0.48, localBand);
                float cloudCoverage = lerp(0.32, 0.62, saturate(_CloudOpacity));
                float d = (macroShape * 0.52 + lobes * 0.48) * vEnvelope;
                d = smoothstep(1.0 - cloudCoverage, 1.0 - cloudCoverage + 0.16, d);
                d = saturate(d - (1.0 - finePuffs) * 0.20 * d);
                return d;
            }

            float HenyeyGreenstein(float cosTheta, float g)
            {
                float g2 = g * g;
                return (1.0 - g2) / (4.0 * 3.14159 * pow(max(0.05, 1.0 + g2 - 2.0 * g * cosTheta), 1.5));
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
                float3 sunDir = normalize(_SunDirection.xyz);
                float sunDot = saturate(dot(dir, sunDir));

                // 1. Deep Starry Twilight-to-Sunset Sky Gradient
                float tHorizon = saturate(y / max(0.05, _HorizonGlowWidth));
                float tMid = saturate((y - 0.10) / 0.40);
                float tZenith = saturate((y - 0.38) / 0.60);

                half3 skyUpper = lerp(_HorizonColor.rgb, _HorizonUpperColor.rgb, smoothstep(0.0, 1.0, tHorizon));
                skyUpper = lerp(skyUpper, _MidSkyColor.rgb, smoothstep(0.0, 1.0, tMid));
                skyUpper = lerp(skyUpper, _ZenithColor.rgb, smoothstep(0.0, 1.0, tZenith));

                float tBelow = saturate((-y) / 0.38);
                half3 skyBelow = lerp(_HorizonColor.rgb * 0.92h, _CloudTint.rgb * 1.15h, smoothstep(0.0, 0.45, tBelow));
                skyBelow = lerp(skyBelow, _NadirColor.rgb, smoothstep(0.28, 1.0, tBelow));
                half3 col = lerp(skyBelow, skyUpper, smoothstep(-0.04, 0.04, y));

                // 1b. Cosmic Twilight Nebula Ribbon (sweeps diagonally across upper-left starry sky)
                float nebulaSwath = exp(-pow((dir.y - 0.34 + dir.x * 0.32) * 3.4, 2.0)) * saturate(0.85 - dir.x * 0.75);
                float nebNoise = fbm3(dir * 3.2 + float3(0.0, 1.5, 2.7));
                col += _NebulaColor.rgb * (nebulaSwath * smoothstep(0.30, 0.74, nebNoise) * _NebulaStrength * 0.75 * smoothstep(0.05, 0.28, y));

                // 2. Crisp Two-Tier Starfield (subtle natural twilight stars in upper sky)
                float starRegion = smoothstep(0.06, 0.36, y);
                if (starRegion > 0.001 && _StarIntensity > 0.001)
                {
                    float3 starCell = floor(dir * _StarDensity);
                    float rnd = hash31(starCell);
                    if (rnd > 0.962)
                    {
                        float3 cellCenter = normalize(starCell + 0.5);
                        float3 delta = (dir - cellCenter) * _StarDensity;
                        float d = length(delta);
                        float core = smoothstep(0.24, 0.02, d);
                        float3 sRight = normalize(cross(float3(0.0, 1.0, 0.0), cellCenter) + 1e-4);
                        float3 sUp = cross(cellCenter, sRight);
                        float2 sd = float2(abs(dot(delta, sRight)), abs(dot(delta, sUp)));
                        float glint = (rnd > 0.989) ? (exp(-sd.x * 16.0) * exp(-sd.y * 4.2) + exp(-sd.y * 16.0) * exp(-sd.x * 4.2)) * 0.45 : 0.0;
                        float twinkle = 0.75 + 0.25 * sin(_Time.y * (1.8 + rnd * 4.5) + rnd * 62.8);
                        half3 starCol = lerp(half3(0.76, 0.92, 1.0), half3(1.0, 0.90, 0.72), frac(rnd * 37.0));
                        col += starCol * ((core + glint) * twinkle * starRegion * _StarIntensity * 0.95h);
                    }
                    float fineDensity = _StarDensity * 2.15;
                    float3 fineCell = floor(dir * fineDensity);
                    float rnd2 = hash31(fineCell + 17.3);
                    if (rnd2 > 0.974)
                    {
                        float3 fineCenter = normalize(fineCell + 0.5);
                        float d2 = length(dir - fineCenter) * fineDensity;
                        float pin = smoothstep(0.22, 0.02, d2);
                        col += half3(0.90, 0.94, 1.0) * (pin * starRegion * _StarIntensity * 0.45);
                    }
                }

                // 3. Focused Golden Sunset Burst + Diagonal Crepuscular Light Shafts
                float3 sunRight = normalize(cross(float3(0.0, 1.0, 0.0), sunDir) + float3(0.0001, 0.0, 0.0));
                float3 sunUp = cross(sunDir, sunRight);
                float3 sunDelta = dir - sunDir * dot(dir, sunDir);
                float rx = dot(sunDelta, sunRight);
                float ry = dot(sunDelta, sunUp);
                float shaftCoord = rx * 0.84 + ry * 0.54;
                float orthoCoord = -rx * 0.54 + ry * 0.84;
                float shaftWave = 0.5 + 0.5 * sin(shaftCoord * 22.0 + 0.8) * cos(shaftCoord * 12.0 - 0.5 + orthoCoord * 2.0);
                float shaftSmooth = smoothstep(0.25, 0.88, shaftWave) * smoothstep(-0.35, 0.55, -orthoCoord + 0.28);
                float crepuscular = pow(sunDot, 2.8) * shaftSmooth * 0.36 * _SunHaloIntensity;
                float sunHalo = pow(sunDot, 6.0) * 0.36 * _SunHaloIntensity + pow(sunDot, 26.0) * 0.90 * _SunHaloIntensity + crepuscular;
                float sunDisc = smoothstep(1.0 - _SunSize * 0.14, 1.0 - _SunSize * 0.03, sunDot);
                col += _SunColor.rgb * (sunHalo + sunDisc * 1.55h);

                // 4. Sculpted Volumetric Cumulus Cloud Towers with Rich Berry-Plum Shadows & Peach Rims
                if (y > -0.10 && y < 0.62 && _CloudOpacity > 0.01)
                {
                    float slabMask = smoothstep(-0.08, 0.02, y) * smoothstep(0.56, 0.26, y);
                    float2 azPos = normalize(float2(dir.x, dir.z) + 1e-4) * 3.0;
                    float towerRidge = fbm3(float3(azPos.x, 1.5, azPos.y) + float3(_Time.y * 0.006, 0.0, 0.0));
                    float peakLimit = saturate(0.24 + 0.76 * pow(towerRidge, 1.15));

                    float3 cloudAccum = float3(0, 0, 0);
                    float transmittance = 1.0;

                    const int STEPS = 12;
                    for (int i = 0; i < STEPS; i++)
                    {
                        float tNorm = (i + 0.5) / (float)STEPS;
                        float radialDist = lerp(3.4, 6.8, tNorm);
                        float3 samplePos = dir * radialDist;
                        float hBand = saturate((dir.y + 0.03) / 0.48);
                        float d = SampleCumulusDensity(samplePos, hBand, peakLimit) * slabMask;

                        if (d > 0.002)
                        {
                            float lightDensity = 0.0;
                            float3 marchPos = samplePos;
                            [unroll]
                            for (int l = 1; l <= 5; l++)
                            {
                                marchPos += sunDir * (0.24 * l);
                                float hLight = saturate(hBand + l * 0.075);
                                lightDensity += SampleCumulusDensity(marchPos, hLight, peakLimit);
                            }

                            float sunTrans = exp(-lightDensity * 1.95);
                            float powder = 1.0 - exp(-d * 3.2);
                            float hg = lerp(HenyeyGreenstein(sunDot, 0.58), 0.35, 0.42);
                            float litEnergy = sunTrans * lerp(0.50, 1.50, powder) * (0.58 + hg * 1.20);

                            half3 bellyShadowCol = lerp(_CloudTint.rgb * 1.10h, _MidSkyColor.rgb * 0.90h, saturate(hBand * 0.80));
                            half3 coralMidCol = lerp(_HorizonUpperColor.rgb, half3(0.96, 0.50, 0.42), 0.38h) * 1.08h;
                            half3 peakSunCol = lerp(_HorizonColor.rgb, _SunColor.rgb, 0.62h) * 1.38h;

                            half3 cloudLitCol = lerp(bellyShadowCol, coralMidCol, smoothstep(0.05, 0.38, litEnergy));
                            cloudLitCol = lerp(cloudLitCol, peakSunCol, smoothstep(0.36, 0.86, litEnergy));

                            float stepAlpha = saturate(d * 0.62);
                            cloudAccum += cloudLitCol * (stepAlpha * transmittance);
                            transmittance *= (1.0 - stepAlpha);
                            if (transmittance < 0.02) break;
                        }
                    }

                    cloudAccum += _SunColor.rgb * (crepuscular * 0.24 * (1.0 - transmittance));
                    float horizonSoften = smoothstep(-0.07, 0.04, y);
                    col = col * lerp(1.0, transmittance, horizonSoften) + cloudAccum * horizonSoften;
                }

                // 5. Creamy-Violet Fluffy Cloud-Sea Carpet below horizon (matched directional slope lighting, 0 seams)
                if (y <= 0.05)
                {
                    float2 seaUV = dir.xz / (abs(y) + 0.32);
                    float3 seaP = float3(seaUV * 1.10, _Time.y * 0.012);
                    float3 eps = float3(sunDir.x * 0.12, sunDir.z * 0.12, 0.0);
                    float h0 = fbm3(seaP) * 0.62 + fbm3(seaP * 2.15 + float3(4.3, -2.7, 0.0)) * 0.38;
                    float h1 = fbm3(seaP + eps) * 0.62 + fbm3((seaP + eps) * 2.15 + float3(4.3, -2.7, 0.0)) * 0.38;
                    float seaSunCatch = saturate((h0 - h1) * 4.2 + 0.52);
                    float seaBillow = smoothstep(0.32, 0.72, h0);
                    float seaMask = smoothstep(0.05, -0.04, y) * smoothstep(-0.85, -0.10, y);

                    half3 seaValley = lerp(_NadirColor.rgb * 1.35h, half3(0.46, 0.36, 0.58), 0.55h);
                    half3 seaCream = half3(0.84, 0.76, 0.90);
                    half3 seaSunRim = lerp(seaCream, _HorizonColor.rgb * 1.12h, 0.22h + pow(sunDot, 2.2) * 0.55h);
                    half3 seaLit = lerp(seaCream * 0.94h, seaSunRim, seaSunCatch);
                    half3 seaCol = lerp(seaValley, seaLit, seaBillow);
                    col = lerp(col, seaCol, seaMask * 0.88h);
                }

                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
