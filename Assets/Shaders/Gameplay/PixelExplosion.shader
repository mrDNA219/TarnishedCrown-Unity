Shader "Tactics/Gameplay/PixelExplosion"
{
    Properties
    {
        [Header(Fire Color)]
        [HDR] _FireColorA("Fire Color A", Color) = (4.0, 0.5, 0.1, 1)
        [HDR] _FireColorB("Fire Color B", Color) = (4.0, 2.2, 0.15, 1)
        [HDR] _FireColorC("Fire Color C", Color) = (3.2, 0.15, 0.05, 1)
        _TintColor("Tint (per-cast override)", Color) = (1, 1, 1, 1)
        _Brightness("Brightness", Range(0.1, 30)) = 10.0

        [Header(Particles)]
        _ParticleCount("Particle Count", Range(4, 1000)) = 32
        _PixelResolution("Pixel Resolution", Range(8, 64)) = 32
        _Gravity("Gravity", Range(0, 3)) = 0.72
        _TwinkleSpeed("Twinkle Speed", Range(0, 40)) = 20.0
        _GlowThreshold("Glow Threshold", Range(50, 400)) = 200.0
        _GlowRadius("Glow Radius (hard cutoff)", Range(0.02, 0.5)) = 0.15

        [Header(Launch Direction)]
        _UpwardBiasChance("Upward Bias Chance", Range(0, 1)) = 0.6
        _MinSpeed("Min Launch Speed", Range(0, 2)) = 0.3
        _MaxSpeed("Max Launch Speed", Range(0, 2)) = 1.0

        [Header(Rendering)]
        [HideInInspector] _Progress("Progress", Range(0,1)) = 0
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
            Name "PixelExplosion"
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
                half4 _FireColorA;
                half4 _FireColorB;
                half4 _FireColorC;
                half4 _TintColor;
                float _Brightness;
                float _ParticleCount;
                float _PixelResolution;
                float _Gravity;
                float _TwinkleSpeed;
                float _GlowThreshold;
                float _GlowRadius;
                float _UpwardBiasChance;
                float _MinSpeed;
                float _MaxSpeed;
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
                float2 uv = IN.uv * 2.0 - 1.0;

                float timecycle = saturate(_Progress);
                float seed = _SeedOffset;

                float invres = 1.0 / _PixelResolution;

                float3 clr = 0.0;
                int count = (int)_ParticleCount;

                [loop]
                for (int i = 0; i < count; i++)
                {
                    float fi = (float)i;
                    seed += fi + tan(seed);

                    float speedHash = frac(sin(seed * 45.164) * 33245.72);
                    float biasHash = frac(sin(seed * 12.9898) * 43758.5453);
                    float upwardAngleHash = frac(sin(seed * 78.233) * 12543.111);
                    float colorHash = frac(sin(seed * 91.345) * 27453.21);

                    float angle = (biasHash < _UpwardBiasChance) ? upwardAngleHash * 3.14159265 : seed;

                    float speed = lerp(_MinSpeed, _MaxSpeed, speedHash);
                    float2 tPos = float2(cos(angle), sin(angle)) * speed;

                    float2 pPos;
                    pPos.x = tPos.x * timecycle;
                    pPos.y = -_Gravity * (timecycle * timecycle) + tPos.y * timecycle;

                    pPos = floor(pPos * _PixelResolution) * invres;

                    float4 r1 = float4(step(pPos, uv), 1.0 - step(pPos + invres, uv));
                    float px1 = r1.x * r1.y * r1.z * r1.w;

                    float glowDist = distance(uv, pPos + 0.015);
                    float px2 = smoothstep(0.0, _GlowThreshold, 1.0 / glowDist);
                    px2 *= smoothstep(_GlowRadius, _GlowRadius * 0.3, glowDist);
                    px1 = max(px1, px2);

                    half3 particleColor = colorHash < 0.3333
                        ? _FireColorA.rgb
                        : (colorHash < 0.6667 ? _FireColorB.rgb : _FireColorC.rgb);

                    clr += px1 * (sin(_Time.y * _TwinkleSpeed + fi) + 1.0) * particleColor;
                }

                half3 col = clr * (1.0 - timecycle) * _TintColor.rgb * _Brightness;
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
