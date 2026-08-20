using System;
using UnityEngine;

[RequireComponent(typeof(Light))]
public class TransientLight : MonoBehaviour, IVfxModuleEffect
{
    public AnimationCurve intensityCurve = new AnimationCurve(
        new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0f));

    [Header("Defaults (used when dispatched as a manifestation beat)")]
    public float intensity = 3f;
    public float range = 3f;
    public float duration = 0.3f;

    Light _light;
    float _elapsed;
    float _playDuration;
    float _peakIntensity;
    Action _onFinished;

    void Awake()
    {
        _light = GetComponent<Light>();
        _light.type = LightType.Point;
    }

    public void Play(Color color, float intensity, float range, float duration, Action onFinished = null)
    {
        _light.color = color;
        _light.range = range;
        _peakIntensity = intensity;
        _playDuration = Mathf.Max(0.05f, duration);
        _onFinished = onFinished;
        _elapsed = 0f;
        _light.intensity = 0f;
    }

    void Update()
    {
        _elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(_elapsed / _playDuration);
        _light.intensity = intensityCurve.Evaluate(t) * _peakIntensity;

        if (t >= 1f)
            Finish();
    }

    void Finish()
    {
        _light.intensity = 0f;
        _onFinished?.Invoke();
        _onFinished = null;

        if (TryGetComponent(out PooledVfxHandle handle))
            handle.Release();
        else
            Destroy(gameObject);
    }

    void IVfxModuleEffect.Play(Color? tint, float? durationOverride, Action onFinished) =>
        Play(tint ?? Color.white, intensity, range, durationOverride ?? duration, onFinished);
}
