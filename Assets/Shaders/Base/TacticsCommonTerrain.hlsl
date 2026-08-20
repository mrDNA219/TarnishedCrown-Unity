#ifndef TACTICS_COMMON_TERRAIN_INCLUDED
#define TACTICS_COMMON_TERRAIN_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

//Set once per map render via Shader.SetGlobalFloat in MapRenderer
float _HeightWorldMin;
float _HeightWorldMax;

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
};

struct Varyings
{
    float4 positionHCS : SV_POSITION;
    nointerpolation float3 normalWS : TEXCOORD0;
    float3 positionWS : TEXCOORD1;
    float3 normalOS : TEXCOORD2;
    float3 positionOS : TEXCOORD3;
};

Varyings TerrainVert(Attributes IN)
{
    Varyings OUT;
    OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
    OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
    OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
    OUT.normalOS = IN.normalOS;
    OUT.positionOS = IN.positionOS.xyz;
    return OUT;
}

Light TerrainGetMainLight(Varyings IN)
{
    float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
    return GetMainLight(shadowCoord);
}

float TerrainNormalizedHeight(float worldY)
{
    return saturate((worldY - _HeightWorldMin) / max(0.001, _HeightWorldMax - _HeightWorldMin));
}

//Full diffuse + shadow + height tint (flat-lit look)
half3 TerrainBaseColor(Varyings IN, half3 albedo, half heightDarkness)
{
    Light mainLight = TerrainGetMainLight(IN);
    float NdotL = saturate(dot(IN.normalWS, mainLight.direction));
    float diffuse = NdotL * mainLight.shadowAttenuation * 0.8 + 0.2;
    half3 color = albedo * diffuse;
    color *= lerp(1.0 - heightDarkness, 1.0, TerrainNormalizedHeight(IN.positionWS.y));
    return color;
}

//Returns dist from the nearest edge of the tile in object space! 0 at edge, 0.5 at center
float TerrainEdgeDist(Varyings IN)
{
    return min(
        min(IN.positionOS.x + 0.5, 0.5 - IN.positionOS.x),
        min(IN.positionOS.z + 0.5, 0.5 - IN.positionOS.z)
    );
}

//1 if this frag is on the top face, else 0 
float TerrainTopFace(Varyings IN)
{
    return step(0.9, dot(normalize(IN.normalOS), float3(0, 1, 0)));
}

//Applies grout between tiles! Grout!
half3 ApplyGrout(half3 color, float topFace, float edgeDist, float groutWidth)
{
    float grout = topFace * (1.0 - step(groutWidth, edgeDist));
    return lerp(color, color * 0.45, grout);
}

float2 TerrainHash2D(float2 p)
{
    p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
    return frac(sin(p) * 43758.5453);
}

float TerrainValueNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    float a = TerrainHash2D(i).x;
    float b = TerrainHash2D(i + float2(1, 0)).x;
    float c = TerrainHash2D(i + float2(0, 1)).x;
    float d = TerrainHash2D(i + float2(1, 1)).x;
    float2 u = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

//Displacement effects!
float TerrainFbmNoise(float2 p)
{
    float h = TerrainValueNoise(p) * 0.5;
    h += TerrainValueNoise(p * 2.17) * 0.3;
    h += TerrainValueNoise(p * 4.55) * 0.2;
    return h;
}

//Slope-samples 
float3 TerrainPerturbNormal(float3 normalBase, float2 uv, float strength, float eps)
{
    float hL = TerrainValueNoise(uv - float2(eps, 0));
    float hR = TerrainValueNoise(uv + float2(eps, 0));
    float hD = TerrainValueNoise(uv - float2(0, eps));
    float hU = TerrainValueNoise(uv + float2(0, eps));
    float2 slope = float2(hR - hL, hU - hD) / (2.0 * eps);
    return normalize(normalBase + float3(slope.x, 0.0, slope.y) * strength);
}

//Normal perturbation
float3 TerrainPerturbNormalFbm(float3 normalBase, float2 uv, float strength, float eps)
{
    float hL = TerrainFbmNoise(uv - float2(eps, 0));
    float hR = TerrainFbmNoise(uv + float2(eps, 0));
    float hD = TerrainFbmNoise(uv - float2(0, eps));
    float hU = TerrainFbmNoise(uv + float2(0, eps));
    float2 slope = float2(hR - hL, hU - hD) / (2.0 * eps);
    return normalize(normalBase + float3(slope.x, 0.0, slope.y) * strength);
}

//Cheap transmission
half3 TerrainTransmission(float3 normalWS, float3 viewDir, float3 lightDir, half3 lightColor, half power, half distortion)
{
    float3 transmitDir = normalize(lightDir + normalWS * distortion);
    float transmitDot = pow(saturate(dot(viewDir, -transmitDir)), power);
    return transmitDot * lightColor;
}

//Animated selection fill + pulsing edge band on the top face
half3 ApplySelectionHighlight(half3 color, float topFace, float edgeDist, float edgeWidth, float inset, half3 highlightColor, half3 highlightInteriorColor, half highlightIntensity, float fillOpacity)
{
    float edgePulse = sin(_Time.y * 3.0) * 0.5 + 0.5;
    float innerPulse = cos(_Time.y * 3.0) * 0.5 + 0.5;
    float animWidth = edgeWidth * (0.8 + 0.4 * edgePulse);

    // Bright band at the physical edge, fading inward over animWidth
    float edgeBand = topFace * (1.0 - smoothstep(0.0, animWidth, edgeDist));
    // Softer glow spilling further toward center
    float innerGlow = topFace * (1.0 - smoothstep(0.0, 0.4, edgeDist));

    half3 result = color;
    //inner
    result += highlightInteriorColor * innerGlow * highlightIntensity * fillOpacity * innerPulse;
    //outer
    result += highlightColor * edgeBand * highlightIntensity * (3.0 + 2.0 * edgePulse);
    return result;
}

//Pulsing edge ring + faint interior fill on mouse hover
half3 ApplyHoverHighlight(half3 color, float topFace, float edgeDist, half hoverIntensity)
{
    float pulse = sin(_Time.y * 2.0) * 0.5 + 0.5;
    float ring = topFace * step(0.04, edgeDist) * (1.0 - step(0.1, edgeDist));
    float interior = topFace * step(0.1, edgeDist);

    half3 result = lerp(color, saturate(color + 0.08), interior * hoverIntensity);
    result = lerp(result, half3(1.0, 1.0, 1.0), ring * (0.4 + 0.4 * pulse) * hoverIntensity);
    return result;
}

#endif
