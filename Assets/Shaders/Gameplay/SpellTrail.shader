Shader "Tactics/Gameplay/SpellTrail"
{
    Properties
    {
        [HDR] _TintColor("Tint Color", Color) = (2.0, 1.2, 0.3, 1)
    }

    // Paired with Unity's built-in TrailRenderer component on the travel-bolt prefabs — the
    // TrailRenderer generates the ribbon geometry and its own Color-over-length gradient (fed here
    // as vertex COLOR); this shader just applies an HDR tint on top so the trail matches each
    // element's palette. One shared shader, differently-tinted materials per element.
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "SpellTrail"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float4 color : COLOR;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _TintColor;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 col = _TintColor.rgb * IN.color.rgb;
                half alpha = IN.color.a;
                // Additive blending ignores alpha in its output equation (src*1 + dst*1), so alpha
                // has to be multiplied into the color here to actually fade the trail out — the
                // blend mode alone won't do it.
                return half4(col * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
