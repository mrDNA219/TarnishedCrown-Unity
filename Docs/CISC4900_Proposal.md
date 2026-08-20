# CISC 4900 — Senior Project in Computer Science
**Brooklyn College, City University of New York**

---
> **To submit:** Copy this document into Google Docs or Word. Set font to Georgia or Times New Roman, 11pt, single spacing, 1-inch margins, then export as PDF. Target length: 1.5–2 pages (not counting bibliography).
---

## Real-Time Shader Programming for a Dark-Fantasy Tactics Game in Unity URP

**Student:** [Your Name] | **Supervisor:** [Supervisor Name, Title, Affiliation]

---

### Abstract

This project designs and implements a custom real-time shader suite for a turn-based tactics game built in Unity's Universal Render Pipeline (URP). The game is a dark-fantasy hybrid inspired by *Final Fantasy Tactics* and *Path of Exile*, featuring a procedurally generated isometric grid with multi-height terrain and distinct tile archetypes (Grassland, Stone, Molten, Cursed, Smoke). The central question is whether bespoke HLSL shaders can simultaneously solve three goals that are in natural tension: communicating gameplay state visually (unit selection, movement range, terrain hazards), establishing a coherent dark-fantasy aesthetic, and maintaining 60fps performance on mid-range consumer hardware. The project delivers a working playable build with all shader systems active and a GPU profiler report quantifying the rendering cost of each pass.

---

### Introduction

Modern tactics and strategy games rely heavily on visual language to communicate state that would otherwise require constant UI narration — which tiles a unit can reach, which terrain is dangerous, which unit is selected. Games like *Final Fantasy Tactics* (Square, 1997) and *Path of Exile* (Grinding Gear Games, 2013) established strong visual identities through careful art and shader design, but both were produced by large teams with proprietary pipelines. The research question for this project is: *how can a single developer implement a comparable shader system from first principles, using publicly documented GPU techniques, within one semester?*

This project is grounded in a working Unity codebase that already implements terrain generation (`MapGrid.cs`), a tile data model (`Tile.cs`), a renderer (`MapRenderer.cs`), a unit system (`Unit.cs`, `UnitRenderer.cs`, `UnitLoader.cs`), and game managers for selection and movement (`SelectionManager.cs`, `MovementManager.cs`). The gameplay logic exists; what is missing is the visual layer that makes it readable and aesthetically compelling. This project fills that gap entirely through custom HLSL shader authorship.

---

### Background

Real-time shader programming operates at the intersection of linear algebra, GPU architecture, and visual perception. Akenine-Möller, Haines, and Hoffman's *Real-Time Rendering* [1] provides the mathematical foundation for the techniques used in this project, including the Fresnel reflectance model (used for selection rim-lighting), stencil buffer operations (used for outline rendering), and physically-based fog (used for atmospheric depth). Unity's Universal Render Pipeline [2] exposes a scriptable renderer architecture that allows injection of custom render passes written in HLSL, which is the technical entry point for this project's post-processing and overlay effects. Kilgard's work on stencil buffer applications [3] documents the two-pass outline technique that forms the basis of the unit selection shader. Green's 2007 SIGGRAPH paper on signed distance field rendering [4] informs the edge-glow effect applied to Cursed tiles, where a smooth distance-based falloff is needed to produce a pulsing energy halo without per-pixel overdraw.

---

### Project Description

All shaders will be authored as hand-written HLSL (`.hlsl` include files with `.shader` ShaderLab wrappers), organized into four functional layers:

**Layer 1 — Terrain Surface Shaders.** A triplanar UV projection shader handles height-based terrain coloring, blending surface textures based on the tile's `height` property (0–4) without UV seams on steep geometry. Three tile-type shaders build on this base: the *Molten* shader adds UV-scrolling lava albedo plus a sine-wave vertex displacement in the vertex stage to simulate heat shimmer; the *Cursed* shader drives emission intensity with a sine function over time to produce a pulsing dark-energy glow, augmented with a signed distance field edge halo; the *Smoke* shader uses layered Voronoi noise in the alpha channel with depth-sorted transparent rendering.

**Layer 2 — Gameplay Feedback Shaders.** Unit selection uses a two-pass stencil outline: pass one renders back-faces scaled along normals, writing to the stencil buffer; pass two renders the normal mesh and discards fragments where the stencil is set, leaving only the colored outline. The movement-range overlay is a separate additive shader applied to walkable tiles driven by `SelectionManager` state, using a dissolve edge (Voronoi noise threshold) to give the highlighted area an organic, non-mechanical boundary. A Fresnel term modulated by relative height difference between the acting unit and its target tile communicates height advantage.

**Layer 3 — Atmospheric Effects.** Height-based depth fog is computed by reconstructing world-space position from the scene depth texture and applying an exponential falloff by Y coordinate. Directional rim lighting is tuned for the fixed isometric camera angle (45° azimuth, 30° elevation) to ensure silhouettes read correctly regardless of scene lighting.

**Layer 4 — Post-Processing Renderer Feature.** A custom `ScriptableRendererFeature` (C# + HLSL blit pass) implements full-screen color grading: desaturated midtones, crushed blacks, and a warm amber highlight to match the PoE palette. This pass runs after the transparent queue but before Unity's built-in post-processing stack.

**Tools:** Unity 6 LTS (URP, Forward+ rendering path), HLSL/ShaderLab, Unity Frame Debugger, Unity GPU Profiler, C#, Git.

---

### Research Plan and Schedule

**Major Goal 1:** Terrain and tile-type shader suite complete and rendering correctly in-engine *(target: Week 6)*
**Major Goal 2:** Gameplay feedback shaders (selection, movement range, height advantage) integrated with live game state *(target: Week 10)*
**Major Goal 3:** Atmosphere and post-processing pass complete; GPU profiler report showing ≥60fps *(target: Week 14)*

| Weeks   | Milestone |
|---------|-----------|
| 1–2     | Read background papers; configure URP project; establish HLSL include architecture (noise, color-space, lighting utils) |
| 3–4     | Triplanar terrain base shader; height-based blending; Grassland and Stone tile materials |
| 5–6     | Molten (vertex displacement + UV scroll), Cursed (SDF glow + emission pulse), Smoke (alpha noise) shaders |
| 7–8     | Two-pass stencil unit selection outline; integrate with SelectionManager |
| 9–10    | Movement-range dissolve overlay; height-advantage Fresnel; integrate with MovementManager |
| 11–12   | Height fog renderer feature; isometric rim lighting pass |
| 13      | Full-screen color grade post-process pass; color palette finalization |
| 14      | GPU profiler pass; optimize hot shader variants; document per-pass costs |
| 15      | Final report and presentation preparation; record gameplay demo video |

---

### Bibliography

[1] Akenine-Möller, T., Haines, E., & Hoffman, N. (2018). *Real-Time Rendering* (4th ed.). CRC Press.

[2] Unity Technologies. (2024). Universal Render Pipeline (URP) overview. *Unity Manual*. https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@14.0/manual/index.html. Accessed May 2026.

[3] Kilgard, M. J. (1999). Improving shadows and reflections via the stencil buffer. *NVIDIA Developer Relations Technical Report*. https://developer.nvidia.com/gpugems/gpugems/part-ii-lighting-and-shadows. Accessed May 2026.

[4] Green, C. (2007). Improved alpha-tested magnification for vector textures and special effects. *ACM SIGGRAPH 2007 Sketches*, 1–5. https://doi.org/10.1145/1278780.1278802.
