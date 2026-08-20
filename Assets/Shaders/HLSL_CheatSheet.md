# HLSL / URP Cheat Sheet
For the Tactics game shader suite. Focused on what you'll actually use.

---

## Coordinate Space Suffixes

| Suffix | Space | Equivalent in WebGL |
|---|---|---|
| `OS` | Object Space — local to the mesh | Raw vertex position |
| `WS` | World Space — after model matrix | `uModel * position` |
| `VS` | View Space — after view matrix | `uView * uModel * position` |
| `HCS` | Homogeneous Clip Space — after projection | `gl_Position` |
| `TS` | Tangent Space — local to the surface (used in normal mapping) | — |

---

## Semantics

### Vertex Input (Attributes)
| Semantic | Data |
|---|---|
| `POSITION` | Vertex position |
| `NORMAL` | Vertex normal |
| `TANGENT` | Vertex tangent (needed for normal maps) |
| `TEXCOORD0`–`TEXCOORD15` | Generic data slots (UVs, custom data) |
| `COLOR` | Vertex color |

### System Value Semantics (SV_)
| Semantic | Equivalent | Used On |
|---|---|---|
| `SV_POSITION` | `gl_Position` | Varyings (vertex output) |
| `SV_Target` | `out vec4 fragColor` | Fragment return value |
| `SV_Depth` | `gl_FragDepth` | Fragment return value (custom depth) |

---

## Transform Functions (Core.hlsl)

```hlsl
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
```

| Function | What it does | WebGL equivalent |
|---|---|---|
| `TransformObjectToHClip(posOS)` | Object → Clip space (full MVP) | `uProj * uView * uModel * pos` |
| `TransformObjectToWorld(posOS)` | Object → World space | `uModel * pos` |
| `TransformWorldToHClip(posWS)` | World → Clip space | `uProj * uView * pos` |
| `TransformObjectToWorldNormal(normalOS)` | Normal Object → World (handles non-uniform scale correctly) | `normalize(mat3(uModel) * normal)` |
| `TransformObjectToWorldDir(dirOS)` | Direction Object → World | `mat3(uModel) * dir` |
| `TransformWorldToView(posWS)` | World → View space | `uView * pos` |

---

## Texture Macros (Core.hlsl)

```hlsl
// Declaration (outside CBUFFER)
TEXTURE2D(_MyTex);
SAMPLER(sampler_MyTex);     // must be "sampler_" + texture name

// In CBUFFER
float4 _MyTex_ST;           // auto-populated tiling/offset: .xy = scale, .zw = offset

// Usage
float2 uv = TRANSFORM_TEX(IN.uv, _MyTex);          // applies tiling/offset
half4  col = SAMPLE_TEXTURE2D(_MyTex, sampler_MyTex, uv);
```

---

## Lighting (Lighting.hlsl)

```hlsl
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
```

### Main Light
```hlsl
Light light = GetMainLight();

light.direction   // float3 — direction toward the light
light.color       // float3 — light color and intensity combined
light.distanceAttenuation  // float — 1.0 for directional lights
light.shadowAttenuation    // float — 1.0 = fully lit, 0.0 = fully shadowed
```

### Basic Diffuse (NdotL)
```hlsl
float NdotL   = saturate(dot(normalWS, light.direction));
float diffuse = NdotL * light.color;
```

### Additional Lights (point/spot)
```hlsl
int count = GetAdditionalLightsCount();
for (int i = 0; i < count; i++)
{
    Light additionalLight = GetAdditionalLight(i, positionWS);
    // same fields as main light
}
```

---

## Built-in Unity Variables

These are always available — no declaration needed.

| Variable | Type | Contains |
|---|---|---|
| `_Time` | `float4` | `.y` = seconds since startup (use this for animation) |
| `_SinTime` | `float4` | `.w` = sin(_Time) — pre-computed for you |
| `_CosTime` | `float4` | `.w` = cos(_Time) |
| `_WorldSpaceCameraPos` | `float3` | Camera position in world space |
| `_ScreenParams` | `float4` | `.xy` = screen width/height in pixels |
| `_ProjectionParams` | `float4` | `.y` = near clip, `.z` = far clip |

---

## CBUFFER Property Types

| HLSL type | Use for |
|---|---|
| `float` / `half` | Single scalar |
| `float2` / `half2` | 2D vector, UV |
| `float3` / `half3` | Color (no alpha), direction, position |
| `float4` / `half4` | Color with alpha, packed data |
| `float4x4` | Matrix |

`half` = 16-bit float. Use `half` for colors and anything that doesn't need precision. Use `float` for positions, world-space data, and depth.

---

## Math Functions

| Function | What it does |
|---|---|
| `saturate(x)` | Clamps to [0, 1] — use constantly for lighting |
| `lerp(a, b, t)` | Linear interpolation — same as GLSL `mix()` |
| `clamp(x, min, max)` | Clamps to [min, max] |
| `dot(a, b)` | Dot product |
| `cross(a, b)` | Cross product |
| `normalize(v)` | Unit vector |
| `length(v)` | Vector magnitude |
| `reflect(i, n)` | Reflect incident vector around normal |
| `frac(x)` | Fractional part — great for UV animation |
| `floor(x)` / `ceil(x)` | Round down / up |
| `step(edge, x)` | 0 if x < edge, 1 otherwise — hard threshold |
| `smoothstep(a, b, x)` | Smooth 0→1 transition between a and b |
| `pow(x, n)` | Power — used for specular, Fresnel falloff |
| `abs(x)` | Absolute value |
| `sin(x)` / `cos(x)` | Trig — use `_Time.y` as input for animation |
| `mul(matrix, vec)` | Matrix multiply (use transform functions instead when possible) |

---

## Common Patterns

### UV Animation (lava flow, water, smoke)
```hlsl
float2 animatedUV = IN.uv + float2(_Time.y * _FlowX, _Time.y * _FlowY);
half4 col = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, animatedUV);
```

### Fresnel (edge glow — used for height advantage effect)
```hlsl
float3 viewDirWS = normalize(_WorldSpaceCameraPos - positionWS);
float  fresnel   = pow(1.0 - saturate(dot(normalWS, viewDirWS)), _FresnelPower);
```

### Dissolve (movement range overlay)
```hlsl
half noise = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, IN.uv).r;
clip(noise - _DissolveAmount);   // discards pixel if noise < threshold
```

### Visualizing data as color (debugging)
```hlsl
return half4(IN.uv.x, IN.uv.y, 0, 1);       // UV coordinates
return half4(normalWS * 0.5 + 0.5, 1);       // normals (remapped to 0-1)
return half4(positionWS.x, 0, positionWS.z, 1) * 0.1; // world position
```
