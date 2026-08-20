// Opaque-queue variant of IceLit for comparison testing (see TileStatusEffect/HeatDistortion
// investigation — mixing Opaque and Transparent tile materials breaks _CameraOpaqueTexture-based
// effects). Mechanical translation only: Ice's alpha was already a flat, unused-elsewhere
// _Opacity constant with no depth-texture dependency, so nothing else needed to change.
Shader "Tactics/Base/IceLitOpaque"
{
    Properties
    {
        _FrostColor("Frost Color (Shadow)", Color) = (0.85, 0.90, 0.97, 1.0)
        _IceColor("Ice SSS Color (Lit)", Color) = (0.08, 0.72, 0.90, 1.0)
        _AmbientFloor("Ambient Floor", Range(0.0, 1.0)) = 0.55
        _WrapDiffuse("SSS Wrap", Range(0.0, 1.0)) = 0.45
        _SSSStrength("SSS Strength", Range(0.0, 5.0)) = 1.0
        _TransmitStrength("Backlit Transmit Strength", Range(0.0, 1.0)) = 0.25
        _TransmitPower("Transmit Power", Range(1.0, 12.0)) = 5.0
        _TransmitDistortion("Transmit Distortion", Range(0.0, 1.0)) = 0.2
        _RoughScale("Surface Scale", Range(1.0, 100.0)) = 1.0
        _RoughStrength("Surface Strength", Range(0.0, 1.0)) = 0.45
        _CrackScale("Crack Scale", Range(1.0, 20.0)) = 6.0
        _CrackWidth("Crack Width", Range(0.01, 0.3)) = 0.12
        _CrackColor("Crack Color", Color) = (0.05, 0.15, 0.35, 1.0)
        _CrackBrightness("Crack Brightness", Range(0.0, 1.0)) = 0.7
        _CrackNoiseStrength("Crack Noise Strength", Range(0.0, 1.0)) = 0.85
        _CellSizeVariation("Cell Size Variation", Range(0.0, 3.0)) = 0.5
        _WarpStrength("Crack Warp Strength", Range(0.0, 0.05)) = 0.015
        _CrackSteepness("Crack Wall Steepness", Range(0.0, 2.0)) = 0.3
        _CrackAOStrength("Crack AO Strength", Range(0.0, 1.0)) = 0.8
        _SparkleIntensity("Sparkle Intensity", Range(0.0, 1.0)) = 0.3
        _HeightDarkness("Height Darkness", Range(0.0, 1.0)) = 0.2
        _GroutWidth("Grout Width", Range(0.0, 0.1)) = 0.04
        [HideInInspector] _HighlightColor("Highlight Color", Color) = (0.2, 0.5, 1.0, 1.0)
        [HideInInspector] _HighlightInteriorColor("Highlight Interior", Color) = (0.2, 0.5, 1.0, 1.0)
        [HideInInspector] _HighlightIntensity("Highlight Intensity", Range(0, 1)) = 0
        _HoverIntensity("Hover Intensity", Range(0, 1)) = 0
        _DepthAbsorptionStrength("Depth Absorption Strength", Range(0.0, 1.0)) = 0.5
        _DepthRange("Tile Height (Object Space)", Range(0.1, 2.0)) = 1.0
        // Kept for Inspector parity with IceLit — unused here, this pass always writes alpha 1.
        _Opacity("Opacity (unused, opaque)", Range(0.0, 1.0)) = 0.7
        _FresnelPower("Fresnel Power", Range(0.5, 8.0)) = 2.0
        _SpecColor("Specular Color", Color) = (0.9, 0.95, 1.0, 1.0)
        _Shininess("Shininess", Range(10.0, 256.0)) = 80.0
        _SpecStrength("Specular Strength", Range(0.0, 1.0)) = 0.6
        _ReflectStrength("Reflection Strength", Range(0.0, 1.0)) = 0.4
        _ReflectRoughness("Reflection Roughness", Range(0.0, 1.0)) = 0.15
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "PreviewType" = "Cube" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            ZWrite On

            HLSLPROGRAM
            #pragma vertex TerrainVert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            #include "TacticsCommonTerrain.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _FrostColor;
                half4 _IceColor;
                half  _AmbientFloor;
                half  _WrapDiffuse;
                half  _SSSStrength;
                half  _TransmitStrength;
                half  _TransmitPower;
                half  _TransmitDistortion;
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
                half  _SparkleIntensity;
                half  _HeightDarkness;
                float _GroutWidth;
                half4 _HighlightColor;
                half4 _HighlightInteriorColor;
                half  _HighlightIntensity;
                half  _HoverIntensity;
                half  _Opacity;
                half  _FresnelPower;
                half4 _SpecColor;
                half  _Shininess;
                half  _SpecStrength;
                half  _ReflectStrength;
                half  _ReflectRoughness;
                half  _DepthAbsorptionStrength;
                half  _DepthRange;
            CBUFFER_END

            void VoronoiCracks(float2 p, float jitter, out float f1, out float f2, out float2 cellDir, out float2 cellSeed, out float2 cellPos1, out float2 cellPos2)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f1 = 8.0; f2 = 8.0;
                cellDir = float2(0, 0);
                cellSeed = float2(0, 0);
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
                            cellSeed = h;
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

                //Planar UV
                float3 absN = abs(normalize(IN.normalOS));
                float2 sideUV = absN.x > absN.z ? IN.positionWS.zy : IN.positionWS.xy;
                float2 baseUV = topFace > 0.5 ? IN.positionWS.xz : sideUV;

                //Domain warp
                float2 warp = TerrainHash2D(baseUV * 0.2) * 2.0 - 1.0;
                float2 crackedUV = baseUV + warp * _WarpStrength;
                float f1, f2;
                float2 cellDir, cellSeed, cellPos1, cellPos2;
                VoronoiCracks(crackedUV * _CrackScale, _CrackNoiseStrength, f1, f2, cellDir, cellSeed, cellPos1, cellPos2);
                float crack = saturate(1.0 - (f2 - f1) / _CrackWidth);

                float3 perturbedN = TerrainPerturbNormalFbm(normalWS, baseUV * _RoughScale, _RoughStrength, 0.4);

                //NdotL
                float NdotL = dot(perturbedN, mainLight.direction);
                float wrapNdotL = saturate((NdotL + _WrapDiffuse) / (1.0 + _WrapDiffuse));
                float shadowLit = wrapNdotL * mainLight.shadowAttenuation;

                half3 iceColor = lerp(_FrostColor.rgb, _IceColor.rgb, shadowLit * _SSSStrength);

                //Brightness
                float brightness = lerp(_AmbientFloor, 1.0, shadowLit);
                half3 baseColor = iceColor * brightness;

                //Height darkening
                baseColor *= lerp(1.0 - _HeightDarkness, 1.0, TerrainNormalizedHeight(IN.positionWS.y));

                //Cracks
                float2 wallDir2D = normalize(cellPos2 - cellPos1);
                float3 crackWallN = normalize(float3(wallDir2D.x, _CrackSteepness, wallDir2D.y));
                float wallNdotL = saturate(dot(crackWallN, mainLight.direction));
                float crackDepthT = 1.0 - saturate((f2 - f1) / _CrackWidth);
                float crackAO = 1.0 - crackDepthT * _CrackAOStrength;
                half3 crackWallColor = _CrackColor.rgb * (wallNdotL * 0.7 + 0.3) * crackAO;
                baseColor = lerp(baseColor, crackWallColor, crack * _CrackBrightness);

                //Sparkles
                float sparklePhase = cellSeed.x * 6.28318;
                float sparkleFreq = 1.0 + cellSeed.y * 1.5;
                float sparkle = topFace * pow(saturate(sin(_Time.y * sparkleFreq + sparklePhase) * 0.5 + 0.5), 10.0);
                baseColor += sparkle * _SparkleIntensity;

                //Depth-based color absorption
                float tileDepthT = saturate((0.5 - IN.positionOS.y) / _DepthRange);
                baseColor *= lerp(half3(1.0, 1.0, 1.0), half3(0.3, 0.6, 1.0), tileDepthT * _DepthAbsorptionStrength);

                //Grout
                baseColor = ApplyGrout(baseColor, topFace, edgeDist, _GroutWidth);

                half3 finalColor = ApplySelectionHighlight(baseColor, topFace, edgeDist, 0.1, 0.1, _HighlightColor.rgb, _HighlightInteriorColor.rgb, _HighlightIntensity, 0.75);

                //Reflection
                float3 viewDir = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float fresnel = pow(1.0 - saturate(dot(viewDir, normalWS)), _FresnelPower);
                float3 reflectDir = reflect(-viewDir, normalWS);
                half3 envReflect = GlossyEnvironmentReflection(reflectDir, IN.positionWS, _ReflectRoughness, 1.0).rgb;
                finalColor += envReflect * _ReflectStrength * (0.2 + 0.8 * fresnel);

                //Backlit transmission
                half3 transmit = TerrainTransmission(normalWS, viewDir, mainLight.direction, mainLight.color, _TransmitPower, _TransmitDistortion);
                finalColor += transmit * _IceColor.rgb * _TransmitStrength;

                //Specular
                float3 halfVec = normalize(viewDir + mainLight.direction);
                float NdotH_flat = saturate(dot(normalWS, halfVec));
                float NdotH_bump = saturate(dot(perturbedN, halfVec));
                float spec = (pow(NdotH_flat, _Shininess * 0.25) * 0.6 + pow(NdotH_bump, _Shininess) * 0.4) * mainLight.shadowAttenuation;
                finalColor += _SpecColor.rgb * spec * _SpecStrength;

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
