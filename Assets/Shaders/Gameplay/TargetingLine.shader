Shader "Tactics/Gameplay/TargetingLine"
{
    Properties
    {
        [Header(Line)]
        _LineWidth("Line Width", Range(0.05, 1.0)) = 0.3

        [Header(Palette)]
        _MeleeColor ("Melee Color", Color) = (1.0, 0.2, 0.2, 1)
        _RangedColor ("Ranged Color", Color) = (1.0, 0.6, 0.1, 1)
        _InstinctiveColor("Instinctive Color", Color) = (0.8, 0.2, 1.0, 1)

        [Header(Rendering)]
        [HideInInspector] _Color("Color", Color) = (1.0, 0.2, 0.2, 1)
        _OuterGlowBrightness("Outer Glow Brightness", Float) = 2.0
        _OuterGlowFalloff("Outer Glow Falloff", Float) = 1.5
        _InnerGlowBrightness("Inner Glow Brightness", Float) = 8.0
        _InnerGlowFalloff("Inner Glow Falloff", Float) = 6.0
        _EdgeFade ("Endpoint Fade", Range(0.01, 0.4)) = 0.08
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZTest Always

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
                float _LineWidth;
                half4 _Color;
                float _OuterGlowBrightness;
                float _OuterGlowFalloff;
                float _InnerGlowBrightness;
                float _InnerGlowFalloff;
                float _EdgeFade;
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
                float u = IN.uv.x;
                float v = IN.uv.y;

                float t = saturate(1.0 - abs(v * 2.0 - 1.0));

                float endFade = smoothstep(0.0, _EdgeFade, u) * smoothstep(0.0, _EdgeFade, 1.0 - u);

                float outerGlow = pow(t, _OuterGlowFalloff) * _OuterGlowBrightness;
                float innerGlow = pow(t, _InnerGlowFalloff) * _InnerGlowBrightness;

                half3 col = _Color.rgb * (outerGlow + innerGlow);
                return half4(col * endFade, 1.0);
            }
            ENDHLSL
        }
    }
}
