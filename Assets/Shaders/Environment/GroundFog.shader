Shader "Tactics/Environment/GroundFog"
{
    Properties
    {
        [HDR] _FogColor("Fog Color", Color) = (0.85, 0.9, 1.0, 1.0)
        _DensityMultiplier("Density", Range(0, 5)) = 1.5
        _Patchiness("Patchiness", Range(0, 1)) = 0.35
        _NoiseScale("Noise Scale", Range(0.01, 0.5)) = 0.15
        _WindSpeed("Wind Speed", Range(0, 2)) = 0.08
        _WindDir("Wind Direction XZ", Vector) = (1, 0, 0, 0)
        _StepCount("Step Count", Range(4, 32)) = 16
        _QuadHeight("Quad Height", Float) = 2.0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Front

        Pass
        {
            Name "GroundFog"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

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
                float4 screenPos : TEXCOORD2;
            };

            float4 _FogColor;
            float _DensityMultiplier;
            float _Patchiness;
            float _NoiseScale;
            float _WindSpeed;
            float4 _WindDir;
            float _StepCount;
            float _QuadHeight;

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

            float FogFBM(float3 p)
            {
                float h = ValueNoise3D(p) * 0.500;
                h += ValueNoise3D(p * 2.17) * 0.250;
                h += ValueNoise3D(p * 4.55) * 0.125;
                h += ValueNoise3D(p * 9.10) * 0.063;
                return h;
            }

            float SampleDensity(float3 pos, float fogMinY, float fogMaxY)
            {
                //Fog is densest at the tile surface and thins out vertically
                float t = saturate((pos.y - fogMinY) / max(fogMaxY - fogMinY, 0.001));
                float vertFalloff = smoothstep(1.0, 0.0, t);

                float3 wind = float3(_WindDir.x, 0.0, _WindDir.z) * _Time.y * _WindSpeed;
                float noise = FogFBM((pos + wind) * _NoiseScale);

                return saturate(noise - _Patchiness) * _DensityMultiplier * vertFalloff;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.worldPos = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.heightT = IN.uv.y;
                OUT.screenPos = ComputeScreenPos(OUT.positionHCS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                //heightT is 0 at the box bottom (tile surface) and 1 at the box top
                //(Subtracting heightT * _QuadHeight) recovers the fog floor Y from any face
                float fogMinY = IN.worldPos.y - IN.heightT * _QuadHeight;
                float fogMaxY = fogMinY + _QuadHeight;

                float3 rayOrigin = _WorldSpaceCameraPos;
                float3 rayDir = normalize(IN.worldPos - rayOrigin);

                //Intersect ray with the fog Y slab
                float invDirY = 1.0 / (rayDir.y + 1e-6);
                float t0 = (fogMinY - rayOrigin.y) * invDirY;
                float t1 = (fogMaxY - rayOrigin.y) * invDirY;
                float tMin = max(min(t0, t1), 0.0);
                float tMax = max(t0, t1);

                //Clip march against geometry inside the fog  
                float2 screenUV = IN.screenPos.xy / IN.screenPos.w;
                float sceneRawDepth = SampleSceneDepth(screenUV);
                float3 sceneWS = ComputeWorldSpacePosition(screenUV, sceneRawDepth, UNITY_MATRIX_I_VP);
                if (sceneWS.y > fogMinY + 0.05 && sceneWS.y < fogMaxY)
                {
                    float sceneT = length(sceneWS - rayOrigin);
                    tMax = min(tMax, sceneT);
                }

                if (tMin >= tMax) discard;

                int steps = max((int)_StepCount, 1);
                float stepSize = (tMax - tMin) / float(steps);
                float distTravelled = tMin + stepSize * 0.5;
                float accumAlpha = 0.0;

                [loop]
                for (int i = 0; i < steps; i++)
                {
                    float3 rayPos = rayOrigin + rayDir * distTravelled;
                    accumAlpha += SampleDensity(rayPos, fogMinY, fogMaxY) * stepSize;
                    distTravelled += stepSize;
                    if (accumAlpha >= 1.0) break;
                }

                return half4(_FogColor.rgb, saturate(accumAlpha));
            }
            ENDHLSL
        }
    }
}
