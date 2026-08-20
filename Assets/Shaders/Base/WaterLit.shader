// REQUIRES in URP Renderer Asset: Depth Texture = Enabled
Shader "Tactics/Base/WaterLit"
{
    Properties
    {
        // Colors & Depth
        _ShallowColor ("Shallow Color", Color) = (0.20, 0.78, 0.80, 0.55)
        _DeepColor ("Deep Color", Color) = (0.04, 0.18, 0.44, 0.90)
        _DepthMaxDistance ("Depth Max Distance", Float) = 1.5
        _DepthStrength ("Depth Strength", Range(0.5, 8.0)) = 3.5

        // Surface Normals (dual scrolling layer)
        _NormalScaleA ("Normal A: forward-right", Range(2.0, 30.0)) = 7.0
        _NormalScaleB ("Normal B: backward-left", Range(2.0, 30.0)) = 11.0
        _NormalStrength ("Normal Strength", Range(0.0, 1.0)) = 0.45
        _NormalSpeedA ("Normal Speed A", Range(0.0, 2.0)) = 0.22
        _NormalSpeedB ("Normal Speed B", Range(0.0, 2.0)) = 0.16

        // Foam
        _FoamColor ("Foam Color", Color) = (0.88, 0.97, 1.00, 1.0)
        _FoamEdgeWidth ("Edge Foam Width", Range(0.0, 0.25)) = 0.12
        _FoamNoiseScale ("Foam Noise Scale", Range(1.0, 20.0)) = 5.0
        _FoamSpeed ("Foam Scroll Speed", Range(0.0, 3.0)) = 1.0
        _FoamLineFrequency ("Foam Line Frequency", Range(1.0, 20.0)) = 7.0
        _FoamDepthThreshold ("Depth Foam Threshold", Range(0.01, 1.0)) = 0.18

        // Caustics
        _CausticsScale ("Caustics Scale", Range(1.0, 20.0)) = 5.0
        _CausticsStrength ("Caustics Strength", Range(0.0, 2.0)) = 0.55
        _CausticsSpeed ("Caustics Speed", Range(0.0, 2.0)) = 0.30
        _CausticsPower ("Caustics Sharpness", Range(1.0, 8.0)) = 3.5
        _CausticsWidth ("Caustics Line Width", Range(0.01, 0.5)) = 0.12

        // Specular
        _SpecStrength ("Specular Strength", Range(0.0, 1.0)) = 0.70

        // Fresnel & Transparency
        _FresnelPower ("Fresnel Power", Range(0.5, 5.0)) = 2.5
        _WaterOpacity ("Water Opacity", Range(0.0, 1.0)) = 0.65
        _AbsorptionDepth ("Absorption Depth", Range(0.5, 20.0)) = 8.0

        // Subsurface Scattering
        _SSSColor ("SSS Color", Color) = (0.10, 0.78, 0.66, 1.0)
        _SSSStrength ("SSS Strength", Range(0.0, 1.0)) = 0.30
        _WrapDiffuse ("Diffuse Wrap", Range(0.0, 1.0)) = 0.35

        // Vertex Waves
        _WaveHeight ("Wave Height", Range(0.0, 0.15)) = 0.06

        // Light Shafts
        _ShaftScale ("Shaft Scale", Range(0.5, 8.0)) = 2.5
        _ShaftSpeed ("Shaft Speed", Range(0.0, 10.0)) = 0.5
        _ShaftStrength ("Shaft Strength", Range(0.0, 1.0)) = 0.35
        _ShaftPower ("Shaft Sharpness", Range(1.0, 8.0)) = 3.5

        // Common terrain
        _HeightDarkness ("Height Darkness", Range(0.0, 1.0)) = 0.15
        _GroutWidth ("Grout Width", Range(0.0, 0.1)) = 0.04
        [HideInInspector] _HighlightColor ("Highlight Color", Color) = (0.2, 0.5, 1.0, 1.0)
        [HideInInspector] _HighlightInteriorColor ("Highlight Interior", Color) = (0.2, 0.5, 1.0, 1.0)
        [HideInInspector] _HighlightIntensity ("Highlight Intensity", Range(0, 1)) = 0
        _HoverIntensity ("Hover Intensity", Range(0, 1)) = 0

    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "PreviewType" = "Cube"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex WaterVert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            #include "TacticsCommonTerrain.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                float _DepthMaxDistance;
                float _DepthStrength;
                float _NormalScaleA;
                float _NormalScaleB;
                half _NormalStrength;
                half _NormalSpeedA;
                half _NormalSpeedB;
                half4 _FoamColor;
                float _FoamEdgeWidth;
                float _FoamNoiseScale;
                half _FoamSpeed;
                half _FoamLineFrequency;
                float _FoamDepthThreshold;
                float _CausticsScale;
                half _CausticsStrength;
                half _CausticsSpeed;
                half _CausticsPower;
                half _CausticsWidth;
                half _SpecStrength;
                half _FresnelPower;
                half _WaterOpacity;
                float _AbsorptionDepth;
                half4 _SSSColor;
                half _SSSStrength;
                half _WrapDiffuse;
                float _WaveHeight;
                float _ShaftScale;
                half _ShaftSpeed;
                half _ShaftStrength;
                half _ShaftPower;
                half _HeightDarkness;
                float _GroutWidth;
                half4 _HighlightColor;
                half4 _HighlightInteriorColor;
                half _HighlightIntensity;
                half _HoverIntensity;
            CBUFFER_END

            struct WaterVaryings
            {
                float4 positionHCS : SV_POSITION;
                nointerpolation float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalOS : TEXCOORD2;
                float3 positionOS : TEXCOORD3;
                float4 screenPos : TEXCOORD4;
            };

            WaterVaryings WaterVert(Attributes IN)
            {
                WaterVaryings OUT;
                float3 posOS = IN.positionOS.xyz;
                float isTop = step(0.9, IN.normalOS.y);
                float3 prePosWS = TransformObjectToWorld(posOS);
                float wave = TerrainFbmNoise(prePosWS.xz * _NormalScaleA
                             + float2(_Time.y * _NormalSpeedA, _Time.y * _NormalSpeedA * 0.55)) * 2.0 - 1.0;
                posOS.y += wave * _WaveHeight * isTop;
                OUT.positionHCS = TransformObjectToHClip(posOS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionWS = TransformObjectToWorld(posOS);
                OUT.normalOS = IN.normalOS;
                OUT.positionOS = posOS;
                OUT.screenPos = ComputeScreenPos(OUT.positionHCS);
                return OUT;
            }

            //Two FBM layers scrolling in different directions 
            float3 WaterSurfaceNormal(float3 baseNormal, float2 uv, float time)
            {
                float2 uvA = uv * _NormalScaleA + float2(time * _NormalSpeedA, time * _NormalSpeedA * 0.55);
                float2 uvB = uv * _NormalScaleB + float2(-time * _NormalSpeedB * 0.45, time * _NormalSpeedB);
                float3 nA = TerrainPerturbNormal(baseNormal, uvA, _NormalStrength, 0.3);
                float3 nB = TerrainPerturbNormal(baseNormal, uvB, _NormalStrength * 0.65, 0.3);
                return normalize(nA + nB);
            }

            //Same Voronoi structure as VolcanicLit 
            void VoronoiCaustics(float2 p, float jitter, out float f1, out float f2)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f1 = 8.0; f2 = 8.0;
                for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    float2 neighbor = float2(x, y);
                    float2 h = TerrainHash2D(i + neighbor);
                    float2 cellPt = neighbor + h * jitter;
                    float dist = length(f - cellPt);
                    if (dist < f1) { f2 = f1; f1 = dist; }
                    else if (dist < f2) { f2 = dist; }
                }
            }

            half WaterCaustics(float2 uv, float time)
            {
                float2 warpA = float2(TerrainFbmNoise(uv * _CausticsScale * 0.5),
                                      TerrainFbmNoise(uv * _CausticsScale * 0.5 + float2(3.3, 1.7))) * 2.0 - 1.0;
                float2 warpB = float2(TerrainFbmNoise(uv * _CausticsScale * 0.5 + float2(5.1, 2.4)),
                                      TerrainFbmNoise(uv * _CausticsScale * 0.5 + float2(1.2, 4.8))) * 2.0 - 1.0;

                float2 uvA = (uv + warpA * 0.2) * _CausticsScale + float2(time * _CausticsSpeed, time * _CausticsSpeed * 0.70);
                float2 uvB = (uv + warpB * 0.2) * _CausticsScale + float2(-time * _CausticsSpeed * 0.65, -time * _CausticsSpeed);

                float f1A, f2A, f1B, f2B;
                VoronoiCaustics(uvA, 0.9, f1A, f2A);
                VoronoiCaustics(uvB, 0.9, f1B, f2B);

                half lineA = 1.0 - saturate((f2A - f1A) / _CausticsWidth);
                half lineB = 1.0 - saturate((f2B - f1B) / _CausticsWidth);
                return pow(lineA * lineB, _CausticsPower);
            }

            half WaterEdgeFoam(float2 uv, float edgeDist, float time)
            {
                float foamNoise = TerrainFbmNoise(uv * _FoamNoiseScale + time * 0.12);
                float foamRadius = _FoamEdgeWidth * (0.5 + foamNoise * 0.5);
                float foamZone = 1.0 - saturate(edgeDist / foamRadius);
                float rings = sin((foamZone * _FoamLineFrequency - time * _FoamSpeed) * 6.28318530718);
                half foamRings = saturate(rings) * foamZone;
                half foamSolid = 1.0 - step(foamRadius * 0.3, edgeDist);
                return saturate(foamRings + foamSolid);
            }

            half WaterSideShafts(float2 sideUV, float sideDepthT, float time)
            {
                float shaftU = sideUV.x * _ShaftScale + time * _ShaftSpeed * 0.07;
                float bandA = TerrainFbmNoise(float2(shaftU, 0.31));
                float bandB = TerrainFbmNoise(float2(shaftU * 1.7 + 2.83, 0.67));
                return pow(saturate(bandA * bandB * 2.5), _ShaftPower) * sideDepthT;
            }

            half WaterTopShafts(float2 posWS_xz, float time)
            {
                float2 uvA = posWS_xz * _ShaftScale * 0.35 + float2(time * _ShaftSpeed * 0.05, time * _ShaftSpeed * 0.03);
                float2 uvB = posWS_xz * _ShaftScale * 0.28 + float2(-time * _ShaftSpeed * 0.04, time * _ShaftSpeed * 0.06);
                float bandA = TerrainFbmNoise(uvA);
                float bandB = TerrainFbmNoise(uvB);
                return pow(saturate(bandA * bandB * 2.5), _ShaftPower * 0.6);
            }

            half4 frag(WaterVaryings IN) : SV_Target
            {
                float time = _Time.y;

                float3 normalOS = normalize(IN.normalOS);

                //Geometry
                float3 normalWS = normalize(IN.normalWS);
                float topFace = step(0.9, normalOS.y);

                float edgeDist = min(min(IN.positionOS.x + 0.5, 0.5 - IN.positionOS.x), min(IN.positionOS.z + 0.5, 0.5 - IN.positionOS.z));

                //World-space planar UV 
                float3 absN = abs(normalOS);
                float2 sideUV = absN.x > absN.z ? IN.positionWS.zy : IN.positionWS.xy;
                float2 baseUV = topFace > 0.5 ? IN.positionWS.xz : sideUV;

                //Depth 
                float2 screenUV = IN.screenPos.xy / IN.screenPos.w;
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
                float waterEyeDepth = IN.screenPos.w;
                float depthDiff = sceneEyeDepth - waterEyeDepth;
                float absorption = saturate(waterEyeDepth / _AbsorptionDepth);

                //Wave noise sample
                float waveH = TerrainFbmNoise(IN.positionWS.xz * _NormalScaleA + float2(time * _NormalSpeedA, time * _NormalSpeedA * 0.55)) * 2.0 - 1.0;

                //Shift the object-space Y by the wave height 
                float animOsY = IN.positionOS.y + waveH * 0.07 * (1.0 - topFace);
                float sideDepthT = saturate(1.0 - (animOsY + 0.5));
                float topDepthT = saturate(pow(saturate(depthDiff / _DepthMaxDistance), 1.0 / _DepthStrength));
                float depthT = topFace > 0.5 ? topDepthT : sideDepthT;

                //Lighting 
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                float3 surfaceNormal = topFace > 0.5 ? WaterSurfaceNormal(normalWS, IN.positionWS.xz, time) : normalWS;

                //Wrapped diffuse light for SSS scatter simulation
                float NdotL = dot(surfaceNormal, mainLight.direction);
                float wrapNdotL = saturate((NdotL + _WrapDiffuse) / (1.0 + _WrapDiffuse));
                float shadowLit = wrapNdotL * mainLight.shadowAttenuation;
                float brightness = lerp(0.25, 1.0, shadowLit);

                //Base water color
                half3 waterColor = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthT) * brightness;
                waterColor = lerp(waterColor, _DeepColor.rgb * 0.7, absorption * 0.35);

                //SSS tint 
                waterColor += _SSSColor.rgb * shadowLit * mainLight.shadowAttenuation * _SSSStrength;

                //Height darkening
                waterColor *= lerp(1.0 - _HeightDarkness, 1.0, TerrainNormalizedHeight(IN.positionWS.y));

                //Caustics
                half caustics = WaterCaustics(IN.positionWS.xz, time);
                float causticFade = saturate(edgeDist / (_FoamEdgeWidth * 2.0));
                waterColor += caustics * _CausticsStrength * topFace * causticFade * brightness;

                //Light shafts
                half shafts = WaterSideShafts(sideUV, sideDepthT, time) * (1.0 - topFace)
                            + WaterTopShafts(IN.positionWS.xz, time) * topFace;
                waterColor += shafts * _ShaftStrength * brightness;

                //Foam edges 
                half edgeFoam = WaterEdgeFoam(baseUV, edgeDist - waveH * 0.04, time) * topFace;
                half depthFoam = (1.0 - topFace) * saturate(1.0 - depthDiff / _FoamDepthThreshold);
                half totalFoam = saturate(edgeFoam + depthFoam);
                waterColor = lerp(waterColor, _FoamColor.rgb, totalFoam);

                //Grout & selection highlight 
                waterColor = ApplyGrout(waterColor, topFace, edgeDist, _GroutWidth);
                half3 finalColor = ApplySelectionHighlight(waterColor, topFace, edgeDist, 0.1, 0.1, _HighlightColor.rgb, _HighlightInteriorColor.rgb, _HighlightIntensity, 0.75);

                //Specular 
                float3 viewDir = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float3 halfVec = normalize(viewDir + mainLight.direction);
                float NdotH = saturate(dot(surfaceNormal, halfVec));
                half spec = pow(NdotH, 96.0) * mainLight.shadowAttenuation * topFace;
                finalColor += half3(0.90, 0.97, 1.0) * spec * _SpecStrength;

                //Fresnel alpha — single opacity slider, fresnel adds edge boost, absorption thickens deep water
                float fresnel = pow(1.0 - saturate(dot(viewDir, normalWS)), _FresnelPower);
                finalColor = ApplyHoverHighlight(finalColor, topFace, edgeDist, _HoverIntensity);
                half alpha = saturate(_WaterOpacity + fresnel * 0.2 + absorption * 0.1);
                alpha = lerp(alpha, 1.0, totalFoam);

                return half4(finalColor, alpha);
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
