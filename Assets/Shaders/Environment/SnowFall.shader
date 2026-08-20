Shader "Tactics/Environment/SnowFall"
{
    Properties
    {
        _PrimaryColor("Large Flake Color", Color) = (0.95, 0.97, 1.0, 0.9)
        _SecondaryColor("Small Flake Color", Color) = (0.8, 0.88, 1.0, 0.6)
        _FallSpeed("Fall Speed", Range(0, 3)) = 0.7
        _PrimaryDensity("Large Flake Density", Range(0.5, 8)) = 2.5
        _PrimarySize("Large Flake Size", Range(0.02, 0.4)) = 0.15
        _SecondaryDensity("Small Flake Density", Range(0.5, 8)) = 5.0
        _SecondarySize("Small Flake Size", Range(0.02, 0.4)) = 0.06
        _DriftStrength("Drift Strength", Range(0, 1)) = 0.35
        _Brightness("Brightness", Range(0, 4)) = 1.2
        _QuadHeight("Quad Height", Float) = 5.0
        _Lean("Lean Direction (XZ world units per quad height)", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "SnowFall"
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
                float3 worldPos : TEXCOORD0;
                float heightT : TEXCOORD1;
            };

            half4 _PrimaryColor;
            half4 _SecondaryColor;
            float _FallSpeed;
            float _PrimaryDensity;
            float _PrimarySize;
            float _SecondaryDensity;
            float _SecondarySize;
            float _DriftStrength;
            float _Brightness;
            float _QuadHeight;
            float2 _Lean;

            float SnowFallRand(float2 seed)
            {
                return frac(sin(dot(seed, float2(127.1, 311.7))) * 43758.5453);
            }

            float SnowFallNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = SnowFallRand(i);
                float b = SnowFallRand(i + float2(1, 0));
                float c = SnowFallRand(i + float2(0, 1));
                float d = SnowFallRand(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float ParticleLayer(float2 worldXZ, float heightT, float density, float particleSize, float phaseSeed)
            {
                float2 leanedXZ = worldXZ - _Lean * heightT;
                float2 gridPos = leanedXZ * density;
                float2 cellID = floor(gridPos);
                float2 cellFrac = frac(gridPos);

                float cellPhase = SnowFallRand(cellID + phaseSeed);
                float fallT = 1.0 - frac(cellPhase + _Time.y * _FallSpeed);

                float px = SnowFallRand(cellID + float2(0.0, phaseSeed)) * 0.8 + 0.1;
                float pz = SnowFallRand(cellID + float2(phaseSeed + 7.3, 19.1)) * 0.8 + 0.1;

                float dropProgress = 1.0 - fallT;
                float2 driftUV = float2(dropProgress * 4.0 + cellPhase * 6.28, phaseSeed * 0.17 + cellPhase * 3.33);
                float2 drift;
                drift.x = SnowFallNoise(driftUV) * 0.50;
                drift.x += SnowFallNoise(driftUV * 2.3 + float2(1.7, 9.2)) * 0.30;
                drift.x += SnowFallNoise(driftUV * 4.7 + float2(8.3, 2.8)) * 0.20;
                drift.y = SnowFallNoise(driftUV + float2(31.7, 17.3)) * 0.50;
                drift.y += SnowFallNoise(driftUV * 2.3 + float2(3.1, 6.7)) * 0.30;
                drift.y += SnowFallNoise(driftUV * 4.7 + float2(5.9, 14.1)) * 0.20;
                drift = (drift - 0.5) * _DriftStrength;

                float2 particleXZ = float2(px, pz) + drift;

                float horizDist = length(cellFrac - particleXZ) / density;
                float vertDist = abs(heightT - fallT) * _QuadHeight;
                float dist3D = length(float2(horizDist, vertDist));
                float radius = particleSize;
                float spatialMask = saturate(1.0 - dist3D / radius);
                spatialMask *= spatialMask;

                float fade = smoothstep(1.0, 0.88, fallT) * smoothstep(0.0, 0.15, fallT);

                return spatialMask * fade;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.worldPos = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.heightT = IN.uv.y;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float p1 = ParticleLayer(IN.worldPos.xz, IN.heightT, _PrimaryDensity, _PrimarySize, 0.0);
                float p2 = ParticleLayer(IN.worldPos.xz, IN.heightT, _PrimaryDensity * 1.3, _PrimarySize, 43.2) * 0.8;
                float primary = saturate(p1 + p2);

                float s1 = ParticleLayer(IN.worldPos.xz, IN.heightT, _SecondaryDensity, _SecondarySize, 31.7);
                float s2 = ParticleLayer(IN.worldPos.xz, IN.heightT, _SecondaryDensity * 1.4, _SecondarySize, 17.3) * 0.75;
                float secondary = saturate(s1 + s2);

                float total = primary + secondary;
                half3 col = total > 0.001 ? (_PrimaryColor.rgb * primary + _SecondaryColor.rgb * secondary) / total : _PrimaryColor.rgb;
                float alpha = saturate(primary * _PrimaryColor.a + secondary * _SecondaryColor.a) * _Brightness;
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
