Shader "Tactics/Environment/VolumetricCloud"
{
    Properties
    {
        [HDR] _CloudColor("Cloud Color", Color) = (1, 1, 1, 1)
        _DensityMultiplier("Density Multiplier", Range(0, 5)) = 1
        _DensityThreshold("Density Threshold", Range(0, 1)) = 0.3
        _Absorption("Absorption", Range(0, 5)) = 1
        _NoiseScale("Noise Scale", Range(0.001, 0.5)) = 0.05
        _NoiseSpeed("Wind Speed", Range(0, 2)) = 0.1
        _WindDir("Wind Direction XZ", Vector) = (1, 0, 0, 0)
        _StepCount("Step Count", Range(4, 64)) = 32
        _CloudMinY("Cloud Min Y", Float) = 3
        _CloudMaxY("Cloud Max Y", Float) = 5
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Front

        Pass
        {
            Name "VolumetricCloud"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
            };

            float4 _CloudColor;
            float _DensityMultiplier;
            float _DensityThreshold;
            float _Absorption;
            float _NoiseScale;
            float _NoiseSpeed;
            float4 _WindDir;
            float _StepCount;
            float _CloudMinY;
            float _CloudMaxY;

            //Maybe not use this one!
            float Hash1(float3 p)
            {
                p = frac(p * float3(127.1, 311.7, 74.7));
                p += dot(p, p.yzx + 19.19);
                return frac((p.x + p.y) * p.z);
            }

            float ValueNoise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                float3 u = f * f * (3.0 - 2.0 * f);

                float v000 = Hash1(i);
                float v100 = Hash1(i + float3(1, 0, 0));
                float v010 = Hash1(i + float3(0, 1, 0));
                float v110 = Hash1(i + float3(1, 1, 0));
                float v001 = Hash1(i + float3(0, 0, 1));
                float v101 = Hash1(i + float3(1, 0, 1));
                float v011 = Hash1(i + float3(0, 1, 1));
                float v111 = Hash1(i + float3(1, 1, 1));

                return lerp(lerp(lerp(v000, v100, u.x), lerp(v010, v110, u.x), u.y), lerp(lerp(v001, v101, u.x), lerp(v011, v111, u.x), u.y), u.z);
            }

            float CloudFBM(float3 p)
            {
                float h = ValueNoise3D(p) * 0.500;
                h += ValueNoise3D(p * 2.17) * 0.250;
                h += ValueNoise3D(p * 4.55) * 0.125;
                h += ValueNoise3D(p * 9.10) * 0.063;
                return h;
            }

            float SampleDensity(float3 worldPos)
            {
                //Smooth falloff toward top and bottom 
                float slabHeight = max(_CloudMaxY - _CloudMinY, 0.001);
                float t = saturate((worldPos.y - _CloudMinY) / slabHeight);
                float vertFalloff = smoothstep(0.0, 0.25, t) * smoothstep(1.0, 0.75, t);

                float3 wind = float3(_WindDir.x, 0.0, _WindDir.z) * _Time.y * _NoiseSpeed;
                float noise = CloudFBM((worldPos + wind) * _NoiseScale);

                return saturate(noise - _DensityThreshold) * _DensityMultiplier * vertFalloff;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.screenPos = ComputeScreenPos(OUT.positionHCS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 rayOrigin = _WorldSpaceCameraPos;
                float3 rayDir = normalize(IN.positionWS - rayOrigin);

                //Intersect ray with the Y slab to get boundary
                float invDirY = 1.0 / (rayDir.y + 1e-6);
                float t0 = (_CloudMinY - rayOrigin.y) * invDirY;
                float t1 = (_CloudMaxY - rayOrigin.y) * invDirY;
                float tMin = max(min(t0, t1), 0.0);
                float tMax = max(t0, t1);

                float2 screenUV = IN.screenPos.xy / IN.screenPos.w;
                float sceneRawDepth = SampleSceneDepth(screenUV);
                float3 sceneWS = ComputeWorldSpacePosition(screenUV, sceneRawDepth, UNITY_MATRIX_I_VP);
                if (sceneWS.y > _CloudMinY + 0.1)
                {
                    float sceneT = length(sceneWS - rayOrigin);
                    tMax = min(tMax, sceneT);
                }

                if (tMin >= tMax) discard;

                int steps = max((int)_StepCount, 1);
                float stepSize = (tMax - tMin) / float(steps);
                float distTravelled = tMin + stepSize * 0.5;
                float transmittance = 1.0;
                float3 accumColor = float3(0, 0, 0);

                [loop]
                for (int i = 0; i < steps; i++)
                {
                    float3 rayPos = rayOrigin + rayDir * distTravelled;
                    float density = SampleDensity(rayPos);
                    if (density > 0.001)
                    {
                        float absorption = density * stepSize * _Absorption;
                        transmittance *= exp(-absorption);
                        accumColor += _CloudColor.rgb * density * stepSize * transmittance;
                    }
                    distTravelled += stepSize;
                    if (transmittance < 0.01) break;
                }

                float alpha = saturate(1.0 - transmittance);
                float3 color = alpha > 0.001 ? accumColor / alpha : float3(0, 0, 0);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
