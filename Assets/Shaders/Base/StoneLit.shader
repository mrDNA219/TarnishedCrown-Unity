Shader "Tactics/Base/StoneLit"
{
    Properties
    {
        _BaseColor("Base Color", Color) = (0.45, 0.43, 0.40, 1.0)
        _AmbientFloor("Ambient Floor", Range(0.0, 1.0)) = 0.2
        _RoughScale("Surface Scale", Range(5.0, 100.0)) = 25.0
        _RoughStrength("Surface Strength", Range(0.0, 1.0)) = 0.4
        _CrackScale("Crack Scale", Range(1.0, 20.0)) = 5.0
        _CrackWidth("Crack Width", Range(0.01, 0.3)) = 0.1
        _CrackColor("Crack Color", Color) = (0.1, 0.09, 0.08, 1.0)
        _CrackBrightness("Crack Brightness", Range(0.0, 1.0)) = 0.8
        _CrackNoiseStrength("Crack Noise Strength", Range(0.0, 1.0)) = 0.85
        _CellSizeVariation("Cell Size Variation", Range(0.0, 3.0)) = 0.8
        _WarpStrength("Crack Warp Strength", Range(0.0, 0.05)) = 0.02
        _CrackSteepness("Crack Wall Steepness", Range(0.0, 2.0)) = 0.5
        _CrackAOStrength("Crack AO Strength", Range(0.0, 1.0)) = 0.9
        _HeightDarkness("Height Darkness", Range(0.0, 1.0)) = 0.3
        _GroutWidth("Grout Width", Range(0.0, 0.1)) = 0.04
        _DepthColor("Depth Color", Color) = (0.2, 0.18, 0.16, 1.0)
        _DepthAbsorptionStrength("Depth Absorption Strength", Range(0.0, 1.0)) = 0.4
        _DepthRange("Tile Height (Object Space)", Range(0.1, 2.0)) = 1.0
        _CellGradientScale("Cell Gradient Scale", Range(0.5, 5.0)) = 2.0
        _CellGradientStrength("Cell Gradient Strength", Range(0.0, 1.0)) = 0.4
        [HideInInspector] _HighlightColor("Highlight Color", Color) = (0.2, 0.5, 1.0, 1.0)
        [HideInInspector] _HighlightInteriorColor("Highlight Interior", Color) = (0.2, 0.5, 1.0, 1.0)
        [HideInInspector] _HighlightIntensity("Highlight Intensity", Range(0, 1)) = 0
        _HoverIntensity("Hover Intensity", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "PreviewType" = "Cube" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex TerrainVert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            #include "TacticsCommonTerrain.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half  _AmbientFloor;
                float _RoughScale;
                half  _RoughStrength;
                float _CrackScale;
                float _CrackWidth;
                half4 _CrackColor;
                half  _CrackBrightness;
                float _CrackNoiseStrength;
                float _CellSizeVariation;
                float _WarpStrength;
                float _CrackSteepness;
                half  _CrackAOStrength;
                half  _HeightDarkness;
                float _GroutWidth;
                half4 _DepthColor;
                half  _DepthAbsorptionStrength;
                half  _DepthRange;
                half  _CellGradientScale;
                half  _CellGradientStrength;
                half4 _HighlightColor;
                half4 _HighlightInteriorColor;
                half  _HighlightIntensity;
                half  _HoverIntensity;
            CBUFFER_END

            void VoronoiCracks(float2 p, float jitter, out float f1, out float f2, out float2 cellDir, out float2 cellPos1, out float2 cellPos2)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f1 = 8.0; f2 = 8.0;
                cellDir = float2(0, 0);
                cellPos1 = float2(0, 0);
                cellPos2 = float2(0, 0);
                for (int y = -2; y <= 2; y++)
                {
                    for (int x = -2; x <= 2; x++)
                    {
                        float2 neighbor = float2(x, y);
                        float2 h = TerrainHash2D(i + neighbor);
                        float2 h2 = frac(h * float2(17.3, 43.7));
                        float2 cellPt = neighbor + h * jitter + (h2 * 2.0 - 1.0) * _CellSizeVariation;
                        float dist = length(f - cellPt);
                        if (dist < f1)
                        {
                            f2 = f1; cellPos2 = cellPos1;
                            f1 = dist; cellPos1 = cellPt;
                            cellDir = h * 2.0 - 1.0;
                        }
                        else if (dist < f2) { f2 = dist; cellPos2 = cellPt; }
                    }
                }
            }

            half4 frag(Varyings IN) : SV_Target
            {
                Light mainLight = TerrainGetMainLight(IN);
                float3 normalWS = normalize(IN.normalWS);
                float topFace = TerrainTopFace(IN);
                float edgeDist = TerrainEdgeDist(IN);

                float3 absN = abs(normalize(IN.normalOS));
                float2 sideUV = absN.x > absN.z ? IN.positionWS.zy : IN.positionWS.xy;
                float2 baseUV = topFace > 0.5 ? IN.positionWS.xz : sideUV;

                float2 warp = TerrainHash2D(baseUV * 0.2) * 2.0 - 1.0;
                float2 crackedUV = baseUV + warp * _WarpStrength;
                float f1, f2;
                float2 cellDir, cellPos1, cellPos2;
                VoronoiCracks(crackedUV * _CrackScale, _CrackNoiseStrength, f1, f2, cellDir, cellPos1, cellPos2);
                float crack = saturate(1.0 - (f2 - f1) / _CrackWidth);

                float3 perturbedN = TerrainPerturbNormalFbm(normalWS, baseUV * _RoughScale, _RoughStrength, 0.4);

                float NdotL = saturate(dot(perturbedN, mainLight.direction));
                float diffuse = NdotL * mainLight.shadowAttenuation;
                float brightness = lerp(_AmbientFloor, 1.0, diffuse);
                half3 baseColor = _BaseColor.rgb * brightness;

                baseColor *= lerp(1.0 - _HeightDarkness, 1.0, TerrainNormalizedHeight(IN.positionWS.y));

                float2 wallDir2D = normalize(cellPos2 - cellPos1);
                float3 crackWallN = normalize(float3(wallDir2D.x, _CrackSteepness, wallDir2D.y));
                float wallNdotL = saturate(dot(crackWallN, mainLight.direction));
                float crackDepthT = 1.0 - saturate((f2 - f1) / _CrackWidth);
                float crackAO = 1.0 - crackDepthT * _CrackAOStrength;
                half3 crackWallColor = _CrackColor.rgb * (wallNdotL * 0.7 + 0.3) * crackAO;
                baseColor = lerp(baseColor, crackWallColor, crack * _CrackBrightness);

                float cellAO = saturate(f1 * _CellGradientScale);
                baseColor *= lerp(1.0 - _CellGradientStrength, 1.0, cellAO);

                float tileDepthT = saturate((0.5 - IN.positionOS.y) / _DepthRange);
                baseColor *= lerp(half3(1.0, 1.0, 1.0), _DepthColor.rgb, tileDepthT * _DepthAbsorptionStrength);

                baseColor = ApplyGrout(baseColor, topFace, edgeDist, _GroutWidth);

                half3 finalColor = ApplySelectionHighlight(baseColor, topFace, edgeDist, 0.1, 0.1, _HighlightColor.rgb, _HighlightInteriorColor.rgb, _HighlightIntensity, 0.75);
                finalColor = ApplyHoverHighlight(finalColor, topFace, edgeDist, _HoverIntensity);
                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionHCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
