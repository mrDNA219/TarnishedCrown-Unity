Shader "Tactics/Base/PolarTileLit"
{
    Properties
    {
        _BaseColor("Base Color", Color) = (0.85, 0.92, 1.0, 1.0)
        _SpecularColor("Specular Color", Color) = (1.0, 1.0, 1.0, 1.0)
        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.8
        _FresnelColor("Fresnel Color", Color) = (0.6, 0.85, 1.0, 1.0)
        _FresnelPower("Fresnel Power", Range(1.0, 8.0)) = 4.0
        _SparkleIntensity("Sparkle Intensity", Range(0.0, 1.0)) = 0.3
        _ParallaxDepth("Parallax Depth", Range(0.0, 0.08)) = 0.02
        _CrackScale("Crack Scale", Range(1.0, 20.0)) = 8.0
        _CrackWidth("Crack Width", Range(0.01, 0.3)) = 0.12
        _CrackColor("Crack Color", Color) = (0.05, 0.15, 0.35, 1.0)
        _CrackDarkness("Crack Darkness", Range(0.0, 1.0)) = 0.7
        _IceInteriorColor("Ice Interior Color", Color) = (0.88, 0.96, 1.0, 1.0)
        _InteriorBrightness("Interior Brightness", Range(0.0, 1.0)) = 0.5
        _CrackNoiseStrength("Crack Noise Strength", Range(0.0, 1.0)) = 0.85
        _WarpStrength("Crack Warp Strength", Range(0.0, 0.3)) = 0.08
        _FacetStrength("Facet Strength", Range(0.0, 0.5)) = 0.2
        _CrackSteepness("Crack Wall Steepness", Range(0.0, 2.0)) = 0.3
        _CrackAOStrength("Crack AO Strength", Range(0.0, 1.0)) = 0.8
        _BumpScale("Frost Bump Scale", Range(1.0, 60.0)) = 25.0
        _BumpStrength("Frost Bump Strength", Range(0.0, 1.0)) = 0.15
        _EdgeGlowColor("Edge Glow Color", Color) = (0.4, 0.85, 1.0, 1.0)
        _EdgeGlowWidth("Edge Glow Width", Range(0.0, 0.2)) = 0.04
        _EdgeGlowIntensity("Edge Glow Intensity", Range(0.0, 3.0)) = 1.0
        [HideInInspector] _HighlightColor("Highlight Color", Color) = (0.2, 0.5, 1.0, 1.0)
        [HideInInspector] _HighlightInteriorColor("Highlight Interior", Color) = (0.2, 0.5, 1.0, 1.0)
        [HideInInspector] _HighlightIntensity("Highlight Intensity", Range(0,1)) = 0
        _HoverIntensity("Hover Intensity", Range(0,1)) = 0
        _GroutWidth("Grout Width", Range(0.0, 0.1)) = 0.04
        _HeightDarkness("Height Darkness", Range(0.0, 1.0)) = 0.2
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
                half4 _SpecularColor;
                half  _Smoothness;
                half4 _FresnelColor;
                half  _FresnelPower;
                half  _SparkleIntensity;
                float _ParallaxDepth;
                float _CrackScale;
                float _CrackWidth;
                half4 _CrackColor;
                half  _CrackDarkness;
                half4 _IceInteriorColor;
                half  _InteriorBrightness;
                float _CrackNoiseStrength;
                float _WarpStrength;
                float _FacetStrength;
                float _CrackSteepness;
                half  _CrackAOStrength;
                float _BumpScale;
                half  _BumpStrength;
                half4 _EdgeGlowColor;
                float _EdgeGlowWidth;
                half  _EdgeGlowIntensity;
                half4 _HighlightColor;
                half4 _HighlightInteriorColor;
                half  _HighlightIntensity;
                half  _HoverIntensity;
                float _GroutWidth;
                half  _HeightDarkness;
            CBUFFER_END

            float2 CrackHash(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float a = CrackHash(i).x;
                float b = CrackHash(i + float2(1, 0)).x;
                float c = CrackHash(i + float2(0, 1)).x;
                float d = CrackHash(i + float2(1, 1)).x;
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float IceBumpHeight(float2 p)
            {
                float h = ValueNoise(p) * 0.5;
                h += ValueNoise(p * 2.17) * 0.3;
                h += ValueNoise(p * 4.55) * 0.2;
                return h;
            }

            void VoronoiCracks(float2 p, float jitter, out float f1, out float f2, out float2 cellDir, out float2 cellSeed, out float2 cellPos1, out float2 cellPos2)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f1 = 8.0; f2 = 8.0;
                cellDir = float2(0, 0);
                cellSeed = float2(0, 0);
                cellPos1 = float2(0, 0);
                cellPos2 = float2(0, 0);
                for (int y = -1; y <= 1; y++)
                {
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 neighbor = float2(x, y);
                        float2 h = CrackHash(i + neighbor);
                        float2 cellPt = neighbor + h * jitter;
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
                float3 viewDir = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float topFace = TerrainTopFace(IN);
                float edgeDist = TerrainEdgeDist(IN);

                //Crack UVs 
                float3 absN = abs(normalize(IN.normalOS));
                float2 sideUV = absN.x > absN.z ? IN.positionWS.zy : IN.positionWS.xy;
                float2 baseUV = topFace > 0.5 ? IN.positionWS.xz : sideUV;
                float2 viewOff = topFace * viewDir.xz / max(0.01, abs(viewDir.y));

                float2 warp = CrackHash(baseUV * 0.2) * 2.0 - 1.0;
                float2 warpedUV = baseUV + warp * _WarpStrength;

                float2 uv1 = baseUV + viewOff * _ParallaxDepth * 0.33;
                float2 uv2 = baseUV + viewOff * _ParallaxDepth * 0.67;
                float2 uv3 = warpedUV + viewOff * _ParallaxDepth;

                float f1a, f2a, f1b, f2b, f1c, f2c;
                float2 cellDir, cellSeed, dummyDir, dummySeed, cellPos1, cellPos2, dummyPos1, dummyPos2;
                VoronoiCracks(uv1 * _CrackScale, _CrackNoiseStrength, f1a, f2a, cellDir, cellSeed, cellPos1, cellPos2);
                VoronoiCracks(uv2 * _CrackScale * 0.75 + float2(3.7, 1.4), _CrackNoiseStrength, f1b, f2b, dummyDir, dummySeed, dummyPos1, dummyPos2);
                VoronoiCracks(uv3 * _CrackScale * 0.55 + float2(7.1, 5.3), _CrackNoiseStrength, f1c, f2c, dummyDir, dummySeed, dummyPos1, dummyPos2);

                //Cracks
                float crack1 = saturate(1.0 - (f2a - f1a) / _CrackWidth);
                float crack2 = saturate(1.0 - (f2b - f1b) / _CrackWidth);
                float crack3 = saturate(1.0 - (f2c - f1c) / _CrackWidth);

                //Normal tweak
                float3 facetNormal = normalize(normalWS + float3(cellDir.x, 0.0, cellDir.y) * _FacetStrength);

                //Surface bumps
                float2 bumpUV = baseUV * _BumpScale;
                const float bumpEps = 0.5;
                float bL = IceBumpHeight(bumpUV - float2(bumpEps, 0));
                float bR = IceBumpHeight(bumpUV + float2(bumpEps, 0));
                float bD = IceBumpHeight(bumpUV - float2(0, bumpEps));
                float bU = IceBumpHeight(bumpUV + float2(0, bumpEps));
                float2 bumpSlope = float2(bR - bL, bU - bD) / (2.0 * bumpEps);
                facetNormal = normalize(facetNormal + float3(bumpSlope.x, 0.0, bumpSlope.y) * _BumpStrength);

                //Diffuse 
                float NdotL = saturate(dot(normalWS, mainLight.direction));
                float diffuse = NdotL * mainLight.shadowAttenuation * 0.8 + 0.2;
                half3 baseColor = _BaseColor.rgb * diffuse;
                baseColor *= lerp(1.0 - _HeightDarkness, 1.0, TerrainNormalizedHeight(IN.positionWS.y));

                //Specular 
                float3 halfDir = normalize(mainLight.direction + viewDir);
                float spec = pow(saturate(dot(facetNormal, halfDir)), max(1.0, _Smoothness * 128.0));
                spec *= mainLight.shadowAttenuation * _Smoothness;
                baseColor += _SpecularColor.rgb * spec;

                //Fresnel rim
                float fresnel = pow(1.0 - saturate(dot(normalWS, viewDir)), _FresnelPower);
                baseColor += _FresnelColor.rgb * fresnel * 8.0;

                //Interior glow
                float interior1 = saturate((f2a - f1a) / 0.75);
                float interior2 = saturate((f2b - f1b) / 0.50);
                float interior3 = saturate((f2c - f1c) / 0.25);
                baseColor = lerp(baseColor, _IceInteriorColor.rgb, interior3 * _InteriorBrightness);
                baseColor = lerp(baseColor, _IceInteriorColor.rgb, interior2 * _InteriorBrightness);
                baseColor = lerp(baseColor, _IceInteriorColor.rgb, interior1 * _InteriorBrightness);

                //Side Face 
                float sideCoord = absN.x > absN.z ? IN.positionOS.z : IN.positionOS.x;
                float sideSign = absN.x > absN.z ? sign(viewDir.z) : sign(viewDir.x);
                float nearEdgeT = saturate(sideCoord * sideSign + 0.5);
                float topT = saturate(IN.positionOS.y + 0.5);
                float cornerDepth = pow(nearEdgeT * topT, 1.5) * (1.0 - topFace);
                baseColor = lerp(baseColor, _IceInteriorColor.rgb, cornerDepth * 0.9);

                //Interior Cracks
                baseColor = lerp(baseColor, _CrackColor.rgb * 0.5, crack3 * _CrackDarkness);
                baseColor = lerp(baseColor, _CrackColor.rgb * 0.6, crack2 * _CrackDarkness);

                //Crack
                float2 wallDir2D = normalize(cellPos2 - cellPos1);
                float3 crackWallN = normalize(float3(wallDir2D.x, _CrackSteepness, wallDir2D.y));
                float wallNdotL = saturate(dot(crackWallN, mainLight.direction));
                float crackDepthT = 1.0 - saturate((f2a - f1a) / _CrackWidth);
                float crackAO = 1.0 - crackDepthT * _CrackAOStrength;
                half3 crackWallColor = _CrackColor.rgb * (wallNdotL * 0.7 + 0.3) * crackAO;
                baseColor = lerp(baseColor, crackWallColor, crack1 * _CrackDarkness);

                //Per-facet sparkles 
                float sparklePhase = cellSeed.x * 6.28318;
                float sparkleFreq = 1.0 + cellSeed.y * 1.5;
                float sparkle = topFace * pow(saturate(sin(_Time.y * sparkleFreq + sparklePhase) * 0.5 + 0.5), 10.0);
                baseColor += sparkle * _SparkleIntensity;

                baseColor = ApplyGrout(baseColor, topFace, edgeDist, _GroutWidth);

                //Cube edge glow
                float sideEdgeDist = min(0.5 - abs(sideCoord), 0.5 - abs(IN.positionOS.y));
                float cubeEdgeDist = lerp(sideEdgeDist, edgeDist, topFace);
                float edgeGlow = 1.0 - smoothstep(0.0, _EdgeGlowWidth, cubeEdgeDist);
                baseColor += _EdgeGlowColor.rgb * edgeGlow * _EdgeGlowIntensity;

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
