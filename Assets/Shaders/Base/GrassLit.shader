Shader "Tactics/Base/GrassLit"
{
    Properties
    {
        _BaseColor("Base Color", Color) = (0.32, 0.55, 0.20, 1.0)
        _GrassDark("Grass Dark Color", Color) = (0.18, 0.38, 0.12, 1.0)
        _SoilColor("Soil Color (Sides)", Color) = (0.28, 0.18, 0.10, 1.0)
        _AmbientFloor("Shadow Ambient Floor", Range(0.0, 1.0)) = 0.22
        _WrapDiffuse("Soft Diffuse Wrap", Range(0.0, 1.0)) = 0.25
        _ColorNoiseScale("Color Variation Scale", Range(1.0, 15.0)) = 5.0
        _ColorNoiseStrength("Color Variation Strength", Range(0.0, 1.0)) = 0.55
        _OverhangWidth("Grass Overhang Width", Range(0.0, 2.0)) = 0.15
        _GrainScale("Micro Grain Scale", Range(10.0, 100.0)) = 40.0
        _GrainStrength("Micro Grain Strength", Range(0.0, 1.0)) = 0.12
        [HideInInspector] _HighlightColor("Highlight Color", Color) = (0.2, 0.5, 1.0, 1.0)
        [HideInInspector] _HighlightInteriorColor("Highlight Interior", Color) = (0.2, 0.5, 1.0, 1.0)
        [HideInInspector] _HighlightIntensity("Highlight Intensity", Range(0,1)) = 0
        _HoverIntensity("Hover Intensity", Range(0,1)) = 0
        _GroutWidth("Grout Width", Range(0.0, 0.1)) = 0.04
        _HeightDarkness("Height Darkness", Range(0.0, 1.0)) = 0.35
        _WindSpeed("Wind Speed", Range(0.0, 3.0)) = 0.8
        _WindFrequency("Wind Frequency", Range(1.0, 20.0)) = 6.0
        _WindSway("Sway Amount", Range(0.0, 1.0)) = 0.3
        _WindStrength("Wind Strength", Range(0.0, 1.0)) = 0.25
        _WindColor("Wind Light Color", Color) = (1.0, 1.0, 0.85, 1.0)
        _SparkleDensity("Sparkle Density", Range(10.0, 100.0)) = 30.0
        _SparkleRadius("Sparkle Radius", Range(0.01, 0.3)) = 0.06
        _SparkleIntensity("Sparkle Intensity", Range(0.0, 3.0)) = 0.8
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
                half4 _GrassDark;
                half4 _SoilColor;
                half  _AmbientFloor;
                half  _WrapDiffuse;
                float _ColorNoiseScale;
                half  _ColorNoiseStrength;
                float _OverhangWidth;
                float _GrainScale;
                half  _GrainStrength;
                half4 _HighlightColor;
                half4 _HighlightInteriorColor;
                half  _HighlightIntensity;
                half  _HoverIntensity;
                float _GroutWidth;
                half  _HeightDarkness;
                half  _WindSpeed;
                half  _WindFrequency;
                half  _WindSway;
                half  _WindStrength;
                half4 _WindColor;
                float _SparkleDensity;
                half  _SparkleRadius;
                half  _SparkleIntensity;
            CBUFFER_END

            half4 frag(Varyings IN) : SV_Target
            {
                Light mainLight = TerrainGetMainLight(IN);
                float3 normalWS = normalize(IN.normalWS);
                float topFace = TerrainTopFace(IN);
                float edgeDist = TerrainEdgeDist(IN);

                //Planar UVs
                float3 absN = abs(normalize(IN.normalOS));
                float2 sideUV = absN.x > absN.z ? IN.positionWS.zy : IN.positionWS.xy;
                float2 topUV = IN.positionWS.xz;
                float2 baseUV = topFace > 0.5 ? topUV : sideUV;

                //Normal perturb
                float3 grainNormal = TerrainPerturbNormal(normalWS, baseUV * _GrainScale, _GrainStrength * lerp(0.5, 1.0, topFace), 0.3);

                //Top face blend
                float colorNoise = TerrainValueNoise(topUV * _ColorNoiseScale);
                half3 topAlbedo = lerp(_BaseColor.rgb, _GrassDark.rgb, smoothstep(0.0, 1.0, colorNoise * _ColorNoiseStrength));

                //Side face overhang
                float distFromTop = 0.5 - IN.positionOS.y;
                float overhangMask = smoothstep(_OverhangWidth, 0.0, distFromTop) * (1.0 - topFace);
                half3 sideAlbedo = lerp(_SoilColor.rgb, _BaseColor.rgb, overhangMask);

                half3 albedo = lerp(sideAlbedo, topAlbedo, topFace);

                //Wrapped diffuse
                float macroNdotL = dot(normalWS, mainLight.direction);
                float wrapGate = saturate(macroNdotL * 3.0 + 1.0);
                float wrapAmount = _WrapDiffuse * wrapGate;
                float NdotL = dot(grainNormal, mainLight.direction);
                float wrapNdotL = saturate((NdotL + wrapAmount) / (1.0 + wrapAmount));
                float litDiffuse = wrapNdotL * mainLight.shadowAttenuation * 0.8;
                float ambient = lerp(_AmbientFloor, _AmbientFloor + 0.1, wrapNdotL);
                half3 color = albedo * (litDiffuse + ambient);
                color *= lerp(1.0 - _HeightDarkness, 1.0, TerrainNormalizedHeight(IN.positionWS.y));

                //Wind effect (double sine wave!)
                float sway = sin(_Time.y * _WindSpeed) * _WindSway;
                float waveX = sin((topUV.x + sway) * _WindFrequency) * 0.5 + 0.5;
                float waveZ = sin((topUV.y + sway * 0.7) * _WindFrequency) * 0.5 + 0.5;
                color += waveX * waveZ * topFace * _WindColor.rgb * _WindStrength;

                //Grout
                color = ApplyGrout(color, topFace, edgeDist, _GroutWidth);

                half3 finalColor = ApplySelectionHighlight(color, topFace, edgeDist, 0.1, 0.1, _HighlightColor.rgb, _HighlightInteriorColor.rgb, _HighlightIntensity, 0.75);

                float2 sparkleUV = topUV * _SparkleDensity;
                float2 sparkleCell = floor(sparkleUV);
                float2 sparkleFrac = frac(sparkleUV);
                float2 sparkleH = TerrainHash2D(sparkleCell);
                float sparklePhase = sparkleH.x * 6.28318;
                float sparkleFreq = 0.5 + sparkleH.y * 1.5;
                float sparkleBlink = pow(saturate(sin(_Time.y * sparkleFreq + sparklePhase) * 0.5 + 0.5), 12.0);
                float sparkleDist = length(sparkleFrac - sparkleH);
                float sparkle = topFace * sparkleBlink * pow(saturate(1.0 - sparkleDist / _SparkleRadius), 4.0);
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
