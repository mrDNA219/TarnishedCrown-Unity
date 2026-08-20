Shader "Tactics/Gameplay/ImpactBurst"
{
    Properties
    {
        [Header(Palette)]
        [HDR] _RangedColor ("Ranged Color", Color) = (2.0, 1.2, 0.2, 1)
        [HDR] _InstinctiveColor("Instinctive Color", Color) = (1.6, 0.4, 2.0, 1)

        [Header(Rendering)]
        [HideInInspector] _Color("Color", Color) = (2.0, 1.2, 0.2, 1)
        [HideInInspector] _Progress("Progress", Range(0,1)) = 0
        _RingSoftness("Ring Softness", Range(0.05, 1.0)) = 0.4

        [Header(Jagged Edge)]
        _EdgeFrequency("Edge Frequency", Range(2, 24)) = 10
        _EdgeJaggedness("Edge Jaggedness", Range(0, 0.5)) = 0.15
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "ImpactBurst"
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

            //Palette colors are inspector only
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Progress;
                float _RingSoftness;
                float _EdgeFrequency;
                float _EdgeJaggedness;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            float ImpactRand(float2 seed)
            {
                return frac(sin(dot(seed, float2(127.1, 311.7))) * 43758.5453);
            }

            float ImpactNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = ImpactRand(i);
                float b = ImpactRand(i + float2(1, 0));
                float c = ImpactRand(i + float2(0, 1));
                float d = ImpactRand(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 centered = IN.uv - 0.5;
                float dist = length(centered) * 2.0;
                float angle = atan2(centered.y, centered.x);

                //Polar noise perturbs the ring radius per angle so the edge cracks/spikes instead of forming a perfect circle.
                float angleNorm = (angle / 6.28318530718) * _EdgeFrequency;
                float jag = (ImpactNoise(float2(angleNorm, 0.0)) - 0.5) * _EdgeJaggedness;

                float ring = smoothstep(1.0, 1.0 - _RingSoftness, dist + jag);
                float fadeOut = 1.0 - _Progress;

                //Color stays at full brightness; only alpha falls off, prevents a dark halo at the edges.
                half3 col = _Color.rgb;
                half alpha = ring * fadeOut;
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
