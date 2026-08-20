Shader "Tactics/Environment/AshFall"
{
    Properties
    {
        _AshColor("Ash Color", Color) = (0.4, 0.38, 0.36, 1.0)
        [HDR] _EmberColor("Ember Color", Color) = (2.0, 0.6, 0.1, 1.0)
        _FallSpeed("Fall Speed", Range(0, 3)) = 1.0
        _AshDensity("Ash Density", Range(0.5, 8)) = 4.0
        _AshSize("Ash Size", Range(0.02, 0.3)) = 0.08
        _EmberDensity("Ember Density", Range(0.3, 4)) = 1.5
        _EmberSize("Ember Size", Range(0.05, 0.4)) = 0.15
        _DriftStrength("Drift Strength", Range(0, 1)) = 0.25
        _PulseSpeed("Ember Pulse Speed", Range(0, 5)) = 2.0
        _Brightness("Brightness", Range(0, 4)) = 1.5
        _QuadHeight("Quad Height", Float) = 4.0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "AshFall"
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

            half4 _AshColor;
            half4 _EmberColor;
            float _FallSpeed;
            float _AshDensity;
            float _AshSize;
            float _EmberDensity;
            float _EmberSize;
            float _DriftStrength;
            float _PulseSpeed;
            float _Brightness;
            float _QuadHeight;

            float AshRand(float2 seed)
            {
                return frac(sin(dot(seed, float2(127.1, 311.7))) * 43758.5453);
            }

            float AshNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = AshRand(i);
                float b = AshRand(i + float2(1, 0));
                float c = AshRand(i + float2(0, 1));
                float d = AshRand(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float ParticleLayer(float2 worldXZ, float heightT, float density, float particleSize, float phaseSeed)
            {
                float2 gridPos = worldXZ * density;
                float2 cellID = floor(gridPos);
                float2 cellFrac = frac(gridPos);

                float cellPhase = AshRand(cellID + phaseSeed);
                float fallT = 1.0 - frac(cellPhase + _Time.y * _FallSpeed);

                float px = AshRand(cellID + float2(0.0, phaseSeed)) * 0.8 + 0.1;
                float pz = AshRand(cellID + float2(phaseSeed + 7.3, 19.1)) * 0.8 + 0.1;

                //Drift
                float dropProgress = 1.0 - fallT;
                float2 driftUV = float2(dropProgress * 4.0 + cellPhase * 6.28, phaseSeed * 0.17 + cellPhase * 3.33);
                float2 drift;
                drift.x = AshNoise(driftUV) * 0.50;
                drift.x += AshNoise(driftUV * 2.3 + float2(1.7, 9.2)) * 0.30;
                drift.x += AshNoise(driftUV * 4.7 + float2(8.3, 2.8)) * 0.20;
                drift.y = AshNoise(driftUV + float2(31.7, 17.3)) * 0.50;
                drift.y += AshNoise(driftUV * 2.3 + float2(3.1, 6.7)) * 0.30;
                drift.y += AshNoise(driftUV * 4.7 + float2(5.9, 14.1)) * 0.20;
                drift = (drift - 0.5) * _DriftStrength;

                float2 particleXZ = float2(px, pz) + drift;

                float horizDist = length(cellFrac - particleXZ) / density;
                float vertDist = abs(heightT - fallT) * _QuadHeight;
                float dist3D = length(float2(horizDist, vertDist));
                float radius = particleSize;
                float spatialMask = saturate(1.0 - dist3D / radius);
                spatialMask *= spatialMask;

                //Fade in just below spawn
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
                //Ash: three passes at varied densities
                float a1 = ParticleLayer(IN.worldPos.xz, IN.heightT, _AshDensity, _AshSize, 0.0);
                float a2 = ParticleLayer(IN.worldPos.xz, IN.heightT, _AshDensity * 1.6, _AshSize, 31.7) * 0.8;
                float a3 = ParticleLayer(IN.worldPos.xz, IN.heightT, _AshDensity * 0.7, _AshSize, 17.3) * 0.9;
                float ash = saturate(a1 + a2 + a3);

                //Embers: two passes with cell pulse
                float e1 = ParticleLayer(IN.worldPos.xz, IN.heightT, _EmberDensity, _EmberSize, 53.1);
                float e2 = ParticleLayer(IN.worldPos.xz, IN.heightT, _EmberDensity * 0.6, _EmberSize, 79.4) * 0.7;
                float emberBase = saturate(e1 + e2);

                //Embers pulse like cooling/heating coals
                float pulse = sin(_Time.y * _PulseSpeed + IN.worldPos.x * 3.7 + IN.worldPos.z * 2.1) * 0.35 + 0.65;
                float ember = emberBase * pulse;

                half3 col = _AshColor.rgb * ash * _Brightness + _EmberColor.rgb * ember * _Brightness;
                float alpha = saturate(ash + ember) * _Brightness;
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
