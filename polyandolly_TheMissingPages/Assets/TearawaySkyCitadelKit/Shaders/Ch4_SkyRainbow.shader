Shader "PolyAndOlly/Ch4_SkyRainbow"
{
    Properties
    {
        _Intensity ("Rainbow Opacity", Range(0.0, 1.0)) = 0.34
        _InnerRadius ("Arc Inner Radius", Range(0.45, 0.85)) = 0.68
        _OuterRadius ("Arc Outer Radius", Range(0.75, 0.99)) = 0.94
    }

    SubShader
    {
        Tags { "Queue"="Transparent+12" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "SkyRainbow"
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
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float _Intensity;
                float _InnerRadius;
                float _OuterRadius;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                return o;
            }

            half3 rainbowSpectrum(float t)
            {
                // Smooth pastel sun-refracted rainbow: violet -> blue -> cyan -> green -> yellow -> orange -> rose-red
                half3 c = 0.5 + 0.5 * cos(6.28318 * (lerp(0.76, 0.02, saturate(t)) + half3(0.0, 0.33, 0.67)));
                return lerp(half3(1.0, 0.96, 0.90), c, 0.78);
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Semi-circular arc anchored at bottom center (uv = 0.5, 0.0)
                float2 p = float2((input.uv.x - 0.5) * 2.0, input.uv.y);
                float r = length(p);
                float bandT = saturate((r - _InnerRadius) / max(0.01, _OuterRadius - _InnerRadius));

                float bandMask = smoothstep(_InnerRadius, _InnerRadius + 0.055, r) *
                                 smoothstep(_OuterRadius, _OuterRadius - 0.055, r);
                // Fade gracefully into mist near both bottom feet
                float feetFade = smoothstep(0.02, 0.32, input.uv.y);

                half3 col = rainbowSpectrum(bandT);
                float alpha = saturate(bandMask * feetFade * _Intensity);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
