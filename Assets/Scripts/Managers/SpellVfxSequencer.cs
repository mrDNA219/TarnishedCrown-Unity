using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class SpellVfxSequencer : MonoBehaviour
{
    [Header("References")]
    public MapGrid grid;
    public VfxPool pool;
    public CameraController cameraController;
    public ScreenDarkenController screenDarkenController;

    [Header("Fallback (used when an instinctive has no profile, or an empty module list)")]
    public GameObject defaultImpactPrefab;

    static readonly Quaternion FlatDecalRotation = Quaternion.Euler(90f, 0f, 0f);

    public void PlayCastSequence(Unit caster, Vector2Int targetPosition, InstinctiveData instinctive,
        IEnumerable<Vector2Int> affectedTiles, Action onComplete)
    {
        List<Vector2Int> tiles = affectedTiles?.ToList() ?? new List<Vector2Int> { targetPosition };
        StartCoroutine(RunSequence(caster, targetPosition, instinctive, tiles, onComplete));
    }

    IEnumerator RunSequence(Unit caster, Vector2Int targetPosition, InstinctiveData instinctive,
        List<Vector2Int> tiles, Action onComplete)
    {
        SpellVfxProfile profile = instinctive.vfx;
        Color? tint = profile != null && profile.hasTintOverride ? profile.tint : (Color?)null;
        Vector3 casterPos = grid.TileWorldPos(caster.gridPosition);

        List<VfxModule> modules = ResolveModules(profile);
        if (modules.Count > 0)
        {
            ApplyShakeOverride(profile);
            BeginDarkenOverride(profile);
            yield return RunModules(modules, casterPos, targetPosition, tiles, tint);
            EndDarkenOverride(profile);
        }

        onComplete?.Invoke();
    }

    List<VfxModule> ResolveModules(SpellVfxProfile profile)
    {
        if (profile != null && profile.modules != null && profile.modules.Length > 0)
            return profile.modules.OrderBy(m => m.startDelay).ToList();

        if (defaultImpactPrefab == null) return new List<VfxModule>();

        return new List<VfxModule>
        {
            new VfxModule { prefab = defaultImpactPrefab, targetMode = ModuleTargetMode.Footprint, gatesResolve = true }
        };
    }

    IEnumerator RunModules(List<VfxModule> modules, Vector3 casterPos, Vector2Int targetPosition,
        List<Vector2Int> tiles, Color? tint)
    {
        float elapsed = 0f;
        int pending = 0;

        void OnModuleFinished() => pending--;

        foreach (VfxModule module in modules)
        {
            float wait = module.startDelay - elapsed;
            if (wait > 0f)
            {
                yield return new WaitForSeconds(wait);
                elapsed += wait;
            }

            Action gateCallback = module.gatesResolve ? OnModuleFinished : (Action)null;

            switch (module.targetMode)
            {
                case ModuleTargetMode.Caster:
                    if (SpawnModule(module.prefab, casterPos, tint, gateCallback) && module.gatesResolve)
                        pending++;
                    break;

                case ModuleTargetMode.CasterToTarget:
                    Vector3 targetWorld = grid.TileWorldPos(targetPosition);
                    if (SpawnTravelModule(module.prefab, casterPos, targetWorld, tint, gateCallback) && module.gatesResolve)
                        pending++;
                    break;

                case ModuleTargetMode.FromAbove:
                    Vector3 fallTarget = grid.TileWorldPos(targetPosition);
                    Vector3 fallFrom = fallTarget + Vector3.up * module.fromHeight;
                    if (SpawnTravelModule(module.prefab, fallFrom, fallTarget, tint, gateCallback) && module.gatesResolve)
                        pending++;
                    break;

                case ModuleTargetMode.Bounce:
                    List<Vector3> waypoints = new List<Vector3> { casterPos };
                    foreach (Vector2Int pos in tiles)
                    {
                        if (grid.GetTile(pos) == null) continue;
                        waypoints.Add(grid.TileWorldPos(pos));
                    }
                    if (SpawnBounceModule(module.prefab, waypoints, tint, gateCallback) && module.gatesResolve)
                        pending++;
                    break;

                case ModuleTargetMode.Footprint:
                    foreach (Vector2Int pos in tiles)
                    {
                        if (grid.GetTile(pos) == null) continue;

                        Vector3 worldPos = grid.TileWorldPos(pos);
                        if (SpawnModule(module.prefab, worldPos, tint, gateCallback) && module.gatesResolve)
                            pending++;
                    }
                    break;

                default: // Center
                    Vector3 centerPos = grid.TileWorldPos(targetPosition);
                    if (SpawnModule(module.prefab, centerPos, tint, gateCallback) && module.gatesResolve)
                        pending++;
                    break;
            }
        }

        yield return new WaitUntil(() => pending <= 0);
    }

    bool SpawnModule(GameObject prefab, Vector3 spawnPos, Color? tint, Action onFinished)
    {
        if (prefab == null) return false;

        GameObject obj = pool.Get(prefab, spawnPos, Quaternion.identity);

        if (obj.TryGetComponent(out GroundDecal decal))
        {
            obj.transform.rotation = FlatDecalRotation;
            decal.Play(tint, null, onFinished);
            return true;
        }
        if (obj.TryGetComponent(out PixelExplosion pixelExplosion))
        {
            float groundY = spawnPos.y - grid.heightStep * 3f;
            obj.transform.position = new Vector3(spawnPos.x, groundY + pixelExplosion.detonationHeight, spawnPos.z);
            pixelExplosion.Play(tint, null, onFinished);
            return true;
        }
        if (obj.TryGetComponent(out EmberEruption emberEruption))
        {
            float groundYEmber = spawnPos.y - grid.heightStep * 3f;
            obj.transform.position = new Vector3(spawnPos.x, groundYEmber + emberEruption.detonationHeight, spawnPos.z);
            emberEruption.Play(tint, null, onFinished);
            return true;
        }
        if (obj.TryGetComponent(out IVfxModuleEffect moduleEffect))
        {
            moduleEffect.Play(tint, null, onFinished);
            return true;
        }
        return false;
    }

    bool SpawnTravelModule(GameObject prefab, Vector3 fromPos, Vector3 toPos, Color? tint, Action onFinished)
    {
        if (prefab == null) return false;

        GameObject obj = pool.Get(prefab, fromPos, Quaternion.identity);
        if (!obj.TryGetComponent(out Projectile projectile)) return false;

        projectile.Launch(fromPos, toPos, ProjectileKind.Instinctive, () => onFinished?.Invoke(), tint);
        return true;
    }

    bool SpawnBounceModule(GameObject prefab, List<Vector3> waypoints, Color? tint, Action onFinished)
    {
        if (prefab == null || waypoints.Count < 2) return false;

        GameObject obj = pool.Get(prefab, waypoints[0], Quaternion.identity);
        if (!obj.TryGetComponent(out BouncingProjectile bouncer)) return false;

        bouncer.Launch(waypoints, tint, () => onFinished?.Invoke());
        return true;
    }

    void ApplyShakeOverride(SpellVfxProfile profile)
    {
        if (profile == null || cameraController == null || profile.shakeIntensityOverride < 0f) return;

        float shakeDuration = profile.shakeDurationOverride >= 0f ? profile.shakeDurationOverride : 0.15f;
        cameraController.Shake(profile.shakeIntensityOverride, shakeDuration);
    }

    void BeginDarkenOverride(SpellVfxProfile profile)
    {
        if (profile == null || screenDarkenController == null || profile.darkenAmount <= 0f) return;

        screenDarkenController.BeginDarken(profile.darkenAmount, profile.darkenFadeInDuration);
    }

    void EndDarkenOverride(SpellVfxProfile profile)
    {
        if (profile == null || screenDarkenController == null || profile.darkenAmount <= 0f) return;

        screenDarkenController.EndDarken(profile.darkenFadeOutDuration);
    }
}
