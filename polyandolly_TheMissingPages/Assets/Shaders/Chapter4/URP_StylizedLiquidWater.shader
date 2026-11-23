Shader "Chapter4/StylizedLiquidWater"
{
    Properties
    {
        _ShallowColor ("Shallow Liquid Color", Color) = (0.14, 0.78, 0.94, 1)
        _DeepColor ("Deep Liquid Color", Color) = (0.04, 0.44, 0.68, 1)
        _FoamColor ("Caustic / Highlight Color", Color) = (0.82, 0.97, 1.0, 1)
        _MainTex ("Water Ripple Texture", 2D) = "white" {}
        _TexScale ("Texture World Scale", Float) = 0.35
        _BaseAlpha ("Base Translucency Alpha", Range(0.15, 0.95)) = 0.62
        _WaveAmplitude ("Vertex Wave Amplitude", Float) = 0.032
        _WaveFrequency ("Vertex Wave Frequency", Float) = 2.2
        _WaveSpeed ("Wave Speed", Float) = 2.1
        _RippleSpeed ("Ripple Scroll Speed", Float) = 0.14
        _FresnelPower ("Fresnel Power", Float) = 2.8
        _SpecularPower ("Specular Tightness", Float) = 48.0
        _SpecularStrength ("Specular Brightness", Float) = 0.85
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            Name "StylizedLiquidForward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float4 _FoamColor;
                float4 _MainTex_ST;
                float _TexScale;
                float _BaseAlpha;
                float _WaveAmplitude;
                float _WaveFrequency;
                float _WaveSpeed;
                float _RippleSpeed;
                float _FresnelPower;
                float _SpecularPower;
                float _SpecularStrength;
            CBUFFER_END

            float LiquidWaveField(float2 xz, float t)
            {
                float w1 = sin(xz.x * _WaveFrequency + xz.y * (_WaveFrequency * 0.65) + t * _WaveSpeed);
                float w2 = cos(xz.y * (_WaveFrequency * 1.35) - xz.x * (_WaveFrequency * 0.55) + t * (_WaveSpeed * 1.25));
                return (w1 * 0.55 + w2 * 0.45);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normWS = normalize(TransformObjectToWorldNormal(IN.normalOS));

                // Displace strictly top liquid surface vertices vertically while keeping deep base anchored
                float topMask = smoothstep(-0.10, 0.35, normWS.y);
                float waveH = LiquidWaveField(posWS.xz, _Time.y) * _WaveAmplitude * topMask;
                posWS.y += waveH;

                OUT.worldPos = posWS;
                OUT.worldNormal = normWS;
                OUT.uv = IN.uv;
                OUT.positionHCS = TransformWorldToHClip(posWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y;
                float2 wUV = IN.worldPos.xz * _TexScale;

                // Two opposite scrolling water ripple layers in world space (zero UV seams)
                float2 uvA = wUV + float2(t * _RippleSpeed, t * (_RippleSpeed * 0.65));
                float2 uvB = wUV * 1.45 - float2(t * (_RippleSpeed * 0.8), -t * (_RippleSpeed * 0.5));
                half3 texA = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uvA).rgb;
                half3 texB = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uvB).rgb;

                float caustic = saturate((texA.r * texB.g) * 2.1);
                float rippleDx = (texA.r - texB.r) * 0.35;
                float rippleDz = (texA.b - texB.b) * 0.35;

                // Perturb world normal dynamically for believable liquid reflections
                float3 waveNorm = normalize(IN.worldNormal + float3(
                    rippleDx + cos(IN.worldPos.x * _WaveFrequency + t * _WaveSpeed) * 0.14,
                    0.0,
                    rippleDz + sin(IN.worldPos.z * _WaveFrequency + t * _WaveSpeed) * 0.14
                ));

                float3 viewDir = normalize(GetWorldSpaceViewDir(IN.worldPos));
                float fresnel = pow(1.0 - saturate(dot(waveNorm, viewDir)), _FresnelPower);

                Light mainLight = GetMainLight();
                float3 halfDir = normalize(mainLight.direction + viewDir);
                float spec = pow(saturate(dot(waveNorm, halfDir)), _SpecularPower) * _SpecularStrength;

                // Translucent aqua-to-deep liquid body + bright caustic filaments + Fresnel sheen
                float3 baseLiquid = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(0.45 + texA.g * 0.40 + fresnel * 0.35));
                float3 finalCol = baseLiquid + _FoamColor.rgb * (caustic * 0.28 + fresnel * 0.32) + mainLight.color * spec;

                float finalAlpha = saturate(_BaseAlpha + fresnel * 0.22 + spec * 0.18 + caustic * 0.08);
                return half4(finalCol, finalAlpha);
            }
            ENDHLSL
        }
    }
}
