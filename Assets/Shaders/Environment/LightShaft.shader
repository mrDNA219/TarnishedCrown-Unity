Shader "Tactics/Environment/LightShaft"
{
    Properties
    {
        [HDR] _ShaftColor("Shaft Color", Color) = (1.0, 0.9, 0.5, 1.0)
        _Density("Density", Range(0.5, 6)) = 1.2
        _ShaftRadius("Shaft Radius", Range(0.02, 0.4)) = 0.18
        _SwaySpeed("Sway Speed", Range(0, 2)) = 0.25
        _SwayAmount("Sway Amount", Range(0, 0.15)) = 0.05
        _Brightness("Brightness", Range(0, 4)) = 1.5
        _ShaftLean("Shaft Lean (XZ world units per quad height)", Vector) = (-0.25, 0.15, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "LightShaft"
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

            half4 _ShaftColor;
            float _Density;
            float _ShaftRadius;
            float _SwaySpeed;
            float _SwayAmount;
            float _Brightness;
            float2 _ShaftLean;

            float ShaftRand(float2 seed)
            {
                return frac(sin(dot(seed, float2(127.1, 311.7))) * 43758.5453);
            }

            float ShaftNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = ShaftRand(i);
                float b = ShaftRand(i + float2(1, 0));
                float c = ShaftRand(i + float2(0, 1));
                float d = ShaftRand(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // Each layer contributes shafts at a given density
            float ShaftLayer(float2 worldXZ, float heightT, float density, float phaseSeed)
            {
                //Shift the sample position by the lean vector (slanted shafts)
                float2 leanedXZ = worldXZ - _ShaftLean * heightT;
                float2 gridPos = leanedXZ * density;
                float2 cellID = floor(gridPos);
                float2 cellFrac = frac(gridPos);

                //Random shaft center per cell 
                float px = ShaftRand(cellID + float2(0.0, phaseSeed)) * 0.5 + 0.25;
                float pz = ShaftRand(cellID + float2(phaseSeed + 5.1, 11.3)) * 0.5 + 0.25;

                //Slow gentle sway (canopy breeze)
                float swayPhase = ShaftRand(cellID + phaseSeed + 77.0) * TWO_PI;
                float sway = sin(_Time.y * _SwaySpeed + swayPhase) * _SwayAmount;

                float2 shaftCenter = float2(px + sway, pz);
                float2 delta = cellFrac - shaftCenter;

                //Noise distortion to simulate passing through foliage
                float2 edgeUV = delta * 5.0 + float2(phaseSeed * 3.7, heightT * 2.0);
                float2 edgeNoise;
                edgeNoise.x = ShaftNoise(edgeUV) * 0.6 + ShaftNoise(edgeUV * 2.2 + float2(4.1, 9.3)) * 0.4;
                edgeNoise.y = ShaftNoise(edgeUV + float2(27.1, 13.7)) * 0.6 + ShaftNoise(edgeUV * 2.2 + float2(7.8, 2.1)) * 0.4;
                edgeNoise = (edgeNoise - 0.5) * 0.08;

                float dist = length(delta + edgeNoise);

                float shaftMask = saturate(1.0 - dist / _ShaftRadius);
                shaftMask *= shaftMask;

                //Height gradient
                float heightFade = smoothstep(0.0, 0.2, heightT) * pow(saturate(heightT), 0.4);

                return shaftMask * heightFade;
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
                float s1 = ShaftLayer(IN.worldPos.xz, IN.heightT, _Density, 0.0);
                float s2 = ShaftLayer(IN.worldPos.xz, IN.heightT, _Density * 0.6, 31.7) * 0.7;

                float intensity = saturate(s1 + s2) * _Brightness;
                half3 col = _ShaftColor.rgb * intensity;
                return half4(col, intensity);
            }
            ENDHLSL
        }
    }
}
