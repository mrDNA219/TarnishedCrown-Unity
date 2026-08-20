using System;
using UnityEngine;

public enum ProjectileKind { Ranged, Instinctive }

[RequireComponent(typeof(MeshRenderer))]
public class Projectile : MonoBehaviour
{
    static readonly int ColorProp = Shader.PropertyToID("_Color");
    static readonly int RangedColorProp = Shader.PropertyToID("_RangedColor");
    static readonly int InstinctiveColorProp = Shader.PropertyToID("_InstinctiveColor");
    static readonly int TintColorProp = Shader.PropertyToID("_TintColor");

    [Header("Flight")]
    public float speed = 12f;
    public float archHeightScale = 0.35f;

    [Header("Impact")]
    public GameObject impactBurstPrefab;

    Vector3 _from;
    Vector3 _to;
    Vector3 _ctrl;
    float _duration;
    float _elapsed;
    Action _onArrive;
    Material _mat;
    ProjectileKind _kind;

    public void Launch(Vector3 from, Vector3 to, ProjectileKind kind, Action onArrive,
        Color? colorOverride = null, float? speedOverride = null, float? archHeightOverride = null)
    {
        _from = from;
        _to = to;
        _kind = kind;
        float arch = archHeightOverride ?? archHeightScale;
        float sp = speedOverride ?? speed;
        _ctrl = ArcMath.ControlPoint(from, to, arch);
        _duration = Mathf.Max(0.05f, Vector3.Distance(from, to) / sp);
        _onArrive = onArrive;
        _elapsed = 0f;

        _mat = GetComponent<MeshRenderer>().material;
        if (_mat.HasProperty(TintColorProp))
        {
            _mat.SetColor(TintColorProp, colorOverride ?? Color.white);
        }
        else if (colorOverride.HasValue)
        {
            _mat.SetColor(ColorProp, colorOverride.Value);
        }
        else
        {
            int colorProp = kind == ProjectileKind.Instinctive ? InstinctiveColorProp : RangedColorProp;
            _mat.SetColor(ColorProp, _mat.GetColor(colorProp));
        }

        transform.position = from;
    }

    void Update()
    {
        _elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(_elapsed / _duration);
        transform.position = ArcMath.Evaluate(_from, _to, _ctrl, t);

        Camera cam = Camera.main;
        if (cam != null)
            transform.rotation = cam.transform.rotation;

        if (t >= 1f)
            Arrive();
    }

    void Arrive()
    {
        if (impactBurstPrefab != null)
        {
            GameObject burst = Instantiate(impactBurstPrefab, transform.position, Quaternion.identity);
            if (burst.TryGetComponent(out ImpactBurst impactBurst))
                impactBurst.Play(_kind);
        }

        _onArrive?.Invoke();

        if (TryGetComponent(out PooledVfxHandle handle))
            handle.Release();
        else
            Destroy(gameObject);
    }
}
