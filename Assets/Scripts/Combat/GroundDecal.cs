using System;
using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class GroundDecal : MonoBehaviour, IVfxModuleEffect
{
    static readonly int ColorProp = Shader.PropertyToID("_Color");
    static readonly int ProgressProp = Shader.PropertyToID("_Progress");

    public float duration = 4f;
    public AnimationCurve alphaCurve = new AnimationCurve(
        new Keyframe(0f, 1f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0f));

    Material _mat;
    float _elapsed;
    float _playDuration;
    Action _onFinished;

    public void Play(Color? colorOverride = null, float? durationOverride = null, Action onFinished = null)
    {
        _mat = GetComponent<MeshRenderer>().material;
        if (colorOverride.HasValue)
            _mat.SetColor(ColorProp, colorOverride.Value);

        _playDuration = Mathf.Max(0.05f, durationOverride ?? duration);
        _onFinished = onFinished;
        _elapsed = 0f;
        _mat.SetFloat(ProgressProp, alphaCurve.Evaluate(0f));
    }

    void Update()
    {
        _elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(_elapsed / _playDuration);
        _mat.SetFloat(ProgressProp, alphaCurve.Evaluate(t));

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
}
