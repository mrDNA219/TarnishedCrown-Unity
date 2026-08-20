Shader "Tactics/Gameplay/HexagonPixel"
{
    Properties
    {
        [Header(Pixelation)]
        _PixelResolution("Pixel Resolution", Range(8, 64)) = 24

        [Header(Shell)]
        _ShellColor("Shell Color", Color) = (0.04, 0.02, 0.07, 1)
        _ShellRadius("Shell Radius", Range(0.1, 0.5)) = 0.38
        [HDR] _RimColor("Rim Color", Color) = (0.6, 0.3, 1.4, 1)
        _RimWidth("Rim Width", Range(0.01, 0.3)) = 0.08

        [Header(Star Core)]
        [HDR] _CoreColor("Core Color", Color) = (4.0, 4.0, 5.0, 1)
        _CoreSize("Core Size", Range(0.005, 0.15)) = 0.045
        _StarLength("Star Beam Length", Range(0.1, 1)) = 0.55
        _StarSharpness("Star Beam Sharpness", Range(1, 30)) = 9.0
        _StarBrightness("Star Beam Brightness", Range(0, 5)) = 1.8
        _TwinkleSpeed("Twinkle Speed", Range(0, 40)) = 14.0
        _TwinkleMin("Twinkle Min", Range(0, 1)) = 0.35

        [Header(Diagonal Star Core)]
        [HDR] _Star2Color("Diagonal Beam Color", Color) = (4.0, 4.0, 5.0, 1)
        _Star2Length("Diagonal Beam Length", Range(0.1, 1)) = 0.45
        _Star2Sharpness("Diagonal Beam Sharpness", Range(1, 40)) = 16.0
        _Star2Brightness("Diagonal Beam Brightness", Range(0, 5)) = 1.0

        [Header(Outer Glow)]
        [HDR] _OuterGlowColor("Outer Glow Color", Color) = (0.3, 0.2, 1.0, 1)
        _OuterGlowRadius("Outer Glow Radius", Range(0.01, 0.5)) = 0.18
        _OuterGlowStrength("Outer Glow Strength", Range(0, 3)) = 1.0

        [Header(Gather Particles)]
        [HDR] _GatherColor("Gather Particle Color", Color) = (3.0, 2.5, 4.0, 1)
        _GatherParticleCount("Gather Particle Count", Range(0, 120)) = 40
        _GatherSpan("Gather Span", Range(0.05, 0.6)) = 0.25
        _GatherTravelWindow("Gather Travel Window", Range(0.05, 1)) = 0.35
        _GatherGlowRadius("Gather Glow Radius", Range(0.01, 0.2)) = 0.05

        [Header(Rendering)]
        _TintColor("Tint (per-cast override)", Color) = (1, 1, 1, 1)
        [HideInInspector] _Progress("Progress", Range(0, 1)) = 1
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
            Name "HexagonPixel"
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
                half4 _ShellColor;
                float _ShellRadius;
                half4 _RimColor;
                float _RimWidth;
                half4 _CoreColor;
                float _CoreSize;
                float _StarLength;
                float _StarSharpness;
                float _StarBrightness;
                float _TwinkleSpeed;
                float _TwinkleMin;
                half4 _Star2Color;
                float _Star2Length;
                float _Star2Sharpness;
                float _Star2Brightness;
                half4 _OuterGlowColor;
                float _OuterGlowRadius;
                float _OuterGlowStrength;
                half4 _GatherColor;
                float _GatherParticleCount;
                float _GatherSpan;
                float _GatherTravelWindow;
                float _GatherGlowRadius;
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

            float HexagonSDF(float2 p, float r)
            {
                const float3 k = float3(-0.866025404, 0.5, 0.577350269);
                p = abs(p);
                p -= 2.0 * min(dot(k.xy, p), 0.0) * k.xy;
                p -= float2(clamp(p.x, -k.z * r, k.z * r), r);
                return length(p) * sign(p.y);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float invRes = 1.0 / _PixelResolution;
                float2 uv = IN.uv * 2.0 - 1.0;
                float2 puv = (floor(uv * _PixelResolution) + 0.5) * invRes;

                float chargeT = saturate(_Progress);
                float chargeEase = chargeT * chargeT * (3.0 - 2.0 * chargeT);
                float animRadius = _ShellRadius * chargeEase;

                float hexDist = HexagonSDF(puv, animRadius);
                float shellMask = step(hexDist, 0.0);
                float rim = smoothstep(-_RimWidth, 0.0, hexDist) * shellMask;

                float dist = length(puv);

                float twinklePhase = sin(_Time.y * _TwinkleSpeed + _SeedOffset * 6.283) * 0.5 + 0.5;
                float twinkle = lerp(_TwinkleMin, 1.0, twinklePhase);

                float beamX = exp(-abs(puv.y) * _StarSharpness) * exp(-abs(puv.x) / max(_StarLength, 0.001));
                float beamY = exp(-abs(puv.x) * _StarSharpness) * exp(-abs(puv.y) / max(_StarLength, 0.001));
                float star = saturate(beamX + beamY) * _StarBrightness * twinkle * chargeEase;

                float2 diag = float2(puv.x - puv.y, puv.x + puv.y) * 0.7071068;
                float beamDiagA = exp(-abs(diag.y) * _Star2Sharpness) * exp(-abs(diag.x) / max(_Star2Length, 0.001));
                float beamDiagB = exp(-abs(diag.x) * _Star2Sharpness) * exp(-abs(diag.y) / max(_Star2Length, 0.001));
                float starDiag = saturate(beamDiagA + beamDiagB) * _Star2Brightness * twinkle * chargeEase;

                float coreBlob = smoothstep(_CoreSize, _CoreSize * 0.3, dist) * twinkle * chargeEase;

                float gatherAccum = 0.0;
                int gatherCount = (int)_GatherParticleCount;
                [loop]
                for (int i = 0; i < gatherCount; i++)
                {
                    float fi = (float)i;
                    float seed = _SeedOffset + fi * 13.17;

                    float spawnHash = frac(sin(seed * 45.164) * 33245.72);
                    float angleHash = frac(sin(seed * 12.9898) * 43758.5453);
                    float radiusHash = frac(sin(seed * 78.233) * 12543.111);

                    float startTime = spawnHash * (1.0 - _GatherTravelWindow);
                    float rawT = (chargeT - startTime) / max(_GatherTravelWindow, 0.001);
                    float activeMask = step(0.0, rawT) * step(rawT, 1.0);
                    float localT = saturate(rawT);

                    float angle = angleHash * 6.28318530718;
                    float outerR = _ShellRadius + _GatherSpan * (0.4 + 0.6 * radiusHash);
                    float r = lerp(outerR, animRadius, localT);
                    float2 pPos = float2(cos(angle), sin(angle)) * r;
                    pPos = floor(pPos * _PixelResolution) * invRes;

                    float4 boxTest = float4(step(pPos, uv), 1.0 - step(pPos + invRes, uv));
                    float px = boxTest.x * boxTest.y * boxTest.z * boxTest.w;

                    float glowDist = distance(uv, pPos + invRes * 0.5);
                    float glow = smoothstep(_GatherGlowRadius, _GatherGlowRadius * 0.3, glowDist);
                    px = max(px, glow);

                    float fade = sin(localT * 3.14159265);
                    gatherAccum += px * fade * activeMask;
                }

                half3 col = _ShellColor.rgb * shellMask;
                col += _RimColor.rgb * rim;
                col += _CoreColor.rgb * star;
                col += _Star2Color.rgb * starDiag;
                col += _CoreColor.rgb * coreBlob * 2.0;
                col += _GatherColor.rgb * gatherAccum;
                col *= _TintColor.rgb;

                float outerDist = max(0.0, hexDist);
                float outerGlow = exp(-outerDist / max(_OuterGlowRadius, 0.001)) * (1.0 - shellMask) * _OuterGlowStrength * chargeEase;
                col += _OuterGlowColor.rgb * _TintColor.rgb * outerGlow;

                float starAlpha = saturate(star + starDiag) * (1.0 - shellMask);
                float gatherAlpha = saturate(gatherAccum) * (1.0 - shellMask);
                float alpha = saturate(shellMask + outerGlow + starAlpha + gatherAlpha);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
