Shader "Tactics/Environment/DustMote"
{
    Properties
    {
        [HDR] _MoteColor("Mote Color", Color) = (0.8, 1.0, 0.3, 1.0)
        _RiseSpeed("Rise Speed", Range(0, 3)) = 0.4
        _Density("Density", Range(0.5, 8)) = 3.0
        _ParticleRadius("Particle Radius", Range(0.02, 0.3)) = 0.08
        _PulseSpeed("Pulse Speed", Range(0, 5)) = 1.2
        _Brightness("Brightness", Range(0, 4)) = 1.5
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "DustMote"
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

            half4 _MoteColor;
            float _RiseSpeed;
            float _Density;
            float _ParticleRadius;
            float _QuadHeight;
            float _PulseSpeed;
            float _Brightness;

            float MoteRand(float2 seed)
            {
                return frac(sin(dot(seed, float2(127.1, 311.7))) * 43758.5453);
            }

            float MoteLayer(float2 worldXZ, float heightT, float density, float phaseSeed)
            {
                float2 gridPos = worldXZ * density;
                float2 cellID = floor(gridPos);
                float2 cellFrac = frac(gridPos);

                //Each cell gets own rise phase 
                float cellPhase = MoteRand(cellID + phaseSeed);
                float riseT = frac(cellPhase + _Time.y * _RiseSpeed);

                //Random XZ position within cell
                float px = MoteRand(cellID + float2(0.0, phaseSeed)) * 0.7 + 0.15;
                float pz = MoteRand(cellID + float2(phaseSeed + 7.3, 19.1)) * 0.7 + 0.15;

                //3D spherical distance
                float horizDist = length(cellFrac - float2(px, pz)) / density;
                float vertDist = abs(heightT - riseT) * _QuadHeight;
                float dist3D = length(float2(horizDist, vertDist));
                float sphereMask = saturate(1.0 - dist3D / _ParticleRadius);
                sphereMask *= sphereMask;

                //fade in/out over lifetime
                float fade = smoothstep(0.0, 0.15, riseT) * smoothstep(1.0, 0.8, riseT);

                //per-particle pulse
                float pulse = sin(MoteRand(cellID + phaseSeed + 93.1) * TWO_PI + _Time.y * _PulseSpeed) * 0.3 + 0.7;

                return sphereMask * fade * pulse;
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
                float m1 = MoteLayer(IN.worldPos.xz, IN.heightT, _Density, 0.0);
                float m2 = MoteLayer(IN.worldPos.xz, IN.heightT, _Density * 1.6, 31.7);
                float m3 = MoteLayer(IN.worldPos.xz, IN.heightT, _Density * 0.7, 17.3) * 0.6;

                float brightness = saturate(m1 + m2 + m3) * _Brightness;
                return half4(_MoteColor.rgb * brightness, brightness);
            }
            ENDHLSL
        }
    }
}
