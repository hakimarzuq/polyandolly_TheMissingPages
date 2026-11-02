
Shader "Chapter4/LaserNoiseEmissive"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.2, 0, 0, 1)
        _EmissionColor ("Emission Color", Color) = (1, 0.1, 0.1, 1)
        _EmissionIntensity ("Emission Intensity", Float) = 3.0
        _NoiseScale ("Noise Scale", Vector) = (8, 4, 0, 0)
        _NoiseSpeed ("Noise Speed", Float) = 1.5
        _ScrollSpeed ("Scroll Speed", Float) = 2.0
        _FlickerSpeed ("Flicker Speed", Float) = 20.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionHCS : SV_POSITION; float2 uv : TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _EmissionColor;
                float _EmissionIntensity;
                float4 _NoiseScale;
                float _NoiseSpeed;
                float _ScrollSpeed;
                float _FlickerSpeed;
            CBUFFER_END
            float hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float vnoise(float2 p)
            {
                float2 i = floor(p); float2 f = frac(p); f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i); float b = hash21(i + float2(1, 0)); float c = hash21(i + float2(0, 1)); float d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }
            Varyings vert(Attributes IN) { Varyings OUT; OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz); OUT.uv = IN.uv; return OUT; }
            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y;
                float2 uv = IN.uv * _NoiseScale.xy;
                uv.y -= t * _ScrollSpeed;
                uv.x += t * _NoiseSpeed * 0.3;
                float n = vnoise(uv);
                n = n * 0.7 + vnoise(uv * 2.3 + t * _NoiseSpeed) * 0.3;
                float flicker = 0.75 + 0.25 * sin(t * _FlickerSpeed + n * 10.0);
                float3 col = _BaseColor.rgb + _EmissionColor.rgb * _EmissionIntensity * (0.55 + 0.45 * n) * flicker;
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
