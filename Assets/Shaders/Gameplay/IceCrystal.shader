Shader "Tactics/Gameplay/IceCrystal"
{
    Properties
    {
        [Header(Pixelation)]
        _PixelResolution("Pixel Resolution", Range(8, 64)) = 24

        [Header(Crystal Shape)]
        _CrystalColor("Crystal Color", Color) = (0.15, 0.35, 0.55, 1)
        _CrystalRadius("Crystal Radius", Range(0.15, 0.6)) = 0.42
        _HeightStretch("Height Stretch (pillar tallness)", Range(1, 3)) = 1.7
        [HDR] _RimColor("Rim Color", Color) = (0.6, 1.4, 1.8, 1)
        _RimWidth("Rim Width", Range(0.01, 0.3)) = 0.07

        [Header(Inner Glow)]
        [HDR] _InnerGlowColor("Inner Glow Color", Color) = (0.6, 1.2, 2.0, 1)
        _InnerGlowStrength("Inner Glow Strength", Range(0, 3)) = 1.0
        _TwinkleSpeed("Twinkle Speed", Range(0, 40)) = 10.0
        _TwinkleMin("Twinkle Min", Range(0, 1)) = 0.5

        [Header(Outer Glow)]
        [HDR] _OuterGlowColor("Outer Glow Color", Color) = (0.3, 0.7, 1.2, 1)
        _OuterGlowRadius("Outer Glow Radius", Range(0.01, 0.5)) = 0.15
        _OuterGlowStrength("Outer Glow Strength", Range(0, 3)) = 0.8

        [Header(Formation)]
        _FormEnd("Form End (progress)", Range(0.01, 0.9)) = 0.25

        [Header(Cracks)]
        [HDR] _CrackColor("Crack Color", Color) = (2.0, 3.0, 4.0, 1)
        _CrackWidth("Crack Width", Range(0.01, 0.3)) = 0.08

        [Header(Shatter)]
        _ShatterStart("Shatter Start (progress)", Range(0.1, 0.95)) = 0.55
        _ShatterResolution("Shatter Chunk Half-Extent", Range(3, 10)) = 6
        _ShatterPieceScale("Shatter Piece Scale", Range(0.3, 1)) = 0.8
        _ShatterScatter("Shatter Lateral Scatter", Range(0, 1)) = 0.3
        _ShatterGravity("Shatter Gravity", Range(0, 5)) = 1.6
        _ShatterSweepAmount("Shatter Top-to-Bottom Sweep", Range(0, 1)) = 0.75
        _ShatterBrightnessBoost("Shatter Fall Brightness Boost", Range(1, 5)) = 2.5

        [Header(Rendering)]
        _TintColor("Tint (per-cast override)", Color) = (1, 1, 1, 1)
        [HideInInspector] _Progress("Progress", Range(0, 1)) = 0
        [HideInInspector] _SeedOffset("Seed Offset", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "IceCrystal"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float _PixelResolution;
                half4 _CrystalColor;
                float _CrystalRadius;
                float _HeightStretch;
                half4 _RimColor;
                float _RimWidth;
                half4 _InnerGlowColor;
                float _InnerGlowStrength;
                float _TwinkleSpeed;
                float _TwinkleMin;
                half4 _OuterGlowColor;
                float _OuterGlowRadius;
                float _OuterGlowStrength;
                float _FormEnd;
                half4 _CrackColor;
                float _CrackWidth;
                float _ShatterStart;
                float _ShatterResolution;
                float _ShatterPieceScale;
                float _ShatterScatter;
                float _ShatterGravity;
                float _ShatterSweepAmount;
                float _ShatterBrightnessBoost;
                half4 _TintColor;
                float _Progress;
                float _SeedOffset;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            float ChunkHash(float2 chunkCoord, float seed)
            {
                return frac(sin(dot(chunkCoord, float2(127.1, 311.7)) + seed * 12.9898) * 43758.5453);
            }

            float ChunkShatterTime(float2 chunkCoord, float invShatterRes)
            {
                float2 center = (chunkCoord + 0.5) * invShatterRes;
                float shapeY = center.y / _HeightStretch;
                float topToBottom = 1.0 - saturate((shapeY + _CrystalRadius) / (2.0 * _CrystalRadius));
                float hash = ChunkHash(chunkCoord, _SeedOffset);
                float sweep = lerp(hash, topToBottom, _ShatterSweepAmount);
                return lerp(_ShatterStart, 1.0, sweep);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float invRes = 1.0 / _PixelResolution;
                float2 uv = IN.uv * 2.0 - 1.0;
                float2 puv = (floor(uv * _PixelResolution) + 0.5) * invRes;

                float t = saturate(_Progress);
                float formEase = smoothstep(0.0, _FormEnd, t);
                float animRadius = _CrystalRadius * formEase;

                float invShatterRes = 1.0 / _ShatterResolution;
                float2 chunkCoord = floor(uv * _ShatterResolution);
                float chunkShatterT = ChunkShatterTime(chunkCoord, invShatterRes);

                float2 shapeP = float2(puv.x, puv.y / _HeightStretch);
                float diamondD = abs(shapeP.x) + abs(shapeP.y) - animRadius;
                float solidMaskBase = step(diamondD, 0.0);
                float solidMask = solidMaskBase * step(t, chunkShatterT);

                float rim = smoothstep(-_RimWidth, 0.0, diamondD) * solidMask;

                float twinklePhase = sin(_Time.y * _TwinkleSpeed + _SeedOffset * 6.283) * 0.5 + 0.5;
                float twinkle = lerp(_TwinkleMin, 1.0, twinklePhase);
                float centerFalloff = saturate(1.0 - (abs(shapeP.x) + abs(shapeP.y)) / max(animRadius, 0.001));
                float innerGlow = pow(centerFalloff, 2.0) * _InnerGlowStrength * twinkle * solidMask;

                float crackPhase = smoothstep(_FormEnd, _ShatterStart, t);
                float2 chunkFrac = frac(uv * _ShatterResolution);
                float edgeDist = min(min(chunkFrac.x, 1.0 - chunkFrac.x), min(chunkFrac.y, 1.0 - chunkFrac.y));
                float crackLine = (1.0 - smoothstep(0.0, _CrackWidth, edgeDist)) * crackPhase * solidMask;

                half3 col = _CrystalColor.rgb * solidMask;
                col += _RimColor.rgb * rim;
                col += _InnerGlowColor.rgb * innerGlow;
                col += _CrackColor.rgb * crackLine;

                float outerDist = max(0.0, diamondD);
                float outerGlow = exp(-outerDist / max(_OuterGlowRadius, 0.001)) * (1.0 - solidMaskBase) * _OuterGlowStrength * formEase * step(t, chunkShatterT);
                col += _OuterGlowColor.rgb * outerGlow;

                float shatterAccum = 0.0;
                float shatterBrightAccum = 0.0;
                int halfN = (int)_ShatterResolution;
                int gridSpan = halfN * 2;
                int totalChunks = gridSpan * gridSpan;
                [loop]
                for (int i = 0; i < totalChunks; i++)
                {
                    int ix = i % gridSpan;
                    int iy = i / gridSpan;
                    float2 chunkCoordI = float2(ix - halfN, iy - halfN);
                    float2 chunkCenterI = (chunkCoordI + 0.5) * invShatterRes;

                    float2 shapeChunkI = float2(chunkCenterI.x, chunkCenterI.y / _HeightStretch);
                    float insideI = step(abs(shapeChunkI.x) + abs(shapeChunkI.y), _CrystalRadius);

                    float shatterTI = ChunkShatterTime(chunkCoordI, invShatterRes);
                    float activeI = step(shatterTI, t) * insideI;

                    float fallT = saturate((t - shatterTI) / max(1.0 - shatterTI, 0.001));

                    float velX = frac(sin(dot(chunkCoordI, float2(269.5, 183.3)) + _SeedOffset * 7.0) * 24634.6);
                    float velY = frac(sin(dot(chunkCoordI, float2(113.5, 271.9)) + _SeedOffset * 3.0) * 15731.7);
                    float2 lateral = (float2(velX, velY) - 0.5) * _ShatterScatter;

                    float2 fallPos = chunkCenterI + lateral * fallT;
                    fallPos.y -= _ShatterGravity * fallT * fallT;

                    float pieceHalf = invShatterRes * 0.5 * _ShatterPieceScale;
                    float2 localOff = uv - fallPos;
                    float insideBox = step(abs(localOff.x), pieceHalf) * step(abs(localOff.y), pieceHalf);

                    float fadeOut = 1.0 - saturate(fallT * 1.15);
                    float contribution = insideBox * activeI * fadeOut;
                    shatterAccum += contribution;

                    float brightness = lerp(1.0, _ShatterBrightnessBoost, fallT);
                    shatterBrightAccum += contribution * brightness;
                }

                col += _CrystalColor.rgb * shatterBrightAccum;
                col += _RimColor.rgb * shatterBrightAccum * 0.4;
                col *= _TintColor.rgb;

                float alpha = saturate(solidMask + outerGlow + crackLine + shatterAccum);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
