Shader "PolyAndOlly/Ch3_NetPaperEdgeLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.42, 0.66, 0.95, 1)
        _EdgeColor ("Fold Edge Ink Color", Color) = (0.14, 0.08, 0.05, 1)
        _GuideColor ("Dashed Crease Line Color", Color) = (0.98, 0.95, 0.85, 0.92)
        _EdgeThickness ("Outer Edge Width", Range(0.005, 0.12)) = 0.036
        _GuideInset ("Crease Inset", Range(0.02, 0.20)) = 0.085
        _DashDensity ("Crease Dash Count", Range(4, 30)) = 12
        _Smoothness ("Smoothness", Range(0, 1)) = 0.18
        _IsTriangle ("Is Triangle UV Mode", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                float3 posOS      : TEXCOORD3;
                float3 normalOS   : TEXCOORD4;
                float  fogCoord   : TEXCOORD5;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _EdgeColor;
                half4 _GuideColor;
                float _EdgeThickness;
                float _GuideInset;
                float _DashDensity;
                half  _Smoothness;
                float _IsTriangle;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs vpi = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs vni = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = vpi.positionCS;
                OUT.positionWS = vpi.positionWS;
                OUT.normalWS = vni.normalWS;
                OUT.uv = IN.uv;
                OUT.posOS = IN.positionOS.xyz;
                OUT.normalOS = IN.normalOS;
                OUT.fogCoord = ComputeFogFactor(vpi.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Detect TrianglePanel UV layout automatically (uv.y spans 0.5..1.5)
                float2 uv = IN.uv;
                float edgeDist;
                float guideAxis;

                if (_IsTriangle > 0.5 || uv.y > 1.02)
                {
                    float vy = uv.y - 0.5;
                    float baseD = vy;
                    float leftD = (uv.x * 2.0 - vy) * 0.44721;
                    float rightD = ((1.0 - uv.x) * 2.0 - vy) * 0.44721;
                    edgeDist = min(baseD, min(leftD, rightD));
                    guideAxis = uv.x + uv.y;
                }
                else
                {
                    // Check cylindrical flat caps (Cylinder primitive) vs box panel
                    float radXZ = length(IN.posOS.xz);
                    if (abs(IN.normalOS.y) > 0.9 && radXZ > 0.46 && abs(IN.posOS.x) < 0.51 && abs(IN.posOS.z) < 0.51 && (abs(uv.x - 0.5) < 0.49 && abs(uv.y - 0.5) < 0.49) && (radXZ < 0.51) && (abs(IN.posOS.y) > 0.85))
                    {
                        edgeDist = max(0.0, 0.5 - radXZ);
                        guideAxis = atan2(IN.posOS.z, IN.posOS.x);
                    }
                    else
                    {
                        float2 d = min(uv, 1.0 - uv);
                        edgeDist = min(d.x, d.y);
                        guideAxis = (d.x < d.y) ? uv.y : uv.x;
                    }
                }

                float aa = max(fwidth(edgeDist), 0.002);
                float outerMask = 1.0 - smoothstep(_EdgeThickness - aa, _EdgeThickness + aa, edgeDist);

                float dashWave = sin(guideAxis * _DashDensity * 6.28318);
                float dashMask = step(0.0, dashWave);
                float innerBand = smoothstep(_GuideInset - aa * 2.0, _GuideInset, edgeDist) *
                                  (1.0 - smoothstep(_GuideInset + 0.015, _GuideInset + 0.015 + aa * 2.0, edgeDist));
                float guideMask = innerBand * dashMask * 0.72;

                half3 surfCol = _BaseColor.rgb;
                surfCol = lerp(surfCol, _GuideColor.rgb, guideMask);
                surfCol = lerp(surfCol, _EdgeColor.rgb, outerMask);

                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.normalWS = NormalizeNormalPerPixel(IN.normalWS);
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                inputData.fogCoord = IN.fogCoord;
                inputData.bakedGI = SampleSH(inputData.normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionCS);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = surfCol;
                surfaceData.alpha = 1.0h;
                surfaceData.metallic = 0.0h;
                surfaceData.smoothness = _Smoothness;
                surfaceData.occlusion = 1.0h;

                half4 finalCol = UniversalFragmentPBR(inputData, surfaceData);
                finalCol.rgb = MixFog(finalCol.rgb, IN.fogCoord);
                return finalCol;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
    }
}
