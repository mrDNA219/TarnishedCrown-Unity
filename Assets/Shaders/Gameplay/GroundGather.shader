Shader "Tactics/Gameplay/GroundGather"
{
    Properties
    {
        [Header(Pixelation)]
        _PixelResolution("Pixel Resolution", Range(8, 64)) = 20

        [Header(Field)]
        _FieldRadius("Field Radius", Range(0.2, 1.2)) = 0.75
        [HDR] _FieldColor("Field Glow Color", Color) = (0.5, 0.2, 1.0, 1)
        _FieldGlowStrength("Field Glow Strength", Range(0, 2)) = 0.5

        [Header(Swirl Particles)]
        [HDR] _SwirlColor("Swirl Particle Color", Color) = (3.0, 1.5, 4.5, 1)
        _SwirlParticleCount("Swirl Particle Count", Range(0, 150)) = 60
        _SwirlSpeed("Swirl Spin Speed", Range(0, 5)) = 0.8
        _SwirlTurns("Swirl Turns", Range(0, 4)) = 1.5
        _SwirlTravelWindow("Swirl Travel Window", Range(0.05, 1)) = 0.5
        _SwirlGlowRadius("Swirl Glow Radius", Range(0.005, 0.08)) = 0.02
        _CoreHoldRadius("Core Hold Radius", Range(0.01, 0.3)) = 0.05

        [Header(Core Buildup)]
        [HDR] _CoreColor("Core Buildup Color", Color) = (4.0, 3.0, 5.0, 1)
        _CoreMaxSize("Core Max Size", Range(0.02, 0.3)) = 0.12
        _TwinkleSpeed("Twinkle Speed", Range(0, 40)) = 18.0
        _TwinkleMin("Twinkle Min", Range(0, 1)) = 0.4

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
            Name "GroundGather"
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
                float _FieldRadius;
                half4 _FieldColor;
                float _FieldGlowStrength;
                half4 _SwirlColor;
                float _SwirlParticleCount;
                float _SwirlSpeed;
                float _SwirlTurns;
                float _SwirlTravelWindow;
                float _SwirlGlowRadius;
                float _CoreHoldRadius;
                half4 _CoreColor;
                float _CoreMaxSize;
                float _TwinkleSpeed;
                float _TwinkleMin;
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
                float dist = length(puv);

                float chargeT = saturate(_Progress);
                float chargeEase = chargeT * chargeT * (3.0 - 2.0 * chargeT);

                float fieldGlow = pow(saturate(1.0 - dist / _FieldRadius), 2.0) * _FieldGlowStrength * chargeEase;

                float coreSize = lerp(0.0, _CoreMaxSize, chargeEase);
                float twinklePhase = sin(_Time.y * _TwinkleSpeed + _SeedOffset * 6.283) * 0.5 + 0.5;
                float twinkle = lerp(_TwinkleMin, 1.0, twinklePhase);
                float coreBlob = smoothstep(coreSize, coreSize * 0.3, dist) * twinkle;

                float swirlAccum = 0.0;
                int swirlCount = (int)_SwirlParticleCount;
                float fieldSpin = _Time.y * _SwirlSpeed;
                [loop]
                for (int i = 0; i < swirlCount; i++)
                {
                    float fi = (float)i;
                    float seed = _SeedOffset + fi * 17.23;

                    float spawnHash = frac(sin(seed * 45.164) * 33245.72);
                    float angleHash = frac(sin(seed * 12.9898) * 43758.5453);
                    float radiusHash = frac(sin(seed * 78.233) * 12543.111);

                    float startTime = spawnHash * (1.0 - _SwirlTravelWindow);
                    float rawT = (chargeT - startTime) / max(_SwirlTravelWindow, 0.001);
                    float activeMask = step(0.0, rawT) * step(rawT, 1.0);
                    float localT = saturate(rawT);

                    float outerR = _FieldRadius * (0.3 + 0.7 * radiusHash);
                    float r = lerp(outerR, _CoreHoldRadius, localT);
                    float angle = angleHash * 6.28318530718 + fieldSpin + _SwirlTurns * (1.0 - localT) * 6.28318530718;

                    float2 pPos = float2(cos(angle), sin(angle)) * r;
                    pPos = floor(pPos * _PixelResolution) * invRes;

                    float4 boxTest = float4(step(pPos, uv), 1.0 - step(pPos + invRes, uv));
                    float px = boxTest.x * boxTest.y * boxTest.z * boxTest.w;

                    float glowDist = distance(uv, pPos + invRes * 0.5);
                    float glow = smoothstep(_SwirlGlowRadius, _SwirlGlowRadius * 0.3, glowDist);
                    px = max(px, glow);

                    float fade = sin(localT * 3.14159265);
                    swirlAccum += px * fade * activeMask;
                }

                half3 col = _FieldColor.rgb * fieldGlow;
                col += _CoreColor.rgb * coreBlob * 2.0;
                col += _SwirlColor.rgb * swirlAccum;
                col *= _TintColor.rgb;

                float alpha = saturate(fieldGlow + coreBlob + swirlAccum);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
