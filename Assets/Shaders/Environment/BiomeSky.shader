Shader "Tactics/Environment/BiomeSky"
{
    Properties
    {
        [HDR] _ZenithColor("Zenith Color", Color) = (0.1, 0.3, 0.7, 1)
        [HDR] _HorizonColor("Horizon Color", Color) = (0.6, 0.75, 0.9, 1)
        [HDR] _NadirColor("Nadir Color", Color) = (0.25, 0.25, 0.3, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 skyDir : TEXCOORD0;
            };

            half4 _ZenithColor;
            half4 _HorizonColor;
            half4 _NadirColor;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.positionHCS.z = OUT.positionHCS.w * UNITY_RAW_FAR_CLIP_VALUE;
                OUT.skyDir = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.skyDir);

                //Remap vertical component
                float t = dir.y * 0.5 + 0.5;

                //Nadir to horizon and horizon to zenith
                float tLower = smoothstep(0.0, 1.0, t * 2.0);
                float tUpper = smoothstep(0.0, 1.0, t * 2.0 - 1.0);

                half3 color = lerp(_NadirColor.rgb, _HorizonColor.rgb, tLower);
                color = lerp(color, _ZenithColor.rgb, tUpper);

                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
