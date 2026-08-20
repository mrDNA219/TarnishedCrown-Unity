Shader "Tactics/Base/TallGrassLit"
{
    Properties
    {
        _BaseColor("Base Color", Color) = (0.26, 0.48, 0.18, 1.0)
        _SoilColor("Soil Color (Sides)", Color) = (0.28, 0.18, 0.10, 1.0)
        _AmbientFloor("Shadow Ambient Floor", Range(0.0, 1.0)) = 0.25
        _WrapDiffuse("Soft Diffuse Wrap", Range(0.0, 1.0)) = 0.35
        _TransmitColor("Transmission Color", Color) = (0.65, 0.85, 0.25, 1.0)
        _TransmitStrength("Transmission Strength", Range(0.0, 1.0)) = 0.3
        _TransmitPower("Transmission Power", Range(1.0, 12.0)) = 4.0
        _TransmitDistortion("Transmission Distortion", Range(0.0, 1.0)) = 0.15
        _TuftScale("Grass Tuft Scale", Range(2.0, 20.0)) = 7.0
        _TuftSharpness("Tuft Sharpness", Range(0.5, 5.0)) = 2.0
        _TuftBrightness("Tuft Brightness", Range(0.0, 1.0)) = 0.35
        _TuftColorVariation("Tuft Color Variation", Range(0.0, 1.0)) = 0.25
        _OverhangWidth("Grass Overhang Width", Range(0.0, 2.0)) = 0.15
        _BladeColorA("Blade Color A", Color) = (0.18, 0.40, 0.10, 1.0)
        _BladeColorB("Blade Color B", Color) = (0.42, 0.68, 0.18, 1.0)
        _BladeFrequency("Blade Frequency", Range(2.0, 30.0)) = 10.0
        _BladeThickness("Blade Thickness", Range(0.1, 2.0)) = 0.5
        _BladeStrength("Blade Strength", Range(0.0, 1.0)) = 0.85
        _WindSpeed("Wind Speed", Range(0.0, 3.0)) = 0.6
        _BladeWindSway("Blade Wind Sway", Range(0.0, 0.5)) = 0.08
        _DappleColor("Dapple Light Color", Color) = (0.85, 0.90, 0.55, 1.0)
        _DappleScale("Dapple Scale", Range(1.0, 10.0)) = 3.5
        _DappleDrift("Dapple Drift", Range(0.0, 1.0)) = 0.12
        _DappleIntensity("Dapple Intensity", Range(0.0, 1.0)) = 0.25
        _DappleWindSway("Dapple Wind Sway", Range(0.0, 0.5)) = 0.12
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
                half4 _BaseColor;
                half4 _SoilColor;
                half  _AmbientFloor;
                half  _WrapDiffuse;
                half4 _TransmitColor;
                half  _TransmitStrength;
                half  _TransmitPower;
                half  _TransmitDistortion;
                float _TuftScale;
                half  _TuftSharpness;
                half  _TuftBrightness;
                half  _TuftColorVariation;
                float _OverhangWidth;
                half4 _BladeColorA;
                half4 _BladeColorB;
                half  _BladeFrequency;
                half  _BladeThickness;
                half  _BladeStrength;
                half  _WindSpeed;
                half  _BladeWindSway;
                half4 _DappleColor;
                float _DappleScale;
                float _DappleDrift;
                half  _DappleIntensity;
                half  _DappleWindSway;
                half4 _HighlightColor;
                half4 _HighlightInteriorColor;
                half  _HighlightIntensity;
                half  _HoverIntensity;
                float _GroutWidth;
                half  _HeightDarkness;
            CBUFFER_END

            //Voronoi
            void VoronoiTufts(float2 p, out float f1, out float2 cellSeed)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f1 = 8.0;
                cellSeed = float2(0, 0);
                for (int y = -1; y <= 1; y++)
                {
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 neighbor = float2(x, y);
                        float2 h = TerrainHash2D(i + neighbor);
                        float2 cellPt = neighbor + h;   // jitter = 1 → fully random placement
                        float dist = length(f - cellPt);
                        if (dist < f1) { f1 = dist; cellSeed = h; }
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

                //World-space UVs
                float3 absN = abs(normalize(IN.normalOS));
                float2 sideUV = absN.x > absN.z ? IN.positionWS.zy : IN.positionWS.xy;
                float2 topUV = IN.positionWS.xz;
                float2 baseUV = topFace > 0.5 ? topUV : sideUV;

                //Voronoi tufts
                half3 topAlbedo = _BaseColor.rgb;
                float f1;
                float2 cellSeed;
                VoronoiTufts(topUV * _TuftScale, f1, cellSeed);
                float tufts = pow(saturate(1.0 - f1 / 0.4), _TuftSharpness);
                half3 tuftColor = lerp(_BaseColor.rgb, _BaseColor.rgb * half3(1.25, 1.1, 0.75), cellSeed.y * _TuftColorVariation);
                tuftColor *= (0.85 + cellSeed.x * 0.3);  
                topAlbedo = lerp(topAlbedo, tuftColor, tufts * _TuftBrightness);

                //Side-face albedo
                float distFromTop = 0.5 - IN.positionOS.y;
                float overhangMask = smoothstep(_OverhangWidth, 0.0, distFromTop) * (1.0 - topFace);
                half3 sideAlbedo = lerp(_SoilColor.rgb, _BaseColor.rgb, overhangMask);

                // Shared wind vector — two sines at different frequencies trace an elliptical path
                float2 windVec = float2(sin(_Time.y * _WindSpeed), sin(_Time.y * _WindSpeed * 1.3 + 1.1));

                // Vertical blade stripes on side faces
                float stripeCoord = (sideUV.x + windVec.x * _BladeWindSway) * _BladeFrequency;
                float2 bladeHash = TerrainHash2D(float2(floor(stripeCoord), 0.0));
                half3 bladeColor = lerp(_BladeColorA.rgb, _BladeColorB.rgb, bladeHash.x) * (0.8 + bladeHash.y * 0.4);
                float bladeMask = pow(saturate(1.0 - abs(frac(stripeCoord) - 0.5) * 2.0), 1.0 / max(0.01, _BladeThickness));
                float bladeGrad = saturate(IN.positionOS.y + 0.5);
                bladeColor *= lerp(0.2, 1.0, bladeGrad);
                sideAlbedo = lerp(sideAlbedo, bladeColor, bladeMask * _BladeStrength * (1.0 - topFace));

                half3 albedo = lerp(sideAlbedo, topAlbedo, topFace);

                //Wrapped 
                float macroNdotL = dot(normalWS, mainLight.direction);
                float wrapGate = saturate(macroNdotL * 3.0 + 1.0);
                float wrapAmount = _WrapDiffuse * wrapGate;
                float NdotL = dot(normalWS, mainLight.direction);
                float wrapNdotL = saturate((NdotL + wrapAmount) / (1.0 + wrapAmount));
                float litDiffuse = wrapNdotL * mainLight.shadowAttenuation * 0.8;
                float ambient = lerp(_AmbientFloor, _AmbientFloor + 0.1, wrapNdotL);
                half3 color = albedo * (litDiffuse + ambient);
                color *= lerp(1.0 - _HeightDarkness, 1.0, TerrainNormalizedHeight(IN.positionWS.y));

                //Backlit transmission 
                half3 transmit = TerrainTransmission(normalWS, viewDir, mainLight.direction, mainLight.color, _TransmitPower, _TransmitDistortion);
                color += transmit * _TransmitStrength * topFace * _TransmitColor.rgb * mainLight.shadowAttenuation;

                //Dappled light
                float2 dappleWind = windVec * _DappleWindSway;
                float2 drift1 = _Time.y * _DappleDrift * float2( 0.031,  0.019);
                float2 drift2 = _Time.y * _DappleDrift * float2(-0.023,  0.037);
                float2 dappleUV = topUV + dappleWind;
                float dapple = saturate(TerrainValueNoise(dappleUV * _DappleScale + drift1) * TerrainValueNoise(dappleUV * _DappleScale * 1.6 + drift2) * 3.5 - 0.2);
                color += _DappleColor.rgb * dapple * _DappleIntensity * topFace * mainLight.shadowAttenuation;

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
