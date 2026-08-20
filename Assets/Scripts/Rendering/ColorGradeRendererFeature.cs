using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;

public class ColorGradeRendererFeature : ScriptableRendererFeature
{
    class ColorGradePass : ScriptableRenderPass
    {
        Material _material;

        class PassData
        {
            public TextureHandle src;
            public Material material;
        }

        public ColorGradePass(Material material)
        {
            _material = material;
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture = true;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            var resourceData = frameData.Get<UniversalResourceData>();

            if (resourceData.isActiveTargetBackBuffer)
                return;

            TextureHandle src = resourceData.activeColorTexture;

            var desc = renderGraph.GetTextureDesc(src);
            desc.name = "_ColorGradeDst";
            desc.clearBuffer = false;
            TextureHandle dst = renderGraph.CreateTexture(desc);

            using (var builder = renderGraph.AddRasterRenderPass<PassData>("Tactics/ColorGrade", out var passData))
            {
                passData.src = src;
                passData.material = _material;

                builder.UseTexture(src);
                builder.SetRenderAttachment(dst, 0);
                builder.AllowPassCulling(false);
                builder.AllowGlobalStateModification(true);

                builder.SetRenderFunc((PassData data, RasterGraphContext ctx) =>
                {
                    ctx.cmd.SetGlobalTexture("_BlitTexture", data.src);
                    ctx.cmd.SetGlobalVector("_BlitScaleBias", new Vector4(1, 1, 0, 0));
                    ctx.cmd.DrawProcedural(Matrix4x4.identity, data.material, 0, MeshTopology.Triangles, 3);
                });
            }

            resourceData.cameraColor = dst;
        }
    }

    Material _material;
    ColorGradePass _pass;

    public override void Create()
    {
        var shader = Shader.Find("Tactics/PostProcess/ColorGrade");
        if (shader == null)
        {
            Debug.LogWarning("[ColorGrade] Shader 'Tactics/PostProcess/ColorGrade' not found.");
            return;
        }
        _material = CoreUtils.CreateEngineMaterial(shader);
        _pass = new ColorGradePass(_material);
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (_material == null || _pass == null) return;

        var stack = VolumeManager.instance.stack;
        var volume = stack.GetComponent<ColorGradeVolume>();
        if (volume == null || !volume.IsActive()) return;

        _material.SetFloat("_Contrast", volume.contrast.value);
        _material.SetFloat("_Saturation", volume.saturation.value);
        _material.SetFloat("_Temperature", volume.temperature.value);
        _material.SetColor("_Lift", volume.lift.value);
        _material.SetColor("_Gain", volume.gain.value);
        _material.SetFloat("_VignetteIntensity", volume.vignetteIntensity.value);
        _material.SetFloat("_VignetteRadius", volume.vignetteRadius.value);
        _material.SetFloat("_VignetteSoftness", volume.vignetteSoftness.value);
        _material.SetFloat("_ScreenDarken", ScreenDarkenController.CurrentAmount);

        renderer.EnqueuePass(_pass);
    }

    protected override void Dispose(bool disposing)
    {
        CoreUtils.Destroy(_material);
    }
}
