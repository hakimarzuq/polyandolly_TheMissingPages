Shader "PolyAndOlly/LitCloudPuff"
{
    Properties
    {
        _BaseMap("Cumulus Billow Mask", 2D) = "white" {}
        _BumpMap("Cumulus Volumetric Normal", 2D) = "bump" {}
        _SunCloudColor("Sunlit Top Cloud Color", Color) = (1.0, 0.84, 0.68, 1.0)
        _ShadowCloudColor("Shadow Belly Cloud Color", Color) = (0.46, 0.34, 0.58, 1.0)
        _RimScatterColor("Sun Rim Scattering", Color) = (1.0, 0.92, 0.74, 1.0)
        _Opacity("Cloud Density", Range(0.05, 1.0)) = 0.62
        _BumpStrength("Normal Relief", Range(0.2, 2.5)) = 1.25
        _ForwardScatter("Sun Forward Scatter", Range(0.0, 1.5)) = 0.75
    }

    SubShader
    {
        Tags { "Queue" = "Transparent-20" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "LitVolumetricCloudPuff"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half4  color      : COLOR;
                float2 uv         : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _SunCloudColor;
                half4 _ShadowCloudColor;
                half4 _RimScatterColor;
                float _Opacity;
                float _BumpStrength;
                float _ForwardScatter;
            CBUFFER_END

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs vi = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = vi.positionCS;
                o.positionWS = vi.positionWS;
                o.color = input.color;
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(vi.positionCS.z);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half maskSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a;
                half3 tNorm = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpStrength);

                // Synthesize 3D billboard spherical + cumulus normal oriented toward camera/up
                float2 centered = input.uv * 2.0 - 1.0;
                float zSph = sqrt(saturate(1.0 - dot(centered, centered)));
                float3 billNormalVS = normalize(float3(centered.x + tNorm.x, centered.y + tNorm.y, zSph));
                float3 worldNormal = normalize(mul((float3x3)UNITY_MATRIX_I_V, billNormalVS));
                // Bias upward slightly so lower cloud-sea tops catch twilight sky light naturally
                worldNormal = normalize(lerp(worldNormal, float3(0, 1, 0), 0.35));

                Light mainLight = GetMainLight();
                float3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);

                // Wrapped sun diffuse + height-gradient cloud shading
                half NdotL = dot(worldNormal, mainLight.direction);
                half wrapLit = saturate(NdotL * 0.55h + 0.45h);
                half topBias = saturate(centered.y * 0.5h + 0.5h);
                half sunMix = saturate(wrapLit * 0.68h + topBias * 0.32h);

                // Forward Henyey-Greenstein scattering along sun rays (silver lining on puff edges)
                half backDot = saturate(dot(-viewDir, mainLight.direction));
                half rimEdge = (1.0h - saturate(maskSample)) * 0.85h + 0.15h;
                half3 forwardGlow = _RimScatterColor.rgb * mainLight.color * (pow(backDot, 3.0h) * _ForwardScatter * rimEdge);

                half3 ambientTop = SampleSH(float3(0, 1, 0)) * 0.16h;
                half3 cloudRgb = lerp(_ShadowCloudColor.rgb, _SunCloudColor.rgb * mainLight.color, sunMix);
                cloudRgb += ambientTop + forwardGlow;
                cloudRgb *= input.color.rgb;

                half alpha = saturate(pow(saturate(maskSample), 1.15h) * input.color.a * _Opacity);
                cloudRgb = MixFog(cloudRgb, input.fogFactor);
                return half4(cloudRgb, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
