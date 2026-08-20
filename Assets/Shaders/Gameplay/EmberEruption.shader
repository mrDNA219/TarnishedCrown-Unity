Shader "Tactics/Gameplay/EmberEruption"
{
    Properties
    {
        [Header(Pixelation)]
        _PixelResolution("Pixel Resolution", Range(8, 64)) = 32

        [Header(Impact Flash)]
        [HDR] _FlashColor("Flash Color", Color) = (6.0, 5.0, 4.0, 1)
        _FlashEnd("Flash End (progress)", Range(0.01, 0.3)) = 0.08
        _FlashRadius("Flash Radius", Range(0.05, 0.6)) = 0.3

        [Header(Crater Core)]
        [HDR] _CoreColor("Core Glow Color", Color) = (4.0, 1.5, 0.3, 1)
        _CoreRadius("Core Radius", Range(0.02, 0.3)) = 0.09
        _TwinkleSpeed("Twinkle Speed", Range(0, 40)) = 16.0
        _TwinkleMin("Twinkle Min", Range(0, 1)) = 0.45

        [Header(Molten Fissures)]
        [HDR] _FissureColor("Fissure Color", Color) = (4.5, 1.2, 0.1, 1)
        _FissureCount("Fissure Count", Range(4, 24)) = 10
        _FissureRadius("Fissure Radius", Range(0.2, 1.0)) = 0.55
        _FissureJitter("Fissure Jitter", Range(0, 1)) = 0.4
        _FissureWidth("Fissure Width", Range(0.005, 0.06)) = 0.018
        _FissureGrowEnd("Fissure Grow End (progress)", Range(0.05, 0.6)) = 0.25
        _FissureCoolStart("Fissure Cool Start (progress)", Range(0.2, 0.9)) = 0.6

        [Header(Eruption Particles)]
        [HDR] _FireColorA("Fire Color A", Color) = (4.0, 0.5, 0.1, 1)
        [HDR] _FireColorB("Fire Color B", Color) = (4.0, 2.2, 0.15, 1)
        [HDR] _FireColorC("Fire Color C", Color) = (3.2, 0.15, 0.05, 1)
        _ParticleCount("Particle Count", Range(4, 300)) = 60
        _Gravity("Gravity", Range(0, 3)) = 0.85
        _UpwardBiasChance("Upward Bias Chance", Range(0, 1)) = 0.65
        _MinSpeed("Min Launch Speed", Range(0, 2)) = 0.3
        _MaxSpeed("Max Launch Speed", Range(0, 2)) = 1.1
        _GlowThreshold("Glow Threshold", Range(50, 400)) = 200.0
        _GlowRadius("Glow Radius (hard cutoff)", Range(0.02, 0.5)) = 0.15
        _EruptionStart("Eruption Start (progress)", Range(0.05, 0.6)) = 0.15
        _EruptionWindow("Eruption Window", Range(0.05, 0.8)) = 0.5

        [Header(Ember Drift)]
        [HDR] _EmberColor("Drifting Ember Color", Color) = (3.0, 0.8, 0.2, 1)
        _EmberCount("Ember Count", Range(0, 150)) = 40
        _EmberRiseSpeed("Ember Rise Speed", Range(0, 2)) = 0.5
        _EmberDrift("Ember Lateral Drift", Range(0, 1)) = 0.3
        _EmberStart("Ember Start (progress)", Range(0.05, 0.8)) = 0.25
        _EmberWindow("Ember Active Window", Range(0.1, 1)) = 0.7
        _EmberFlicker("Ember Flicker Speed", Range(0, 40)) = 12.0

        [Header(Rendering)]
        _TintColor("Tint (per-cast override)", Color) = (1, 1, 1, 1)
        [HideInInspector] _Progress("Progress", Range(0, 1)) = 0
        [HideInInspector] _SeedOffset("Seed Offset", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "EmberEruption"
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
                half4 _FlashColor;
                float _FlashEnd;
                float _FlashRadius;
                half4 _CoreColor;
                float _CoreRadius;
                float _TwinkleSpeed;
                float _TwinkleMin;
                half4 _FissureColor;
                float _FissureCount;
                float _FissureRadius;
                float _FissureJitter;
                float _FissureWidth;
                float _FissureGrowEnd;
                float _FissureCoolStart;
                half4 _FireColorA;
                half4 _FireColorB;
                half4 _FireColorC;
                float _ParticleCount;
                float _Gravity;
                float _UpwardBiasChance;
                float _MinSpeed;
                float _MaxSpeed;
                float _GlowThreshold;
                float _GlowRadius;
                float _EruptionStart;
                float _EruptionWindow;
                half4 _EmberColor;
                float _EmberCount;
                float _EmberRiseSpeed;
                float _EmberDrift;
                float _EmberStart;
                float _EmberWindow;
                float _EmberFlicker;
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

            half4 frag(Varyings IN) : SV_Target
            {
                float invRes = 1.0 / _PixelResolution;
                float2 uv = IN.uv * 2.0 - 1.0;
                float2 puv = (floor(uv * _PixelResolution) + 0.5) * invRes;

                float t = saturate(_Progress);

                float flashT = saturate(t / _FlashEnd);
                float flash = (1.0 - flashT) * (1.0 - flashT);
                float flashGlow = smoothstep(_FlashRadius, 0.0, length(puv)) * flash;

                float twinklePhase = sin(_Time.y * _TwinkleSpeed + _SeedOffset * 6.283) * 0.5 + 0.5;
                float twinkle = lerp(_TwinkleMin, 1.0, twinklePhase);
                float coreFade = 1.0 - smoothstep(_FissureCoolStart, 1.0, t);
                float coreGlow = smoothstep(_CoreRadius, 0.0, length(puv)) * twinkle * coreFade;

                float distFromCenter = length(puv);
                float ang = atan2(puv.y, puv.x);
                float sectorF = (ang + 3.14159265) / (2.0 * 3.14159265) * _FissureCount;
                float sectorIndex = floor(sectorF);
                float sectorFrac = frac(sectorF);
                float sectorHash = frac(sin(sectorIndex * 91.345 + _SeedOffset * 13.1) * 24634.6);
                float maxLen = _FissureRadius * lerp(1.0 - _FissureJitter, 1.0, sectorHash);
                float growT = saturate(t / _FissureGrowEnd);
                float curLen = maxLen * growT;

                float sectorAngleWidth = 2.0 * 3.14159265 / _FissureCount;
                float angleFromSectorCenter = (sectorFrac - 0.5) * sectorAngleWidth;
                float wiggle = sin(distFromCenter * 14.0 + sectorIndex * 9.17) * _FissureWidth * 1.3;
                float perpDist = abs(angleFromSectorCenter * distFromCenter + wiggle);
                float lineMask = step(perpDist, _FissureWidth) * step(distFromCenter, curLen);

                float coolT = 1.0 - smoothstep(_FissureCoolStart, 1.0, t);
                float fissureGlow = lineMask * coolT;

                half3 fireAccum = 0.0;
                int count = (int)_ParticleCount;
                float seed = _SeedOffset;
                [loop]
                for (int i = 0; i < count; i++)
                {
                    float fi = (float)i;
                    seed += fi + tan(seed);

                    float spawnHash = frac(sin(seed * 33.71) * 9421.3);
                    float startTime = _EruptionStart + spawnHash * _EruptionWindow;
                    float localT = saturate((t - startTime) / max(1.0 - startTime, 0.001));
                    float active = step(startTime, t);

                    float speedHash = frac(sin(seed * 45.164) * 33245.72);
                    float biasHash = frac(sin(seed * 12.9898) * 43758.5453);
                    float upwardAngleHash = frac(sin(seed * 78.233) * 12543.111);
                    float colorHash = frac(sin(seed * 91.345) * 27453.21);
                    float originHash = frac(sin(seed * 57.234) * 19281.5);
                    float originAngleHash = frac(sin(seed * 68.912) * 31245.9);

                    float angle = (biasHash < _UpwardBiasChance) ? upwardAngleHash * 3.14159265 : seed;
                    float speed = lerp(_MinSpeed, _MaxSpeed, speedHash);
                    float2 tPos = float2(cos(angle), sin(angle)) * speed;

                    float originAngle = originAngleHash * 6.28318530718;
                    float originRadius = originHash * _FissureRadius * 0.6;
                    float2 originPos = float2(cos(originAngle), sin(originAngle) * 0.35) * originRadius;

                    float2 pPos;
                    pPos.x = originPos.x + tPos.x * localT;
                    pPos.y = originPos.y - _Gravity * (localT * localT) + tPos.y * localT;

                    pPos = floor(pPos * _PixelResolution) * invRes;

                    float4 r1 = float4(step(pPos, uv), 1.0 - step(pPos + invRes, uv));
                    float px1 = r1.x * r1.y * r1.z * r1.w;

                    float glowDist = distance(uv, pPos + 0.015);
                    float px2 = smoothstep(0.0, _GlowThreshold, 1.0 / glowDist);
                    px2 *= smoothstep(_GlowRadius, _GlowRadius * 0.3, glowDist);
                    px1 = max(px1, px2);

                    half3 particleColor = colorHash < 0.3333
                        ? _FireColorA.rgb
                        : (colorHash < 0.6667 ? _FireColorB.rgb : _FireColorC.rgb);

                    float twinkleP = (sin(_Time.y * _TwinkleSpeed + fi) + 1.0);
                    float fadeOut = 1.0 - saturate(localT * 1.1);

                    fireAccum += px1 * twinkleP * particleColor * active * fadeOut;
                }

                half3 emberAccum = 0.0;
                int emberCount = (int)_EmberCount;
                float seedE = _SeedOffset * 3.7 + 51.0;
                [loop]
                for (int j = 0; j < emberCount; j++)
                {
                    float fj = (float)j;
                    seedE += fj + tan(seedE);

                    float spawnHash = frac(sin(seedE * 29.4) * 7451.2);
                    float startTime = _EmberStart + spawnHash * _EmberWindow;
                    float localT = saturate((t - startTime) / max(1.0 - startTime, 0.001));
                    float active = step(startTime, t);

                    float xHash = frac(sin(seedE * 17.8) * 4231.9);
                    float originX = (xHash - 0.5) * _FissureRadius * 1.2;

                    float2 pPos;
                    pPos.x = originX + sin(localT * 6.0 + seedE) * _EmberDrift * localT;
                    pPos.y = localT * _EmberRiseSpeed * 1.8 - 0.3;

                    pPos = floor(pPos * _PixelResolution) * invRes;

                    float4 r1 = float4(step(pPos, uv), 1.0 - step(pPos + invRes, uv));
                    float px = r1.x * r1.y * r1.z * r1.w;

                    float flicker = (sin(_Time.y * _EmberFlicker + fj * 3.1) + 1.0) * 0.5;
                    float fadeOut = 1.0 - saturate(localT * 1.05);

                    emberAccum += px * flicker * fadeOut * active;
                }

                half3 col = _FlashColor.rgb * flashGlow;
                col += _CoreColor.rgb * coreGlow;
                col += _FissureColor.rgb * fissureGlow;
                col += fireAccum;
                col += _EmberColor.rgb * emberAccum;
                col *= _TintColor.rgb;

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
