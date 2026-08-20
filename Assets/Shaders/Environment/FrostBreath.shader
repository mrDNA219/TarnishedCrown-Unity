Shader "Tactics/Environment/FrostBreath"
{
    Properties
    {
        _Color("Mist Color", Color) = (0.8, 0.92, 1.0, 1.0)
        _RiseSpeed("Rise Speed", Range(0, 2)) = 0.25
        _Density("Density", Range(0.5, 6)) = 2.5
        _WispSize("Wisp Size", Range(0.05, 0.6)) = 0.28
        _SwaySpeed("Sway Speed", Range(0, 3)) = 0.5
        _Opacity("Opacity", Range(0, 2)) = 0.7
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "FrostBreath"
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
            float _WispSize;
            float _SwaySpeed;
            float _Opacity;

            float FrostRand(float2 seed)
            {
                return frac(sin(dot(seed, float2(127.1, 311.7))) * 43758.5453);
            }

            float FrostNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = FrostRand(i);
                float b = FrostRand(i + float2(1, 0));
                float c = FrostRand(i + float2(0, 1));
                float d = FrostRand(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float FrostLayer(float2 worldXZ, float heightT, float density, float phaseSeed)
            {
                float2 gridPos = worldXZ * density;
                float2 cellID = floor(gridPos);
                float2 cellFrac = frac(gridPos);


                float cellPhase = FrostRand(cellID + phaseSeed);
                float riseT = frac(cellPhase + _Time.y * _RiseSpeed);

                float px = FrostRand(cellID + float2(0.0, phaseSeed)) * 0.6 + 0.2;
                float pz = FrostRand(cellID + float2(phaseSeed + 3.1, 8.7)) * 0.6 + 0.2;

                float swayPhase = FrostRand(cellID + phaseSeed + 17.0) * TWO_PI;
                float sway = sin(_Time.y * _SwaySpeed + swayPhase) * 0.07;
                float2 wispCenter = float2(px + sway, pz);

                float wispSize = _WispSize * (0.6 + riseT * 0.7);

                float2 delta = cellFrac - wispCenter;
                float2 warpUV = delta * 4.0 + float2(cellPhase * 6.28, riseT * 3.0);
                float2 warp;
                //toggle random values if you want!
                warp.x = FrostNoise(warpUV) * 0.5 + FrostNoise(warpUV * 2.1 + float2(3.7, 1.2)) * 0.3 + FrostNoise(warpUV * 4.3 + float2(8.1, 5.9)) * 0.2;
                warp.y = FrostNoise(warpUV + float2(17.3, 31.7)) * 0.5 + FrostNoise(warpUV * 2.1 + float2(6.2, 9.4)) * 0.3 + FrostNoise(warpUV * 4.3 + float2(2.8, 12.1))* 0.2;
                warp = (warp - 0.5) * 0.18;

                float dist = length(delta + warp);
                float shape = saturate(1.0 - dist / wispSize);
                shape *= shape;

                float verticalMask = saturate(1.0 - abs(heightT - riseT) / 0.18);

                float fade = smoothstep(0.0, 0.12, riseT) * smoothstep(1.0, 0.35, riseT);

                return shape * verticalMask * fade;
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
                float f1 = FrostLayer(IN.worldPos.xz, IN.heightT, _Density, 0.0);
                float f2 = FrostLayer(IN.worldPos.xz, IN.heightT, _Density * 1.4, 31.7) * 0.8;
                float f3 = FrostLayer(IN.worldPos.xz, IN.heightT, _Density * 0.7, 17.3) * 0.9;

                float alpha = saturate(f1 + f2 + f3) * _Opacity;
                return half4(_Color.rgb, alpha * _Color.a);
            }
            ENDHLSL
        }
    }
}
