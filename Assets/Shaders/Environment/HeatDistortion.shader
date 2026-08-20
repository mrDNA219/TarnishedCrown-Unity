Shader "Tactics/Environment/HeatDistortion"
{
    Properties
    {
        _DistortionStrength("Distortion Strength", Range(0, 0.05)) = 0.012
        _ScrollSpeed("Scroll Speed", Range(0, 5)) = 1.5
        _NoiseScale("Noise Scale", Range(0.1, 5)) = 1.2
        [Toggle] _DebugGeometry("Debug Geometry (show red)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest LEqual
        Cull Off

        Pass
        {
            Name "HeatDistortion"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_CameraOpaqueTexture);
            SAMPLER(sampler_CameraOpaqueTexture);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float4 screenPos : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float heightT : TEXCOORD2;
            };

            float _DistortionStrength;
            float _ScrollSpeed;
            float _NoiseScale;
            float _DebugGeometry;

            float HeatHash(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p.yx + 19.19);
                return frac((p.x + p.y) * p.x);
            }

            float HeatNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(HeatHash(i), HeatHash(i + float2(1, 0)), u.x), lerp(HeatHash(i + float2(0,1)), HeatHash(i + float2(1, 1)), u.x), u.y);
            }

            float2 HeatFBM(float2 p)
            {
                float2 d = 0;
                d.x = HeatNoise(p) * 0.5;
                d.x += HeatNoise(p * 2.1) * 0.3;
                d.x += HeatNoise(p * 4.4) * 0.2;
                d.y = HeatNoise(p + float2(31.7, 17.3)) * 0.5;
                d.y += HeatNoise(p * 2.1 + float2(8.3, 2.8)) * 0.3;
                d.y += HeatNoise(p * 4.4 + float2(3.1, 6.7)) * 0.2;
                return d - 0.5;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.screenPos = ComputeScreenPos(OUT.positionHCS);
                OUT.worldPos = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.heightT = IN.uv.y;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 screenUV = IN.screenPos.xy / IN.screenPos.w;

                //Noise scrolls upward in world space 
                float2 noiseUV = IN.worldPos.xz * _NoiseScale + float2(0.0, _Time.y * _ScrollSpeed);
                float2 distortion = HeatFBM(noiseUV);

                //Fade to zero at the base so distortion appears to rise off the surface
                float2 offset = distortion * _DistortionStrength * IN.heightT;

                if (_DebugGeometry > 0.5)
                    return half4(1, 0, 0, 0.5);

                half3 scene = SAMPLE_TEXTURE2D(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, screenUV + offset).rgb;
                return half4(scene, 1.0);
            }
            ENDHLSL
        }
    }
}
