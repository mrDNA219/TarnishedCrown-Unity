Shader "Tactics/Base/CursedLit"
{
    Properties
    {
        _VoidBaseColor("Void Base Color", Color) = (0.03, 0.01, 0.05, 1.0)
        _VoidDeepColor("Void Deep Color", Color) = (0.08, 0.02, 0.1, 1.0)
        _AmbientFloor("Ambient Floor", Range(0.0, 1.0)) = 0.15
        _RoughScale("Rough Surface Scale", Range(5.0, 100.0)) = 15.0
        _RoughStrength("Rough Surface Strength", Range(0.0, 1.0)) = 0.35
        _PatchScale("Void Patch Scale", Range(1.0, 20.0)) = 3.0
        _VeinColor("Vein Color", Color) = (0.85, 0.15, 1.0, 1.0)
        _VeinScale("Vein Scale", Range(1.0, 20.0)) = 5.0
        _VeinWarpStrength("Swirl Warp Strength", Range(0.0, 3.0)) = 1.2
        _VeinThreshold("Swirl Threshold", Range(0.0, 1.0)) = 0.45
        _VeinContrast("Swirl Contrast", Range(1.0, 10.0)) = 4.0
        _VeinCrawlSpeed("Vein Crawl Speed", Range(0.0, 0.5)) = 0.06
        _VeinPulseSpeed("Vein Pulse Speed", Range(0.0, 5.0)) = 1.0
        _VeinIntensity("Vein Intensity", Range(0.0, 10.0)) = 3.0
        _HeightDarkness("Height Darkness", Range(0.0, 1.0)) = 0.2
        _GroutWidth("Grout Width", Range(0.0, 0.1)) = 0.04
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
                half4 _VoidBaseColor;
                half4 _VoidDeepColor;
                half  _AmbientFloor;
                float _RoughScale;
                half  _RoughStrength;
                float _PatchScale;
                half4 _VeinColor;
                float _VeinScale;
                half  _VeinWarpStrength;
                half  _VeinThreshold;
                half  _VeinContrast;
                half  _VeinCrawlSpeed;
                half  _VeinPulseSpeed;
                half  _VeinIntensity;
                half  _HeightDarkness;
                float _GroutWidth;
                half4 _HighlightColor;
                half4 _HighlightInteriorColor;
                half  _HighlightIntensity;
                half  _HoverIntensity;
            CBUFFER_END

            half4 frag(Varyings IN) : SV_Target
            {
                Light mainLight = TerrainGetMainLight(IN);
                float3 normalWS = normalize(IN.normalWS);
                float topFace = TerrainTopFace(IN);
                float edgeDist = TerrainEdgeDist(IN);

                float3 absN = abs(normalize(IN.normalOS));
                float2 sideUV = absN.x > absN.z ? IN.positionWS.zy : IN.positionWS.xy;
                float2 baseUV = topFace > 0.5 ? IN.positionWS.xz : sideUV;

                float3 perturbedN = TerrainPerturbNormalFbm(normalWS, baseUV * _RoughScale, _RoughStrength, 0.4);
                float NdotL = saturate(dot(perturbedN, mainLight.direction));
                float diffuse = NdotL * mainLight.shadowAttenuation;
                float brightness = lerp(_AmbientFloor, 1.0, diffuse);

                float patch = TerrainFbmNoise(baseUV * _PatchScale);
                half3 voidTone = lerp(_VoidBaseColor.rgb, _VoidDeepColor.rgb, patch);
                half3 color = voidTone * brightness;

                color *= lerp(1.0 - _HeightDarkness, 1.0, TerrainNormalizedHeight(IN.positionWS.y));

                float2 veinUV = baseUV * _VeinScale + _Time.y * _VeinCrawlSpeed * float2(0.6, 0.4);
                float2 q = float2(TerrainFbmNoise(veinUV), TerrainFbmNoise(veinUV + float2(5.2, 1.3)));
                float2 r = float2(
                    TerrainFbmNoise(veinUV + q * _VeinWarpStrength + float2(1.7, 9.2)),
                    TerrainFbmNoise(veinUV + q * _VeinWarpStrength + float2(8.3, 2.8))
                );
                float swirlRaw = TerrainFbmNoise(veinUV + r * _VeinWarpStrength);

                float veins = saturate((swirlRaw - _VeinThreshold) * _VeinContrast);
                float pulse = sin(_Time.y * _VeinPulseSpeed + patch * 6.28318) * 0.5 + 0.5;
                color += _VeinColor.rgb * veins * (0.6 + 0.4 * pulse) * _VeinIntensity;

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
