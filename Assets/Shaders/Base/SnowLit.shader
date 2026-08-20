Shader "Tactics/Base/SnowLit"
{
    Properties
    {
        _BaseColor("Base Color", Color) = (0.95, 0.96, 0.98, 1.0)
        _AmbientFloor("Shadow Ambient Floor", Range(0.0, 1.0)) = 0.2
        _WrapDiffuse("Soft Diffuse Wrap", Range(0.0, 2.0)) = 0.4
        _GrainScale("Micro Grain Scale", Range(10.0, 150.0)) = 60.0
        _GrainStrength("Micro Grain Strength", Range(0.0, 1.0)) = 0.12
        _ClumpScale("Clump Scale", Range(1.0, 15.0)) = 5.0
        _ClumpStrength("Clump Strength", Range(0.0, 1.0)) = 0.35
        _ClumpVariation("Clump Variation (per-tile)", Range(0.0, 1.0)) = 1.0
        [HideInInspector] _HighlightColor("Highlight Color", Color) = (0.2, 0.5, 1.0, 1.0)
        [HideInInspector] _HighlightInteriorColor("Highlight Interior", Color) = (0.2, 0.5, 1.0, 1.0)
        [HideInInspector] _HighlightIntensity("Highlight Intensity", Range(0,1)) = 0
        _HoverIntensity("Hover Intensity", Range(0,1)) = 0
        _GroutWidth("Grout Width", Range(0.0, 0.1)) = 0.04
        _HeightDarkness("Height Darkness", Range(0.0, 1.0)) = 0.35
        _SparkleScale("Sparkle Scale", Range(10.0, 100.0)) = 40.0
        _SparkleSize("Sparkle Size", Range(0.01, 0.3)) = 0.08
        _SparkleIntensity("Sparkle Intensity", Range(0.0, 5.0)) = 2.0
        _DomeStrength("Dome Strength", Range(0.0, 1.0)) = 0.3
        _DomeFalloff("Dome Falloff", Range(0.5, 4.0)) = 2.0
        _DepthColor("Depth Color", Color) = (0.7, 0.82, 0.95, 1.0)
        _DepthAbsorptionStrength("Depth Absorption Strength", Range(0.0, 1.0)) = 0.3
        _DepthRange("Tile Height (Object Space)", Range(0.1, 2.0)) = 1.0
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
                half  _WrapDiffuse;
                float _GrainScale;
                half  _GrainStrength;
                float _ClumpScale;
                half  _ClumpStrength;
                half  _ClumpVariation;
                half4 _HighlightColor;
                half4 _HighlightInteriorColor;
                half  _HighlightIntensity;
                half  _HoverIntensity;
                float _SparkleScale;
                half  _SparkleSize;
                half  _SparkleIntensity;
                float _GroutWidth;
                half  _HeightDarkness;
                half  _DomeStrength;
                half  _DomeFalloff;
                half4 _DepthColor;
                half  _DepthAbsorptionStrength;
                half  _DepthRange;
            CBUFFER_END

            half4 frag(Varyings IN) : SV_Target
            {
                Light mainLight = TerrainGetMainLight(IN);
                float3 normalWS = normalize(IN.normalWS);
                float topFace = TerrainTopFace(IN);
                float edgeDist = TerrainEdgeDist(IN);

                //Planar UV per face
                float3 absN = abs(normalize(IN.normalOS));
                float2 sideUV = absN.x > absN.z ? IN.positionWS.zy : IN.positionWS.xy;
                float2 baseUV = topFace > 0.5 ? IN.positionWS.xz : sideUV;

                //Two stacked normal perturbs
                float3 grainNormal = TerrainPerturbNormal(normalWS, baseUV * _GrainScale, _GrainStrength, 0.3);
                float3 snowNormal  = TerrainPerturbNormalFbm(grainNormal, baseUV * _ClumpScale, _ClumpStrength * _ClumpVariation, 0.5);

                //Soft wrapped diffuse
                float macroNdotL = dot(normalWS, mainLight.direction);
                float wrapGate = saturate(macroNdotL * 3.0 + 1.0);
                float wrapAmount = _WrapDiffuse * wrapGate;
                float NdotL = dot(snowNormal, mainLight.direction);
                float wrapNdotL = saturate((NdotL + wrapAmount) / (1.0 + wrapAmount));
                float litDiffuse = wrapNdotL * mainLight.shadowAttenuation * 0.8;
                float ambient = lerp(_AmbientFloor, _AmbientFloor + 0.1, wrapNdotL);
                float diffuse = litDiffuse + ambient;
                half3 baseColor = _BaseColor.rgb * diffuse;
                baseColor *= lerp(1.0 - _HeightDarkness, 1.0, TerrainNormalizedHeight(IN.positionWS.y));

                float2 sparkleUV = baseUV * _SparkleScale;
                float2 sparkleCell = floor(sparkleUV);
                float2 sparkleFrac = frac(sparkleUV);
                float2 sparkleH = TerrainHash2D(sparkleCell);
                float sparklePhase = sparkleH.x * 6.28318;
                float sparkleFreq = 1.0 + sparkleH.y * 3.0;
                float sparkleBlink = pow(saturate(sin(_Time.y * sparkleFreq + sparklePhase) * 0.5 + 0.5), 8.0);
                float sparkleDist = length(sparkleFrac - sparkleH);
                float sparkle = topFace * sparkleBlink * pow(saturate(1.0 - sparkleDist / _SparkleSize), 4.0);
                float dome = topFace * pow(saturate(edgeDist * 2.0), _DomeFalloff);
                baseColor += dome * _DomeStrength;

                float tileDepthT = saturate((0.5 - IN.positionOS.y) / _DepthRange);
                baseColor *= lerp(half3(1.0, 1.0, 1.0), _DepthColor.rgb, tileDepthT * _DepthAbsorptionStrength);

                baseColor = ApplyGrout(baseColor, topFace, edgeDist, _GroutWidth);

                half3 finalColor = ApplySelectionHighlight(baseColor, topFace, edgeDist, 0.1, 0.1, _HighlightColor.rgb, _HighlightInteriorColor.rgb, _HighlightIntensity, 0.75);
                finalColor += sparkle * _SparkleIntensity;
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
