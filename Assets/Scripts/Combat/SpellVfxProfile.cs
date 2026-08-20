using UnityEngine;

[CreateAssetMenu(fileName = "NewSpellVfx", menuName = "Tactics/Spell VFX Profile")]
public class SpellVfxProfile : ScriptableObject
{
    [Header("Modules (ordered by Start Delay; Caster-targeted modules are typically the windup)")]
    public VfxModule[] modules;

    [Header("Color")]
    public bool hasTintOverride;
    public Color tint = Color.white;

    [Header("Camera Shake Override")]
    public float shakeIntensityOverride = -1f; 
    public float shakeDurationOverride = -1f;

    [Header("Screen Darken")]
    [Range(0f, 1f)] public float darkenAmount = 0f;
    public float darkenFadeInDuration = 0.15f;
    public float darkenFadeOutDuration = 0.4f;
}
