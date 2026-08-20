Shader "Tactics/Environment/SnowDrift"
{
    Properties
    {
        _Color("Snow Color", Color) = (0.9, 0.95, 1.0, 1.0)
        _RiseSpeed("Rise Speed", Range(0, 5)) = 1.2
        _Density("Density", Range(0.5, 8)) = 4.0
        _ParticleSize("Particle Size", Range(0.02, 0.4)) = 0.12
        _DriftStrength("Drift Strength", Range(0, 3)) = 0.6
        _Brightness("Brightness", Range(0, 4)) = 2.0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "SnowDrift"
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

            half4 _Color;
            float _RiseSpeed;
            float _Density;
            float _ParticleSize;
            float _DriftStrength;
            float _Brightness;

            float SnowRand(float2 seed)
            {
                return frac(sin(dot(seed, float2(127.1, 311.7))) * 43758.5453);
            }

            float SnowNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = SnowRand(i);
                float b = SnowRand(i + float2(1, 0));
                float c = SnowRand(i + float2(0, 1));
                float d = SnowRand(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float SnowLayer(float2 worldXZ, float heightT, float density, float phaseSeed)
            {
                float2 gridPos = worldXZ * density;
                float2 cellID = floor(gridPos);
                float2 cellFrac = frac(gridPos);

                float cellPhase = SnowRand(cellID + phaseSeed);
                float riseT = frac(cellPhase + _Time.y * _RiseSpeed);

                float px = SnowRand(cellID + float2(0.0, phaseSeed)) * 0.8 + 0.1;
                float pz = SnowRand(cellID + float2(phaseSeed + 7.3, 19.1)) * 0.8 + 0.1;

                //Zigzag path
                float2 pathUV = float2(riseT * 5.0 + cellPhase * 6.28, phaseSeed * 0.17 + cellPhase * 3.33);
                float2 drift;
                drift.x = SnowNoise(pathUV) * 0.50;
                drift.x += SnowNoise(pathUV * 2.3 + float2(1.7, 9.2)) * 0.30;
                drift.x += SnowNoise(pathUV * 4.7 + float2(8.3, 2.8)) * 0.20;
                drift.y = SnowNoise(pathUV + float2(31.7, 17.3)) * 0.50;
                drift.y += SnowNoise(pathUV * 2.3 + float2(3.1, 6.7)) * 0.30;
                drift.y += SnowNoise(pathUV * 4.7 + float2(5.9, 14.1))* 0.20;
                drift = (drift - 0.5) * _DriftStrength;

                float2 particleXZ = float2(px, pz) + drift;

                float dist = length(cellFrac - particleXZ);
                float spatialMask = saturate(1.0 - dist / _ParticleSize);
                spatialMask *= spatialMask;

                float verticalMask = saturate(1.0 - abs(heightT - riseT) / 0.12);

                float fade = smoothstep(0.0, 0.1, riseT) * smoothstep(1.0, 0.75, riseT);

                return spatialMask * verticalMask * fade;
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
                float s1 = SnowLayer(IN.worldPos.xz, IN.heightT, _Density, 0.0);
                float s2 = SnowLayer(IN.worldPos.xz, IN.heightT, _Density * 1.5, 31.7) * 0.7;
                float s3 = SnowLayer(IN.worldPos.xz, IN.heightT, _Density * 0.6, 17.3) * 0.9;

                float brightness = saturate(s1 + s2 + s3) * _Brightness;
                return half4(_Color.rgb, brightness * _Color.a);
            }
            ENDHLSL
        }
    }
}
