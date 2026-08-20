using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class GroundGather : MonoBehaviour, IVfxModuleEffect
{
    static readonly int TintProp = Shader.PropertyToID("_TintColor");
    static readonly int ProgressProp = Shader.PropertyToID("_Progress");
    static readonly int SeedOffsetProp = Shader.PropertyToID("_SeedOffset");
    static readonly Quaternion FlatRotation = Quaternion.Euler(90f, 0f, 0f);

    [Header("Quad Size (world units, baked once)")]
    public float quadSize = 3f;

    [Header("Height Above Ground")]
    public float hoverHeight = 0.02f;

    [Header("Timing")]
    public float duration = 1.2f;

    Mesh _mesh;
    Material _mat;
    float _elapsed;
    float _playDuration;
    Action _onFinished;

    void Awake()
    {
        _mesh = BuildMesh();
        GetComponent<MeshFilter>().mesh = _mesh;
    }

    public void Play(Color? tint, float? durationOverride, Action onFinished)
    {
        _mat = GetComponent<MeshRenderer>().material;
        _mat.SetColor(TintProp, tint ?? Color.white);
        _mat.SetFloat(SeedOffsetProp, UnityEngine.Random.Range(0f, 1000f));

        transform.rotation = FlatRotation;
        transform.position += Vector3.up * hoverHeight;

        _playDuration = Mathf.Max(0.05f, durationOverride ?? duration);
        _onFinished = onFinished;
        _elapsed = 0f;
        _mat.SetFloat(ProgressProp, 0f);
    }

    void Update()
    {
        _elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(_elapsed / _playDuration);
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

    Mesh BuildMesh()
    {
        float h = quadSize * 0.5f;
        var verts = new List<Vector3>
        {
            new Vector3(-h, -h, 0f), new Vector3(h, -h, 0f), new Vector3(h, h, 0f), new Vector3(-h, h, 0f)
        };
        var uvs = new List<Vector2>
        {
            new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1)
        };
        var tris = new List<int> { 0, 1, 2, 0, 2, 3 };

        var mesh = new Mesh { name = "GroundGatherQuad" };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }
}
