Shader "PolyAndOlly/Ch4_SkyWaterfall"
{
    Properties
    {
        _BaseColor ("Water Color", Color) = (0.58, 0.78, 0.90, 0.76)
        _FoamColor ("Foam Streak Color", Color) = (1.0, 0.96, 0.88, 0.96)
        _SunTint ("Golden Backlit Shimmer", Color) = (1.0, 0.84, 0.56, 1.0)
        _ScrollSpeed ("Fall Speed", Range(0.2, 6.0)) = 1.85
        _StreakFreq ("Streak Frequency", Range(1.0, 14.0)) = 6.2
        _FadeBottom ("Bottom Mist Fade", Range(0.0, 0.45)) = 0.14
    }
    SubShader
    {
        Tags { "Queue"="Transparent+6" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Waterfall"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float fogCoord : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _FoamColor;
                half4 _SunTint;
                float _ScrollSpeed;
                float _StreakFreq;
                float _FadeBottom;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.5);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = pos.positionCS;
                o.uv = input.uv;
                o.fogCoord = ComputeFogFactor(pos.positionCS.z);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float t = _Time.y * _ScrollSpeed;
                float n1 = vnoise(float2(input.uv.x * _StreakFreq, input.uv.y * 4.8 + t));
                float n2 = vnoise(float2(input.uv.x * _StreakFreq * 2.1 + 1.7, input.uv.y * 9.0 + t * 1.55));
                float streaks = smoothstep(0.36, 0.82, n1 * 0.62 + n2 * 0.38);

                // Billowing bright foam crest at top & misty spray brightening near ocean splash
                float topFoam = smoothstep(0.86, 0.99, input.uv.y);
                float bottomSpray = smoothstep(0.24, 0.02, input.uv.y);
                float sideSoft = smoothstep(0.0, 0.18, input.uv.x) * smoothstep(1.0, 0.82, input.uv.x);
                float botFade = smoothstep(0.0, max(0.01, _FadeBottom), input.uv.y);

                // Golden-hour backlit rim glow along outer cascading spray edges
                float rimGlow = (1.0 - smoothstep(0.15, 0.45, abs(input.uv.x - 0.5) * 2.0));
                float foamMix = saturate(streaks * 0.78 + topFoam * 0.92 + bottomSpray * 0.68);
                half3 col = lerp(_BaseColor.rgb, _FoamColor.rgb, foamMix);
                col += _SunTint.rgb * (0.18 + 0.24 * streaks + 0.22 * (1.0 - rimGlow));

                col = MixFog(col, input.fogCoord);
                float alpha = saturate(_BaseColor.a * (0.72 + 0.28 * foamMix) * sideSoft * botFade);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
