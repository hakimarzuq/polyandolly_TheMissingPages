Shader "PolyAndOlly/Ch3_SunShaftBeam"
{
    Properties
    {
        _BaseColor ("Shaft Color", Color) = (1.0, 0.82, 0.48, 0.22)
        _Softness ("Edge Softness", Range(0.5, 4.0)) = 2.0
        _NoiseScale ("Dust Shimmer Scale", Range(0.5, 10.0)) = 3.2
        _ScrollSpeed ("Dust Drift Speed", Range(0.0, 1.0)) = 0.08
        _Strength ("Beam Intensity", Range(0.0, 2.0)) = 1.0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+20" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "SunShaft"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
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
                float3 viewDirWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Softness;
                float _NoiseScale;
                float _ScrollSpeed;
                float _Strength;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(posWS);
                o.uv = input.uv;
                o.viewDirWS = normalize(_WorldSpaceCameraPos - posWS);
                o.normalWS = normalize(TransformObjectToWorldNormal(float3(0.0, 0.0, 1.0)));
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Soft bell-curve horizontal fade (zero hard quad edges!)
                float sideFade = pow(saturate(sin(input.uv.x * 3.14159265)), _Softness);
                // Smooth top/bottom fade: brightest near upper sun origin, softly melting into chasm mist
                float vertFade = smoothstep(0.0, 0.35, input.uv.y) * smoothstep(1.0, 0.55, input.uv.y);
                // Grazing fade so shafts vanish gracefully when viewed straight edge-on
                float faceFade = smoothstep(0.04, 0.35, abs(dot(input.viewDirWS, input.normalWS)));

                // Gentle drifting volumetric dust shimmer inside the light beam
                float t = _Time.y * _ScrollSpeed;
                float n1 = noise2D(float2(input.uv.x * _NoiseScale + t * 0.45, input.uv.y * _NoiseScale * 0.55 - t));
                float n2 = noise2D(float2(input.uv.x * _NoiseScale * 1.9 - t * 0.3, input.uv.y * _NoiseScale * 1.1));
                float shimmer = lerp(0.70, 1.25, n1 * 0.65 + n2 * 0.35);

                // Subtle ray striations along beam length
                float stripes = 0.72 + 0.28 * sin(input.uv.x * 18.8495 + n2 * 1.4);

                float alpha = saturate(_BaseColor.a * sideFade * vertFade * faceFade * shimmer * stripes * _Strength);
                return half4(_BaseColor.rgb * (0.9 + 0.35 * input.uv.y), alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
