using UnityEngine;

public enum ModuleTargetMode { Caster, Center, Footprint, CasterToTarget, FromAbove, Bounce }

// One entry in a spell's VFX sequence (SpellVfxProfile.modules).
[System.Serializable]
public struct VfxModule
{
    public GameObject prefab;
    public float startDelay;          // seconds from sequence start — absolute, not cumulative
    public ModuleTargetMode targetMode;
    public bool gatesResolve;         // true = SpellVfxSequencer waits for this module to finish before resolving damage/heal/tile-status
    public float fromHeight;          // FromAbove only: how high above the target the fall starts
}
