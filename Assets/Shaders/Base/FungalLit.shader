Shader "Tactics/Base/FungalLit"
{
    Properties
    {
        _SoilColor("Soil Color", Color) = (0.07, 0.09, 0.05, 1.0)
        _CapColor("Cap Color", Color) = (0.35, 0.12, 0.48, 1.0)
        _GillColor("Gill Color", Color) = (0.18, 0.06, 0.25, 1.0)
        _EmissionColor("Emission Color", Color) = (0.3, 1.0, 0.75, 1.0)
        _EmissionIntensity("Emission Intensity", Range(0.0, 4.0)) = 1.8
        _PulseFreq("Pulse Frequency", Range(0.1, 4.0)) = 1.2
        _CapScale("Cap Scale", Range(1.0, 8.0)) = 3.0
        _CapRadius("Cap Radius", Range(0.05, 0.5)) = 0.28
        _GillCount("Gill Count", Range(2.0, 16.0)) = 8.0
        _MyceliumScale("Mycelium Scale", Range(4.0, 30.0)) = 14.0
        _MyceliumThreshold("Mycelium Threshold", Range(0.01, 0.2)) = 0.06
        _MyceliumColor("Mycelium Color", Color) = (0.65, 0.82, 0.6, 1.0)
        _MyceliumIntensity("Mycelium Intensity", Range(0.0, 1.0)) = 0.35
        [HideInInspector] _HighlightColor("Highlight Color", Color) = (0.2, 0.5, 1.0, 1.0)
        [HideInInspector] _HighlightInteriorColor("Highlight Interior", Color) = (0.2, 0.5, 1.0, 1.0)
        [HideInInspector] _HighlightIntensity("Highlight Intensity", Range(0,1)) = 0
        _HoverIntensity("Hover Intensity", Range(0,1)) = 0
        _GroutWidth("Grout Width", Range(0.0, 0.1)) = 0.04
        _HeightDarkness("Height Darkness", Range(0.0, 1.0)) = 0.35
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
                half4 _SoilColor;
                half4 _CapColor;
                half4 _GillColor;
                half4 _EmissionColor;
                half _EmissionIntensity;
                half _PulseFreq;
                float _CapScale;
                float _CapRadius;
                float _GillCount;
                float _MyceliumScale;
                float _MyceliumThreshold;
                half4 _MyceliumColor;
                half _MyceliumIntensity;
                half4 _HighlightColor;
                half4 _HighlightInteriorColor;
                half _HighlightIntensity;
                half _HoverIntensity;
                float _GroutWidth;
                half _HeightDarkness;
            CBUFFER_END

            void MushroomVoronoi(float2 p, out float f1, out float2 seed, out float2 toCenter)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f1 = 8.0;
                seed = float2(0, 0);
                toCenter = float2(0, 0);
                for (int y = -1; y <= 1; y++)
                {
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 nb = float2(x, y);
                        float2 h = TerrainHash2D(i + nb);
                        float2 cellPt = nb + h * 0.85;
                        float dist = length(f - cellPt);
                        if (dist < f1)
                        {
                            f1 = dist;
                            seed = h;
                            toCenter = cellPt - f;
                        }
                    }
                }
            }

            half4 frag(Varyings IN) : SV_Target
            {
                Light mainLight = TerrainGetMainLight(IN);
                float3 normalWS = normalize(IN.normalWS);
                float topFace = TerrainTopFace(IN);
                float edgeDist = TerrainEdgeDist(IN);

                //face UVs
                float3 absN = abs(normalize(IN.normalOS));
                float2 sideUV = absN.x > absN.z ? IN.positionWS.zy : IN.positionWS.xy;
                float2 baseUV = topFace > 0.5 ? IN.positionWS.xz : sideUV;

                //diffuse
                float NdotL = saturate(dot(normalWS, mainLight.direction));
                float diffuse = NdotL * mainLight.shadowAttenuation * 0.8 + 0.2;
                half3 baseColor = _SoilColor.rgb * diffuse;
                baseColor *= lerp(1.0 - _HeightDarkness, 1.0, TerrainNormalizedHeight(IN.positionWS.y));

                //voronoi mushroom placement
                float f1;
                float2 capSeed, toCenter;
                MushroomVoronoi(baseUV * _CapScale, f1, capSeed, toCenter);

                float insideCap = step(f1, _CapRadius) * topFace;

                //gill radial pattern
                float angle = atan2(toCenter.y, toCenter.x);
                float gillMask = abs(sin(angle * _GillCount));
                half3 capCol = lerp(_GillColor.rgb, _CapColor.rgb, gillMask);

                //rim brightening
                float rimT = smoothstep(_CapRadius * 0.65, _CapRadius, f1);
                capCol = lerp(capCol, _CapColor.rgb * 1.4, rimT * insideCap);

                capCol *= diffuse;
                baseColor = lerp(baseColor, capCol, insideCap);

                //mycelium threads
                float fbm = TerrainFbmNoise(baseUV * _MyceliumScale + float2(3.7, 11.3));
                float mycelium = 1.0 - smoothstep(0.0, _MyceliumThreshold, abs(fbm - 0.5));
                mycelium *= topFace * (1.0 - insideCap);
                baseColor = lerp(baseColor, _MyceliumColor.rgb * diffuse, mycelium * _MyceliumIntensity);

                baseColor = ApplyGrout(baseColor, topFace, edgeDist, _GroutWidth);

                //per-cap emission pulse
                float pulse = sin(_Time.y * _PulseFreq + capSeed.x * 6.28318) * 0.5 + 0.5;
                half3 emission = _EmissionColor.rgb * pulse * _EmissionIntensity * insideCap;

                half3 finalColor = ApplySelectionHighlight(baseColor, topFace, edgeDist, 0.1, 0.1, _HighlightColor.rgb, _HighlightInteriorColor.rgb, _HighlightIntensity, 0.75);
                finalColor = ApplyHoverHighlight(finalColor, topFace, edgeDist, _HoverIntensity);
                return half4(finalColor + emission, 1.0);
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
