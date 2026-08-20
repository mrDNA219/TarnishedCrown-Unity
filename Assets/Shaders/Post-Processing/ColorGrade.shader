Shader "Tactics/PostProcess/ColorGrade"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            Name "ColorGrade"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _Contrast;
            float _Saturation;
            float _Temperature;
            float4 _Lift;
            float4 _Gain;
            float _VignetteIntensity;
            float _VignetteRadius;
            float _VignetteSoftness;
            float _ScreenDarken;

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, input.texcoord);

                //Saturation
                half lum = dot(col.rgb, half3(0.2126, 0.7152, 0.0722));
                col.rgb = lerp(half3(lum, lum, lum), col.rgb, _Saturation);

                //Contrast
                col.rgb = (col.rgb - 0.5h) * _Contrast + 0.5h;

                //Temperature
                col.r = saturate(col.r + _Temperature * 0.1);
                col.b = saturate(col.b - _Temperature * 0.1);

                //Lift and Gain
                col.rgb += _Lift.rgb * (1.0 - col.rgb);
                col.rgb *= _Gain.rgb;

                //Vignette 
                float2 centered = input.texcoord - 0.5;
                float vig = 1.0 - _VignetteIntensity * smoothstep(_VignetteRadius, _VignetteRadius + _VignetteSoftness, length(centered));
                col.rgb *= vig;

                col.rgb *= (1.0 - saturate(_ScreenDarken));

                return half4(saturate(col.rgb), col.a);
            }
            ENDHLSL
        }
    }
}
