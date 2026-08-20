using System;
using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class ImpactBurst : MonoBehaviour, IVfxModuleEffect
{
    static readonly int ColorProp = Shader.PropertyToID("_Color");
    static readonly int RangedColorProp = Shader.PropertyToID("_RangedColor");
    static readonly int InstinctiveColorProp = Shader.PropertyToID("_InstinctiveColor");
    static readonly int ProgressProp = Shader.PropertyToID("_Progress");

    public float duration = 0.25f;
    public float startScale = 0.2f;
    public float endScale = 1f;

    Material _mat;
    float _elapsed;
    float _playDuration;
    Action _onFinished;

    public void Play(ProjectileKind kind, Color? colorOverride = null, float? durationOverride = null,
        Action onFinished = null)
    {
        _mat = GetComponent<MeshRenderer>().material;
        if (colorOverride.HasValue)
        {
            _mat.SetColor(ColorProp, colorOverride.Value);
        }
        else
        {
            int colorProp = kind == ProjectileKind.Instinctive ? InstinctiveColorProp : RangedColorProp;
            _mat.SetColor(ColorProp, _mat.GetColor(colorProp));
        }

        Camera cam = Camera.main;
        if (cam != null)
            transform.rotation = cam.transform.rotation;

        transform.localScale = Vector3.one * startScale;
        _playDuration = durationOverride ?? duration;
        _onFinished = onFinished;
        _elapsed = 0f;
    }

    void Update()
    {
        _elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(_elapsed / _playDuration);

        transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, t);
        _mat.SetFloat(ProgressProp, t);

        if (t >= 1f)
            Finish();
    }

    void Finish()
    {
        _onFinished?.Invoke();
        _onFinished = null;

        if (TryGetComponent(out PooledVfxHandle handle))
            handle.Release();
        else
            Destroy(gameObject);
    }

    void IVfxModuleEffect.Play(Color? tint, float? durationOverride, Action onFinished) =>
        Play(ProjectileKind.Instinctive, tint, durationOverride, onFinished);
}
