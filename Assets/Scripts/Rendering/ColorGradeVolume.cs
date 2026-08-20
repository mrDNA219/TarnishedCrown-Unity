using System;
using UnityEngine;
using UnityEngine.Rendering;

[Serializable, VolumeComponentMenu("Tactics/Color Grade")]
public sealed class ColorGradeVolume : VolumeComponent, IPostProcessComponent
{
    public ClampedFloatParameter contrast = new ClampedFloatParameter(1f, 0f, 2f);
    public ClampedFloatParameter saturation = new ClampedFloatParameter(1f, 0f, 2f);
    public ClampedFloatParameter temperature = new ClampedFloatParameter(0f, -1f, 1f);
    public ColorParameter lift = new ColorParameter(Color.black, false, false, true);
    public ColorParameter gain = new ColorParameter(Color.white, false, false, true);
    public ClampedFloatParameter vignetteIntensity = new ClampedFloatParameter(0f, 0f, 1f);
    public ClampedFloatParameter vignetteRadius = new ClampedFloatParameter(0.35f, 0f, 1f);
    public ClampedFloatParameter vignetteSoftness = new ClampedFloatParameter(0.3f, 0f, 1f);

    public bool IsActive() => active;
    public bool IsTileCompatible() => false;
}
