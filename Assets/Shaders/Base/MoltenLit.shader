Shader "Tactics/Base/MoltenLit"
{
    Properties
    {
        _LavaCrustColor("Lava Crust Color", Color) = (0.08, 0.02, 0.01, 1.0)
        _LavaHotColor("Lava Hot Color", Color) = (1.0, 0.35, 0.02, 1.0)
        _LavaGlowColor("Lava Glow Color", Color) = (1.0, 0.85, 0.15, 1.0)
        _LavaScale("Lava Scale", Range(1.0, 10.0)) = 3.0
        _LavaSpeed("Lava Flow Speed", Range(0.0, 2.0)) = 0.25
        _LavaWarpStrength("Lava Warp Strength", Range(0.0, 2.0)) = 0.8
        _LavaThreshold("Lava Threshold", Range(0.0, 1.0)) = 0.45
        _LavaContrast("Lava Contrast", Range(1.0, 10.0)) = 5.0
        _SideGlowSpeed("Side Glow Speed", Range(0.0, 4.0)) = 1.5
        _SideGlowIntensity("Side Glow Intensity", Range(0.5, 4.0)) = 2.0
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
                half4 _LavaCrustColor;
                half4 _LavaHotColor;
                half4 _LavaGlowColor;
                float _LavaScale;
                float _LavaSpeed;
                float _LavaWarpStrength;
                half  _LavaThreshold;
                half  _LavaContrast;
                float _SideGlowSpeed;
                half  _SideGlowIntensity;
                half4 _HighlightColor;
                half4 _HighlightInteriorColor;
                half  _HighlightIntensity;
                half  _HoverIntensity;
                float _GroutWidth;
            CBUFFER_END

            half4 frag(Varyings IN) : SV_Target
            {
                Light mainLight = TerrainGetMainLight(IN);
                float topFace = TerrainTopFace(IN);
                float edgeDist = TerrainEdgeDist(IN);

                //Planar UVs
                float3 absN = abs(normalize(IN.normalOS));
                float2 sideUV = absN.x > absN.z ? IN.positionWS.zy : IN.positionWS.xy;
                float2 baseUV = topFace > 0.5 ? IN.positionWS.xz : sideUV;

                //Direction flow
                float2 flowUV = baseUV + _Time.y * _LavaSpeed * float2(0.04, 0.025);
                float2 p = flowUV * _LavaScale;

                //Domain warp
                float2 q = float2(TerrainFbmNoise(p + _Time.y * _LavaSpeed * 0.03), TerrainFbmNoise(p + float2(5.2, 1.3)));
                float2 r = float2(TerrainFbmNoise(p + q * _LavaWarpStrength + float2(1.7, 9.2)), TerrainFbmNoise(p + q * _LavaWarpStrength + float2(8.3, 2.8) - _Time.y * _LavaSpeed * 0.02));
                float lavaRaw = TerrainFbmNoise(p + r * _LavaWarpStrength);

                //Hot/Cool zones
                float hotness = saturate((lavaRaw - (1.0 - _LavaThreshold)) * _LavaContrast);

                //Three-way blend
                half3 lavaColor = lerp(_LavaCrustColor.rgb, _LavaHotColor.rgb, hotness);
                lavaColor = lerp(lavaColor, _LavaGlowColor.rgb, pow(hotness, 3.0));

                //Side-face pulse
                float sidePhase = _Time.y * _SideGlowSpeed + IN.positionWS.x * 0.5 + IN.positionWS.z * 0.3;
                float sideBoost = lerp(0.6, _SideGlowIntensity, sin(sidePhase) * 0.5 + 0.5);

                half3 color = lavaColor * lerp(sideBoost, 1.0, topFace);
                color *= lerp(0.85, 1.0, mainLight.shadowAttenuation);

                //Grout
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
