Shader "Tactics/Gameplay/Projectile"
{
    Properties
    {
        [Header(Palette)]
        [HDR] _RangedColor ("Ranged Color", Color) = (2.0, 1.2, 0.2, 1)
        [HDR] _InstinctiveColor("Instinctive Color", Color) = (1.6, 0.4, 2.0, 1)

        [Header(Rendering)]
        [HideInInspector] _Color("Color", Color) = (2.0, 1.2, 0.2, 1)
        _CoreBrightness("Core Brightness", Float) = 6.0
        _CoreFalloff("Core Falloff", Float) = 4.0
        _GlowBrightness("Glow Brightness", Float) = 2.0
        _GlowFalloff("Glow Falloff", Float) = 1.5

        [Header(Crackle)]
        _NoiseScale("Noise Scale", Float) = 6.0
        _NoiseSpeed("Noise Speed", Float) = 2.5
        _WarpStrength("Warp Strength", Float) = 0.6
        _CrackleStrength("Crackle Strength", Range(0, 1)) = 0.6
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Projectile"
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
                half4 _Color;
                float _CoreBrightness;
                float _CoreFalloff;
                float _GlowBrightness;
                float _GlowFalloff;
                float _NoiseScale;
                float _NoiseSpeed;
                float _WarpStrength;
                float _CrackleStrength;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            float ProjectileRand(float2 seed)
            {
                return frac(sin(dot(seed, float2(127.1, 311.7))) * 43758.5453);
            }

            float ProjectileNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = ProjectileRand(i);
                float b = ProjectileRand(i + float2(1, 0));
                float c = ProjectileRand(i + float2(0, 1));
                float d = ProjectileRand(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float dist = saturate(length(IN.uv - 0.5) * 2.0);
                float t = 1.0 - dist;

                //Domain-warped flicker: one noise layer offsets the lookup for a second, so the core swirls instead of pulsing uniformly
                float2 warpUV = IN.uv * _NoiseScale + _Time.y * _NoiseSpeed;
                float warp = ProjectileNoise(warpUV + ProjectileNoise(warpUV * 2.0) * _WarpStrength);
                float crackle = lerp(1.0 - _CrackleStrength, 1.0, warp);

                float core = pow(t, _CoreFalloff) * _CoreBrightness * crackle;
                float glow = pow(t, _GlowFalloff) * _GlowBrightness;

                half3 col = _Color.rgb * (core + glow);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
