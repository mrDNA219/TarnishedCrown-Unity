Shader "Tactics/Base/VolcanicLit"
{
    Properties
    {
        _RockColor("Rock Color", Color) = (0.04, 0.07, 0.09, 1.0)
        _SpecColor("Specular Color", Color) = (0.85, 0.90, 0.95, 1.0)
        _Shininess("Shininess", Range(32.0, 512.0)) = 220.0
        _SpecStrength("Specular Strength", Range(0.0, 1.0)) = 0.85
        _ReflectStrength("Reflection Strength", Range(0.0, 1.0)) = 0.3
        _ReflectRoughness("Reflection Roughness", Range(0.0, 1.0)) = 0.05
        _CrackScale("Crack Scale", Range(2.0, 20.0)) = 6.0
        _CrackWidth("Crack Width", Range(0.01, 0.3)) = 0.12
        _CrackWarp("Crack Warp", Range(0.0, 0.3)) = 0.08
        _LavaGlowColorA("Lava Glow Color A (Red)", Color) = (0.9, 0.08, 0.0, 1.0)
        _LavaGlowColorB("Lava Glow Color B (Orange)", Color) = (1.0, 0.45, 0.0, 1.0)
        _LavaGlowSpeed("Lava Glow Speed", Range(0.0, 5.0)) = 1.2
        _LavaGlowIntensity("Lava Glow Intensity", Range(0.5, 100.0)) = 2.5
        _HeightDarkness("Height Darkness", Range(0.0, 1.0)) = 0.4
        [HideInInspector] _HighlightColor("Highlight Color", Color) = (1.0, 0.5, 0.0, 1.0)
        [HideInInspector] _HighlightInteriorColor("Highlight Interior", Color) = (1.0, 0.5, 0.0, 1.0)
        [HideInInspector] _HighlightIntensity("Highlight Intensity", Range(0,1)) = 0
        _HoverIntensity("Hover Intensity", Range(0,1)) = 0
        _GroutWidth("Grout Width", Range(0.0, 0.1)) = 0.04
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
                half4 _RockColor;
                half4 _SpecColor;
                half  _Shininess;
                half  _SpecStrength;
                half  _ReflectStrength;
                half  _ReflectRoughness;
                float _CrackScale;
                float _CrackWidth;
                float _CrackWarp;
                half4 _LavaGlowColorA;
                half4 _LavaGlowColorB;
                float _LavaGlowSpeed;
                half  _LavaGlowIntensity;
                half  _HeightDarkness;
                half4 _HighlightColor;
                half4 _HighlightInteriorColor;
                half  _HighlightIntensity;
                half  _HoverIntensity;
                float _GroutWidth;
            CBUFFER_END

            void VoronoiCracks(float2 p, float jitter, out float f1, out float f2, out float2 cellSeed)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f1 = 8.0; f2 = 8.0;
                cellSeed = float2(0, 0);
                for (int y = -1; y <= 1; y++)
                {
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 neighbor = float2(x, y);
                        float2 h = TerrainHash2D(i + neighbor);
                        float2 cellPt = neighbor + h * jitter;
                        float dist = length(f - cellPt);
                        if (dist < f1) { f2 = f1; f1 = dist; cellSeed = h; }
                        else if (dist < f2) { f2 = dist; }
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

                float NdotL = saturate(dot(normalWS, mainLight.direction));
                float diffuse = NdotL * mainLight.shadowAttenuation * 0.7 + 0.3;
                half3 color = _RockColor.rgb * diffuse;
                color *= lerp(1.0 - _HeightDarkness, 1.0, TerrainNormalizedHeight(IN.positionWS.y));

                float3 halfVec = normalize(viewDir + mainLight.direction);
                float NdotH = saturate(dot(normalWS, halfVec));
                float spec = pow(NdotH, _Shininess) * mainLight.shadowAttenuation;
                color += _SpecColor.rgb * spec * _SpecStrength;

                //Glassy environment reflection
                float3 reflectDir = reflect(-viewDir, normalWS);
                half3 envReflect = GlossyEnvironmentReflection(reflectDir, IN.positionOS, _ReflectRoughness, 1.0).rgb;
                color += envReflect * _ReflectStrength * topFace * _SpecColor;

                //Voronoi lava cracks
                float2 topUV = IN.positionWS.xz;
                float2 warp = float2(TerrainFbmNoise(topUV * _CrackScale * 0.5), TerrainFbmNoise(topUV * _CrackScale * 0.5 + float2(3.7, 1.9))) * 2.0 - 1.0;
                float2 crackUV = topUV + warp * _CrackWarp;

                float f1, f2;
                float2 cellSeed;
                VoronoiCracks(crackUV * _CrackScale, 0.85, f1, f2, cellSeed);
                float crack = saturate(1.0 - (f2 - f1) / _CrackWidth);

                //Per-crack phase 
                float glowPhase = _Time.y * _LavaGlowSpeed + cellSeed.x * 6.28318;
                float glowT = sin(glowPhase) * 0.5 + 0.5;
                half3 crackColor = lerp(_LavaGlowColorA.rgb, _LavaGlowColorB.rgb, glowT) * _LavaGlowIntensity;

                //Crack glow on topface
                color += crackColor * crack * topFace;

                color = ApplyGrout(color, topFace, edgeDist, _GroutWidth);

                half3 finalColor = ApplySelectionHighlight(color, topFace, edgeDist, 0.1, 0.1, _HighlightColor.rgb, _HighlightInteriorColor.rgb, _HighlightIntensity, 0.75);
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
