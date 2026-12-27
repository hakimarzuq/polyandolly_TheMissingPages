Shader "PolyAndOlly/Ch4_VolumetricCloudMist"
{
    Properties
    {
        _LitColor ("Sunlit Cloud Color", Color) = (1.0, 0.92, 0.80, 1.0)
        _ShadowColor ("Cloud Shadow Tint", Color) = (0.76, 0.68, 0.78, 1.0)
        _Opacity ("Master Opacity", Range(0.0, 1.0)) = 0.62
        _NoiseScale ("Cloud Detail Scale", Range(0.5, 8.0)) = 2.4
        _DriftSpeed ("Cloud Drift Speed", Range(0.0, 0.5)) = 0.035
        _Softness ("Edge Falloff Power", Range(0.8, 4.0)) = 1.85
    }

    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "VolumetricCloudMist"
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
                half4 _LitColor;
                half4 _ShadowColor;
                float _Opacity;
                float _NoiseScale;
                float _DriftSpeed;
                float _Softness;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.53);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(hash21(i), hash21(i + float2(1, 0)), f.x),
                    lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), f.x),
                    f.y
                );
            }

            float fbm(float2 p)
            {
                float v = 0.0;
                v += 0.54 * vnoise(p);
                v += 0.30 * vnoise(p * 2.13 + float2(7.1, 13.4));
                v += 0.16 * vnoise(p * 4.37 + float2(-5.2, 9.8));
                return v;
            }

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs vpi = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = vpi.positionCS;
                o.uv = input.uv;
                o.fogCoord = ComputeFogFactor(vpi.positionCS.z);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Smooth radial envelope so quad edges are 100% invisible!
                float2 centered = (input.uv - 0.5) * 2.0;
                float r2 = dot(centered, centered);
                float radial = pow(saturate(1.0 - r2), _Softness);

                float t = _Time.y * _DriftSpeed;
                float n = fbm(input.uv * _NoiseScale + float2(t, t * 0.45));
                float n2 = fbm(input.uv * (_NoiseScale * 1.65) + float2(-t * 0.7, t * 0.3) + 5.2);
                float billow = smoothstep(0.24, 0.84, n * 0.65 + n2 * 0.35);

                // Warm sunlit top/left rim vs soft lavender shadow belly
                float sunGrad = saturate(0.35 + input.uv.y * 0.55 + (1.0 - input.uv.x) * 0.25 + (n - 0.5) * 0.35);
                half3 col = lerp(_ShadowColor.rgb, _LitColor.rgb, sunGrad);
                col = MixFog(col, input.fogCoord);

                float alpha = saturate(radial * (0.42 + 0.58 * billow) * _Opacity);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
