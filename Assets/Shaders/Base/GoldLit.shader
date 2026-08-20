Shader "Tactics/Base/GoldLit"
{
    Properties
    {
        _GoldBaseColor("Gold Base Color", Color) = (0.35, 0.22, 0.05, 1.0)
        _GoldHighColor("Gold High Color", Color) = (1.0, 0.78, 0.25, 1.0)
        _AmbientFloor("Ambient Floor", Range(0.0, 1.0)) = 0.25
        _RoughScale("Rough Surface Scale", Range(5.0, 100.0)) = 20.0
        _RoughStrength("Rough Surface Strength", Range(0.0, 1.0)) = 0.5
        _ColorPatchScale("Color Patch Scale", Range(1.0, 20.0)) = 4.0
        _ColorPatchStrength("Color Patch Strength", Range(0.0, 1.0)) = 0.3
        _SparkleColor("Sparkle Color", Color) = (1.0, 0.95, 0.8, 1.0)
        _SparkleScale("Sparkle Scale", Range(5.0, 100.0)) = 40.0
        _SparkleThreshold("Sparkle Threshold", Range(0.0, 1.0)) = 0.88
        _SparkleSpeed("Sparkle Speed", Range(0.0, 5.0)) = 1.5
        _SparkleIntensity("Sparkle Intensity", Range(0.0, 10.0)) = 3.0
        _HeightDarkness("Height Darkness", Range(0.0, 1.0)) = 0.25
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
                half4 _GoldBaseColor;
                half4 _GoldHighColor;
                half  _AmbientFloor;
                float _RoughScale;
                half  _RoughStrength;
                float _ColorPatchScale;
                half  _ColorPatchStrength;
                half4 _SparkleColor;
                float _SparkleScale;
                half  _SparkleThreshold;
                half  _SparkleSpeed;
                half  _SparkleIntensity;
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

                //Planar UVs
                float3 absN = abs(normalize(IN.normalOS));
                float2 sideUV = absN.x > absN.z ? IN.positionWS.zy : IN.positionWS.xy;
                float2 baseUV = topFace > 0.5 ? IN.positionWS.xz : sideUV;

                //Rough, craggy surface via perturbed fake-normal — no normal maps, procedural only
                float3 perturbedN = TerrainPerturbNormalFbm(normalWS, baseUV * _RoughScale, _RoughStrength, 0.4);
                float NdotL = saturate(dot(perturbedN, mainLight.direction));
                float diffuse = NdotL * mainLight.shadowAttenuation;
                float brightness = lerp(_AmbientFloor, 1.0, diffuse);

                //Low-frequency patchiness so it doesn't read as one flat gold tone
                float patch = TerrainFbmNoise(baseUV * _ColorPatchScale);
                half3 goldTone = lerp(_GoldBaseColor.rgb, _GoldHighColor.rgb, saturate(patch + _ColorPatchStrength));
                half3 color = goldTone * brightness;

                color *= lerp(1.0 - _HeightDarkness, 1.0, TerrainNormalizedHeight(IN.positionWS.y));

                float2 cellUV = baseUV * _SparkleScale;
                float2 cellId = floor(cellUV);
                float2 cellFrac = frac(cellUV);

                float2 h = TerrainHash2D(cellId);
                float sparklePresent = step(_SparkleThreshold, h.x);
                float2 jitter = (TerrainHash2D(cellId + 17.0) - 0.5) * 0.7;
                float distToPoint = length(cellFrac - 0.5 - jitter);
                float pointMask = sparklePresent * (1.0 - smoothstep(0.0, 0.15, distToPoint));

                float phase = h.y * 62.831853;
                float freq = lerp(0.6, 1.8, h.x);
                float twinkle = pow(saturate(sin(_Time.y * _SparkleSpeed * freq + phase) * 0.5 + 0.5), 6.0);

                color += _SparkleColor.rgb * pointMask * twinkle * _SparkleIntensity;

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
