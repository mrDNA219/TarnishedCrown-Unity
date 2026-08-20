using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class BouncingProjectile : MonoBehaviour
{
    static readonly int TintColorProp = Shader.PropertyToID("_TintColor");

    [Header("Flight")]
    public float hopSpeed = 16f;
    public float archHeightScale = 0.2f;

    List<Vector3> _waypoints;
    int _hopIndex;
    Vector3 _from;
    Vector3 _to;
    Vector3 _ctrl;
    float _duration;
    float _elapsed;
    Action _onFinished;
    Material _mat;

    public void Launch(List<Vector3> waypoints, Color? tint, Action onFinished)
    {
        _mat = GetComponent<MeshRenderer>().material;
        _mat.SetColor(TintColorProp, tint ?? Color.white);
        _onFinished = onFinished;

        if (waypoints == null || waypoints.Count < 2)
        {
            if (waypoints != null && waypoints.Count > 0)
                transform.position = waypoints[0];
            Finish();
            return;
        }

        _waypoints = waypoints;
        transform.position = _waypoints[0];
        _hopIndex = 0;
        BeginHop();
    }

    void BeginHop()
    {
        _from = _waypoints[_hopIndex];
        _to = _waypoints[_hopIndex + 1];
        _ctrl = ArcMath.ControlPoint(_from, _to, archHeightScale);
        _duration = Mathf.Max(0.05f, Vector3.Distance(_from, _to) / hopSpeed);
        _elapsed = 0f;
    }

    void Update()
    {
        if (_waypoints == null) return;

        _elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(_elapsed / _duration);
        transform.position = ArcMath.Evaluate(_from, _to, _ctrl, t);

        Camera cam = Camera.main;
        if (cam != null)
            transform.rotation = cam.transform.rotation;

        if (t >= 1f)
        {
            _hopIndex++;
            if (_hopIndex >= _waypoints.Count - 1)
                Finish();
            else
                BeginHop();
        }
    }

    void Finish()
    {
        _waypoints = null;
        _onFinished?.Invoke();
        _onFinished = null;

        if (TryGetComponent(out PooledVfxHandle handle))
            handle.Release();
        else
            Destroy(gameObject);
    }
}
